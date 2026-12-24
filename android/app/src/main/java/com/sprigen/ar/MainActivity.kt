package com.sprigen.ar

import android.Manifest
import android.app.Activity
import android.content.pm.PackageManager
import android.opengl.GLES11Ext
import android.opengl.GLES20
import android.opengl.GLSurfaceView
import android.os.Bundle
import android.view.Gravity
import android.view.MotionEvent
import android.view.View
import android.widget.Button
import android.widget.LinearLayout
import android.widget.TextView
import android.widget.FrameLayout
import androidx.core.app.ActivityCompat
import androidx.core.content.ContextCompat
import com.google.ar.core.*
import java.nio.ByteBuffer
import java.nio.ByteOrder
import java.nio.FloatBuffer
import javax.microedition.khronos.egl.EGLConfig
import javax.microedition.khronos.opengles.GL10

class MainActivity : Activity(), GLSurfaceView.Renderer {
    private lateinit var gl: GLSurfaceView
    private lateinit var status: TextView
    private lateinit var scoreView: TextView
    private var session: Session? = null
    private var textureId = -1
    private var score = 0
    private var mode = "TRAINING"
    private var program = 0
    private var position = 0
    private var uv = 0
    private var texture = 0
    private val taps = java.util.concurrent.ConcurrentLinkedQueue<Pair<Float, Float>>()
    private val quad = floatArrayOf(-1f,-1f, 1f,-1f, -1f,1f, 1f,1f)
    private val tex = floatArrayOf(0f,1f, 1f,1f, 0f,0f, 1f,0f)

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
            setPadding(24, 24, 24, 24)
            gravity = Gravity.TOP or Gravity.START
        }
        status = TextView(this).apply { text = "SPRIGEN AR • Scan a flat surface"; textSize = 16f; setTextColor(0xFFFFFFFF.toInt()) }
        scoreView = TextView(this).apply { text = "SCORE 0"; textSize = 20f; setTextColor(0xFF35E6FF.toInt()) }
        hud.addView(status); hud.addView(scoreView)
        val modes = LinearLayout(this).apply { orientation = LinearLayout.HORIZONTAL }
        listOf("TRAINING", "SOLO").forEach { label ->
            val b = Button(this).apply { text = label; setOnClickListener { mode = label; score = 0; scoreView.text = "SCORE 0"; status.text = "$label • Tap a detected surface to shoot" } }
            modes.addView(b)
        }
        hud.addView(modes)
        val rootParams = FrameLayout.LayoutParams(FrameLayout.LayoutParams.WRAP_CONTENT, FrameLayout.LayoutParams.WRAP_CONTENT, Gravity.TOP or Gravity.START)
        root.addView(hud, rootParams)
        setContentView(root)
        if (ContextCompat.checkSelfPermission(this, Manifest.permission.CAMERA) != PackageManager.PERMISSION_GRANTED) {
            ActivityCompat.requestPermissions(this, arrayOf(Manifest.permission.CAMERA), 7)
        }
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
                    val config = Config(arSession).apply { planeFindingMode = Config.PlaneFindingMode.HORIZONTAL_AND_VERTICAL }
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

    override fun onSurfaceCreated(unused: GL10?, config: EGLConfig?) {
        val ids = IntArray(1)
        GLES20.glGenTextures(1, ids, 0)
        textureId = ids[0]
        GLES20.glBindTexture(GLES11Ext.GL_TEXTURE_EXTERNAL_OES, textureId)
        GLES20.glTexParameteri(GLES11Ext.GL_TEXTURE_EXTERNAL_OES, GLES20.GL_TEXTURE_MIN_FILTER, GLES20.GL_LINEAR)
        GLES20.glTexParameteri(GLES11Ext.GL_TEXTURE_EXTERNAL_OES, GLES20.GL_TEXTURE_MAG_FILTER, GLES20.GL_LINEAR)
        session?.setCameraTextureName(textureId)
        val vs = "attribute vec4 aPosition; attribute vec2 aUv; varying vec2 vUv; void main(){gl_Position=aPosition;vUv=aUv;}"
        val fs = "#extension GL_OES_EGL_image_external : require\nprecision mediump float; uniform samplerExternalOES sTexture; varying vec2 vUv; void main(){gl_FragColor=texture2D(sTexture,vUv);}"
        program = GLES20.glCreateProgram()
        val v = shader(GLES20.GL_VERTEX_SHADER, vs)
        val f = shader(GLES20.GL_FRAGMENT_SHADER, fs)
        GLES20.glAttachShader(program, v); GLES20.glAttachShader(program, f); GLES20.glLinkProgram(program)
        position = GLES20.glGetAttribLocation(program, "aPosition")
        uv = GLES20.glGetAttribLocation(program, "aUv")
        texture = GLES20.glGetUniformLocation(program, "sTexture")
    }

    private fun shader(type: Int, src: String): Int {
        val id = GLES20.glCreateShader(type)
        GLES20.glShaderSource(id, src); GLES20.glCompileShader(id)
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
            GLES20.glUseProgram(program)
            val p = quadBuffer(quad); val t = quadBuffer(tex)
            GLES20.glEnableVertexAttribArray(position); GLES20.glVertexAttribPointer(position, 2, GLES20.GL_FLOAT, false, 0, p)
            GLES20.glEnableVertexAttribArray(uv); GLES20.glVertexAttribPointer(uv, 2, GLES20.GL_FLOAT, false, 0, t)
            GLES20.glActiveTexture(GLES20.GL_TEXTURE0); GLES20.glBindTexture(GLES11Ext.GL_TEXTURE_EXTERNAL_OES, textureId)
            GLES20.glUniform1i(texture, 0); GLES20.glDrawArrays(GLES20.GL_TRIANGLE_STRIP, 0, 4)
            while (true) {
                val tap = taps.poll() ?: break
                val hit = frame.hitTest(tap.first * gl.width, tap.second * gl.height)
                    .firstOrNull { h -> h.trackable is Plane && (h.trackable as Plane).isPoseInPolygon(h.hitPose) }
                if (hit != null) {
                    score += if (mode == "SOLO") 10 else 5
                    scoreView.post { scoreView.text = "SCORE $score" }
                    status.post { status.text = "HIT! +" + if (mode == "SOLO") "10" else "5" }
                } else {
                    status.post { status.text = "Scan a flat surface, then tap it to shoot" }
                }
            }
        } catch (_: Exception) { }
    }

    private fun quadBuffer(data: FloatArray): FloatBuffer =
        ByteBuffer.allocateDirect(data.size * 4).order(ByteOrder.nativeOrder()).asFloatBuffer().put(data).also { it.position(0) }
}
