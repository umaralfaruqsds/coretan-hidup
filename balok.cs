// Lima rumah balok di Desktop 1 dan kejahilan di atas tab. Semua balok dan bentuk rumahnya rancangan sendiri.
using System; using System.Collections; using System.Collections.Generic; using System.Linq; using System.Windows; using System.Windows.Media;

/// Lima rumah kecil dari balok 2D, satu untuk tiap tokoh. Tiap huruf satu balok: B tiang, K papan, A anyaman bambu, W papan cat, M bata, D daun, J jendela, P pintu, S batu, G genting, T tenda, L lampion.
public class Rumah : Benda, IMenetap {
    public const double U = 26, Tinggi = 11 * U;
    class Bentuk { string pemilik; public string Pemilik { get { return pemilik == "Oren" ? Milik.Oren : pemilik; } set { pemilik = value; } } public string Atap, Bendera; public string[] D; }
    static readonly Bentuk[] bentuk = {
        new Bentuk { Pemilik = "Oren", Atap = "#b8573a", Bendera = "#f07a2e", D = new[] { "...GG...", ".GGGGGG.", "GGGGGGGG", "LABPPBAL", ".JBPPBJ.", ".ABPPBA.", "KKKKKKKK", "B..SS..B" } }, // panggung bambu
        new Bentuk { Pemilik = "Saga", Atap = "#6d3b57", Bendera = "#e0443e", D = new[] { "...GG...", "..GGGG..", ".GGGGGG.", "..MJJM..", "..MMMM..", ".KKKKKK.", "..MPPM..", "..MPPM..", "..MPPM..", ".SSSSSS." } }, // menara pengintai
        new Bentuk { Pemilik = "Daun", Atap = "#3f8f54", Bendera = "#3fa653", D = new[] { "..DDDD..", ".DDDDDD.", "DDDDDDDD", "DAJPPAAD", ".AAPPJA.", ".AAPPAA.", "KKKKKKKK", "L..BB..L", "...BB...", "..SBBS.." } }, // rumah pohon
        new Bentuk { Pemilik = "Nila", Atap = "#4a63b8", Bendera = "#7d56d0", D = new[] { "..GGGG..", ".GGGGGG.", "GGGGGGGG", ".WWWWWW.", ".JWPPWJ.", ".JWPPWJ.", ".WWPPWW.", "SSSSSSSS" } }, // pondok biru
        new Bentuk { Pemilik = "Kunyit", Atap = "#f2b91d", Bendera = "#f2b91d", D = new[] { ".GGGGGG.", "TTTTTTTT", "BJJJBPPB", "BJJJBPPB", "BKKKBPPB", "SSSSSSSS" } } }; // warung
    public static int Banyak { get { return bentuk.Length; } }
    readonly Bentuk ini; public string Atap { get { return ini.Atap; } } readonly string[] denah; public readonly int Ke; public string Pemilik { get { return ini.Pemilik; } }
    /// Tersentuh jendela lain: digambar di belakangnya. Hampir seluruhnya tertutup: tidak dibangun dulu.
    public bool Belakang { get; private set; } public bool Tertutup; List<Rect> halangan = new List<Rect>();
    public void Halangi(IEnumerable<Rect> jendela) {
        var b = Badan; halangan = jendela.Where(j => j.IntersectsWith(b)).ToList(); Belakang = halangan.Count > 0; int kena = 0; if (Belakang) for (int i = 0; i < 8; i++) for (int n = 0; n < 12; n++) { var p = new Point(b.X + (i + .5) * b.Width / 8, b.Y + (n + .5) * b.Height / 12); if (halangan.Any(j => j.Contains(p))) kena++; } Tertutup = kena > 72; // lebih dari tiga perempat
    }
    class Sel { public int K, B; public char Jenis; public bool Ada; public double Pesan = -99, Baru = 9; }
    class Terbang { public Sel S; public Point A; public double T; }
    readonly Dunia w; readonly List<Sel> sel = new List<Sel>(); readonly List<Terbang> terbang = new List<Terbang>(); public bool Dirayakan; public double JedaCabut; bool kotor = true; double gambarLalu = -1;
    public Rumah(Dunia d, int ke) { w = d; Ke = ke; ini = bentuk[ke]; denah = ini.D; for (int b = 0; b < denah.Length; b++) { var s = denah[denah.Length - 1 - b]; for (int i = 0; i < s.Length; i++) { int k = b % 2 == 0 ? i : s.Length - 1 - i; if (s[k] != '.') sel.Add(new Sel { K = k, B = b, Jenis = s[k] }); } } }
    public double Lebar { get { return denah[0].Length * U; } } /// Diperkecil kalau layarnya sempit, supaya kelimanya muat berjajar.
    double Skala { get { return Math.Min(1, (w.L - 150) / (bentuk.Length * (Lebar + 14))); } }
    public double Kiri { get { double l = Lebar * Skala, sela = (w.L - 90 - bentuk.Length * l) / (bentuk.Length + 1); return sela + Ke * (l + sela); } }
    public int Jumlah { get { return sel.Count; } } public int Jadi { get { return sel.Count(s => s.Ada); } } public bool Selesai { get { return sel.All(s => s.Ada); } }
    public override bool Berubah { get { if (!kotor && (w.Waktu - gambarLalu < .03 || (terbang.Count == 0 && sel.All(s => s.Baru > 1.2)))) return false; kotor = false; gambarLalu = w.Waktu; return true; /* jendelanya besar: cukup 30 gambar per detik */ } }
    /// Boleh dimasuki kalau pernah jadi, walaupun ada satu dua balok yang sedang dicabut.
    public bool BisaDimasuki { get { return Dirayakan || Selesai; } } double buka; string kaca = "#cfeaf2", kacaLalu; int dengkur; static string kacaKini = "#cfeaf2";
    public Rect Pintu { get { var r = Rect.Empty; foreach (var s in sel) if (s.Jenis == 'P') r.Union(Petak(s)); return r; } }
    /// Lampu jendela dan dengkurnya mengikuti siapa yang benar-benar ada di dalam.
    void Hidupkan(double dt) { bool ada = false, bangun = false, lewat = false; foreach (var t in w.Tokohs) { if (t.LewatPintu == Ke) lewat = true; if (t.DiRumah == Ke) { if (t.TidurDalam) ada = true; else bangun = true; } } double lalu = buka; buka = Math.Max(0, Math.Min(1, buka + (lewat ? dt : -dt) / .22)); kaca = w.Malam ? bangun ? "#ffd873" : "#2c3a56" : "#cfeaf2"; int z = ada ? 1 + (int)(w.Waktu / .7) % 3 : 0; if (buka != lalu || kaca != kacaLalu || z != dengkur) kotor = true; kacaLalu = kaca; dengkur = z; }
    Rect Petak(Sel s) { double q = U * Skala; return new Rect(Kiri + s.K * q, w.Lantai - (s.B + 1) * q, q, q); }
    public double Tengah { get { return Kiri + Lebar * Skala / 2; } }
    public Rect Badan { get { double q = Skala; return new Rect(Kiri, w.Lantai - denah.Length * U * q, Lebar * q, denah.Length * U * q); } }
    public Point Pusat(int i) { var r = Petak(sel[i]); return new Point(r.X + r.Width / 2, r.Y + r.Width / 2); } public char Jenis(int i) { return sel[i].Jenis; }
    /// Balok berikutnya yang belum terpasang, dari bawah ke atas. -1 kalau tidak ada.
    public int Pesan() { int i = sel.FindIndex(s => !s.Ada && w.Waktu - s.Pesan > 4); if (i >= 0) sel[i].Pesan = w.Waktu; return i; }
    public void Lempar(int i, Point dari) { terbang.Add(new Terbang { S = sel[i], A = dari }); sel[i].Pesan = w.Waktu; }
    /// Balok yang bisa dicabut: dekat lantai dan bukan tiang atau papan penyangga.
    public int BisaCabut() { var c = Enumerable.Range(0, sel.Count).Where(i => sel[i].Ada && sel[i].B >= 2 && sel[i].B <= 4 && "AWMJD".IndexOf(sel[i].Jenis) >= 0).ToList(); return c.Count == 0 ? -1 : c[w.R.Next(c.Count)]; }
    public char Cabut(int i) { sel[i].Ada = false; sel[i].Pesan = w.Waktu; kotor = true; JedaCabut = w.Waktu + 45; return sel[i].Jenis; }
    public void Langkah(double dt) {
        Hidupkan(dt); foreach (var s in sel) s.Baru += dt * 5; for (int i = terbang.Count - 1; i >= 0; i--) { var t = terbang[i]; t.T += dt / .38; if (t.T >= 1) { t.S.Ada = true; t.S.Baru = 0; terbang.RemoveAt(i); kotor = true; } }
    }
    /// Bagian atas balok yang tidak tertutup bisa diinjak, jadi atapnya bisa dipanjat.
    public IEnumerable<Plat> Pijakan() {
        double q = U * Skala;
        for (int b = 0; b < denah.Length; b++) { int awal = -1; for (int k = 0; k <= denah[0].Length; k++) { bool ada = sel.Any(s => s.Ada && s.K == k && s.B == b && s.Jenis != 'L') && !sel.Any(s => s.Ada && s.K == k && s.B == b + 1); if (ada && awal < 0) awal = k; if (!ada && awal >= 0) { double x0 = Kiri + awal * q, x1 = Kiri + k * q, y = w.Lantai - (b + 1) * q; if (!halangan.Any(j => y > j.Top && y < j.Bottom && x1 > j.Left && x0 < j.Right)) yield return new Plat { Id = (IntPtr)(-7000 - Ke * 100 - b), X0 = Kiri + awal * q, X1 = Kiri + k * q, Y = w.Lantai - (b + 1) * q, Ox = Kiri, Oy = w.Lantai }; awal = -1; } } }
    }
    public string Tulis() { return new string(sel.Select(s => s.Ada ? '1' : '0').ToArray()); }
    public void Baca(string t) { if (t == null || t.Length != sel.Count) return; for (int i = 0; i < t.Length; i++) sel[i].Ada = t[i] == '1'; Dirayakan = Selesai; kotor = true; }
    public override Rect Kotak() { double t = denah.Length * U + 60; return new Rect(Kiri - 130, w.Lantai - t, Lebar * Skala + 260, t); }
    void Pasang(DrawingContext d, Sel s, double x, double y, double q, double putar) { // x, y = tengah bawah balok
        d.PushTransform(new MatrixTransform(q, 0, 0, q, x, y)); if (putar != 0) d.PushTransform(new RotateTransform(putar, 0, -U / 2)); int gagang = 0; if (s.Jenis == 'P') { var baris = denah[denah.Length - 1 - s.B]; bool bawah = s.B > 0 && denah[denah.Length - s.B][s.K] == 'P', atas = s.B + 1 < denah.Length && denah[denah.Length - 2 - s.B][s.K] == 'P'; if (atas && (bawah || !(s.B + 2 < denah.Length && denah[denah.Length - 3 - s.B][s.K] == 'P'))) gagang = baris.IndexOf('P') == s.K ? 1 : -1; }
        Balok(d, new Rect(-U / 2, -U, U, U), s.Jenis, s.K, s.B, ini.Atap, gagang); if (putar != 0) d.Pop(); d.Pop();
    }
    public override void Gambar(DrawingContext d) {
        double k = Skala; kacaKini = kaca; foreach (var s in sel) if (s.Ada) { double q = s.Baru < 1 ? .82 + .18 * s.Baru + .14 * Math.Sin(s.Baru * Math.PI) : 1; var r = Petak(s); Pasang(d, s, r.X + r.Width / 2, r.Bottom, q * k, 0); }
        if (Dirayakan) { var b = Badan; var p = new Point(b.X + b.Width / 2, b.Y); d.DrawLine(Pena("#20242b", 4), p, p + new Vector(0, -26 * k)); var g = new StreamGeometry(); using (var c = g.Open()) { c.BeginFigure(p + new Vector(0, -27 * k), true, true); c.LineTo(p + new Vector(22 * k, -20 * k), true, true); c.LineTo(p + new Vector(0, -12 * k), true, true); } d.DrawGeometry(Warna(ini.Bendera), Pena("#20242b", 2), g); }
        kacaKini = "#cfeaf2"; if (buka > 0) { var p = Pintu; p.Inflate(-2 * k, -2 * k); d.DrawRectangle(Warna(w.Malam ? "#6b4a2c" : "#4a3527"), Pena("#20242b", 1.6), p); double l = p.Width / 2 * (1 - .82 * buka * (2 - buka)); foreach (var r in new[] { new Rect(p.X, p.Y, l, p.Height), new Rect(p.Right - l, p.Y, l, p.Height) }) d.DrawRectangle(Warna("#c2503f"), Pena("#20242b", 1.6), r); }
        if (dengkur > 0) { var b = Badan; for (int i = 0; i < dengkur; i++) { double u = (5 + i * 2.5) * k, x = b.Right - (34 - i * 15) * k, y = b.Y - (2 + i * 15) * k; var g = new StreamGeometry(); using (var c = g.Open()) { c.BeginFigure(new Point(x - u, y - u), false, false); c.LineTo(new Point(x + u, y - u), true, true); c.LineTo(new Point(x - u, y + u), true, true); c.LineTo(new Point(x + u, y + u), true, true); } d.DrawGeometry(null, Pena("#20242b", 6 * k), g); d.DrawGeometry(null, Pena("#fff8e8", 3 * k), g); } }
        foreach (var t in terbang) { var r = Petak(t.S); double x = t.A.X + (r.X + r.Width / 2 - t.A.X) * t.T, y = t.A.Y + (r.Y + r.Width / 2 - t.A.Y) * t.T - 46 * 4 * t.T * (1 - t.T); Pasang(d, t.S, x, y + r.Width / 2, k, (1 - t.T) * 200); }
    }
    public static void Balok(DrawingContext d, Rect r, char j, int k, int b, string atap, int gagang) {
        var tepi = Pena("#20242b", 1.6); double x = r.X, y = r.Y; Action<string, double, double, double, double, double> g = (c, t, x1, y1, x2, y2) => d.DrawLine(Pena(c, t), new Point(x + x1, y + y1), new Point(x + x2, y + y2)); Action<string> dasar = c => d.DrawRoundedRectangle(Warna(c), tepi, r, 3, 3);
        switch (j) {
            case 'B': dasar("#8a5636"); g("#6f4229", 1.6, 8, 4, 8, 22); g("#a56b45", 1.6, 17, 5, 17, 21); break;
            case 'K': dasar("#c98f55"); g("#a87340", 1.6, 3, 9, 23, 9); g("#a87340", 1.6, 3, 17, 23, 17); g("#a87340", 1.6, k % 2 == 0 ? 9 : 17, 10, k % 2 == 0 ? 9 : 17, 16); break;
            case 'A': dasar("#ecd9a0"); for (int i = 0; i < 3; i++) for (int n = 0; n < 3; n++) { double cx = 5.5 + i * 7.5, cy = 5.5 + n * 7.5; if ((i + n + k + b) % 2 == 0) g("#c9ab62", 2.4, cx - 2, cy, cx + 2, cy); else g("#b8964c", 2.4, cx, cy - 2, cx, cy + 2); } break;
            case 'J': { dasar("#2f7f86"); d.DrawRectangle(Warna(kacaKini), Pena("#20242b", 1.2), new Rect(x + 4.5, y + 4.5, 17, 17)); g("#2f7f86", 2.4, 13, 5, 13, 21); g("#2f7f86", 2.4, 5, 13, 21, 13); break; }
            case 'P': dasar("#c2503f"); g("#9c3c2f", 1.6, 13, 3, 13, 23); if (gagang != 0) d.DrawEllipse(Warna("#f5b82e"), Pena("#20242b", 1), new Point(x + (gagang > 0 ? 21 : 5), y + 13), 2.4, 2.4); break;
            case 'S': dasar("#aab0b5"); g("#868d94", 1.8, 3, 11, 14, 11); g("#868d94", 1.8, 14, 4, 14, 11); g("#868d94", 1.8, 9, 12, 9, 22); g("#868d94", 1.8, 10, 18, 23, 18); break;
            case 'G': dasar(atap); foreach (var c in new[] { 1.5, 9.5, 17.5 }) { var s = new StreamGeometry(); using (var o = s.Open()) { o.BeginFigure(new Point(x + c, y + 12), false, false); o.QuadraticBezierTo(new Point(x + c + 3.8, y + 24), new Point(x + c + 7.4, y + 12), true, true); } d.DrawGeometry(null, Pena(Tokoh.Gelap(atap), 1.8), s); } break;
            case 'W': dasar("#e6ebf2"); g("#bcc7d8", 1.6, 3, 9, 23, 9); g("#bcc7d8", 1.6, 3, 17.5, 23, 17.5); break;
            case 'M': dasar("#b9654c"); g("#e0a58c", 1.6, 3, 9, 23, 9); g("#e0a58c", 1.6, 3, 17.5, 23, 17.5); g("#e0a58c", 1.6, 13, 3, 13, 9); g("#e0a58c", 1.6, 7, 9, 7, 17); g("#e0a58c", 1.6, 19, 9, 19, 17); g("#e0a58c", 1.6, 13, 18, 13, 23); break;
            case 'D': dasar((k + b) % 3 == 0 ? "#57a95f" : "#469a55"); g("#2f7a42", 2.2, 6, 8, 10, 6); g("#2f7a42", 2.2, 15, 12, 20, 10); g("#2f7a42", 2.2, 7, 19, 12, 17); if ((k * 3 + b) % 5 == 0) d.DrawEllipse(Warna("#f0a63c"), Pena("#20242b", 1), new Point(x + 19, y + 19), 3, 3); break;
            case 'T': dasar(k % 2 == 0 ? "#d9583f" : "#f6efdd"); g("#20242b", 1.2, 4, 21, 22, 21); break;
            case 'L': g("#20242b", 1.8, 13, 0, 13, 6); d.DrawRoundedRectangle(Warna("#f3a43a"), tepi, new Rect(x + 6, y + 6, 14, 15), 6, 6); g("#fff0b8", 3, 13, 10, 13, 17); g("#20242b", 1.8, 13, 21, 13, 25); break;
        }
    }
}

/// Kepulan kecil saat balok curian dijatuhkan.
public class Asap : Benda {
    readonly double x, y; double umur; public Asap(double x, double y) { this.x = x; this.y = y; } public void Langkah(double dt) { umur += dt; if (umur > .55) Mati = true; } public override Rect Kotak() { return new Rect(x - 60, y - 60, 120, 120); }
    public override void Gambar(DrawingContext d) { double q = umur / .55; d.PushOpacity(Math.Max(0, 1 - q * q)); for (int i = 0; i < 7; i++) { double s = i * Math.PI * 2 / 7, n = 9 + 28 * Math.Sqrt(q); d.DrawEllipse(Warna("#fff8e8"), Pena("#20242b", 1.8), new Point(x + Math.Cos(s) * n, y + Math.Sin(s) * n), 13 * (1 - q * .6), 13 * (1 - q * .6)); } d.Pop(); }
}

public partial class Dunia {
    public bool AdaRumah; public readonly List<Rumah> Rumahs = new List<Rumah>(); public double JedaTab = 12;
    /// Lima rumah di Desktop 1. Kalau dimatikan, hasil kerjanya tidak hilang.
    public void PilihRumah(bool ada) {
        if (ada == AdaRumah) return; AdaRumah = ada; while (Rumahs.Count < Rumah.Banyak) Rumahs.Add(new Rumah(this, Rumahs.Count)); if (!ada) { Bendas.RemoveAll(b => b is Rumah); return; } Bendas.InsertRange(0, Rumahs); if (Claude != null) Claude.Ucap(Rumahs.All(r => r.Selesai) ? "Lima rumah kita masih berdiri." : Rumahs.Any(r => r.Jadi > 0) ? "Ayo lanjutkan rumah-rumahnya!" : "Ayo bangun lima rumah. Satu untuk tiap orang!");
    }
}

public partial class Tokoh {
    char dibawa; string warnaAtap = "#b8573a";
    // ---------- jahil di atas tab ----------
    Plat TabTerjangkau() { return w.Plats.Where(p => p.Tab && (p.Id == Di.Id || (w.Tangga == null && Y - p.Y > 90 && Y - p.Y < 1100 && Math.Min(p.X1, Di.X1) - Math.Max(p.X0, Di.X0) > 80))).OrderBy(p => p.Id == Di.Id ? 0 : 1).ThenBy(p => Math.Abs((p.X0 + p.X1) / 2 - X)).FirstOrDefault(); }
    public IEnumerator JahilTab() {
        var p = TabTerjangkau(); if (p == null) yield break; w.JedaTab = w.Waktu + 40; Catat("incar tab");
        if (p.Id != Di.Id) {
            yield return PanjatKe(p, Math.Max(Math.Max(p.X0, Di.X0) + 35, Math.Min(Math.Min(p.X1, Di.X1) - 35, X)), "Ssst, aku mau ke tab-tabmu."); if (Di == null || Di.Id != p.Id) yield break;
        }
        int kali = w.R.Next(3, 6); for (int i = 0; i < kali && Di != null; i++) {
            int apa = i == 0 ? 0 : w.R.Next(5); if (apa == 0) { Catat("mengendap di tab"); yield return Mengendap(X + (w.R.Next(2) * 2 - 1) * w.Acak(70, 170)); }
            else if (apa == 1) { Catat("ketuk tab"); if (w.R.Next(2) == 0) Ucap(new[] { "Tok, tok! Ada orang di tab ini?", "Tab sebanyak ini dibaca semua?", "Tenang, tidak kututup, kok." }[w.R.Next(3)]); for (int n = 0; n < 3 && Di != null; n++) { laju = 24; mau = P(.85, -.2, 1.0, 1.8, .7, 1.7, .9, .5, .2, .8); yield return Tunggu(.14); if (Di == null) yield break; laju = 44; mau = P(1.0, -.3, 1.0, 1.8, .7, 1.7, .5, .1, .2, .8); yield return Tunggu(.08); efek.Add(new double[] { 0, Hadap * 26, -4, 0 }); } laju = 14; mau = Diri; yield return Tunggu(.25); }
            else if (apa == 2) { Catat("injak tab"); for (int n = 0; n < 2 && Di != null; n++) yield return Melompat(X, Y, false); }
            else if (apa == 3) { Catat("intip tab"); double t = 1.6; laju = 12; while (t > 0 && Di != null) { t -= dt; mau = P(1.25, .35 + .15 * Math.Sin(w.Waktu * 5), .5, .8, .1, .5, .9, .5, .6, .7); yield return null; } }
            else { Catat("duduk di tab"); yield return DudukSebentar(); }
            yield return Tunggu(.1);
        }
    }
    /// Berjalan jinjit pelan-pelan dengan badan membungkuk.
    IEnumerator Mengendap(double tuju) {
        tuju = Jepit(tuju, Math.Max(Di.X0 + 12, 20), Math.Min(Di.X1 - 12, w.L - 20)); double lama = 0; while (Di != null && Math.Abs(tuju - X) > 4 && lama < 5) { lama += dt; Hadap = Math.Sign(tuju - X); double g = Math.Min(Math.Abs(tuju - X), 62 * (1 + .5 * Math.Sin(w.Waktu * 7)) * dt); X += g * Hadap; Langkahkan(g, false); double s = Math.Sin(w.Waktu * 7) * .1; mau = P(.5, -.45, mau[2], mau[3], mau[4], mau[5], 1.1 + s, 1.5, .8 - s, 1.7); yield return null; } laju = 14; mau = Diri;
    }

    // ---------- rumah balok ----------
    void GambarBawaan(DrawingContext d, Rangka r) { if (dibawa == 0) return; var p = r.Tangan[0][2] + (r.Tangan[1][2] - r.Tangan[0][2]) * .5; Rumah.Balok(d, new Rect(p.X - Rumah.U / 2, p.Y - Rumah.U + 4, Rumah.U, Rumah.U), dibawa, 0, 3, warnaAtap, 0); }
    /// Rumah sendiri dulu, lalu membantu yang terdekat. Null kalau semua sudah jadi atau tertutup jendela.
    Rumah Garapan() { return !w.AdaRumah || Di == null || Y < w.Lantai - 5 ? null : w.Rumahs.Where(r => !r.Selesai && !r.Tertutup).OrderBy(r => r.Pemilik == Nama ? 0 : 1).ThenBy(r => Math.Abs(r.Badan.X + r.Badan.Width / 2 - X)).FirstOrDefault(); }
    Rumah Incaran() { return !w.AdaRumah || Di == null || Y < w.Lantai - 5 ? null : w.Rumahs.Where(r => r.Dirayakan && r.Selesai && !r.Tertutup && r.Pemilik != Nama && w.Waktu > r.JedaCabut).OrderBy(r => Math.Abs(r.Badan.X - X)).FirstOrDefault(); }
    public IEnumerator Bangun() {
        var r = Garapan(); if (r == null) { Ucap(!w.AdaRumah ? "Rumahnya sedang dimatikan." : w.Rumahs.All(q => q.Selesai) ? "Semua rumahnya sudah jadi." : "Rumahnya sedang tertutup jendela."); yield return Lambai(); yield break; } warnaAtap = r.Atap; Catat(r.Dirayakan ? "perbaiki rumah" : "bangun rumah"); memimpin = true; // sedang bekerja: tidak diajak main dulu
        int n = Nama == Milik.Oren ? w.R.Next(14, 22) : w.R.Next(7, 13);
        for (int i = 0; i < n && Di != null && w.AdaRumah && !r.Tertutup; i++) {
            int s = r.Pesan(); if (s < 0) break; var p = r.Pusat(s); double jauh = Math.Abs(p.X - X); if (jauh > 140 || jauh < 26) { double x = p.X + (X < p.X ? -1 : 1) * w.Acak(48, 100); if (x < 30 || x > w.L - 30) x = p.X + (x < 30 ? 1 : -1) * 75; yield return Pergi(x, jauh > 260); } if (Di == null) break;
            Hadap = p.X >= X ? 1 : -1; laju = 26; dibawa = r.Jenis(s); mau = P(.6, -.2, .9, 1.4, .5, 1.3, .7, .3, .6, .35); yield return Tunggu(.11); if (Di == null) break; // memungut
            mau = P(-.22, -.15, .35, .3, -.35, .2, 2.75, .5, 2.6, .6); yield return Tunggu(.15); if (Di == null) break; laju = 46; mau = P(.28, -.1, .5, .35, -.45, .1, 1.85, .05, 1.7, .1); yield return Tunggu(.04); dibawa = '\0'; r.Lempar(s, new Point(X + Hadap * 24, Y - 74)); w.Catat("pasang balok"); yield return Tunggu(.07); laju = 18; mau = Diri; yield return Tunggu(.06);
        }
        dibawa = '\0'; laju = 14; mau = Diri; yield return Tunggu(.5); memimpin = false; if (Di != null && r.Selesai && !r.Dirayakan) { r.Dirayakan = true; Catat("rumah jadi"); Ucap(r.Pemilik == Nama ? "Rumahku jadi! Atapnya boleh dipanjat." : "Rumah " + r.Pemilik + " jadi!"); yield return Lompat(); }
    }
    /// Si usil mencabut satu balok dan lari. Nanti dipasang lagi.
    public IEnumerator CabutBalok() {
        var r = Incaran(); if (r == null) yield break; warnaAtap = r.Atap; int s = r.BisaCabut(); if (s < 0) yield break; var p = r.Pusat(s); yield return Pergi(p.X - Hadap * 20, true); if (Di == null || !w.AdaRumah || Math.Abs(p.X - X) > 60) yield break; laju = 34; mau = P(-.1, -.2, .3, .4, -.3, .3, 2.6, .2, 2.4, .3); yield return Tunggu(.22); if (Di == null || !w.AdaRumah) yield break;
        dibawa = r.Cabut(s); Catat("cabut balok"); Ucap(new[] { "Pinjam satu, ya!", "Balok ini longgar, kok.", "Hihi, bolong!" }[w.R.Next(3)]); var c = w.Tokohs.FirstOrDefault(t => t.Nama == r.Pemilik) ?? w.Claude; if (c != null && c != this) c.Ucap(c.Nama == r.Pemilik ? "Hei, itu rumahku!" : "Hei, kembalikan!"); yield return Pergi(X > w.L / 2 ? 60 : w.L - 60, true); dibawa = '\0'; if (Di != null) { w.Bendas.Add(new Asap(X + Hadap * 16, Y - 45)); yield return Santai(); }
    }
}
