package com.sprigen.ar

import android.Manifest
import android.app.Activity
import android.app.AlertDialog
import android.content.pm.PackageManager
import android.opengl.GLES11Ext
import android.opengl.GLES20
import android.opengl.GLSurfaceView
import android.opengl.Matrix
import android.os.Bundle
import android.view.Gravity
import android.view.MotionEvent
import android.view.View
import android.text.InputType
import android.widget.Button
import android.widget.EditText
import android.widget.FrameLayout
import android.widget.LinearLayout
import android.widget.TextView
import androidx.core.app.ActivityCompat
import androidx.core.content.ContextCompat
import com.google.ar.core.*
import java.nio.ByteBuffer
import java.nio.ByteOrder
import java.nio.FloatBuffer
import java.net.HttpURLConnection
import java.net.URL
import java.net.URLEncoder
import org.json.JSONObject
import java.util.UUID
import java.util.concurrent.Executors
import java.util.concurrent.ScheduledFuture
import java.util.concurrent.TimeUnit
import java.util.concurrent.ConcurrentLinkedQueue
import javax.microedition.khronos.egl.EGLConfig
import javax.microedition.khronos.opengles.GL10
import kotlin.math.cos
import kotlin.math.sin

class MainActivity : Activity(), GLSurfaceView.Renderer {
    private data class Target(val anchor: Anchor, val phase: Float)

    private lateinit var gl: GLSurfaceView
    private lateinit var status: TextView
    private lateinit var scoreView: TextView
    private lateinit var targetsView: TextView
    private lateinit var ammoView: TextView
    private var session: Session? = null
    private var textureId = -1
    private var score = 0
    private var mode = "TRAINING"
    private var wave = 1
    private var shots = 0
    private var hits = 0
    private var ammo = 8
    private var streak = 0
    private var cameraProgram = 0
    private var cameraPosition = 0
    private var cameraUv = 0
    private var cameraTexture = 0
    private var overlayProgram = 0
    private var overlayPosition = 0
    private var overlayColor = 0
    private var sphereProgram = 0
    private var spherePosition = 0
    private var sphereMvp = 0
    private var sphereColor = 0
    private val sphereVertices = makeSphere(16, 24)
    private val taps = ConcurrentLinkedQueue<Pair<Float, Float>>()
    private val targets = mutableListOf<Target>()
    private val viewMatrix = FloatArray(16)
    private val projectionMatrix = FloatArray(16)
    private val modelMatrix = FloatArray(16)
    private val viewModel = FloatArray(16)
    private val mvpMatrix = FloatArray(16)
    private val quad = floatArrayOf(-1f,-1f, 1f,-1f, -1f,1f, 1f,1f)
    private val tex = floatArrayOf(0f,1f, 1f,1f, 0f,0f, 1f,0f)
    private var laserX = 0f
    private var laserY = 0f
    private var laserUntil = 0L
    private var lastStatusAt = 0L
    private val networkExecutor = Executors.newSingleThreadScheduledExecutor()
    private var multiplayerTask: ScheduledFuture<*>? = null
    private var multiplayerUrl = ""
    private var multiplayerRoom = ""
    private val playerId = UUID.randomUUID().toString().replace("-", "").take(12)
    private var remotePlayers = 0
    private var opponentScore = 0

    override fun onCreate(savedInstanceState: Bundle?) {
        super.onCreate(savedInstanceState)
        window.decorView.systemUiVisibility = (View.SYSTEM_UI_FLAG_FULLSCREEN or View.SYSTEM_UI_FLAG_HIDE_NAVIGATION or View.SYSTEM_UI_FLAG_IMMERSIVE_STICKY)
        val root = FrameLayout(this)
        gl = GLSurfaceView(this).apply {
            preserveEGLContextOnPause = true
            setEGLContextClientVersion(2)
            setRenderer(this@MainActivity)
            renderMode = GLSurfaceView.RENDERMODE_CONTINUOUSLY
            setOnTouchListener { _, e ->
                if (e.action == MotionEvent.ACTION_UP) taps.add(Pair(e.x / width, e.y / height))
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
            text = "SPRIGEN AR • Move phone to scan a floor or table"
            textSize = 15f
            setTextColor(0xFFFFFFFF.toInt())
        }
        scoreView = TextView(this).apply {
            text = "SCORE 0"
            textSize = 21f
            setTextColor(0xFF35E6FF.toInt())
        }
        targetsView = TextView(this).apply {
            text = "TARGETS 0  •  WAVE 1"
            textSize = 14f
            setTextColor(0xFFFFFFFF.toInt())
        }
        hud.addView(status)
        hud.addView(scoreView)
        hud.addView(targetsView)
        ammoView = TextView(this).apply {
            text = "AMMO 8 / 8"
            textSize = 15f
            setTextColor(0xFFFFD166.toInt())
        }
        hud.addView(ammoView)
        val modes = LinearLayout(this).apply { orientation = LinearLayout.HORIZONTAL }
        listOf("TRAINING", "SOLO").forEach { label ->
            val b = Button(this).apply {
                text = label
                setOnClickListener {
                    mode = label
                    resetGame()
                    ammoView.text = "AMMO $ammo / 8"
                    status.text = "$label • Aim at a target and tap to fire"
                }
            }
            modes.addView(b)
        }
        hud.addView(modes)
        val multiplayer = Button(this).apply {
            text = "MULTIPLAYER ROOM"
            setOnClickListener { showMultiplayerSetup() }
        }
        hud.addView(multiplayer)
        val params = FrameLayout.LayoutParams(FrameLayout.LayoutParams.WRAP_CONTENT, FrameLayout.LayoutParams.WRAP_CONTENT, Gravity.TOP or Gravity.START)
        root.addView(hud, params)
        val fire = Button(this).apply {
            text = "FIRE"
            textSize = 18f
            setOnClickListener {
                if (ammo > 0) taps.add(Pair(0.5f, 0.5f))
                else status.text = "MAGAZINE EMPTY • Press RELOAD"
            }
        }
        val fireParams = FrameLayout.LayoutParams(170, 110, Gravity.BOTTOM or Gravity.RIGHT)
        fireParams.setMargins(0, 0, 28, 28)
        root.addView(fire, fireParams)
        val reload = Button(this).apply {
            text = "RELOAD"
            setOnClickListener {
                ammo = 8
                ammoView.text = "AMMO $ammo / 8"
                status.text = "RELOADED • Ready!"
            }
        }
        val reloadParams = FrameLayout.LayoutParams(150, 90, Gravity.BOTTOM or Gravity.LEFT)
        reloadParams.setMargins(24, 0, 0, 32)
        root.addView(reload, reloadParams)
        setContentView(root)
        if (ContextCompat.checkSelfPermission(this, Manifest.permission.CAMERA) != PackageManager.PERMISSION_GRANTED) {
            ActivityCompat.requestPermissions(this, arrayOf(Manifest.permission.CAMERA), 7)
        }
    }


    private fun showMultiplayerSetup() {
        val layout = LinearLayout(this).apply {
            orientation = LinearLayout.VERTICAL
            setPadding(28, 12, 28, 4)
        }
        val urlInput = EditText(this).apply {
            hint = "Firebase Realtime Database URL"
            inputType = InputType.TYPE_CLASS_TEXT or InputType.TYPE_TEXT_VARIATION_URI
            setSingleLine(true)
            setText(getPreferences(MODE_PRIVATE).getString("firebase_url", ""))
        }
        val roomInput = EditText(this).apply {
            hint = "Room code (e.g. ROOM7)"
            inputType = InputType.TYPE_CLASS_TEXT or InputType.TYPE_TEXT_FLAG_CAP_CHARACTERS
            setSingleLine(true)
        }
        val nameInput = EditText(this).apply {
            hint = "Player name"
            inputType = InputType.TYPE_CLASS_TEXT or InputType.TYPE_TEXT_FLAG_CAP_WORDS
            setSingleLine(true)
            setText(getPreferences(MODE_PRIVATE).getString("player_name", "Player"))
        }
        layout.addView(urlInput)
        layout.addView(roomInput)
        layout.addView(nameInput)
        AlertDialog.Builder(this)
            .setTitle("Join a multiplayer room")
            .setMessage("Both phones use the same Firebase database URL and room code.")
            .setView(layout)
            .setNegativeButton("CANCEL", null)
            .setPositiveButton("JOIN") { _, _ ->
                val url = urlInput.text.toString().trim().trimEnd('/')
                val room = roomInput.text.toString().trim().uppercase().filter { it.isLetterOrDigit() || it == '-' || it == '_' }
                val name = nameInput.text.toString().trim().ifBlank { "Player" }.take(18)
                if (!url.startsWith("https://") || room.isBlank()) {
                    status.text = "Enter a valid HTTPS database URL and room code"
                } else {
                    getPreferences(MODE_PRIVATE).edit()
                        .putString("firebase_url", url)
                        .putString("player_name", name).apply()
                    startMultiplayer(url, room, name)
                }
            }.show()
    }

    private fun startMultiplayer(url: String, room: String, name: String) {
        multiplayerTask?.cancel(true)
        multiplayerUrl = url
        multiplayerRoom = room
        mode = "MULTI"
        resetGame()
        status.text = "Connecting to room " + room + "..."
        multiplayerTask = networkExecutor.scheduleAtFixedRate({
            syncMultiplayer(name)
        }, 0, 2, TimeUnit.SECONDS)
    }

    private fun syncMultiplayer(name: String) {
        try {
            val roomPath = "/rooms/" + URLEncoder.encode(multiplayerRoom, "UTF-8") + "/players"
            val root = multiplayerUrl.trimEnd('/')
            val playersUrl = URL(root + roomPath + ".json")
            val get = playersUrl.openConnection() as HttpURLConnection
            get.requestMethod = "GET"
            get.connectTimeout = 5000
            get.readTimeout = 5000
            val existing = get.inputStream.bufferedReader().use { it.readText() }
            get.disconnect()

            val now = System.currentTimeMillis()
            val players = if (existing == "null" || existing.isBlank()) JSONObject() else JSONObject(existing)
            var count = 0
            var bestOpponent = 0
            val keys = players.keys()
            while (keys.hasNext()) {
                val key = keys.next()
                val p = players.optJSONObject(key) ?: continue
                if (now - p.optLong("updatedAt", 0L) < 15000L) {
                    count++
                    if (key != playerId) bestOpponent = maxOf(bestOpponent, p.optInt("score", 0))
                }
            }

            val player = JSONObject()
                .put("name", name)
                .put("score", score)
                .put("hits", hits)
                .put("mode", "MULTI")
                .put("updatedAt", now)
            val write = URL(root + roomPath + "/" + playerId + ".json").openConnection() as HttpURLConnection
            write.requestMethod = "PUT"
            write.doOutput = true
            write.connectTimeout = 5000
            write.readTimeout = 5000
            write.setRequestProperty("Content-Type", "application/json; charset=utf-8")
            write.outputStream.use { it.write(player.toString().toByteArray(Charsets.UTF_8)) }
            write.inputStream.close()
            write.disconnect()

            remotePlayers = count
            opponentScore = bestOpponent
            runOnUiThread {
                if (mode == "MULTI") {
                    targetsView.text = "ROOM " + multiplayerRoom + " • PLAYERS " + remotePlayers
                    scoreView.text = "YOU " + score + "  •  OPPONENT " + opponentScore
                    status.text = if (remotePlayers > 1) "MULTIPLAYER CONNECTED • Hit targets to score" else "ROOM READY • Waiting for another player"
                }
            }
        } catch (e: Exception) {
            runOnUiThread {
                if (mode == "MULTI") status.text = "ROOM CONNECTION ERROR • Check URL and database rules"
            }
        }
    }

    private fun resetGame() {
        targets.forEach { if (it.anchor.trackingState != TrackingState.STOPPED) it.anchor.detach() }
        targets.clear()
        score = 0
        wave = 1
        shots = 0
        hits = 0
        ammo = 8
        streak = 0
        ammoView.text = "AMMO $ammo / 8"
        scoreView.text = "SCORE 0"
        targetsView.text = "TARGETS 0  •  WAVE 1"
        status.text = "Scan a flat surface to create your first targets"
    }

    override fun onResume() {
        super.onResume()
        if (ContextCompat.checkSelfPermission(this, Manifest.permission.CAMERA) == PackageManager.PERMISSION_GRANTED) {
            try {
                if (session == null) {
                    when (ArCoreApk.getInstance().requestInstall(this, true)) {
                        ArCoreApk.InstallStatus.INSTALL_REQUESTED -> return
                        ArCoreApk.InstallStatus.INSTALLED -> {}
                    }
                    val arSession = Session(this)
                    session = arSession
                    val config = Config(arSession).apply {
                        planeFindingMode = Config.PlaneFindingMode.HORIZONTAL
                        focusMode = Config.FocusMode.AUTO
                    }
                    arSession.configure(config)
                }
                session?.resume()
                gl.onResume()
            } catch (e: Exception) {
                if (::status.isInitialized) status.post { status.text = "ARCore unavailable: " + e.javaClass.simpleName }
            }
        } else gl.onResume()
    }

    override fun onPause() {
        super.onPause()
        gl.onPause()
        session?.pause()
    }

    override fun onDestroy() {
        multiplayerTask?.cancel(true)
        networkExecutor.shutdownNow()
        targets.forEach { it.anchor.detach() }
        session?.close()
        session = null
        super.onDestroy()
    }

    override fun onSurfaceCreated(unused: GL10?, config: EGLConfig?) {
        val ids = IntArray(1)
        GLES20.glGenTextures(1, ids, 0)
        textureId = ids[0]
        GLES20.glBindTexture(GLES11Ext.GL_TEXTURE_EXTERNAL_OES, textureId)
        GLES20.glTexParameteri(GLES11Ext.GL_TEXTURE_EXTERNAL_OES, GLES20.GL_TEXTURE_MIN_FILTER, GLES20.GL_LINEAR)
        GLES20.glTexParameteri(GLES11Ext.GL_TEXTURE_EXTERNAL_OES, GLES20.GL_TEXTURE_MAG_FILTER, GLES20.GL_LINEAR)

        val cameraVs = "attribute vec4 aPosition; attribute vec2 aUv; varying vec2 vUv; void main(){gl_Position=aPosition;vUv=aUv;}"
        val cameraFs = "#extension GL_OES_EGL_image_external : require\nprecision mediump float; uniform samplerExternalOES sTexture; varying vec2 vUv; void main(){gl_FragColor=texture2D(sTexture,vUv);}"
        cameraProgram = linkProgram(cameraVs, cameraFs)
        cameraPosition = GLES20.glGetAttribLocation(cameraProgram, "aPosition")
        cameraUv = GLES20.glGetAttribLocation(cameraProgram, "aUv")
        cameraTexture = GLES20.glGetUniformLocation(cameraProgram, "sTexture")

        val overlayVs = "attribute vec2 aPosition; void main(){gl_Position=vec4(aPosition,0.0,1.0);}"
        val overlayFs = "precision mediump float; uniform vec4 uColor; void main(){gl_FragColor=uColor;}"
        overlayProgram = linkProgram(overlayVs, overlayFs)
        overlayPosition = GLES20.glGetAttribLocation(overlayProgram, "aPosition")
        overlayColor = GLES20.glGetUniformLocation(overlayProgram, "uColor")

        val sphereVs = "attribute vec3 aPosition; uniform mat4 uMvp; void main(){gl_Position=uMvp*vec4(aPosition,1.0);}"
        val sphereFs = "precision mediump float; uniform vec4 uColor; void main(){gl_FragColor=uColor;}"
        sphereProgram = linkProgram(sphereVs, sphereFs)
        spherePosition = GLES20.glGetAttribLocation(sphereProgram, "aPosition")
        sphereMvp = GLES20.glGetUniformLocation(sphereProgram, "uMvp")
        sphereColor = GLES20.glGetUniformLocation(sphereProgram, "uColor")
    }

    private fun linkProgram(vertex: String, fragment: String): Int {
        val p = GLES20.glCreateProgram()
        val v = shader(GLES20.GL_VERTEX_SHADER, vertex)
        val f = shader(GLES20.GL_FRAGMENT_SHADER, fragment)
        GLES20.glAttachShader(p, v)
        GLES20.glAttachShader(p, f)
        GLES20.glLinkProgram(p)
        val status = IntArray(1)
        GLES20.glGetProgramiv(p, GLES20.GL_LINK_STATUS, status, 0)
        if (status[0] == 0) throw IllegalStateException(GLES20.glGetProgramInfoLog(p))
        return p
    }

    private fun shader(type: Int, src: String): Int {
        val id = GLES20.glCreateShader(type)
        GLES20.glShaderSource(id, src)
        GLES20.glCompileShader(id)
        val status = IntArray(1)
        GLES20.glGetShaderiv(id, GLES20.GL_COMPILE_STATUS, status, 0)
        if (status[0] == 0) throw IllegalStateException(GLES20.glGetShaderInfoLog(id))
        return id
    }

    override fun onSurfaceChanged(unused: GL10?, width: Int, height: Int) {
        GLES20.glViewport(0, 0, width, height)
        session?.setDisplayGeometry(windowManager.defaultDisplay.rotation, width, height)
    }

    override fun onDrawFrame(unused: GL10?) {
        val s = session ?: return
        try {
            s.setCameraTextureName(textureId)
            val frame = s.update()
            GLES20.glClear(GLES20.GL_COLOR_BUFFER_BIT or GLES20.GL_DEPTH_BUFFER_BIT)
            drawCamera()
            GLES20.glEnable(GLES20.GL_DEPTH_TEST)
            val camera = frame.camera
            camera.getViewMatrix(viewMatrix, 0)
            camera.getProjectionMatrix(projectionMatrix, 0, 0.1f, 100f)

            if (targets.isNotEmpty()) {
                val now = System.nanoTime()
                val iterator = targets.iterator()
                while (iterator.hasNext()) {
                    val target = iterator.next()
                    if (target.anchor.trackingState != TrackingState.TRACKING) continue
                    drawSphere(target.anchor.pose, if (mode == "SOLO") 0.07f else 0.085f,
                        0.08f + 0.04f * sin(now / 300000000.0 + target.phase).toFloat(),
                        0.92f, 1f)
                    val screen = project(target.anchor.pose)
                    if (screen != null) {
                        val drift = if (mode == "SOLO") sin(now / 650000000.0 + target.phase).toFloat() * 0.045f else 0f
                        drawRing(screen.first + drift, screen.second, 0.075f, 0.012f, 0.15f, 0.95f, 1f)
                        drawRing(screen.first + drift, screen.second, 0.035f, 1f, 0.8f, 0.12f, 1f)
                    }
                }
            }
            GLES20.glDisable(GLES20.GL_DEPTH_TEST)
            drawCrosshair()
            if (System.nanoTime() < laserUntil) drawLaser(laserX, laserY)

            while (true) {
                val tap = taps.poll() ?: break
                val x = tap.first * 2f - 1f
                val y = 1f - tap.second * 2f
                laserX = x
                laserY = y
                laserUntil = System.nanoTime() + 180000000L
                if (ammo <= 0) {
                    status.post { status.text = "MAGAZINE EMPTY • Press RELOAD" }
                    continue
                }
                ammo--
                ammoView.post { ammoView.text = "AMMO $ammo / 8" }
                shots++
                val targetIndex = targets.indexOfFirst { target ->
                    if (target.anchor.trackingState != TrackingState.TRACKING) false
                    else {
                        val screen = project(target.anchor.pose)
                        if (screen == null) false else {
                            val drift = if (mode == "SOLO") sin(System.nanoTime() / 650000000.0 + target.phase).toFloat() * 0.045f else 0f
                            val dx = x - (screen.first + drift)
                            val dy = y - screen.second
                            dx * dx + dy * dy < 0.095f * 0.095f
                        }
                    }
                }
                if (targetIndex >= 0) {
                    targets.removeAt(targetIndex).anchor.detach()
                    hits++
                    streak++
                    val points = if (mode == "SOLO") 15 else 10
                    val bonus = if (streak >= 3) 5 else 0
                    score += points + bonus
                    scoreView.post { scoreView.text = "SCORE $score  •  $hits HITS" }
                    status.post { status.text = if (bonus > 0) "COMBO x$streak! +${points + bonus}" else "DIRECT HIT! +$points" }
                    if (targets.isEmpty() && mode == "SOLO") {
                        wave++
                        spawnTargets(frame, 3 + wave.coerceAtMost(5))
                        status.post { status.text = "WAVE $wave • Targets are faster now!" }
                    } else {
                        targetsView.post { targetsView.text = "TARGETS ${targets.size}  •  WAVE $wave" }
                    }
                } else {
                    streak = 0
                    val planeHit = frame.hitTest(tap.first * gl.width, tap.second * gl.height)
                        .firstOrNull { h -> h.trackable is Plane && (h.trackable as Plane).isPoseInPolygon(h.hitPose) }
                    if (planeHit != null && targets.isEmpty()) {
                        spawnTargets(frame, if (mode == "SOLO") 3 else 4, planeHit.hitPose)
                        status.post { status.text = "Targets deployed • Tap the glowing rings!" }
                    } else {
                        status.post { status.text = "MISS • Aim at the glowing target" }
                    }
                }
            }
            targetsView.post { targetsView.text = "TARGETS ${targets.size}  •  WAVE $wave  •  SHOTS $shots" }
        } catch (_: Exception) {
            // ARCore can briefly throw while tracking or the camera is changing state.
        }
    }

    private fun spawnTargets(frame: Frame, count: Int, preferredPose: Pose? = null) {
        val planeHit = if (preferredPose == null) {
            frame.hitTest(gl.width * 0.5f, gl.height * 0.5f).firstOrNull {
                it.trackable is Plane && (it.trackable as Plane).isPoseInPolygon(it.hitPose)
            }
        } else null
        val basePose = preferredPose ?: planeHit?.hitPose ?: return
        val offsets = listOf(
            floatArrayOf(0f, 0f, 0f),
            floatArrayOf(-0.22f, 0.05f, -0.08f),
            floatArrayOf(0.22f, -0.04f, -0.12f),
            floatArrayOf(-0.12f, 0.18f, -0.25f),
            floatArrayOf(0.14f, -0.16f, -0.30f),
            floatArrayOf(0f, 0.25f, -0.38f),
            floatArrayOf(0.28f, 0.12f, -0.42f),
            floatArrayOf(-0.28f, -0.12f, -0.42f)
        )
        repeat(count.coerceAtMost(offsets.size)) { i ->
            val o = offsets[i]
            val pose = basePose.compose(Pose.makeTranslation(o[0], o[1], o[2]))
            targets.add(Target(session?.createAnchor(pose) ?: return, i * 1.7f))
        }
        targetsView.post { targetsView.text = "TARGETS ${targets.size}  •  WAVE $wave  •  SHOTS $shots" }
    }

    private fun project(pose: Pose): Pair<Float, Float>? {
        pose.toMatrix(modelMatrix, 0)
        Matrix.multiplyMM(viewModel, 0, viewMatrix, 0, modelMatrix, 0)
        Matrix.multiplyMM(mvpMatrix, 0, projectionMatrix, 0, viewModel, 0)
        val x = mvpMatrix[12]
        val y = mvpMatrix[13]
        val w = mvpMatrix[15]
        if (w <= 0.01f) return null
        val nx = x / w
        val ny = y / w
        if (nx !in -1.25f..1.25f || ny !in -1.25f..1.25f) return null
        return Pair(nx, ny)
    }

    private fun drawCamera() {
        GLES20.glUseProgram(cameraProgram)
        val p = quadBuffer(quad)
        val t = quadBuffer(tex)
        GLES20.glEnableVertexAttribArray(cameraPosition)
        GLES20.glVertexAttribPointer(cameraPosition, 2, GLES20.GL_FLOAT, false, 0, p)
        GLES20.glEnableVertexAttribArray(cameraUv)
        GLES20.glVertexAttribPointer(cameraUv, 2, GLES20.GL_FLOAT, false, 0, t)
        GLES20.glActiveTexture(GLES20.GL_TEXTURE0)
        GLES20.glBindTexture(GLES11Ext.GL_TEXTURE_EXTERNAL_OES, textureId)
        GLES20.glUniform1i(cameraTexture, 0)
        GLES20.glDrawArrays(GLES20.GL_TRIANGLE_STRIP, 0, 4)
    }

    private fun drawRing(cx: Float, cy: Float, radius: Float, r: Float, g: Float, b: Float, a: Float) {
        val vertices = FloatArray(72)
        for (i in 0 until 36) {
            val angle = i * (Math.PI * 2.0 / 36.0)
            vertices[i * 2] = cx + cos(angle).toFloat() * radius
            vertices[i * 2 + 1] = cy + sin(angle).toFloat() * radius
        }
        drawLines(vertices, GLES20.GL_LINE_LOOP, r, g, b, a, 4f)
    }

    private fun drawCrosshair() {
        drawLines(floatArrayOf(-0.025f,0f, 0.025f,0f, 0f,-0.04f, 0f,0.04f), GLES20.GL_LINES, 1f,1f,1f,0.8f,2f)
    }

    private fun drawLaser(x: Float, y: Float) {
        drawLines(floatArrayOf(0f,-0.82f, x,y), GLES20.GL_LINES, 1f,0.08f,0.04f,1f,5f)
    }

    private fun drawLines(vertices: FloatArray, primitive: Int, r: Float, g: Float, b: Float, a: Float, lineWidth: Float) {
        GLES20.glUseProgram(overlayProgram)
        val buffer = quadBuffer(vertices)
        GLES20.glEnableVertexAttribArray(overlayPosition)
        GLES20.glVertexAttribPointer(overlayPosition, 2, GLES20.GL_FLOAT, false, 0, buffer)
        GLES20.glUniform4f(overlayColor, r, g, b, a)
        GLES20.glLineWidth(lineWidth)
        GLES20.glDrawArrays(primitive, 0, vertices.size / 2)
        GLES20.glDisableVertexAttribArray(overlayPosition)
    }


    private fun drawSphere(pose: Pose, radius: Float, red: Float, green: Float, blue: Float) {
        pose.toMatrix(modelMatrix, 0)
        Matrix.scaleM(modelMatrix, 0, radius, radius, radius)
        Matrix.multiplyMM(viewModel, 0, viewMatrix, 0, modelMatrix, 0)
        Matrix.multiplyMM(mvpMatrix, 0, projectionMatrix, 0, viewModel, 0)
        GLES20.glUseProgram(sphereProgram)
        val buffer = quadBuffer(sphereVertices)
        GLES20.glEnableVertexAttribArray(spherePosition)
        GLES20.glVertexAttribPointer(spherePosition, 3, GLES20.GL_FLOAT, false, 0, buffer)
        GLES20.glUniformMatrix4fv(sphereMvp, 1, false, mvpMatrix, 0)
        GLES20.glUniform4f(sphereColor, red, green, blue, 1f)
        GLES20.glDrawArrays(GLES20.GL_TRIANGLES, 0, sphereVertices.size / 3)
        GLES20.glDisableVertexAttribArray(spherePosition)
    }

    private fun makeSphere(stacks: Int, slices: Int): FloatArray {
        val out = ArrayList<Float>()
        fun vertex(lat: Double, lon: Double) {
            val x = cos(lat) * cos(lon)
            val y = sin(lat)
            val z = cos(lat) * sin(lon)
            out.add(x.toFloat()); out.add(y.toFloat()); out.add(z.toFloat())
        }
        for (i in 0 until stacks) {
            val lat0 = -Math.PI / 2.0 + Math.PI * i / stacks
            val lat1 = -Math.PI / 2.0 + Math.PI * (i + 1) / stacks
            for (j in 0 until slices) {
                val lon0 = 2.0 * Math.PI * j / slices
                val lon1 = 2.0 * Math.PI * (j + 1) / slices
                vertex(lat0, lon0); vertex(lat1, lon0); vertex(lat1, lon1)
                vertex(lat0, lon0); vertex(lat1, lon1); vertex(lat0, lon1)
            }
        }
        return out.toFloatArray()
    }

    private fun quadBuffer(data: FloatArray): FloatBuffer =
        ByteBuffer.allocateDirect(data.size * 4).order(ByteOrder.nativeOrder()).asFloatBuffer().put(data).also { it.position(0) }
}
