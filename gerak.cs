// Mesin gerak: mengubah pose (mau) menjadi gerakan yang luwes.
// Tiap sendi adalah pegas dengan bobot sendiri, jadi lengan bawah tertinggal lalu menyusul. Kaki menapak di titik nyata dan
// melangkah kalau perlu, jadi tidak meluncur. Pinggul punya bobot: turun saat mendarat, lalu memantul naik.
using System; using System.Collections.Generic; using System.Linq; using System.Windows; using System.Windows.Media;

public partial class Tokoh {
    class Telapak { public double X, H, AX, T; public bool Ayun, Bebas = true; public Vector Sisa, Rel; }
    class Rangka { public Point Pinggul, Leher, Kepala; public Point[] Batang; public Point[][] Kaki = new Point[2][], Tangan = new Point[2][]; }
    static readonly double[] Lincahnya = { 1.0, .85, 1.1, 1.15, 1.1, 1.15, .95, .72, .92, .7 }, Redam = { .72, .6, .82, .85, .82, .85, .62, .52, .6, .5 };
    readonly double[] laj = new double[10], tuju = new double[10]; readonly Telapak[] telapak = { new Telapak(), new Telapak() }; readonly List<Point> jejakTangan = new List<Point>(), jejakKaki = new List<Point>(); Point tanganLama, kakiLama;
    double pinggulX, pinggulY = -Tinggi, pinggulV, pinggulXV, muka = 1, mukaV, xLama = double.NaN, cepat, pelan, jatuhV, beku, berat, langkahS = 58, tapakDuty = .58, lariR, sejakLangkah = 9, irama = -1; bool melangkah; Rangka rangka;

    static double Antara(double a, double b, double t) { return a + (b - a) * t; }
    static double Jepit(double v, double a, double b) { return Math.Max(a, Math.Min(b, v)); }
    static double Halus(double t) { t = Jepit(t, 0, 1); return t * t * (3 - 2 * t); }
    static double[] Campur(double[] a, double[] b, double t) { t = Jepit(t, 0, 1); var c = new double[a.Length]; for (int i = 0; i < c.Length; i++) c[i] = a[i] + (b[i] - a[i]) * t; return c; }
    static void Pegas(ref double x, ref double v, double ke, double w0, double z, double dt, double batas = 1e9) { int n = (int)Math.Ceiling(dt / .004); double h = dt / n; for (int i = 0; i < n; i++) { v += ((ke - x) * w0 * w0 - 2 * z * w0 * v) * h; if (v > batas) v = batas; else if (v < -batas) v = -batas; x += v * h; } }
    void Debu(double kuat) { for (int i = 0; i < 2 + (int)(kuat * 3); i++) efek.Add(new double[] { 3, X + w.Acak(-9, 9), Y, 0, w.Acak(-1, 1) * (30 + 50 * kuat), 2.5 + 3 * kuat }); }

    /// Berjalan atau berlari sejauh "gerak". Panjang langkah mengikuti kecepatan, jadi kakinya pas dengan lantai.
    void Langkahkan(double gerak, bool lari) {
        double v = gerak / Math.Max(dt, .001); lariR = Halus((v - 115) / 95); langkahS = Antara(24 + .36 * v, 118, lariR); tapakDuty = Antara(.58, .32, lariR);
        if (sejakLangkah > .15) { int mundur = telapak[0].X * Hadap <= telapak[1].X * Hadap ? 0 : 1; fase = (tapakDuty - mundur * .5) * Math.PI * 2; if (lari) Debu(.2); } // kaki yang di belakang melangkah lebih dulu
        fase += gerak / langkahS * Math.PI * 2; melangkah = true; laju = 34;
        double a = -Math.Cos(fase - .3), g = C.Sifat == 1 ? 1.25 : C.Sifat == 3 ? .8 : 1, dua = Math.Cos(2 * fase), r = lariR, ayunan = Antara(.52, .95, r) * g, siku = Antara(.22, 1.5, r), condong = Antara(C.Sifat == 2 ? .17 : .06, .27, r) + dua * Antara(.02, .045, r);
        mau = P(condong, -condong * .55 - dua * .03, .5 * Math.Cos(fase), .2, -.5 * Math.Cos(fase), .2, ayunan * a + r * .1, siku + Antara(.32, .3, r) * Math.Max(-.4, a), -ayunan * a + r * .1, siku + Antara(.32, .3, r) * Math.Max(-.4, -a));
    }
    void Mendarat(double v) {
        jatuhV = v; double k = Jepit(v / 900, 0, 1); pinggulV += v * .4; laj[0] += 4.5 * k; laj[1] += 5 * k; laj[6] += 7 * k; laj[8] -= 7 * k; if (k > .45) Debu(k);
    }
    /// Kaki ikut saat jendela tempat berdiri bergeser.
    void GeserKaki(double dx) { foreach (var t in telapak) { t.X += dx; t.AX += dx; } xLama += dx; }

    Vector UjungKaki(double[] p, int i, double arah) { double a = p[2 + i * 2], b = a - p[3 + i * 2]; return new Vector((Math.Sin(a) * Paha + Math.Sin(b) * Betis) * arah, Math.Cos(a) * Paha + Math.Cos(b) * Betis); }
    /// Titik terendah sebuah pose, diukur dari pinggul.
    static double Terendah(double[] p) {
        double b = Math.Max(3, -Math.Cos(p[0]) * Dada - Math.Cos(p[0] + p[1]) * 13 + Kepala), bahu = -Math.Cos(p[0]) * Dada * .9;
        for (int i = 0; i < 2; i++) { double l = Math.Cos(p[2 + i * 2]) * Paha, s = bahu + Math.Cos(p[6 + i * 2]) * Lengan; b = Math.Max(b, Math.Max(Math.Max(l, l + Math.Cos(p[2 + i * 2] - p[3 + i * 2]) * Betis), Math.Max(s, s + Math.Cos(p[6 + i * 2] + p[7 + i * 2]) * Lengan)) + 1); } return b;
    }

    void Gerakkan() {
        if (irama < 0) irama = (Math.Abs(Nama.GetHashCode()) % 100) / 100.0; if (double.IsNaN(xLama)) xLama = X; double vx = (X - xLama) / Math.Max(dt, .001); xLama = X; if (Math.Abs(vx) > 2500) vx = 0;
        cepat += (vx - cepat) * (1 - Math.Exp(-28 * dt)); pelan += (vx - pelan) * (1 - Math.Exp(-8 * dt)); double sentak = Jepit((cepat - pelan) * Hadap, -260, 260); bool baruBerhenti = !melangkah && sejakLangkah == 0; sejakLangkah = melangkah ? 0 : sejakLangkah + dt;
        bool gantung = Dipegang || Gelantung, tegak = Di != null && !gantung && !panjat && !rebah && Math.Abs(Putar) < .2 && Math.Abs(putarMau) < .2;

        // sendi: pose tujuan + napas + dorongan badan, dikejar oleh pegas
        double napas = Math.Sin(w.Waktu * (1.9 + irama * .5) + irama * 6); for (int i = 0; i < 10; i++) tuju[i] = mau[i];
        if (tegak && tidur <= 0) { tuju[0] += napas * .018 + sentak * .0011; tuju[1] += -sentak * .0006 + (melangkah ? 0 : lihat.Y * .22); tuju[6] += napas * .03 - sentak * .0022; tuju[8] -= napas * .03 + sentak * .0022; }
        if (gantung) { double s = Jepit(ayunV * Hadap, -9, 9); tuju[2] -= s * .07; tuju[4] -= s * .055; tuju[3] += Math.Abs(s) * .05; if (Dipegang) { tuju[6] -= s * .06; tuju[8] -= s * .08; } }
        double tempo = .94 + .12 * irama, gesit = laju > 48 ? 36 : melangkah ? 22 : 15; for (int i = 0; i < 10; i++) Pegas(ref kini[i], ref laj[i], tuju[i], Math.Min(95, laju * 1.55 * Lincahnya[i] * tempo), Redam[i], dt, gesit); // sendi punya kecepatan paling tinggi, seperti otot
        foreach (int i in new[] { 3, 5, 7, 9 }) if (kini[i] < -.04) { kini[i] = -.04; laj[i] = Math.Max(0, laj[i]) * .3; } // lutut dan siku tidak menekuk terbalik
        Pegas(ref muka, ref mukaV, Hadap, 27, .95, dt); muka = Jepit(muka, -1, 1);

        // pinggul: bobot badan
        if (tegak) {
            double ke = melangkah ? -(Antara(26.2, 26, lariR) + Antara(1.3, -2.4, lariR) * (C.Sifat == 1 ? 1.35 : 1) * Math.Cos(2 * (fase - Math.PI * tapakDuty))) : -Terendah(mau) + napas * .5;
            Pegas(ref pinggulY, ref pinggulV, ke, melangkah ? 52 : Jepit(laju * 1.25, 17, 30), melangkah ? .9 : .58, dt); if (pinggulY > -3) { pinggulY = -3; pinggulV = Math.Min(0, -pinggulV * .25); } if (pinggulY < -30.5) { pinggulY = -30.5; pinggulV = Math.Max(0, pinggulV); }
        } else if (Di != null && !gantung) { double b = 3, cs = Math.Cos(Putar), sn = Math.Sin(Putar); if (rangka != null) { foreach (var s in rangka.Kaki.Concat(rangka.Tangan)) foreach (var a in s) b = Math.Max(b, a.Y - rangka.Pinggul.Y + 1); b = Math.Max(b, rangka.Kepala.Y - rangka.Pinggul.Y + Kepala); } Pegas(ref pinggulY, ref pinggulV, -b, 34, .6, dt); if (pinggulY > -3) { pinggulY = -3; pinggulV *= -.35; } }
        else Pegas(ref pinggulY, ref pinggulV, -Tinggi, 20, .8, dt);
        Pegas(ref pinggulX, ref pinggulXV, tegak ? berat : 0, 11, .8, dt); berat = 0;

        // telapak kaki
        double rendah = tegak && !melangkah ? Terendah(mau) : 0;
        for (int i = 0; i < 2; i++) {
            var t = telapak[i]; bool bebas = t.Bebas, ayunLama = t.Ayun; var u = UjungKaki(mau, i, Hadap); if (Math.Abs(t.X - X) > 62) t.Bebas = true;
            if (melangkah && tegak) {
                double p = fase / (Math.PI * 2) + i * .5; p -= Math.Floor(p); if (t.Bebas) t.X = X + t.Rel.X; t.Bebas = false;
                if (p < tapakDuty) { if (t.Ayun || bebas) { t.X = X + Hadap * (langkahS * tapakDuty / 2 - p * langkahS); if (lariR > .8 && w.R.Next(4) == 0) efek.Add(new double[] { 3, t.X, Y, 0, -Hadap * 35, 3 }); } t.Ayun = false; t.H = 0; }
                else { if (!t.Ayun) { t.Ayun = true; t.AX = t.X; } double q = (p - tapakDuty) / (1 - tapakDuty); t.X = Antara(t.AX, X + Hadap * ((1 - p) * langkahS + langkahS * tapakDuty / 2), Halus(q)); t.X = X + Jepit(t.X - X, -31, 31); t.H = Antara(5.5, 15, lariR) * Math.Sin(Math.PI * Math.Pow(q, .8)); t.T = 0; if (ayunLama == false && bebas) ayunLama = true; }
            } else if (tegak && rendah > 13 && u.Y > rendah - 6) {
                double ke = X + u.X; if (t.Bebas) { t.X = ke; t.Ayun = false; t.H = 0; } t.Bebas = false; if (t.Ayun && baruBerhenti) { t.AX = t.X; t.T = 0; }
                if (t.Ayun) { t.T += dt / (laju > 40 ? .1 : .17); if (t.T >= 1) { t.Ayun = false; t.X = ke; t.H = 0; } else { t.X = Antara(t.AX, ke, Halus(t.T)); t.H = Math.Min(7, Math.Abs(ke - t.AX) * .4) * Math.Sin(Math.PI * t.T); } }
                else { double jauh = Math.Abs(ke - t.X); t.H = Math.Max(0, t.H - 90 * dt); if (jauh > 20 || (jauh > 7 && !telapak[1 - i].Ayun)) { t.Ayun = true; t.AX = t.X; t.T = 0; } }
            } else { t.Bebas = true; t.Ayun = false; }
            if (tegak && !t.Bebas && !t.Ayun) { double dx = t.X - X - pinggulX, lebar = Paha + Betis - .3; if (Math.Abs(dx) < 23) { double paling = -Math.Sqrt(lebar * lebar - dx * dx); if (pinggulY < paling) { pinggulY = paling; pinggulV = Math.Max(0, pinggulV); } } } // langkah lebar: pinggul ikut turun
            t.Sisa *= Math.Exp(-(tegak ? 15 : 11) * dt); if (bebas != t.Bebas) { t.Sisa = t.Rel - (t.Bebas ? UjungKaki(kini, i, muka) + new Vector(pinggulX, pinggulY) : new Vector(t.X - X, -t.H)); if (t.Sisa.Length > 70) t.Sisa *= 70 / t.Sisa.Length; }
            else if (!t.Bebas) { var beda = t.Rel - new Vector(t.X - X, -t.H) - t.Sisa; if (beda.Length > 900 * dt + 3) { t.Sisa += beda; if (t.Sisa.Length > 70) t.Sisa *= 70 / t.Sisa.Length; } } // berbalik di tengah langkah: kakinya menyusul, bukan meloncat
        }
        melangkah = false;
    }

    static Point Belok(Point a, Point b, Point c, double t) { double s = 1 - t; return new Point(s * s * a.X + 2 * s * t * b.X + t * t * c.X, s * s * a.Y + 2 * s * t * b.Y + t * t * c.Y); }
    /// Lengan dan kaki digambar dengan sendi yang membulat, bukan patah.
    static Point[] Lunak(Point[] s) { var a = s[1] + (s[0] - s[1]) * .5; var b = s[1] + (s[2] - s[1]) * .5; return new[] { s[0], a, Belok(a, s[1], b, .2), Belok(a, s[1], b, .4), Belok(a, s[1], b, .6), Belok(a, s[1], b, .8), b, s[2] }; }
    static Point[] Lipat(Point a, Point c, double arah) {
        var d = c - a; double n = Math.Max(.01, d.Length); d /= n; if (n > Paha + Betis - .15) { n = Paha + Betis - .15; c = a + d * n; } double m = Math.Max(n, 3), x = (Paha * Paha + m * m - Betis * Betis) / (2 * m), h = Math.Sqrt(Math.Max(0, Paha * Paha - x * x)); return new[] { a, a + d * x + new Vector(d.Y, -d.X) * h * arah, c };
    }
    Rangka Susun() {
        var r = new Rangka(); bool gantung = Dipegang || Gelantung; double sudut = Putar + (gantung ? ayun : 0), cs = Math.Cos(sudut), sn = Math.Sin(sudut); var o = new Point(0, 0);
        Func<Point, double, double, Point> dari = (a, s, n) => new Point(a.X + Math.Sin(s) * n * muka, a.Y + Math.Cos(s) * n); Func<Point, Point> putar = a => new Point(a.X * cs - a.Y * sn, a.X * sn + a.Y * cs);
        var leher = dari(o, Math.PI - kini[0], Dada); var kepala = dari(leher, Math.PI - kini[0] - kini[1], 13); double lentur = Jepit(kini[0] * .45 + laj[0] * .035, -.55, .55); var tengah = dari(o, Math.PI - kini[0] + lentur, Dada * .52); var bahu = Belok(o, tengah, leher, .9);
        for (int i = 0; i < 2; i++) {
            var lutut = dari(o, kini[2 + i * 2], Paha); r.Kaki[i] = new[] { o, lutut, dari(lutut, kini[2 + i * 2] - kini[3 + i * 2], Betis) };
            double lg = Gelantung ? Lengan * 1.4 : Lengan; var siku = dari(bahu, kini[6 + i * 2], lg); r.Tangan[i] = new[] { bahu, siku, dari(siku, kini[6 + i * 2] + kini[7 + i * 2], lg) }; r.Kaki[i] = r.Kaki[i].Select(putar).ToArray(); r.Tangan[i] = r.Tangan[i].Select(putar).ToArray();
        }
        r.Batang = Enumerable.Range(0, 6).Select(i => putar(Belok(o, tengah, leher, i / 5.0))).ToArray(); r.Pinggul = o; r.Leher = putar(leher); r.Kepala = putar(kepala); Vector g;
        if (gantung) { var pegang = Gelantung ? r.Tangan[0][2] : new Point(r.Kepala.X, r.Kepala.Y - 6); g = w.Kursor - new Point(X, Y) - (Vector)pegang; pinggulY = -Tinggi; pinggulV = 0; } else g = new Vector(pinggulX, pinggulY);
        r.Pinggul += g; r.Leher += g; r.Kepala += g; for (int i = 0; i < r.Batang.Length; i++) r.Batang[i] += g; foreach (var s in r.Kaki.Concat(r.Tangan)) for (int i = 0; i < 3; i++) s[i] += g;
        for (int i = 0; i < 2; i++) {
            var t = telapak[i]; if (!gantung) { var f = (t.Bebas ? r.Kaki[i][2] : new Point(t.X - X, -t.H)) + t.Sisa; if (Di != null && f.Y > 0) f.Y = 0; if (!t.Bebas || t.Sisa.Length > .3 || (Di != null && r.Kaki[i][2].Y > 0 && !rebah)) r.Kaki[i] = Lipat(r.Pinggul, f, muka); } t.Rel = (Vector)r.Kaki[i][2];
        }
        return r;
    }
    /// Untuk tes: letak kaki yang sedang menapak, atau NaN.
    public double Tapak(int i) { return telapak[i].Bebas || telapak[i].Ayun || telapak[i].Sisa.Length > 1 || rangka.Kaki[i][2].Y < -1 ? double.NaN : X + rangka.Kaki[i][2].X; }
    public bool Menyerang { get { return laju > 48; } }
    public bool Berputar { get { return Math.Abs(Putar) > .05 || Dipegang || Gelantung; } }
    public bool PunyaRangka { get { return rangka != null; } }
    public Vector[] Ujung() { return rangka.Kaki.Concat(rangka.Tangan).Select(s => (Vector)s[2]).Concat(new[] { (Vector)rangka.Kepala, (Vector)rangka.Pinggul }).ToArray(); }
    public static string Gelap(string warna) { string h; if (gelap.TryGetValue(warna, out h)) return h; var c = (Color)ColorConverter.ConvertFromString(warna); return gelap[warna] = string.Format("#{0:x2}{1:x2}{2:x2}", (int)(c.R * .82), (int)(c.G * .82), (int)(c.B * .84)); } static readonly Dictionary<string, string> gelap = new Dictionary<string, string>();
    /// Sapuan tipis di belakang pukulan, tendangan, dan ayunan senjata yang cepat.
    void Jejak() {
        var t = rangka.Tangan[0][2]; int s = Genggam; if (s == 1 || s == 2 || s == 5) { var v = t - rangka.Tangan[0][1]; double a = Math.Atan2(v.Y, v.X) - Hadap * .55; t += new Vector(Math.Cos(a), Math.Sin(a)) * 34; } var k = rangka.Kaki[0][2]; bool boleh = laju > 48 && !Dipegang && !Gelantung;
        Catatkan(jejakTangan, t, boleh && (t - tanganLama).Length / dt > 420); Catatkan(jejakKaki, k, boleh && telapak[0].Bebas && Di != null && (k - kakiLama).Length / dt > 420); tanganLama = t; kakiLama = k;
    }
    void Catatkan(List<Point> j, Point p, bool cepatnya) { if (cepatnya) { j.Add(p); if (j.Count > 7) j.RemoveAt(0); } else if (j.Count > 0) j.RemoveAt(0); }
    void GambarJejak(DrawingContext d, List<Point> j) { for (int i = 1; i < j.Count; i++) d.DrawLine(Pena("#" + (28 + 14 * i).ToString("x2") + C.Warna.Substring(1), 1.5 + i * .9), j[i - 1], j[i]); }
    void GambarDebu(DrawingContext d, double[] e) { double q = e[3] / .42; var p = new Point(e[1] - X + e[4] * e[3], e[2] - Y - 3 - 12 * q); double n = e[5] * (.6 + q); d.PushOpacity(Math.Max(0, .8 * (1 - q))); d.DrawEllipse(Warna("#e9dfc8"), Pena("#8a8172", 1.3), p, n, n * .8); d.Pop(); }

    // ---------- gerakan yang tersusun dari beberapa bagian ----------
    static readonly double[] Terentang = P(.12, .15, -.15, .1, -.5, .25, 2.75, .1, 2.5, .15), Meringkuk = P(.3, .1, 1.15, 1.5, .55, 1.35, 1.5, .5, 1.1, .6), Meraih = P(-.06, .2, .55, .4, -.12, .3, 2.1, .25, 1.8, .35), Terbang = P(.22, -.1, 1.15, .7, -.85, .75, -.9, .6, 1.6, .5);
    public System.Collections.IEnumerator JalanKe(double x, bool lari) { return Pergi(x, lari); }
    public System.Collections.IEnumerator Diam() { mau = Diri; laju = 14; while (true) yield return null; }
    public void TaruhDi(Plat p) { Di = p; Y = p.Y; }
    public void Taruh(double x) { X = xLama = x; Y = w.Lantai; Hadap = 1; Vx = 0; telapak[0].Bebas = telapak[1].Bebas = true; }
    System.Collections.IEnumerator Daratkan() {
        urusUdara = false; putarMau = Putar = 0; double k = Jepit(jatuhV / 900, 0, 1); laju = 30; mau = Campur(Diri, Jongkok, .3 + .7 * k); yield return Tunggu(.07 + .11 * k); laju = 12; mau = Campur(Diri, P(-.05, -.05, .16, .08, -.16, .08, .3, .3, -.3, .3), k); yield return Tunggu(.14 + .14 * k); mau = Diri; laju = 14;
    }
    System.Collections.IEnumerator Melompat(double tx, double ty, bool salto) {
        double puncak = Math.Min(Y, ty) - 34, tinggi = Y - puncak, naik = Math.Sqrt(2 * G * tinggi), t = naik / G + Math.Sqrt(2 * Math.Max(0, ty - puncak) / G), kuat = Jepit(tinggi / 170, 0, 1); bool jauh = Math.Abs(tx - X) / t > 150;
        Hadap = tx == X ? Hadap : Math.Sign(tx - X); laju = 22; mau = Campur(Jongkok, P(.7, -.3, 1.3, 2.05, 1.05, 2.05, -1.15, .2, -1.3, .2), kuat); yield return Tunggu(.13 + .08 * kuat); if (Di == null) yield break; // ancang-ancang
        laju = 46; mau = Terentang; yield return Tunggu(.045); if (Di == null) yield break; if (kuat > .5) Debu(.4);
        urusUdara = true; Di = null; Y -= 1; Vy = -naik; Vx = (tx - X) / t; laju = 20; double lama = 0;
        while (Di == null && lama < 3) {
            lama += dt; double q = lama / t; if (salto && q > .16 && q < .88) { Putar = putarMau = Hadap * Math.PI * 2 * Halus((q - .16) / .72); mau = Meringkuk; laju = 26; }
            else { Putar = putarMau = 0; double s = Vy / naik; mau = s < 0 ? Campur(jauh ? Terbang : Meringkuk, Terentang, -s * 1.15 - .1) : Campur(jauh ? Terbang : Campur(Meringkuk, Meraih, .4), Meraih, s * 1.6); laju = 17; }
            yield return null;
        }
        yield return Daratkan();
    }
    public System.Collections.IEnumerator Santai() {
        Catat("santai"); int gaya = w.R.Next(7); double t = w.Acak(1.1, 2.8), awal = t; laju = 9; int sisi = w.R.Next(2) * 2 - 1;
        while (t > 0) {
            t -= dt; double q = Halus((awal - t) / .35) * Halus(t / .3), s = Math.Sin(w.Waktu * 2.6), c = Math.Sin(w.Waktu * 13); var p = Diri;
            if (gaya == 1) p = P(.04, .22, .13, .06, -.13, .06, 2.35 + .06 * c, 2.0 + .22 * c, -.1, .2); // menggaruk kepala
            else if (gaya == 2) p = P(-.2, -.25, .1, .04, -.12, .04, 3.0, .15 + .1 * s, 3.2, .1); // meregang
            else if (gaya == 3) { p = P(.05, -.04, .2, .28, -.1, 0, -.55, 1.5, .1, .2); berat = sisi * 4 * q; } // bertolak pinggang
            else if (gaya == 4) p = P(.02, .1 + .16 * Math.Sin(w.Waktu * 1.7), .13, .06, -.13, .06, .95, 1.75, .8, 1.9); // bersedekap
            else { berat = 3.5 * Math.Sin(w.Waktu * 1.3 + irama * 6) * q; p = P(.02, .05 * s, .13, .1, -.13, .06, .16, .28, -.14, .26); }
            mau = Campur(Diri, p, q); if (Math.Abs(w.Kursor.X - X) < 300 && Math.Abs(w.Kursor.X - X) > 20) Hadap = Math.Sign(w.Kursor.X - X); yield return null;
        }
        laju = 14;
    }

    // ancang-ancang, kena, dan gerak susulan tiap jurus: 0 tebas atas, 1 tusuk, 2 sabet bawah, 3 pukulan lurus, 4 pukulan ayun, 5 tendangan lurus, 6 tendangan putar, 7 sapuan kaki
    static readonly double[][] Ancang = { P(-.3, .1, .45, .5, -.5, .3, 3.5, .5, .5, 1.3), P(-.22, .1, .5, .6, -.45, .3, -.9, 1.9, .9, 1.2), P(.1, .1, .7, 1.0, -.4, .7, -1.3, .4, .4, 1.6), P(-.24, .12, .45, .55, -.45, .3, -1.0, 2.2, .8, 1.7), P(.32, .05, .75, 1.1, -.3, .9, -.75, 1.3, .7, 1.8), P(-.15, .1, 1.35, 2.0, -.12, .15, .7, 1.7, -.5, 1.3), P(.25, -.1, -.75, 1.0, .1, .3, -.9, .6, 1.2, .8), P(.5, -.1, 1.1, 1.8, .8, 1.7, -.8, .5, .6, 1.2) };
    static readonly double[][] Pukul = { P(.42, -.1, .85, .75, -.75, .05, 1.0, .05, -.7, 1.0), P(.4, -.15, .95, .7, -.8, .02, 1.55, .02, -.9, .7), P(.25, -.1, .9, .9, -.7, .1, 1.3, .1, -.7, .9), P(.36, -.12, .75, .6, -.75, .05, 1.6, .02, -.75, 1.6), P(-.12, -.2, .4, .15, -.45, .1, 2.5, .5, -.8, 1.0), P(-.42, .25, 1.6, .03, -.3, .12, .35, 1.2, -.9, .5), P(-.62, .4, 1.95, .02, -.28, .1, -.7, .4, 1.2, .5), P(-.5, .3, 1.5, .02, .75, 1.7, -.9, .2, .8, .6) };
    static readonly double[][] Susulan = { P(.5, .05, .8, .8, -.7, .1, .25, .2, -.9, .6), P(.3, -.1, .8, .7, -.7, .05, 1.3, .4, -.6, .9), P(.05, -.1, .7, .6, -.6, .1, 2.5, .3, -.5, .9), P(.22, -.05, .6, .5, -.6, .1, 1.1, .9, -.4, 1.7), P(-.2, -.25, .3, .1, -.4, .1, 2.9, .4, -.6, .8), P(-.12, .1, 1.1, 1.0, -.2, .15, .6, 1.4, -.4, 1.2), P(-.15, .1, 1.0, .9, -.3, .2, .8, .8, -.6, .9), P(.2, 0, .9, 1.3, .3, 1.2, .2, .6, .5, .9) };
    static double[] Kuda(double f) { double s = Math.Sin(f), c = Math.Cos(f * .5); return P(.16 + .03 * c, -.05, .45 + .06 * s, .62 + .22 * s, -.38 - .05 * s, .42 + .18 * s, .65 + .14 * s, 1.85 - .12 * c, .25 - .1 * s, 2.05 + .1 * c); }
    /// Saling mengintai: naik turun ringan sambil mengatur jarak.
    System.Collections.IEnumerator Mengintai(Tokoh b, double jauh, double lama) {
        laju = b.laju = 18; while (lama > 0 && Bisa(b)) { lama -= dt; mau = Kuda(w.Waktu * 12); b.mau = Kuda(w.Waktu * 12.7 + 1.8); double geser = (Math.Abs(b.X - X) - jauh) * Math.Min(1, dt * 7) * .5; X += Hadap * geser; b.X += b.Hadap * geser; yield return null; }
    }
    /// s0: 0 tangan kosong, 1 pedang, 2 palu.
    public System.Collections.IEnumerator Tarung(Tokoh b, int s0) {
        double jauh = s0 > 0 ? 86 : 64, sisi = X < b.X ? -1 : 1; Ajak(b); Catat(s0 > 0 ? "duel senjata" : "tarung"); yield return Pergi(b.X + sisi * jauh, true); if (Di == null || b.Di == null || Math.Abs(X - b.X) > jauh + 26) { b.wayang = false; yield break; }
        Hadap = -sisi; b.Hadap = sisi; if (s0 > 0) { Beri(s0); b.Beri(w.R.Next(1, 3)); laju = b.laju = 22; double lama = .95; while (lama > 0 && Bisa(b)) { lama -= dt; double g = Math.Sin(w.Waktu * 11), h = Math.Cos(w.Waktu * 7); mau = b.mau = P(-.05, -.1, .3, .3, -.3, .3, 1.7 + .35 * g, .3 + .3 * h, -.2, .8); yield return null; } }
        yield return Mengintai(b, jauh, w.Acak(.45, .8)); int kali = w.R.Next(4, 8), beruntun = 0; Tokoh s = this;
        for (int i = 0; i < kali; i++) {
            if (!Bisa(b)) { b.wayang = false; yield break; } bool akhir = i == kali - 1; if (i > 0 && (beruntun >= 2 || w.R.Next(3) > 0)) { s = s == this ? b : this; beruntun = 0; } beruntun++; var l = s == this ? b : this;
            int j = akhir ? (s0 > 0 ? w.R.Next(2) * 2 : w.R.Next(2) * 2 + 4) : s0 > 0 ? w.R.Next(3) : 3 + w.R.Next(5), balas = akhir ? 0 : w.R.Next(5); double siap = akhir ? .3 : j == 3 ? .12 : .17; bool kaki = j >= 5;
            s.laju = akhir ? 20 : 27; s.mau = Ancang[j]; s.Vx = s.Hadap * (akhir ? -70 : kaki ? 110 : 40); yield return Tunggu(siap); if (!Bisa(b)) { b.wayang = false; yield break; }
            // yang diserang bereaksi sedikit sebelum kena: menangkis, condong menghindar, atau merunduk
            l.laju = 38; if (balas == 1 || balas == 2) l.mau = s0 > 0 ? P(-.18, .1, .4, .5, -.5, .25, 1.9, .9, .5, 1.6) : P(-.2, .15, .4, .5, -.5, .25, 1.15, 2.0, .9, 2.1); else if (balas == 3) { l.mau = j == 7 ? Loncat : P(-.72, .3, .5, .5, -.35, .6, .3, 1.6, -.5, 1.4); l.Vx = s.Hadap * 190; } else if (balas == 4) { if (j == 7) balas = 0; else l.mau = P(.75, -.4, 1.25, 1.95, .95, 1.95, .9, 2.0, .6, 2.1); }
            s.laju = 60; s.mau = Pukul[j]; s.Vx = s.Hadap * (akhir ? 330 : kaki ? 260 : 210); yield return Tunggu(kaki ? .075 : .055); if (!Bisa(b)) { b.wayang = false; yield break; }
            bool kena = balas == 0 || balas == 1 || balas == 2; if (kena) { s.beku = l.beku = akhir ? .1 : .05; l.efek.Add(new double[] { 0, l.Hadap * 9, j == 7 ? -8 : kaki ? -44 : -56, 0 }); }
            if (akhir) { l.Bawaan = null; l.Senjata = 0; l.Di = null; l.Y -= 1; l.Vx = s.Hadap * 330; l.Vy = -470; Catat("terpental"); if (l == this) { b.Mulai(b.Menang(this)); Mulai(Terpental()); yield break; } b.Mulai(b.Terpental()); yield return Menang(b); yield break; }
            if (balas == 0) { l.laju = 42; l.mau = j == 7 ? P(.4, -.3, .9, .4, -.6, .9, 2.0, .3, 2.3, .4) : j == 4 ? P(-.6, -.6, .35, .2, -.35, .4, .6, .4, -1.0, .3) : P(-.5, .35, .5, .4, -.4, .5, 1.2, .3, .6, .4); l.Vx = s.Hadap * 210; } else if (kena) l.Vx = s.Hadap * 90;
            yield return Tunggu(.05); s.laju = 20; s.mau = Susulan[j]; yield return Tunggu(w.Acak(.1, .16)); yield return Mengintai(b, jauh, w.R.Next(3) == 0 ? w.Acak(.4, .75) : w.Acak(.12, .26));
        }
    }
}
