package id.coretanhidup.layar;

import android.app.WallpaperColors;
import android.content.Context;
import android.graphics.Color;
import android.os.Bundle;
import android.os.SystemClock;
import android.service.wallpaper.WallpaperService;
import android.view.MotionEvent;
import android.view.SurfaceHolder;

/** Wallpaper hidupnya. Tidak membaca apa pun tentang aplikasi, ikon, atau berkas di perangkat. */
public final class Layar extends WallpaperService {
    @Override public Engine onCreateEngine() { return new Mesin(); }

    private final class Mesin extends Engine {
        private Kanvas kanvas;
        private float ax, ay, letak = -1;
        private long at, ketukLalu;

        @Override public void onCreate(SurfaceHolder s) {
            super.onCreate(s);
            setTouchEventsEnabled(true);
            setOffsetNotificationsEnabled(true);
            kanvas = new Kanvas(Layar.this) { @Override public SurfaceHolder getHolder() { return getSurfaceHolder(); } };
        }
        @Override public void onVisibilityChanged(boolean ada) { if (kanvas != null) kanvas.tampak(ada); }
        @Override public void onDestroy() { if (kanvas != null) kanvas.buang(); kanvas = null; super.onDestroy(); }

        private void ketuk(float x, float y) { long k = SystemClock.uptimeMillis(); if (k - ketukLalu < 350 || kanvas == null) return; ketukLalu = k; kanvas.ketuk(x, y); }
        @Override public Bundle onCommand(String a, int x, int y, int z, Bundle isi, boolean hasil) { if ("android.wallpaper.tap".equals(a)) ketuk(x, y); return super.onCommand(a, x, y, z, isi, hasil); }
        @Override public void onTouchEvent(MotionEvent e) {
            if (e.getActionMasked() == MotionEvent.ACTION_DOWN) { ax = e.getX(); ay = e.getY(); at = e.getEventTime(); }
            float jauh = 12 * getResources().getDisplayMetrics().density;
            if (e.getActionMasked() == MotionEvent.ACTION_UP && e.getEventTime() - at < 300 && Math.hypot(e.getX() - ax, e.getY() - ay) < jauh) ketuk(e.getX(), e.getY());
        }
        /** Sebagian peluncur selalu melaporkan letak yang sama; itu bukan geseran, jadi diabaikan. */
        @Override public void onOffsetsChanged(float x, float y, float dx, float dy, int px, int py) { if (letak >= 0 && x != letak && dx > 0 && dx < 1 && kanvas != null) kanvas.geser(x); letak = x; }
        @Override public WallpaperColors onComputeColors() { return new WallpaperColors(Color.valueOf(0xff5aa5d8), Color.valueOf(0xff63b35a), Color.valueOf(0xfff07a2e)); }
    }
}
