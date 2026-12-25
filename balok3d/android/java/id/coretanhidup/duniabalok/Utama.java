package id.coretanhidup.duniabalok;

import android.app.Activity;
import android.app.AlertDialog;
import android.opengl.GLSurfaceView;
import android.os.Build;
import android.os.Bundle;
import android.system.ErrnoException;
import android.system.Os;
import android.view.MotionEvent;
import android.view.View;
import android.view.WindowInsets;
import android.view.WindowInsetsController;
import android.view.WindowManager;
import java.util.Locale;
import java.util.concurrent.CountDownLatch;
import java.util.concurrent.TimeUnit;
import javax.microedition.khronos.egl.EGLConfig;
import javax.microedition.khronos.opengles.GL10;

/** Satu layar penuh. Semua isi permainannya ada di Rust. */
public final class Utama extends Activity implements GLSurfaceView.Renderer {
    private GLSurfaceView kanvas;
    private boolean gagal;

    @Override protected void onCreate(Bundle b) {
        super.onCreate(b);
        try { Os.setenv("DUNIA_FOLDER", getFilesDir().getAbsolutePath(), true); } catch (ErrnoException e) { throw new IllegalStateException(e); }
        WindowManager.LayoutParams p = getWindow().getAttributes();
        p.layoutInDisplayCutoutMode = WindowManager.LayoutParams.LAYOUT_IN_DISPLAY_CUTOUT_MODE_NEVER;
        p.preferredRefreshRate = 60f;
        getWindow().setAttributes(p);
        getWindow().addFlags(WindowManager.LayoutParams.FLAG_KEEP_SCREEN_ON);
        kanvas = new GLSurfaceView(this);
        kanvas.setEGLContextClientVersion(3);
        kanvas.setEGLConfigChooser(8, 8, 8, 0, 24, 0);
        kanvas.setPreserveEGLContextOnPause(true);
        kanvas.setRenderer(this);
        kanvas.setOnTouchListener((v, e) -> sentuh(e));
        setContentView(kanvas);
        penuh();
    }

    private boolean sentuh(MotionEvent e) {
        int i = e.getActionIndex();
        switch (e.getActionMasked()) {
            case MotionEvent.ACTION_DOWN: case MotionEvent.ACTION_POINTER_DOWN: Inti.sentuh(0, e.getPointerId(i), e.getX(i), e.getY(i)); break;
            case MotionEvent.ACTION_MOVE: for (int n = 0; n < e.getPointerCount(); n++) Inti.sentuh(1, e.getPointerId(n), e.getX(n), e.getY(n)); break;
            case MotionEvent.ACTION_UP: case MotionEvent.ACTION_POINTER_UP: Inti.sentuh(2, e.getPointerId(i), e.getX(i), e.getY(i)); break;
            case MotionEvent.ACTION_CANCEL: Inti.sentuh(3, 0, 0, 0); break;
            default: break;
        }
        return true;
    }

    @SuppressWarnings("deprecation") private void penuh() {
        if (Build.VERSION.SDK_INT >= 30) {
            getWindow().setDecorFitsSystemWindows(false);
            WindowInsetsController c = kanvas.getWindowInsetsController();
            if (c != null) { c.setSystemBarsBehavior(WindowInsetsController.BEHAVIOR_SHOW_TRANSIENT_BARS_BY_SWIPE); c.hide(WindowInsets.Type.systemBars()); }
        } else {
            kanvas.setSystemUiVisibility(View.SYSTEM_UI_FLAG_IMMERSIVE_STICKY | View.SYSTEM_UI_FLAG_FULLSCREEN | View.SYSTEM_UI_FLAG_HIDE_NAVIGATION | View.SYSTEM_UI_FLAG_LAYOUT_STABLE | View.SYSTEM_UI_FLAG_LAYOUT_FULLSCREEN | View.SYSTEM_UI_FLAG_LAYOUT_HIDE_NAVIGATION);
        }
    }

    @Override public void onWindowFocusChanged(boolean ada) { super.onWindowFocusChanged(ada); if (ada) penuh(); }
    @SuppressWarnings("deprecation") @Override public void onBackPressed() { Inti.sentuh(9, 0, 0, 0); }

    /** Dunianya disimpan dulu sebelum layarnya berhenti, karena Android boleh menutup program di latar belakang. */
    @Override protected void onPause() {
        CountDownLatch tunggu = new CountDownLatch(1);
        kanvas.queueEvent(() -> { Inti.jeda(); tunggu.countDown(); });
        try { tunggu.await(3, TimeUnit.SECONDS); } catch (InterruptedException e) { Thread.currentThread().interrupt(); }
        kanvas.onPause();
        super.onPause();
    }
    @Override protected void onResume() { super.onResume(); kanvas.onResume(); kanvas.queueEvent(Inti::lanjut); penuh(); }

    @Override public void onSurfaceCreated(GL10 g, EGLConfig c) {
        String b = Locale.getDefault().getLanguage();
        gagal = Inti.siap(!(b.equals("in") || b.equals("id") || b.equals("ms"))) != 0;
        if (gagal) runOnUiThread(() -> new AlertDialog.Builder(this).setMessage(R.string.belum_didukung).setCancelable(false).setPositiveButton(android.R.string.ok, (d, n) -> finish()).show());
    }
    @Override public void onSurfaceChanged(GL10 g, int l, int t) { if (!gagal) Inti.ukuran(l, t); }
    @Override public void onDrawFrame(GL10 g) { if (!gagal && Inti.gambar() != 0) runOnUiThread(this::finishAndRemoveTask); }
}
