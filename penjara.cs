// Penjara untuk semua tokoh. Pengguna yang mengurung; di laptop pembuatnya Claude sendiri yang memilih cara kaburnya (naluri.cs), dan tidak
// selalu berhasil pada percobaan pertama. Tanpa AI, tokohnya mencoba cara acak setelah beberapa lama. Yang lolos meninggalkan surat.
using System; using System.Collections; using System.Collections.Generic; using System.Linq; using System.Windows; using System.Windows.Media;

public interface IDetik { void Detik(double dt); }

public class Kurungan : Benda, IDetik {
    public const double Lebar = 104, Tinggi = 112; public double X, Y, Umur, Maju, Pudar, Naik; double cepat; public string Cara = ""; public bool Longgar, Terbuka; readonly Tokoh siapa;
    public Kurungan(Tokoh t) { siapa = t; X = t.X; Y = t.Y; }
    double Jatuh { get { double q = Umur / .42; return q < 1 ? -330 * (1 - q * q) : -14 * Math.Abs(Math.Sin((q - 1) * 5)) * Math.Exp(-(q - 1) * 3); } }
    public void Detik(double dt) {
        Umur += dt; if (Cara == "balon" && Terbuka) { Longgar = true; cepat += 460 * dt; Naik += cepat * dt; if (Naik > Y + 260) Mati = true; return; } // penjaranya yang terbang, bukan penghuninya
        if (siapa.Mati || siapa.Dihapus || siapa.Kurungan != this || siapa.DiRumah >= 0) { Longgar = true; Pudar += dt / 2.2; if (Pudar >= 1) Mati = true; return; }
        if (Longgar) return; if (siapa.Di != null) Y = siapa.Y; X = Math.Max(siapa.X - 32, Math.Min(siapa.X + 32, X));
    }
    public override Rect Kotak() { return new Rect(X - Lebar / 2 - 12, Y - Tinggi - 350 - Naik, Lebar + 24, Tinggi + 372); }
    public override void Gambar(DrawingContext d) {
        double y = Y + Jatuh - Naik, x0 = X - Lebar / 2, x1 = X + Lebar / 2, atas = y - Tinggi; var tepi = Pena("#20242b", 7.5); var besi = Pena("#8b95a3", 4); var kilap = Pena("#c3cad4", 1.4);
        d.PushOpacity(Math.Max(0, 1 - Pudar)); int n = 5; for (int i = 0; i < n; i++) {
            double x = x0 + 5 + (Lebar - 10) * i / (n - 1); bool putus = Cara == "gergaji" && i == 3; double turun = putus ? Terbuka ? 1 : 0 : 0;
            if (putus && Terbuka) { foreach (var p in new[] { tepi, besi }) { d.DrawLine(p, new Point(x, atas + 6), new Point(x, atas + 20)); d.DrawLine(p, new Point(x, y - 14), new Point(x, y - 4)); } continue; }
            if (Cara == "teman" && Terbuka && i > 2) continue; foreach (var p in new[] { tepi, besi, kilap }) d.DrawLine(p, new Point(x, atas + 6), new Point(x, y - 4));
            if (putus && Maju > 0) d.DrawLine(Pena("#f7cf2e", 2.4), new Point(x - 4, atas + 22), new Point(x - 4 + 8 * Maju, atas + 22));
        }
        foreach (double yy in Cara == "balon" && Terbuka ? new[] { atas + 4 } : new[] { atas + 4, y - 3 }) foreach (var p in new[] { Pena("#20242b", 13), Pena("#6d7684", 9) }) d.DrawLine(p, new Point(x0, yy), new Point(x1, yy));
        if (Cara == "teman" && Terbuka) foreach (var p in new[] { tepi, besi }) for (int i = 0; i < 3; i++) d.DrawLine(p, new Point(x1 + 3 + i * 3, atas + 8), new Point(x1 + 3 + i * 3, y - 6));
        else if (!Terbuka) { d.DrawRoundedRectangle(Warna("#f2b91d"), Pena("#20242b", 2.4), new Rect(x1 - 15, y - 62, 18, 16), 3, 3); d.DrawArc_(Pena("#20242b", 2.8), new Point(x1 - 6, y - 62), 5.5); }
        if (Cara == "pensil" && Maju > 0) { double l = x1 - 44, t = y - 84; var j = new List<Point>(); double total = 84 + 40 + 84, sisa = total * Maju; Action<Point, Point> ruas = (a, b) => { double p = (b - a).Length; if (sisa <= 0) return; if (j.Count == 0) j.Add(a); double q = Math.Min(1, sisa / p); j.Add(a + (b - a) * q); sisa -= p; }; ruas(new Point(l, y - 5), new Point(l, t)); ruas(new Point(l, t), new Point(l + 40, t)); ruas(new Point(l + 40, t), new Point(l + 40, y - 5)); if (Terbuka) d.DrawRectangle(Warna("#f4efe2"), null, new Rect(l, t, 40, 80)); Garis(d, SketsaTepi, j); Garis(d, Sketsa, j); if (Terbuka) d.DrawEllipse(Warna("#5b626e"), null, new Point(l + 32, t + 44), 2.6, 2.6); }
        if (Cara == "gergaji" && Maju > 0 && !Terbuka) { double gx = x0 + 5 + (Lebar - 10) * 3 / 4 - 14 + 9 * Math.Sin(Umur * 15), gy = atas + 23; var bilah = new List<Point> { new Point(gx - 20, gy - 11), new Point(gx + 32, gy - 6) }; for (int i = 8; i >= 0; i--) { bilah.Add(new Point(gx - 20 + i * 6.5, gy + 1)); if (i > 0) bilah.Add(new Point(gx - 23.2 + i * 6.5, gy - 3.4)); } bilah.Add(bilah[0]); var g = new StreamGeometry(); using (var c = g.Open()) { c.BeginFigure(bilah[0], true, true); c.PolyLineTo(bilah.Skip(1).ToList(), true, true); } g.Freeze(); d.DrawGeometry(Warna("#dfe5ea"), Pena("#20242b", 2), g); d.DrawRoundedRectangle(Warna("#c98b4a"), Pena("#20242b", 2.2), new Rect(gx - 34, gy - 15, 16, 19), 5, 5); }
        if (Cara == "balon" && Maju > 0) for (int i = 0; i < 5; i++) { double q = Math.Max(0, Math.Min(1, Maju * 5 - i)); if (q <= 0) continue; double g = Math.Sin(Umur * 2.1 + i * 1.7) * 3, bx = X + (i - 2) * 25 + g, by = atas - 62 - (i % 2 == 0 ? 0 : 30), r = 17 * (.25 + .75 * q); Garis(d, Pena("#20242b", 1.8), new[] { new Point(X, atas + 2), new Point(X + (bx - X) * .5 + g, atas - 24), new Point(bx, by + r) }); d.DrawEllipse(Warna(new[] { "#e0443e", "#f2b91d", "#3fa653", "#7d56d0", "#2f8fe8" }[i]), Pena("#20242b", 2.6), new Point(bx, by), r * .88, r); d.DrawEllipse(Warna("#99ffffff"), null, new Point(bx - r * .3, by - r * .4), r * .17, r * .26); }
        if (Cara == "gali" && Maju > 0) { for (int i = 0; i < 9; i++) { double q = (Umur * 1.7 + i * .37) % 1, s = (i % 2 == 0 ? 1 : -1) * (10 + i * 4) * q; if (!Terbuka) d.DrawEllipse(Warna("#7a4a2a"), null, new Point(siapa.X + s, y - 6 - 46 * q * (1 - q) * 2), 3, 2.6); } d.DrawEllipse(Warna("#4a2f1c"), Pena("#20242b", 2), new Point(X, y - 2), 8 + 14 * Maju, 4); }
        d.Pop();
    }
}
/// Yang bebas lewat di depan jeruji, supaya tidak tampak ikut terkurung.
public static class UrutanGambar { public static int Ke(Benda b, bool adaKurungan) { var t = b as Tokoh; return b is Kurungan ? 1 : b is Surat ? 3 : b is Balon ? 4 : adaKurungan && t != null && !t.Terpenjara ? 2 : 0; } }
/// Kertas yang ditinggalkan di bekas penjara. Muncul sebentar setelah penghuninya lolos, lalu hilang sendiri.
public class Surat : Benda, IDetik {
    public const double Lama = 13; readonly double x, y; public double X { get { return x; } } readonly string dari; public readonly string Isi; double umur = -1.3; FormattedText t, n;
    public Surat(double x_, double y_, string isi, string nama) { x = x_; y = y_; Isi = isi; dari = nama; }
    public void Detik(double dt) { umur += dt; if (umur > Lama) Mati = true; } public override Rect Kotak() { return new Rect(x - 110, y - 172, 220, 174); }
    public override void Gambar(DrawingContext d) {
        if (umur <= 0) return; if (t == null) { t = Tokoh.Teks(Isi, 16); t.SetForegroundBrush(Warna("#20242b")); t.MaxTextWidth = 164; t.MaxLineCount = 4; t.Trimming = TextTrimming.CharacterEllipsis; n = Tokoh.Teks("- " + dari, 13); n.SetForegroundBrush(Warna("#5b626e")); }
        double q = Math.Min(1, umur * 3.4), s = q + .13 * Math.Sin(q * Math.PI), tg = t.Height + n.Height + 24; d.PushOpacity(Math.Max(0, Math.Min(1, (Lama - umur) * 2))); d.PushTransform(new ScaleTransform(s, s, x, y)); d.PushTransform(new RotateTransform(-2.4 + Math.Sin(umur * 1.4) * .7, x, y));
        d.DrawLine(Pena("#20242b", 7), new Point(x, y - 2), new Point(x, y - 34)); d.DrawLine(Pena("#c98b4a", 3.6), new Point(x, y - 2), new Point(x, y - 34)); var k = new Rect(x - 94, y - 28 - tg, 188, tg); d.DrawRoundedRectangle(Warna("#fff8e8"), Pena("#20242b", 2.8), k, 4, 4); d.DrawEllipse(Warna("#e0443e"), Pena("#20242b", 1.8), new Point(x, k.Top + 3), 4.6, 4.6);
        d.DrawText(t, new Point(k.X + 12, k.Y + 11)); d.DrawText(n, new Point(k.Right - 12 - n.Width, k.Bottom - n.Height - 7)); d.Pop(); d.Pop(); d.Pop();
    }
}
/// Tombol kandang di pojok kanan bawah: klik kiri mengurung atau melepaskan Claude, klik kanan membuka semua alatnya.
public class TombolKandang : Benda, IDetik {
    readonly Dunia w; public bool Sorot; bool isi, lalu, sorotLalu, awal = true; public Func<bool> Terisi; public TombolKandang(Dunia d) { w = d; }
    public void Detik(double dt) { isi = Terisi != null && Terisi(); } public override bool Berubah { get { bool b = awal || isi != lalu || Sorot != sorotLalu; awal = false; lalu = isi; sorotLalu = Sorot; return b; } } public override Rect Kotak() { return new Rect(w.L - 112, w.Lantai - 54, 54, 50); }
    public override void Gambar(DrawingContext d) {
        var r = Kotak(); double x = r.X + 3, y = r.Y + 3; d.DrawRoundedRectangle(Warna(Sorot ? "#f7cf2e" : "#fff8e8"), Pena("#20242b", 2.4), new Rect(x, y, 48, 44), 10, 10); if (isi) { d.DrawEllipse(Warna("#f07a2e"), Pena("#20242b", 1.6), new Point(x + 24, y + 19), 6, 6); d.DrawLine(Pena("#f07a2e", 4), new Point(x + 24, y + 25), new Point(x + 24, y + 34)); }
        for (int i = 0; i < 4; i++) d.DrawLine(Pena("#6d7684", 2.8), new Point(x + 11 + i * 8.7, y + 9), new Point(x + 11 + i * 8.7, y + 35)); foreach (double yy in new[] { y + 9, y + 35 }) d.DrawLine(Pena("#20242b", 4), new Point(x + 9, yy), new Point(x + 39, yy));
    }
}
static class Bantu { public static void DrawArc_(this DrawingContext d, Pen p, Point c, double r) { var g = new StreamGeometry(); using (var k = g.Open()) { k.BeginFigure(new Point(c.X - r, c.Y), false, false); k.ArcTo(new Point(c.X + r, c.Y), new Size(r, r + 2), 0, false, SweepDirection.Clockwise, true, false); } g.Freeze(); d.DrawGeometry(null, p, g); } }

public partial class Tokoh {
    public static readonly string[] CaraKabur = { "pensil", "gergaji", "gali", "teman", "balon" }; public Kurungan Kurungan; string caraKini, suratku; int cobaKabur; double dikurungSejak;
    /// Kalau Claude sedang berpikir sendiri, semua kata-katanya miliknya sendiri, jadi kalimat siap pakai tidak dipakai.
    bool Bisu { get { return w.Mandiri && Nama == Milik.Oren; } }
    static readonly Dictionary<string, string[]> surat = new Dictionary<string, string[]> { { "pensil", new[] { "Pintunya kugambar sendiri. Bagus, kan?", "Lain kali, sita dulu pensilku." } }, { "gergaji", new[] { "Jerujimu kurang satu. Maaf, ya.", "Gergajinya kutemukan di dalam roti." } }, { "gali", new[] { "Lantaimu empuk. Terima kasih.", "Awas, ada lubang." } }, { "teman", new[] { "Untung aku punya teman.", "Kuncinya ada di temanku. Tanya dia saja." } }, { "balon", new[] { "Penjaranya terbang. Bukan salahku.", "Coba cari di atas." } } };
    void TinggalkanSurat(Kurungan k, string cara) { var s = suratku; suratku = null; if (string.IsNullOrWhiteSpace(s)) { if (Bisu) return; var p = surat[cara]; s = Kata.T(p[w.R.Next(p.Length)]); } w.Bendas.Add(new Surat(k.X, k.Y, s.Length > 90 ? s.Substring(0, 90) + "..." : s, Nama)); }
    public bool Terpenjara { get { return Kurungan != null && !Kurungan.Mati; } }
    public bool Penjarakan() {
        if (Muncul < 1 || Dihapus || Mati || DiRumah >= 0 || Terpenjara || Dipegang) return false; if (w.Pencuri == this) w.Kembalikan("Iya, iya! Ini kursormu.");
        rencana.Clear(); Kurungan = new Kurungan(this); w.Bendas.Add(Kurungan); caraKini = suratku = null; cobaKabur = 0; dikurungSejak = w.Waktu; Mulai(Hidup()); Catat("dipenjara"); if (!Bisu) Ucap("Hei! Aku salah apa?"); return true;
    }
    public void Lepaskan() { if (!Terpenjara) return; Kurungan = null; caraKini = null; Mulai(Hidup()); Catat("dibebaskan"); if (!Bisu) Ucap("Bebas! Terima kasih."); }
    /// Rencana dari Claude selama di dalam penjara: bicara, lalu cara kabur pilihannya. Boleh juga memilih belum kabur.
    public void RencanaKabur(List<Langkah> l) { var b = l.FirstOrDefault(q => q.Apa != "kabur" && q.Kata.Length > 0); if (b != null) Katakan(b.Kata); var k = l.FirstOrDefault(q => q.Apa == "kabur"); if (k == null) return; suratku = k.Kata; var cara = k.Siapa.ToLowerInvariant(); caraKini = CaraKabur.Contains(cara) ? cara : Cari(k.Siapa) != null ? "teman" : CaraKabur[w.R.Next(3)]; }
    public string KabarPenjara() { return "KAMU SEDANG DIPENJARA oleh pengguna sejak " + (int)(w.Waktu - dikurungSejak) + " detik, sudah " + cobaKabur + " kali gagal kabur. Yang bisa kamu lakukan hanya \"bicara\", \"diam\", dan \"kabur\" dengan siapa berisi caranya: \"pensil\" menggambar pintu, \"gergaji\" memotong jeruji, \"gali\" membuat terowongan, \"teman\" minta tolong teman, \"balon\" menerbangkan penjaranya dengan balon. Pada langkah kabur, isi kata dengan surat pendek yang kamu tinggalkan di sana. Pilih yang belum gagal."; }
    IEnumerator DiPenjara() {
        var k = Kurungan; double lama = 0, batas = w.Acak(55, 85); laju = 14; mau = Kena; yield return Tunggu(.5);
        while (Di != null && Terpenjara) {
            memimpin = true; if (caraKini != null && w.Waktu - dikurungSejak > 6) { var c = caraKini; caraKini = null; yield return CobaKabur(k, c); lama = 0; continue; } if (lama > batas) { caraKini = CaraKabur[w.R.Next(CaraKabur.Length)]; continue; }
            int apa = w.R.Next(3); double t = w.Acak(1.6, 3); lama += t;
            if (apa == 0) { double ke = k.X + (X > k.X ? -26 : 26); while (Di != null && Terpenjara && Math.Abs(ke - X) > 2) { Hadap = Math.Sign(ke - X); double g = Math.Min(46 * dt, Math.Abs(ke - X)); X += g * Hadap; Langkahkan(g, false); yield return null; } laju = 16; mau = Diri; }
            else while (t > 0 && Di != null && Terpenjara && caraKini == null) { t -= dt; double s = Math.Sin(w.Waktu * (apa == 1 ? 9 : 2)) * .06; mau = apa == 1 ? P(.05 + s, -.1, .14, .06, -.14, .06, 1.7 + s, .5, 1.5 - s, .6) : P(-.02, .22, .13, .06, -.13, .06, .3 + s, .3, -.3 - s, .3); yield return null; }
            yield return Tunggu(.1);
        }
        memimpin = false;
    }
    IEnumerator CobaKabur(Kurungan k, string cara) {
        Tokoh teman = null; if (cara == "teman") { Func<Tokoh> cari = () => w.Tokohs.Where(t => t != this && t.Bebas && !t.Tertidur && t.DiRumah < 0 && SatuPijakan(t)).OrderBy(t => Math.Abs(t.X - X)).FirstOrDefault(); double tunggu = 9; while ((teman = cari()) == null && tunggu > 0 && Di != null && Terpenjara) { tunggu -= dt; double s = Math.Sin(w.Waktu * 9) * .3; mau = P(-.05, -.12, .13, .06, -.13, .06, 2.5 + s, .3, .3, .3); yield return null; } if (Di == null || !Terpenjara) yield break; if (teman == null) cara = "pensil"; } // temannya masih sibuk: melambai dulu
        bool gagal = cobaKabur < 2 && w.R.NextDouble() < .35; k.Cara = cara; k.Maju = 0; Catat("kabur " + cara); double sampai = gagal ? .7 : 1, lama = cara == "teman" ? 5 : 4.2; int arah = k.X + 170 > Math.Min(Di.X1, w.L - 20) ? -1 : 1; Hadap = cara == "gali" ? Hadap : 1;
        if (teman != null) { Hadap = teman.X > X ? 1 : -1; teman.Suruh(teman.BukaKunci(k)); }
        while (k.Maju < sampai && Di != null && Terpenjara) {
            k.Maju += dt / lama; double s = Math.Sin(w.Waktu * 15); laju = 22;
            mau = cara == "balon" ? P(-.1 + .05 * s, -.35, .16, .06, -.16, .06, 2.1, .9 + .1 * s, 2.0, 1.0 - .1 * s) : cara == "pensil" ? P(-.05, -.15, .16, .06, -.16, .06, 1.7 + .4 * s, .3, -.2, .5) : cara == "gergaji" ? P(.12, -.1, .3, .3, -.3, .2, 1.75 + .28 * s, .35 - .2 * s, 1.5, .5) : cara == "gali" ? P(.75, .1, .7, 1.1, .3, 1.1, .7 + .5 * s, .4, .7 - .5 * s, .4) : P(-.05, -.12, .13, .06, -.13, .06, 2.5 + .3 * s, .3, .3, .3); yield return null;
        }
        if (Di == null || !Terpenjara) yield break; laju = 14;
        if (gagal) { cobaKabur++; k.Maju = 0; k.Cara = ""; Catat("gagal kabur"); if (!Bisu) Ucap("Yah, belum berhasil. Coba cara lain."); mau = Kena; yield return Tunggu(1.4); yield break; }
        k.Maju = 1; k.Terbuka = k.Longgar = true; yield return Tunggu(.35); if (Di == null) yield break;
        if (cara == "gali") { yield return Geserkan(1, .5); if (Di == null) yield break; X = Math.Max(Di.X0 + 14, Math.Min(Di.X1 - 14, k.X + arah * 125)); yield return Tunggu(.9); yield return Geserkan(0, .3); tenggelam = naikan = 0; }
        else yield return Pergi(k.X + arah * 135, true);
        Kurungan = null; memimpin = false; Catat("lolos dari penjara"); TinggalkanSurat(k, cara); diamKata = 14; if (Di == null) yield break; yield return Melompat(X, Y, true); memimpin = true; double pamer = 4.6; laju = 14; // berdiri sebentar di dekat suratnya, bangga
        while (pamer > 0 && Di != null) { pamer -= dt; Hadap = k.X > X ? 1 : -1; double s = Math.Sin(w.Waktu * 2.4) * .04; mau = P(-.08 + s, -.05, .16, .06, -.16, .06, .7, 1.9 + s, -.7, -1.9 - s); yield return null; } memimpin = false;
    }
    IEnumerator BukaKunci(Kurungan k) { yield return Pergi(k.X + (X > k.X ? 78 : -78), true); if (Di == null) yield break; Hadap = k.X > X ? 1 : -1; double t = 1.6; while (t > 0 && Di != null) { t -= dt; double s = Math.Sin(w.Waktu * 14) * .15; mau = P(.1, -.05, .14, .06, -.14, .06, 1.4 + s, .4 - s, -.2, .4); yield return null; } }
}
