package id.coretanhidup.layar;

import android.content.Context;
import android.opengl.GLSurfaceView;
import android.os.PowerManager;
import android.system.ErrnoException;
import android.system.Os;
import android.view.Choreographer;
import java.util.Locale;
import java.util.TimeZone;
import javax.microedition.khronos.egl.EGLConfig;
import javax.microedition.khronos.opengles.GL10;

/** Permukaan gambar yang dipakai wallpaper dan pratinjaunya. Hanya menggambar selama terlihat. */
class Kanvas extends GLSurfaceView implements GLSurfaceView.Renderer, Choreographer.FrameCallback {
    private long dunia;
    private volatile int jeda = 16;
    private volatile boolean gagal;
    private boolean ada;
    private long lalu;
    private final PowerManager daya;

    Kanvas(Context c) {
        super(c);
        daya = c.getSystemService(PowerManager.class);
        try { Os.setenv("CORETAN_FOLDER", c.getFilesDir().getAbsolutePath(), true); } catch (ErrnoException e) { throw new IllegalStateException(e); }
        String b = Locale.getDefault().getLanguage();
        dunia = Inti.buat(!(b.equals("in") || b.equals("id") || b.equals("ms")), jam(), c.getResources().getDisplayMetrics().density);
        setEGLContextClientVersion(3);
        setEGLConfigChooser(8, 8, 8, 0, 0, 0);
        setPreserveEGLContextOnPause(true);
        setRenderer(this);
        setRenderMode(RENDERMODE_WHEN_DIRTY);
    }

    /** Jam setempat, 0 sampai 24. */
    private static float jam() { long k = System.currentTimeMillis(); return ((k + TimeZone.getDefault().getOffset(k)) % 86400000L) / 3600000f; }

    void tampak(boolean baru) {
        if (baru == ada || dunia == 0) return;
        ada = baru;
        final long d = dunia;
        queueEvent(() -> Inti.terlihat(d, baru));
        if (baru) { onResume(); lalu = 0; Choreographer.getInstance().postFrameCallback(this); } else { Choreographer.getInstance().removeFrameCallback(this); onPause(); }
    }
    void ketuk(float x, float y) { final long d = dunia; if (d != 0) { jeda = 16; queueEvent(() -> Inti.sentuh(d, x, y)); } }
    void geser(float g) { final long d = dunia; if (d != 0) queueEvent(() -> Inti.geser(d, g)); }
    /** Benang gambarnya dihentikan dulu, baru dunianya dibuang. */
    void buang() { if (dunia == 0) return; tampak(false); super.onDetachedFromWindow(); Inti.hapus(dunia); dunia = 0; }

    @Override public void doFrame(long kini) {
        if (!ada) return;
        int perlu = daya != null && daya.isPowerSaveMode() ? Math.max(jeda, 50) : jeda;
        // setelah menggambar boleh tidur sebentar; kalau belum waktunya, tunggu giliran layar berikutnya saja
        boolean saatnya = (kini - lalu) / 1000000L >= perlu - 4;
        if (saatnya) { lalu = kini; requestRender(); }
        Choreographer.getInstance().postFrameCallbackDelayed(this, saatnya ? Math.max(0, perlu - 16) : 0);
    }
    @Override public void onSurfaceCreated(GL10 g, EGLConfig c) { gagal = Inti.siap(dunia) != 0; }
    @Override public void onSurfaceChanged(GL10 g, int l, int t) { Inti.ukuran(dunia, l, t); }
    @Override public void onDrawFrame(GL10 g) { if (!gagal) jeda = Inti.gambar(dunia, jam()); }
}
