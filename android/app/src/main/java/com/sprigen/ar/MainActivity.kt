package com.sprigen.ar

import android.Manifest
import android.app.Activity
import android.app.AlertDialog
import android.content.pm.PackageManager
import android.graphics.SurfaceTexture
import android.hardware.Camera
import android.hardware.Sensor
import android.hardware.SensorEvent
import android.hardware.SensorEventListener
import android.hardware.SensorManager
import android.opengl.GLES11Ext
import android.opengl.GLES20
import android.opengl.GLSurfaceView
import android.os.Bundle
import android.view.Gravity
import android.view.MotionEvent
import android.view.Surface
import android.view.View
import android.text.InputType
import android.widget.Button
import android.widget.EditText
import android.widget.FrameLayout
import android.widget.LinearLayout
import android.widget.TextView
import androidx.core.app.ActivityCompat
import androidx.core.content.ContextCompat
import java.net.HttpURLConnection
import java.net.URL
import java.net.URLEncoder
import java.nio.ByteBuffer
import java.nio.ByteOrder
import java.nio.FloatBuffer
import org.json.JSONObject
import java.util.UUID
import java.util.concurrent.Executors
import java.util.concurrent.ScheduledFuture
import java.util.concurrent.TimeUnit
import kotlin.math.cos
import kotlin.math.sin
import kotlin.math.atan2
import kotlin.math.abs
import javax.microedition.khronos.egl.EGLConfig
import javax.microedition.khronos.opengles.GL10

class MainActivity : Activity(), GLSurfaceView.Renderer, SensorEventListener {
    private data class Target(var azimuth: Float, var elevation: Float, var azimuthSpeed: Float, var elevationSpeed: Float, val phase: Float)
    private lateinit var gl: GLSurfaceView
    private lateinit var status: TextView
    private lateinit var scoreView: TextView
    private lateinit var targetsView: TextView
    private lateinit var ammoView: TextView
    private var camera: Camera? = null
    private var surfaceTexture: SurfaceTexture? = null
    private var textureId = -1
    private var cameraProgram = 0
    private var cameraPosition = 0
    private var cameraUv = 0
    private var cameraTexture = 0
    private var overlayProgram = 0
    private var overlayPosition = 0
    private var overlayColor = 0
    private var score = 0
    private var mode = "TRAINING"
    private var wave = 1
    private var shots = 0
    private var hits = 0
    private var ammo = 8
    private var streak = 0
    private lateinit var sensorManager: SensorManager
    private var rotationSensor: Sensor? = null
    @Volatile private var phoneYaw = 0f
    @Volatile private var phonePitch = 0f
    @Volatile private var worldCenterYaw = 0f
    @Volatile private var worldCenterPitch = 0f
    private var lastDroneUpdate = 0L
    private val horizontalHalfFov = 0.72f
    private val verticalHalfFov = 0.43f
    private val taps = java.util.concurrent.ConcurrentLinkedQueue<Pair<Float, Float>>()
    private val targets = mutableListOf<Target>()
    private val quad = floatArrayOf(-1f,-1f, 1f,-1f, -1f,1f, 1f,1f)
    private val tex = floatArrayOf(0f,1f, 1f,1f, 0f,0f, 1f,0f)
    private var laserX = 0f
    private var laserY = 0f
    private var laserUntil = 0L
    private val networkExecutor = Executors.newSingleThreadScheduledExecutor()
    private var multiplayerTask: ScheduledFuture<*>? = null
    private var multiplayerUrl = ""
    private var multiplayerRoom = ""
    private val playerId = UUID.randomUUID().toString().replace("-", "").take(12)
    private var remotePlayers = 0
    private var opponentScore = 0

    override fun onCreate(savedInstanceState: Bundle?) {
        super.onCreate(savedInstanceState)
        sensorManager = getSystemService(SENSOR_SERVICE) as SensorManager
        rotationSensor = sensorManager.getDefaultSensor(Sensor.TYPE_ROTATION_VECTOR)
        window.decorView.systemUiVisibility = View.SYSTEM_UI_FLAG_FULLSCREEN or View.SYSTEM_UI_FLAG_HIDE_NAVIGATION or View.SYSTEM_UI_FLAG_IMMERSIVE_STICKY
        val root = FrameLayout(this)
        gl = GLSurfaceView(this).apply {
            preserveEGLContextOnPause = true
            setEGLContextClientVersion(2)
            setRenderer(this@MainActivity)
            renderMode = GLSurfaceView.RENDERMODE_CONTINUOUSLY
            setOnTouchListener { _, e ->
                if (e.action == MotionEvent.ACTION_UP) taps.add(Pair(e.x / width.coerceAtLeast(1), e.y / height.coerceAtLeast(1)))
                true
            }
        }
        root.addView(gl)
        val hud = LinearLayout(this).apply {
            orientation = LinearLayout.VERTICAL
            setPadding(22, 18, 22, 18)
            gravity = Gravity.TOP or Gravity.START
        }
        status = TextView(this).apply {
            text = "SPRIGEN • CAMERA MODE • Tap to shoot"
            textSize = 15f
            setTextColor(0xFFFFFFFF.toInt())
        }
        scoreView = TextView(this).apply {
            text = "SCORE 0"
            textSize = 21f
            setTextColor(0xFF35E6FF.toInt())
        }
        targetsView = TextView(this).apply {
            text = "TARGETS 4 • WAVE 1"
            textSize = 14f
            setTextColor(0xFFFFFFFF.toInt())
        }
        ammoView = TextView(this).apply {
            text = "AMMO 8 / 8"
            textSize = 15f
            setTextColor(0xFFFFD166.toInt())
        }
        hud.addView(status); hud.addView(scoreView); hud.addView(targetsView); hud.addView(ammoView)
        val modes = LinearLayout(this).apply { orientation = LinearLayout.HORIZONTAL }
        listOf("TRAINING", "SOLO").forEach { label ->
            modes.addView(Button(this).apply {
                text = label
                setOnClickListener {
                    mode = label
                    resetGame()
                    status.text = "$label • Aim at the targets and tap"
                }
            })
        }
        hud.addView(modes)
        hud.addView(Button(this).apply {
            text = "MULTIPLAYER ROOM"
            setOnClickListener { showMultiplayerSetup() }
        })
        root.addView(hud, FrameLayout.LayoutParams(FrameLayout.LayoutParams.WRAP_CONTENT, FrameLayout.LayoutParams.WRAP_CONTENT, Gravity.TOP or Gravity.START))
        root.addView(Button(this).apply {
            text = "FIRE"
            textSize = 18f
            setOnClickListener {
                if (ammo > 0) taps.add(Pair(0.5f, 0.5f)) else status.text = "MAGAZINE EMPTY • Press RELOAD"
            }
        }, FrameLayout.LayoutParams(170, 110, Gravity.BOTTOM or Gravity.RIGHT).apply { setMargins(0,0,28,28) })
        root.addView(Button(this).apply {
            text = "RELOAD"
            setOnClickListener { ammo = 8; ammoView.text = "AMMO 8 / 8"; status.text = "RELOADED • Ready!" }
        }, FrameLayout.LayoutParams(150, 90, Gravity.BOTTOM or Gravity.LEFT).apply { setMargins(24,0,0,32) })
        setContentView(root)
        if (ContextCompat.checkSelfPermission(this, Manifest.permission.CAMERA) != PackageManager.PERMISSION_GRANTED) {
            ActivityCompat.requestPermissions(this, arrayOf(Manifest.permission.CAMERA), 7)
        }
    }

    private fun showMultiplayerSetup() {
        val layout = LinearLayout(this).apply { orientation = LinearLayout.VERTICAL; setPadding(28,12,28,4) }
        val urlInput = EditText(this).apply {
            hint = "Firebase Realtime Database URL"
            inputType = InputType.TYPE_CLASS_TEXT or InputType.TYPE_TEXT_VARIATION_URI
            setSingleLine(true); setText(getPreferences(MODE_PRIVATE).getString("firebase_url", ""))
        }
        val roomInput = EditText(this).apply {
            hint = "Room code (e.g. ROOM7)"
            inputType = InputType.TYPE_CLASS_TEXT or InputType.TYPE_TEXT_FLAG_CAP_CHARACTERS
            setSingleLine(true)
        }
        val nameInput = EditText(this).apply {
            hint = "Player name"
            inputType = InputType.TYPE_CLASS_TEXT or InputType.TYPE_TEXT_FLAG_CAP_WORDS
            setSingleLine(true); setText(getPreferences(MODE_PRIVATE).getString("player_name", "Player"))
        }
        layout.addView(urlInput); layout.addView(roomInput); layout.addView(nameInput)
        AlertDialog.Builder(this).setTitle("Join a multiplayer room")
            .setMessage("Both phones use the same Firebase URL and room code.")
            .setView(layout).setNegativeButton("CANCEL", null)
            .setPositiveButton("JOIN") { _, _ ->
                val url = urlInput.text.toString().trim().trimEnd('/')
                val room = roomInput.text.toString().trim().uppercase().filter { it.isLetterOrDigit() || it == '-' || it == '_' }
                val name = nameInput.text.toString().trim().ifBlank { "Player" }.take(18)
                if (!url.startsWith("https://") || room.isBlank()) status.text = "Enter a valid HTTPS URL and room code"
                else {
                    getPreferences(MODE_PRIVATE).edit().putString("firebase_url", url).putString("player_name", name).apply()
                    startMultiplayer(url, room, name)
                }
            }.show()
    }

    private fun startMultiplayer(url: String, room: String, name: String) {
        multiplayerTask?.cancel(true)
        multiplayerUrl = url; multiplayerRoom = room; mode = "MULTI"
        resetGame()
        status.text = "Connecting to room $room..."
        multiplayerTask = networkExecutor.scheduleAtFixedRate({ syncMultiplayer(name) }, 0, 2, TimeUnit.SECONDS)
    }

    private fun syncMultiplayer(name: String) {
        try {
            val roomPath = "/rooms/" + URLEncoder.encode(multiplayerRoom, "UTF-8") + "/players"
            val root = multiplayerUrl.trimEnd('/')
            val get = URL(root + roomPath + ".json").openConnection() as HttpURLConnection
            get.connectTimeout = 5000; get.readTimeout = 5000
            val existing = get.inputStream.bufferedReader().use { it.readText() }; get.disconnect()
            val now = System.currentTimeMillis()
            val players = if (existing == "null" || existing.isBlank()) JSONObject() else JSONObject(existing)
            var count = 0; var bestOpponent = 0
            val keys = players.keys()
            while (keys.hasNext()) {
                val key = keys.next(); val p = players.optJSONObject(key) ?: continue
                if (now - p.optLong("updatedAt", 0L) < 15000L) {
                    count++
                    if (key != playerId) bestOpponent = maxOf(bestOpponent, p.optInt("score", 0))
                }
            }
            val player = JSONObject().put("name", name).put("score", score).put("hits", hits).put("mode", "MULTI").put("updatedAt", now)
            val write = URL(root + roomPath + "/" + playerId + ".json").openConnection() as HttpURLConnection
            write.requestMethod = "PUT"; write.doOutput = true; write.connectTimeout = 5000; write.readTimeout = 5000
            write.setRequestProperty("Content-Type", "application/json; charset=utf-8")
            write.outputStream.use { it.write(player.toString().toByteArray(Charsets.UTF_8)) }
            write.inputStream.close(); write.disconnect()
            remotePlayers = count; opponentScore = bestOpponent
            runOnUiThread {
                if (mode == "MULTI") {
                    targetsView.text = "ROOM $multiplayerRoom • PLAYERS $remotePlayers"
                    scoreView.text = "YOU $score • OPPONENT $opponentScore"
                    status.text = if (remotePlayers > 1) "MULTIPLAYER CONNECTED • Shoot targets" else "ROOM READY • Waiting for player"
                }
            }
        } catch (_: Exception) {
            runOnUiThread { if (mode == "MULTI") status.text = "ROOM ERROR • Check Firebase URL and rules" }
        }
    }

    private fun resetGame() {
        worldCenterYaw = phoneYaw
        worldCenterPitch = phonePitch
        targets.clear(); score = 0; wave = 1; shots = 0; hits = 0; ammo = 8; streak = 0
        scoreView.text = "SCORE 0"; ammoView.text = "AMMO 8 / 8"
        spawnTargets(if (mode == "SOLO") 3 else 4)
        updateTargetsLabel()
    }

    private fun spawnTargets(count: Int) {
        // Store drone directions in world angles, not fixed screen coordinates.
        val spots = listOf(
            Pair(-0.48f, 0.22f), Pair(-0.16f, 0.30f), Pair(0.20f, 0.22f), Pair(0.48f, 0.30f),
            Pair(-0.38f, -0.16f), Pair(0.04f, -0.12f), Pair(0.38f, -0.18f), Pair(0.0f, 0.38f)
        )
        val offset = (System.nanoTime() % spots.size).toInt()
        repeat(count.coerceAtMost(spots.size)) { i ->
            val p = spots[(i + wave - 1 + offset) % spots.size]
            // Fixed world bearings: phone rotation moves the targets across the camera view.
            targets.add(Target(worldCenterYaw + p.first, worldCenterPitch + p.second, 0f, 0f, i * 1.7f + wave))
        }
        lastDroneUpdate = System.nanoTime()
        updateTargetsLabel()
    }

    private fun wrapAngle(value: Float): Float {
        var a = value
        while (a > Math.PI) a -= (2f * Math.PI).toFloat()
        while (a < -Math.PI) a += (2f * Math.PI).toFloat()
        return a
    }

    private fun targetScreenPosition(target: Target, now: Long): Pair<Float, Float>? {
        val dt = ((now - lastDroneUpdate).coerceAtLeast(0L) / 1_000_000_000f).coerceAtMost(0.05f)
        if (dt > 0f) {
            target.azimuth += target.azimuthSpeed * dt
            target.elevation += target.elevationSpeed * dt
            if (abs(wrapAngle(target.azimuth - worldCenterYaw)) > 0.62f) target.azimuthSpeed *= -1f
            if (abs(target.elevation - worldCenterPitch) > 0.42f) target.elevationSpeed *= -1f
        }
        val dx = wrapAngle(target.azimuth - phoneYaw)
        val dy = target.elevation - phonePitch
        val x = -dx / horizontalHalfFov
        val y = dy / verticalHalfFov
        if (x !in -1.15f..1.15f || y !in -1.15f..1.15f) return null
        return Pair(x, y)
    }

    override fun onSensorChanged(event: SensorEvent) {
        if (event.sensor.type != Sensor.TYPE_ROTATION_VECTOR) return
        val rotationMatrix = FloatArray(9)
        val remappedMatrix = FloatArray(9)
        val orientation = FloatArray(3)
        SensorManager.getRotationMatrixFromVector(rotationMatrix, event.values)
        val (axisX, axisY) = when (windowManager.defaultDisplay.rotation) {
            Surface.ROTATION_90 -> Pair(SensorManager.AXIS_Y, SensorManager.AXIS_MINUS_X)
            Surface.ROTATION_180 -> Pair(SensorManager.AXIS_MINUS_X, SensorManager.AXIS_MINUS_Y)
            Surface.ROTATION_270 -> Pair(SensorManager.AXIS_MINUS_Y, SensorManager.AXIS_X)
            else -> Pair(SensorManager.AXIS_X, SensorManager.AXIS_Y)
        }
        SensorManager.remapCoordinateSystem(rotationMatrix, axisX, axisY, remappedMatrix)
        SensorManager.getOrientation(remappedMatrix, orientation)
        phoneYaw = orientation[0]
        phonePitch = orientation[1]
    }

    override fun onAccuracyChanged(sensor: Sensor?, accuracy: Int) {}


    private fun updateTargetsLabel() {
        targetsView.text = "TARGETS ${targets.size} • WAVE $wave • SHOTS $shots"
    }

    override fun onResume() {
        super.onResume()
        gl.onResume()
        rotationSensor?.let { sensorManager.registerListener(this, it, SensorManager.SENSOR_DELAY_GAME) }
        if (ContextCompat.checkSelfPermission(this, Manifest.permission.CAMERA) == PackageManager.PERMISSION_GRANTED) {
            gl.queueEvent { openCamera() }
        }
    }

    override fun onPause() {
        sensorManager.unregisterListener(this)
        gl.queueEvent { closeCamera() }
        gl.onPause()
        super.onPause()
    }

    override fun onDestroy() {
        multiplayerTask?.cancel(true)
        networkExecutor.shutdownNow()
        super.onDestroy()
    }

    override fun onSurfaceCreated(unused: GL10?, config: EGLConfig?) {
        val ids = IntArray(1)
        GLES20.glGenTextures(1, ids, 0); textureId = ids[0]
        GLES20.glBindTexture(GLES11Ext.GL_TEXTURE_EXTERNAL_OES, textureId)
        GLES20.glTexParameteri(GLES11Ext.GL_TEXTURE_EXTERNAL_OES, GLES20.GL_TEXTURE_MIN_FILTER, GLES20.GL_LINEAR)
        GLES20.glTexParameteri(GLES11Ext.GL_TEXTURE_EXTERNAL_OES, GLES20.GL_TEXTURE_MAG_FILTER, GLES20.GL_LINEAR)
        val vs = "attribute vec4 aPosition; attribute vec2 aUv; varying vec2 vUv; void main(){gl_Position=aPosition;vUv=aUv;}"
        val fs = "#extension GL_OES_EGL_image_external : require\nprecision mediump float; uniform samplerExternalOES sTexture; varying vec2 vUv; void main(){gl_FragColor=texture2D(sTexture,vUv);}"
        cameraProgram = linkProgram(vs, fs)
        cameraPosition = GLES20.glGetAttribLocation(cameraProgram, "aPosition")
        cameraUv = GLES20.glGetAttribLocation(cameraProgram, "aUv")
        cameraTexture = GLES20.glGetUniformLocation(cameraProgram, "sTexture")
        val ovs = "attribute vec2 aPosition; void main(){gl_Position=vec4(aPosition,0.0,1.0);}"
        val ofs = "precision mediump float; uniform vec4 uColor; void main(){gl_FragColor=uColor;}"
        overlayProgram = linkProgram(ovs, ofs)
        overlayPosition = GLES20.glGetAttribLocation(overlayProgram, "aPosition")
        overlayColor = GLES20.glGetUniformLocation(overlayProgram, "uColor")
        openCamera()
    }

    private fun openCamera() {
        if (camera != null || ContextCompat.checkSelfPermission(this, Manifest.permission.CAMERA) != PackageManager.PERMISSION_GRANTED) return
        try {
            val cam = Camera.open()
            val st = SurfaceTexture(textureId)
            st.setOnFrameAvailableListener { gl.requestRender() }
            cam.setPreviewTexture(st)
            val params = cam.parameters
            val sizes = params.supportedPreviewSizes
            val chosen = sizes.minByOrNull { kotlin.math.abs(it.width * 1f / it.height - 16f / 9f) }
            if (chosen != null) params.setPreviewSize(chosen.width, chosen.height)
            cam.parameters = params
            val info = Camera.CameraInfo()
            Camera.getCameraInfo(0, info)
            val degrees = when (windowManager.defaultDisplay.rotation) {
                Surface.ROTATION_90 -> 90
                Surface.ROTATION_180 -> 180
                Surface.ROTATION_270 -> 270
                else -> 0
            }
            val displayOrientation = if (info.facing == Camera.CameraInfo.CAMERA_FACING_FRONT) {
                (360 - (info.orientation + degrees) % 360) % 360
            } else {
                (info.orientation - degrees + 360) % 360
            }
            cam.setDisplayOrientation(displayOrientation)
            cam.startPreview()
            camera = cam; surfaceTexture = st
        } catch (e: Exception) {
            runOnUiThread { status.text = "Camera error: ${e.javaClass.simpleName}" }
        }
    }

    private fun closeCamera() {
        try { camera?.stopPreview(); camera?.release() } catch (_: Exception) {}
        camera = null
        try { surfaceTexture?.release() } catch (_: Exception) {}
        surfaceTexture = null
    }

    private fun linkProgram(vertex: String, fragment: String): Int {
        val p = GLES20.glCreateProgram()
        val v = shader(GLES20.GL_VERTEX_SHADER, vertex); val f = shader(GLES20.GL_FRAGMENT_SHADER, fragment)
        GLES20.glAttachShader(p,v); GLES20.glAttachShader(p,f); GLES20.glLinkProgram(p)
        val ok = IntArray(1); GLES20.glGetProgramiv(p,GLES20.GL_LINK_STATUS,ok,0)
        if (ok[0] == 0) throw IllegalStateException(GLES20.glGetProgramInfoLog(p))
        return p
    }

    private fun shader(type: Int, src: String): Int {
        val id = GLES20.glCreateShader(type); GLES20.glShaderSource(id,src); GLES20.glCompileShader(id)
        val ok = IntArray(1); GLES20.glGetShaderiv(id,GLES20.GL_COMPILE_STATUS,ok,0)
        if (ok[0] == 0) throw IllegalStateException(GLES20.glGetShaderInfoLog(id))
        return id
    }

    override fun onSurfaceChanged(unused: GL10?, width: Int, height: Int) { GLES20.glViewport(0,0,width,height) }

    override fun onDrawFrame(unused: GL10?) {
        GLES20.glClear(GLES20.GL_COLOR_BUFFER_BIT or GLES20.GL_DEPTH_BUFFER_BIT)
        try { surfaceTexture?.updateTexImage() } catch (_: Exception) {}
        drawCamera()
        GLES20.glEnable(GLES20.GL_BLEND)
        GLES20.glBlendFunc(GLES20.GL_SRC_ALPHA, GLES20.GL_ONE_MINUS_SRC_ALPHA)
        val now = System.nanoTime()
        targets.forEach { target ->
            val screen = targetScreenPositionNoUpdate(target) ?: return@forEach
            drawDrone(screen.first, screen.second, 1f, target.phase, now)
        }
        drawLines(floatArrayOf(-0.025f,0f, 0.025f,0f, 0f,-0.04f, 0f,0.04f), GLES20.GL_LINES, 1f,1f,1f,0.8f,2f)
        drawWeapon()
        while (true) {
            val tap = taps.poll() ?: break
            val x = tap.first * 2f - 1f
            val y = 1f - tap.second * 2f
            if (ammo <= 0) { status.post { status.text = "MAGAZINE EMPTY • Press RELOAD" }; continue }
            ammo--; shots++
            ammoView.post { ammoView.text = "AMMO $ammo / 8" }
            val index = targets.indexOfFirst { t ->
                val p = targetScreenPositionNoUpdate(t)
                if (p == null) false else {
                    val dx = x - p.first; val dy = y - p.second
                    dx*dx + dy*dy < 0.105f * 0.105f
                }
            }
            if (index >= 0) {
                targets.removeAt(index); hits++; streak++
                val base = if (mode == "SOLO") 15 else 10
                val bonus = if (streak >= 3) 5 else 0
                score += base + bonus
                scoreView.post { scoreView.text = "SCORE $score • $hits HITS" }
                status.post { status.text = if (bonus > 0) "COMBO x$streak! +${base+bonus}" else "DIRECT HIT! +$base" }
                if (mode == "SOLO" && targets.isEmpty()) {
                    wave++; spawnTargets(3 + wave.coerceAtMost(5))
                    status.post { status.text = "WAVE $wave • Keep shooting!" }
                } else if (mode != "SOLO") {
                    // Training and multiplayer keep a full practice field after every hit.
                    spawnTargets(1)
                }
            } else {
                streak = 0
                status.post { status.text = "MISS • Aim at a glowing target" }
            }
            updateTargetsLabelSafe()
        }
    }

    private fun updateTargetsLabelSafe() { targetsView.post { updateTargetsLabel() } }

    private fun targetScreenPositionNoUpdate(target: Target): Pair<Float, Float>? {
        val dx = wrapAngle(target.azimuth - phoneYaw)
        val dy = target.elevation - phonePitch
        val x = -dx / horizontalHalfFov
        val y = dy / verticalHalfFov
        if (x !in -1.15f..1.15f || y !in -1.15f..1.15f) return null
        return Pair(x, y)
    }

    private fun drawCamera() {
        if (textureId < 0 || cameraProgram == 0) return
        GLES20.glUseProgram(cameraProgram)
        val p = buffer(quad); val t = buffer(tex)
        GLES20.glEnableVertexAttribArray(cameraPosition)
        GLES20.glVertexAttribPointer(cameraPosition,2,GLES20.GL_FLOAT,false,0,p)
        GLES20.glEnableVertexAttribArray(cameraUv)
        GLES20.glVertexAttribPointer(cameraUv,2,GLES20.GL_FLOAT,false,0,t)
        GLES20.glActiveTexture(GLES20.GL_TEXTURE0)
        GLES20.glBindTexture(GLES11Ext.GL_TEXTURE_EXTERNAL_OES,textureId)
        GLES20.glUniform1i(cameraTexture,0)
        GLES20.glDrawArrays(GLES20.GL_TRIANGLE_STRIP,0,4)
    }

    // Futuristic interceptor drone with layered armor, four illuminated rotor pods and a front sensor.
    private fun drawDrone(cx: Float, cy: Float, scale: Float, phase: Float, now: Long) {
        val s = scale * 1.18f
        val arm = 0.090f * s
        val rotor = 0.032f * s
        val spin = (now / 52000000.0 + phase).toFloat()
        val pods = arrayOf(
            Pair(cx - arm, cy + arm * 0.72f),
            Pair(cx + arm, cy + arm * 0.72f),
            Pair(cx - arm, cy - arm * 0.72f),
            Pair(cx + arm, cy - arm * 0.72f)
        )

        // Soft underbody shadow gives the drone separation from the camera image.
        drawRing(cx, cy - 0.010f * s, 0.080f * s, 0.00f, 0.02f, 0.04f, 0.55f, 7f)
        // Reinforced carbon arms: dark structure first, then narrow cyan edge highlights.
        pods.forEach { p ->
            drawLines(floatArrayOf(cx, cy, p.first, p.second), GLES20.GL_LINES, 0.025f, 0.07f, 0.12f, 1f, 8f)
            drawLines(floatArrayOf(cx, cy, p.first, p.second), GLES20.GL_LINES, 0.05f, 0.82f, 1f, 1f, 2f)
        }

        // Four armored motor housings and animated twin-blade rotors.
        pods.forEachIndexed { i, p ->
            drawRing(p.first, p.second, rotor * 1.28f, 0.015f, 0.08f, 0.13f, 1f, 6f)
            drawRing(p.first, p.second, rotor, 0.10f, 0.88f, 1f, 1f, 2.5f)
            val a = spin + i * 0.72f
            val dx = cos(a.toDouble()).toFloat() * rotor * 1.48f
            val dy = sin(a.toDouble()).toFloat() * rotor * 1.48f
            val px = cos((a + Math.PI / 2.0)).toFloat() * rotor * 0.30f
            val py = sin((a + Math.PI / 2.0)).toFloat() * rotor * 0.30f
            drawLines(floatArrayOf(p.first - dx - px, p.second - dy - py,
                p.first + dx + px, p.second + dy + py), GLES20.GL_LINES, 0.75f, 0.96f, 1f, 0.95f, 3f)
            drawRing(p.first, p.second, rotor * 0.22f, 1f, 0.68f, 0.16f, 1f, 2f)
        }

        // Angular armored fuselage, with a dark shell and a raised metallic center panel.
        drawLines(floatArrayOf(
            cx - 0.052f*s, cy + 0.010f*s,
            cx - 0.026f*s, cy + 0.043f*s,
            cx + 0.026f*s, cy + 0.043f*s,
            cx + 0.052f*s, cy + 0.010f*s,
            cx + 0.043f*s, cy - 0.034f*s,
            cx, cy - 0.050f*s,
            cx - 0.043f*s, cy - 0.034f*s
        ), GLES20.GL_TRIANGLE_FAN, 0.018f, 0.09f, 0.15f, 1f, 1f)
        drawLines(floatArrayOf(
            cx - 0.034f*s, cy + 0.012f*s,
            cx - 0.018f*s, cy + 0.031f*s,
            cx + 0.018f*s, cy + 0.031f*s,
            cx + 0.034f*s, cy + 0.012f*s,
            cx + 0.026f*s, cy - 0.020f*s,
            cx, cy - 0.034f*s,
            cx - 0.026f*s, cy - 0.020f*s
        ), GLES20.GL_TRIANGLE_FAN, 0.04f, 0.30f, 0.43f, 1f, 1f)
        drawLines(floatArrayOf(
            cx - 0.052f*s, cy + 0.010f*s,
            cx - 0.026f*s, cy + 0.043f*s,
            cx + 0.026f*s, cy + 0.043f*s,
            cx + 0.052f*s, cy + 0.010f*s,
            cx + 0.043f*s, cy - 0.034f*s,
            cx, cy - 0.050f*s,
            cx - 0.043f*s, cy - 0.034f*s
        ), GLES20.GL_LINE_LOOP, 0.20f, 0.94f, 1f, 1f, 2.5f)

        // Front-facing optical module, twin navigation lights and rear exhaust detail.
        drawRing(cx, cy + 0.025f*s, 0.014f*s, 0.02f, 0.04f, 0.07f, 1f, 4f)
        drawRing(cx, cy + 0.025f*s, 0.008f*s, 1f, 0.90f, 0.30f, 1f, 3f)
        drawRing(cx - 0.034f*s, cy - 0.012f*s, 0.006f*s, 1f, 0.12f, 0.20f, 1f, 3f)
        drawRing(cx + 0.034f*s, cy - 0.012f*s, 0.006f*s, 0.10f, 1f, 0.62f, 1f, 3f)
        drawLines(floatArrayOf(cx - 0.014f*s, cy - 0.039f*s, cx + 0.014f*s, cy - 0.039f*s),
            GLES20.GL_LINES, 0.08f, 0.72f, 1f, 1f, 3f)
    }

    // Compact first-person sci-fi blaster held at the bottom of the view.
    private fun drawWeapon() {
        val y = -0.78f
        drawLines(floatArrayOf(-0.045f,y+0.01f, -0.018f,y-0.10f, 0.025f,y-0.10f, 0.052f,y+0.01f), GLES20.GL_TRIANGLE_FAN, 0.025f,0.07f,0.12f,1f,1f)
        drawLines(floatArrayOf(-0.11f,y+0.035f, -0.075f,y+0.095f, 0.075f,y+0.095f, 0.11f,y+0.035f, 0.075f,y-0.005f, -0.075f,y-0.005f), GLES20.GL_TRIANGLE_FAN, 0.018f,0.09f,0.15f,1f,1f)
        drawLines(floatArrayOf(-0.11f,y+0.035f, -0.075f,y+0.095f, 0.075f,y+0.095f, 0.11f,y+0.035f, 0.075f,y-0.005f, -0.075f,y-0.005f), GLES20.GL_LINE_LOOP, 0.15f,0.88f,1f,1f,2.5f)
        drawLines(floatArrayOf(-0.038f,y+0.09f, -0.026f,y+0.16f, 0.026f,y+0.16f, 0.038f,y+0.09f), GLES20.GL_TRIANGLE_FAN, 0.04f,0.20f,0.30f,1f,1f)
        drawLines(floatArrayOf(-0.026f,y+0.16f, 0.026f,y+0.16f), GLES20.GL_LINES, 0.25f,0.95f,1f,1f,3f)
        drawRing(0f,y+0.04f,0.018f,0.08f,0.82f,1f,1f,2.5f)
    }

    private fun drawRing(cx: Float, cy: Float, radius: Float, r: Float, g: Float, b: Float, a: Float, width: Float) {
        val v = FloatArray(72)
        for (i in 0 until 36) {
            val angle = i * (Math.PI * 2.0 / 36.0)
            v[i*2] = cx + cos(angle).toFloat()*radius
            v[i*2+1] = cy + sin(angle).toFloat()*radius
        }
        drawLines(v,GLES20.GL_LINE_LOOP,r,g,b,a,width)
    }

    private fun drawLines(vertices: FloatArray, primitive: Int, r: Float, g: Float, b: Float, a: Float, width: Float) {
        GLES20.glUseProgram(overlayProgram)
        val bfr = buffer(vertices)
        GLES20.glEnableVertexAttribArray(overlayPosition)
        GLES20.glVertexAttribPointer(overlayPosition,2,GLES20.GL_FLOAT,false,0,bfr)
        GLES20.glUniform4f(overlayColor,r,g,b,a)
        GLES20.glLineWidth(width)
        GLES20.glDrawArrays(primitive,0,vertices.size/2)
        GLES20.glDisableVertexAttribArray(overlayPosition)
    }

    private fun buffer(data: FloatArray): FloatBuffer =
        ByteBuffer.allocateDirect(data.size*4).order(ByteOrder.nativeOrder()).asFloatBuffer().put(data).also { it.position(0) }
}
