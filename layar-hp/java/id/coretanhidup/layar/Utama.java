package id.coretanhidup.layar;

import android.app.Activity;
import android.app.WallpaperManager;
import android.content.ActivityNotFoundException;
import android.content.ComponentName;
import android.content.Intent;
import android.os.Bundle;
import android.view.Gravity;
import android.view.MotionEvent;
import android.view.View;
import android.view.ViewGroup;
import android.widget.Button;
import android.widget.FrameLayout;
import android.widget.LinearLayout;
import android.widget.TextView;
import android.widget.Toast;

/** Layar pembuka: gengnya sudah hidup di sini, dan satu tombol untuk memasangnya sebagai wallpaper. */
public final class Utama extends Activity {
    private Kanvas kanvas;
    private float ax, ay;

    @Override protected void onCreate(Bundle b) {
        super.onCreate(b);
        float d = getResources().getDisplayMetrics().density;
        FrameLayout akar = new FrameLayout(this);
        kanvas = new Kanvas(this);
        kanvas.setOnTouchListener((v, e) -> { if (e.getActionMasked() == MotionEvent.ACTION_DOWN) { ax = e.getX(); ay = e.getY(); } else if (e.getActionMasked() == MotionEvent.ACTION_UP && Math.hypot(e.getX() - ax, e.getY() - ay) < 12 * d) kanvas.ketuk(e.getX(), e.getY()); return true; });
        akar.addView(kanvas);
        LinearLayout k = new LinearLayout(this);
        k.setOrientation(LinearLayout.VERTICAL);
        k.setBackgroundResource(R.drawable.kartu);
        int p = (int) (16 * d);
        k.setPadding(p, p, p, p);
        TextView t = new TextView(this);
        t.setText(R.string.penjelasan); t.setTextColor(0xff211c2b); t.setTextSize(15);
        Button n = new Button(this);
        n.setText(R.string.pasang); n.setAllCaps(false); n.setTextSize(17); n.setTextColor(0xff211c2b); n.setBackgroundResource(R.drawable.tombol); n.setStateListAnimator(null); n.setMinHeight((int) (52 * d));
        n.setOnClickListener(v -> pasang());
        k.addView(t);
        LinearLayout.LayoutParams a = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MATCH_PARENT, ViewGroup.LayoutParams.WRAP_CONTENT);
        a.topMargin = (int) (12 * d);
        k.addView(n, a);
        int lebar = Math.min(getResources().getDisplayMetrics().widthPixels - 2 * p, (int) (420 * d));
        FrameLayout.LayoutParams q = new FrameLayout.LayoutParams(lebar, ViewGroup.LayoutParams.WRAP_CONTENT, Gravity.TOP | Gravity.CENTER_HORIZONTAL);
        akar.addView(k, q);
        akar.setOnApplyWindowInsetsListener((v, i) -> { q.topMargin = i.getSystemWindowInsetTop() + p; k.setLayoutParams(q); return i; });
        akar.setSystemUiVisibility(View.SYSTEM_UI_FLAG_LAYOUT_STABLE | View.SYSTEM_UI_FLAG_LAYOUT_FULLSCREEN | View.SYSTEM_UI_FLAG_LAYOUT_HIDE_NAVIGATION);
        setContentView(akar);
    }

    private void pasang() {
        Intent i = new Intent(WallpaperManager.ACTION_CHANGE_LIVE_WALLPAPER).putExtra(WallpaperManager.EXTRA_LIVE_WALLPAPER_COMPONENT, new ComponentName(this, Layar.class));
        try { startActivity(i); } catch (ActivityNotFoundException e) {
            try { startActivity(new Intent(WallpaperManager.ACTION_LIVE_WALLPAPER_CHOOSER)); } catch (ActivityNotFoundException f) { Toast.makeText(this, R.string.tidak_bisa, Toast.LENGTH_LONG).show(); }
        }
    }
    @Override protected void onResume() { super.onResume(); kanvas.tampak(true); }
    @Override protected void onPause() { kanvas.tampak(false); super.onPause(); }
    @Override protected void onDestroy() { kanvas.buang(); super.onDestroy(); }
}
