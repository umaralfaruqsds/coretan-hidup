// Dunia Coretan Hidup: tokoh, gerak, dan benda gambar. Tidak tahu apa pun tentang Windows, jadi bisa diuji tanpa layar.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Media;

public class Plat { public bool Tab, Folder; public IntPtr Id; public double X0, X1, Y, Ox, Oy; }

public abstract class Benda {
    /// Salah berarti gambarnya sama dengan sebelumnya, jadi tidak perlu digambar ulang.
    public virtual bool Berubah { get { return true; } }
    public bool Mati;
    public abstract Rect Kotak();
    public abstract void Gambar(DrawingContext d);
    static readonly Dictionary<string, Brush> kuas = new Dictionary<string, Brush>(); static readonly Dictionary<string, Pen> penas = new Dictionary<string, Pen>();
    public static Brush Warna(string s) { Brush ada; if (kuas.TryGetValue(s, out ada)) return ada; var b = new SolidColorBrush((Color)ColorConverter.ConvertFromString(s)); b.Freeze(); kuas[s] = b; return b; }
    public static Pen Pena(string s, double t) { var kunci = s + t; Pen ada; if (penas.TryGetValue(kunci, out ada)) return ada; var p = new Pen(Warna(s), t) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round, LineJoin = PenLineJoin.Round }; p.Freeze(); penas[kunci] = p; return p; }
    public static readonly Pen Tepi = Pena("#20242b", 8.5), Sketsa = Pena("#5b626e", 2.6), SketsaTepi = Pena("#f4efe2", 5.6);
    public static readonly Pen Raba = Pena("#02000000", 20); // nyaris tak terlihat, supaya badan mudah dipegang mouse
    public static void Garis(DrawingContext d, Pen p, IList<Point> t) {
        if (t.Count < 2) return;
        var g = new StreamGeometry();
        using (var c = g.Open()) { c.BeginFigure(t[0], false, false); c.PolyLineTo(t.Skip(1).ToList(), true, true); }
        g.Freeze(); d.DrawGeometry(null, p, g);
    }
    /// Pensil dengan ujung di titik t, miring sebesar sudut derajat.
    public static void Pensil(DrawingContext d, Point t, double sudut) {
        d.PushTransform(new TranslateTransform(t.X, t.Y)); d.PushTransform(new RotateTransform(sudut));
        d.DrawLine(Pena("#20242b", 9), new Point(0, -9), new Point(0, -40));
        d.DrawLine(Pena("#f5b82e", 6), new Point(0, -11), new Point(0, -33));
        d.DrawLine(Pena("#e2552a", 6), new Point(0, -37), new Point(0, -40));
        d.DrawLine(Pena("#f3dcb4", 4), new Point(0, -8), new Point(0, -5));
        d.DrawLine(Pena("#20242b", 2.4), new Point(0, -4), new Point(0, 0));
        d.Pop(); d.Pop();
    }
}

/// Ciri satu tokoh, disimpan sebagai satu baris teks.
public class Ciri {
    public string Nama = "Coret", Warna = "#ff8a1f"; public int Sifat, Hias; public bool Mata = true, Cincin;
    public static readonly string[] Sifats = { "Penggambar", "Pelompat", "Usil", "Penyayang", "Jago bola", "Penolong" }, Hiass = { "Polos", "Syal", "Ikat kepala", "Jambul", "Percik", "Topi", "Tas" };
    public static readonly string[] Warnas = { "#ff8a1f", "#e23b34", "#35b44a", "#2f8fe8", "#f7cf2e", "#17a08a", "#8d6fe0", "#f06fae", "#7a4a2a", "#9aa3ad", "#f6f2e8", "#2a2f38" };
    static readonly string[] nama = { "Bimo", "Cici", "Dodo", "Eka", "Fafa", "Gogo", "Hani", "Iwan", "Jojo", "Kiki", "Lala", "Momo", "Nana", "Oki", "Pipit", "Riri", "Sasa", "Tito", "Uci", "Wawa", "Yoyo", "Zaza" };
    public Ciri() { }
    public Ciri(string n, string w, int s, int h) { Nama = n; Warna = w; Sifat = s; Hias = h; }
    public static Ciri[] Geng() { return new[] { Claude(), new Ciri("Saga", "#e0443e", 2, 6), new Ciri("Daun", "#3fa653", 1, 2), new Ciri("Nila", "#7d56d0", 3, 1), new Ciri("Kunyit", "#f2b91d", 4, 5) }; }
    public static Ciri Claude() { return new Ciri(Milik.Oren, "#f07a2e", 5, 4); }
    public static string NamaAcak(Random r) { return nama[r.Next(nama.Length)]; }
    public static Ciri Acak(Random r) { return new Ciri(NamaAcak(r), Warnas[r.Next(Warnas.Length)], r.Next(5), r.Next(4)) { Cincin = r.Next(4) == 0 }; }
    public Ciri Salin() { return (Ciri)MemberwiseClone(); }
    public string Tulis() { return string.Join("|", Nama, Warna, Sifat, Hias, Mata ? 1 : 0, Cincin ? 1 : 0); }
    public static Ciri Baca(string baris) {
        var p = (baris ?? "").Split('|'); int s, h; if (p.Length != 6 || !System.Text.RegularExpressions.Regex.IsMatch(p[1], "^#[0-9a-fA-F]{6}$") || !int.TryParse(p[2], out s) || !int.TryParse(p[3], out h) || s < 0 || s >= Sifats.Length || h < 0 || h >= Hiass.Length) return null;
        return new Ciri(Rapikan(p[0]), p[1], s, h) { Mata = p[4] == "1", Cincin = p[5] == "1" };
    }
    public static string Rapikan(string n) { n = new string((n ?? "").Where(c => c != '|' && !char.IsControl(c)).ToArray()).Trim(); return n.Length == 0 ? "Coret" : n.Length > 14 ? n.Substring(0, 14) : n; }
}

public partial class Dunia {
    public const int Paling = 40; public Tokoh Tamu; public double TamuSejak;
    public double L, T, Lantai;
    public List<Plat> Plats = new List<Plat>();
    public Point Kursor; public Vector KursorV; public double KursorDiam, Menganggur, Waktu;
    public List<Tokoh> Tokohs = new List<Tokoh>();
    public List<Benda> Bendas = new List<Benda>();
    public Random R = new Random();
    public Tokoh Siapa; public Dictionary<string, int> Hitung = new Dictionary<string, int>();
    public void Catat(string s) { int n; Hitung.TryGetValue(s, out n); Hitung[s] = n + 1; }
    public double Acak(double a, double b) { return a + R.NextDouble() * (b - a); }
    public Bola Bola { get { return Bendas.OfType<Bola>().FirstOrDefault(); } }
    public Tangga Tangga { get { return Bendas.OfType<Tangga>().FirstOrDefault(); } }

    public Dunia(double l, double t, double lantai) {
        L = l; T = t; Lantai = lantai; Kursor = new Point(l / 2, t / 2);
    }
    public void Isi(IList<Ciri> semua) { for (int i = 0; i < semua.Count && i < Paling; i++) Tokohs.Add(new Tokoh(this, semua[i], L * (i + 1.0) / (Math.Min(semua.Count, Paling) + 1), 0.3 + i * Math.Min(0.9, 6.0 / semua.Count))); }
    /// Yang tinggal hanya tokoh oren, Saga, Daun, Nila, dan Kunyit, masing-masing satu. Yang hilang dipanggil lagi.
    public int SisakanGeng() {
        int hapus = 0; foreach (var c in Ciri.Geng()) { var ada = Seluruh.Where(t => t.Nama == c.Nama && !t.Dihapus).OrderBy(t => t.C.Warna == c.Warna ? 0 : 1).ToList(); if (ada.Count == 0) Tambah(c, Acak(80, L - 80)); foreach (var t in ada.Skip(1)) { t.Dihapus = true; hapus++; } }
        foreach (var t in Seluruh.Where(t => !t.Dihapus && !Ciri.Geng().Any(c => c.Nama == t.Nama)).ToList()) { t.Dihapus = true; hapus++; } return hapus;
    }
    /// Tokoh baru digambar di lantai, lalu disambut yang lain. Null kalau sudah penuh.
    public Tokoh Tambah(Ciri c, double x) { if (Seluruh.Count() >= Paling) return null; var t = new Tokoh(this, c, Math.Max(40, Math.Min(L - 40, x)), 0.05); Tokohs.Add(t); Tamu = t; TamuSejak = Waktu; return t; }

    public void PasangPlat(List<Plat> baru) {
        if (AdaRumah) foreach (var r in Rumahs) baru.AddRange(r.Pijakan());
        baru.Add(new Plat { Id = IntPtr.Zero, X0 = 0, X1 = L, Y = Lantai });
        foreach (var a in Tokohs) if (a.Di != null) a.Ikut(baru);
        Plats = baru;
    }

    public void Langkah(double dt) {
        Waktu += dt;
        KursorDiam = KursorV.Length > 25 ? 0 : KursorDiam + dt;
        foreach (var a in Tokohs.ToList()) a.Langkah(dt);
        foreach (var b in Bendas.ToList()) { if (b is Bola) ((Bola)b).Langkah(this, dt); if (b is Tangga) ((Tangga)b).Langkah(dt); if (b is Balon) ((Balon)b).Langkah(dt); if (b is Peluru) ((Peluru)b).Langkah(this, dt); if (b is Cipratan) ((Cipratan)b).Langkah(dt); if (b is Barang) ((Barang)b).Langkah(this, dt); if (b is Rumah) ((Rumah)b).Langkah(dt); if (b is Asap) ((Asap)b).Langkah(dt); if (b is PintuDesktop) ((PintuDesktop)b).Langkah(dt); if (b is FolderPortal) ((FolderPortal)b).Langkah(dt); if (b is Sinar) ((Sinar)b).Langkah(dt); if (b is IDetik) ((IDetik)b).Detik(dt); }
        UrusCuri(dt); UlangiPerintah(); UrusWaktu();
        Bendas.RemoveAll(b => b.Mati); Tokohs.RemoveAll(a => a.Mati);
    }

    /// Pijakan yang dilewati saat jatuh dari y0 ke y1.
    public Plat Injak(double x, double y0, double y1) {
        return Plats.Where(p => x >= p.X0 && x <= p.X1 && p.Y >= y0 - 0.5 && p.Y <= y1).OrderBy(p => p.Y).FirstOrDefault();
    }
}

/// Balon kata yang mengikuti kepala tokohnya.
public class Balon : Benda {
    public bool Pikiran; public readonly Tokoh Siapa; readonly string teks; double umur; readonly double lama; readonly Dunia w; FormattedText t;
    public Balon(Dunia d, Tokoh s, string kata) { w = d; Siapa = s; teks = Kata.T(kata); lama = 2.6 + teks.Length * .06; }
    public void Langkah(double dt) { umur += dt; if (umur > lama || Siapa.Mati || Siapa.Dihapus) Mati = true; }
    double Kiri { get { return Math.Max(4, Math.Min(w.L - 244, Siapa.X - 120)); } }
    public override Rect Kotak() { return new Rect(Kiri, Math.Max(2, Siapa.Y - 212), 240, 124); }
    public override void Gambar(DrawingContext d) {
        if (t == null) { t = Tokoh.Teks(teks, 14.5); t.SetForegroundBrush(Warna("#20242b")); t.MaxTextWidth = 206; t.MaxLineCount = 4; t.Trimming = TextTrimming.CharacterEllipsis; }
        var k = Kotak(); double q = Math.Min(1, umur * 7), l = t.WidthIncludingTrailingWhitespace + 24, tg = t.Height + 14, bawah = k.Bottom - 12, x = Math.Max(k.X + 2 + l / 2, Math.Min(k.Right - 2 - l / 2, Siapa.X)), ekor = Math.Max(x - l / 2 + 16, Math.Min(x + l / 2 - 16, Siapa.X));
        d.PushOpacity(Math.Min(q, Math.Max(0, (lama - umur) * 4))); d.PushTransform(new ScaleTransform(.7 + .3 * q, .7 + .3 * q, ekor, bawah + 10));
        var kotak = new RectangleGeometry(new Rect(x - l / 2, bawah - tg, l, tg), 10, 10); var e = new StreamGeometry(); using (var g = e.Open()) { g.BeginFigure(new Point(ekor - 7, bawah - 2), true, true); g.LineTo(new Point(ekor, bawah + 9), true, true); g.LineTo(new Point(ekor + 7, bawah - 2), true, true); }
        if (Pikiran) { var pn = Pena("#20242b", 2.2); d.DrawRoundedRectangle(Warna("#fff8e8"), pn, new Rect(x - l / 2, bawah - tg - 2, l, tg), 18, 18); d.DrawEllipse(Warna("#fff8e8"), pn, new Point(ekor - 3, bawah + 3), 4.5, 3.5); d.DrawEllipse(Warna("#fff8e8"), pn, new Point(ekor + 1, bawah + 10), 2.4, 2); }
        else d.DrawGeometry(Warna("#fff8e8"), Pena("#20242b", 2.4), Geometry.Combine(kotak, e, GeometryCombineMode.Union, null)); d.DrawText(t, new Point(x - l / 2 + 12, bawah - tg + 7)); d.Pop(); d.Pop();
    }
}

public class Bola : Benda {
    public double X, Y, Vx, Vy, Sudut, Umur; const double J = 13;
    public Bola(double x, double y) { X = x; Y = y; }
    public void Tendang(double vx, double vy) { Vx = vx; Vy = vy; }
    public void Langkah(Dunia w, double dt) {
        Umur += dt; if (Umur > 75) Mati = true;
        double y0 = Y; Vy += 1300 * dt; X += Vx * dt; Y += Vy * dt; Sudut += Vx * dt / J * 57;
        if (X < J) { X = J; Vx = Math.Abs(Vx) * 0.8; } if (X > w.L - J) { X = w.L - J; Vx = -Math.Abs(Vx) * 0.8; }
        var p = Vy > 0 ? w.Injak(X, y0, Y) : null;
        if (p != null) { Y = p.Y; Vy = Vy > 90 ? -Vy * 0.62 : 0; Vx *= Vy == 0 ? Math.Exp(-0.9 * dt) : 0.9; }
        if (Y > w.T + 200) Mati = true;
    }
    public override Rect Kotak() { return new Rect(X - 20, Y - 33, 40, 40); }
    public override void Gambar(DrawingContext d) {
        double o = Umur < 0.4 ? Umur / 0.4 : Umur > 74 ? Math.Max(0, 75 - Umur) : 1;
        d.PushOpacity(o); d.PushTransform(new RotateTransform(Sudut, X, Y - J));
        d.DrawEllipse(Warna("#fff8e8"), Pena("#20242b", 2.6), new Point(X, Y - J), J - 1.3, J - 1.3);
        d.DrawLine(Pena("#e2552a", 4), new Point(X - 8, Y - J), new Point(X + 8, Y - J));
        d.DrawLine(Pena("#2f5d8c", 4), new Point(X, Y - J - 8), new Point(X, Y - J + 8));
        d.Pop(); d.Pop();
    }
}

public class Tangga : Benda {
    public double X, Atas, Bawah, Umur; public const double Jadi = 2.2; readonly double miring;
    public Tangga(double x, double atas, double bawah) { X = x; Atas = atas; Bawah = bawah; miring = 2; }
    public bool Siap { get { return Umur > Jadi && Umur < 32; } }
    public void Langkah(double dt) { Umur += dt; if (Umur > 35) Mati = true; }
    public override Rect Kotak() { return new Rect(X - 40, Atas - 62, 90, Bawah - Atas + 70); }
    List<Point[]> Goresan() {
        var g = new List<Point[]>();
        g.Add(new[] { new Point(X - 13 - miring, Bawah), new Point(X - 13, Atas - 12) });
        g.Add(new[] { new Point(X + 13, Atas - 12), new Point(X + 13 + miring, Bawah) });
        for (double y = Bawah - 14; y > Atas - 4; y -= 17) g.Add(new[] { new Point(X - 14, y + 1), new Point(X + 14, y - 1) });
        return g;
    }
    public override void Gambar(DrawingContext d) {
        if (Umur > 33) d.PushOpacity(Math.Max(0, (35 - Umur) / 2)); else d.PushOpacity(1);
        var g = Goresan(); double sisa = g.Sum(s => (s[1] - s[0]).Length) * Math.Min(1, Umur / Jadi); Point ujung = g[0][0];
        var garis = new List<Point[]>();
        foreach (var s in g) { double n = (s[1] - s[0]).Length; if (sisa <= 0) break; ujung = s[0] + (s[1] - s[0]) * Math.Min(1, sisa / n); garis.Add(new[] { s[0], ujung }); sisa -= n; }
        foreach (var s in garis) d.DrawLine(SketsaTepi, s[0], s[1]);
        foreach (var s in garis) d.DrawLine(Sketsa, s[0], s[1]);
        d.Pop();
        if (Umur < Jadi) Pensil(d, ujung, 28);
    }
}

public partial class Tokoh : Benda {
    // sudut tubuh: condong, kepala, lalu paha+lutut (2 kaki) dan lengan+siku (2 tangan); nol = lurus ke bawah, positif = ke depan
    static double[] P(params double[] v) { return v; }
    static readonly double[] Diri = P(.02, 0, .13, .06, -.13, .06, .16, .25, -.14, .25);
    static readonly double[] Jongkok = P(.55, -.2, 1.15, 1.9, .9, 1.9, -.6, .3, -.8, .3);
    static readonly double[] Loncat = P(.1, .1, .45, .9, -.35, .5, 2.7, .1, 2.4, .2);
    static readonly double[] Duduk = P(-.12, .1, 1.62, .15, 1.45, .3, -.5, .1, -.35, .1);
    static readonly double[] Baring = P(0, 0, .1, .15, -.05, .1, .4, .3, -.4, .2);
    static readonly double[] Tangkis = P(-.12, .1, .3, .3, -.4, .2, .9, 1.9, .7, 1.9);
    static readonly double[] Kena = P(-.55, -.5, .3, .1, -.3, .3, .9, .2, -.9, .2);
    static readonly double[] Siaga = P(.15, 0, .4, .5, -.35, .35, .6, 1.8, .2, 2.0);
    const double Dada = 27, Kepala = 10.5, Paha = 15, Betis = 15, Lengan = 14.5, Tinggi = 29, G = 1500;

    public readonly Ciri C; public bool Sorot, Dihapus; Tokoh rekan; bool memimpin, rebah, ditolong; readonly Brush mataKuas;
    public string Nama { get { return C.Nama; } } public double X, Y, Vx, Vy, Hadap = 1, Putar, Muncul; public Plat Di;
    Dunia w; readonly Brush isi; readonly Pen pena; double tunda;
    double[] mau = Diri, kini = (double[])Diri.Clone(); double laju = 16, fase, putarMau, dt, kedip, tidur;
    readonly Stack<IEnumerator> naskah = new Stack<IEnumerator>(); bool urusUdara, panjat, wayang; Vector lihat;
    public bool Dipegang, Gelantung; double ayun, ayunV; Vector kursorLama; readonly Point[] kain, kainLama;
    readonly List<double[]> efek = new List<double[]>(); // jenis (0 kilat, 1 z), x, y, umur
    public bool Tertidur { get { return tidur > 0; } }
    bool Sibuk { get { return w.Pencuri == this || wayang || memimpin || rebah || pesan != null || Dihapus || Mati || Dipegang || Gelantung || panjat || Di == null || Muncul < 1; } }

    public Tokoh(Dunia d, Ciri c, double x, double nanti) {
        w = d; C = c; isi = Warna(c.Warna); pena = Pena(c.Warna, 5); var cw = (Color)ColorConverter.ConvertFromString(c.Warna); mataKuas = Warna(cw.R * .3 + cw.G * .59 + cw.B * .11 < 75 ? "#fff8e8" : "#20242b"); X = x; Y = d.Lantai; tunda = nanti; kedip = d.Acak(1, 4);
        kain = new Point[c.Hias == 1 || c.Hias == 2 ? 6 : 0]; kainLama = new Point[kain.Length];
        for (int i = 0; i < kain.Length; i++) kain[i] = kainLama[i] = new Point(x, Y - 66 + i * 4);
        AwaliRasa(); Mulai(Hidup());
    }
    void Mulai(IEnumerator s) { dibawa = '\0'; tenggelam = naikan = bibir = 0; if (menjalankan) Lanjutkan(); menjalankan = false; naskah.Clear(); naskah.Push(s); urusUdara = panjat = wayang = Gelantung = memimpin = rebah = ditolong = false; tembus = 0; ambangKini = null; DiRumah = LewatPintu = -1; dalam = 0; TidurDalam = MauKeluar = false; Berhenti(); pandang = null; var r = rekan; rekan = null; if (r != null && r.rekan == this) { r.rekan = null; r.wayang = false; } putarMau = Putar = 0; tidur = 0; }

    void Catat(string s) { w.Siapa = this; w.Catat(s); Sedang = s; Tersentuh(s); if (Nama == Milik.Oren) w.Alami(s); if (C.Sifat == 5 && (!w.Mandiri || Nama != Milik.Oren || s == "dipegang" || s == "terpental")) Celoteh(s); } // kalau berpikir sendiri, kata-katanya juga miliknya sendiri
    bool Gambaris { get { return C.Sifat == 0 || C.Sifat == 5; } }
    double diamKata = 3;
    /// Kalimat siap pakai menurut kejadian. Tidak ada kecerdasan di sini, hanya pilihan acak.
    void Celoteh(string s) {
        if (diamKata > 0) return; string[] k = null; int jam = DateTime.Now.Hour;
        if (s == "gambar tangga") k = new[] { "Sebentar, aku gambar tangga dulu.", "Tangga buat kalian semua!" }; else if (s == "gambar bola") k = new[] { "Siapa mau main bola?", "Bola baru, masih hangat dari pensil." };
        else if (s == "menolong") k = new[] { "Ayo, berdiri lagi.", "Kamu nggak apa-apa?", "Pegang tanganku." }; else if (s == "dipegang") k = new[] { "Eh, tinggi juga ya!", "Pelan-pelan, pensilku jatuh nanti." };
        else if (s == "terpental") k = new[] { "Aduh! Oke, kamu menang.", "Aku nggak siap tadi!" }; else if (s == "khawatir") k = new[] { "Turunkan dia pelan-pelan, ya!", "Bertahanlah!" }; else if (s == "gelantungan") k = new[] { "Kursormu kuat juga." };
        else if (s == "sambut" && w.Tamu != null) k = new[] { "Halo, " + w.Tamu.Nama + "!", "Selamat datang, " + w.Tamu.Nama + "!" }; else if (s == "duduk berdua") k = new[] { "Istirahat sebentar enak juga." }; else if (s == "tos") k = new[] { "Kerja bagus!" };
        else if (s == "lambai") k = jam >= 21 || jam < 4 ? new[] { "Sudah malam. Jangan lupa tidur, ya." } : new[] { "Halo! Aku " + Nama + ".", "Mau bikin apa hari ini?", "Jangan lupa minum air." };
        if (k != null) { Ucap(k[w.R.Next(k.Length)]); diamKata = 14; }
    }
    public void Ucap(string s) { if (Muncul < 1 || Dihapus || string.IsNullOrWhiteSpace(s)) return; foreach (var b in w.Bendas.OfType<Balon>().Where(b => b.Siapa == this)) b.Mati = true; w.Bendas.Add(new Balon(w, this, s)); }
    /// Kalimat dari luar: berhenti sebentar, lambaikan tangan, lalu bicara.
    public void Sampaikan(string s) { if (!Sibuk) Mulai(Lambai()); diamKata = 14; Ucap(s); }

    // ---------- langkah ----------
    public void Langkah(double langkah) {
        dt = langkah; if (w.Waktu < tungguSampai && !Dipegang && !Dihapus) return; // menunya sedang dibuka: diam dulu supaya mudah dipilih
        if (beku > 0 && !Dipegang) { beku -= dt; return; } // jeda sekejap saat pukulan kena
        if (Dihapus) { Dipegang = false; Muncul -= dt / .8; if (Muncul <= 0) { Muncul = 0; Mati = true; } return; }
        if (Muncul < 1) { tunda -= dt; if (tunda < 0) Muncul = Math.Min(1, Muncul + dt / 1.7); Di = w.Plats.FirstOrDefault(p => p.Id == IntPtr.Zero); if (Muncul >= 1) { mau = Loncat; Vy = -330; Di = null; Mulai(Jatuh()); } return; }
        Tubuh(); if (DiRumah >= 0) { diamKata -= dt; Jalankan(); return; } // di dalam rumah: gerakannya ada di sana, bukan di desktop
        diamKata -= dt; UrusSenjata();
        if (Dipegang || Gelantung) Ayun();
        if (!Dipegang) {
            if (Di == null && !urusUdara && !panjat && !Gelantung) Mulai(Jatuh());
            Jalankan();
            if (!Gelantung && !panjat) Fisika();
        }
        Putar += (putarMau - Putar) * (1 - Math.Exp(-14 * dt));
        kedip -= dt; if (kedip < -0.13) kedip = w.Acak(1.5, 5);
        for (int i = efek.Count - 1; i >= 0; i--) { efek[i][3] += dt; if (efek[i][3] > (efek[i][0] == 0 ? 0.22 : efek[i][0] == 3 ? 0.42 : 1.8)) efek.RemoveAt(i); }
        if (tidur > 0) { tidur += dt; if (tidur > 1.7) { tidur = 0.01; efek.Add(new double[] { 1, 8 * Hadap, -50, 0 }); } }
        var arah = (pandang ?? (w.Pencuri != null && w.Pencuri != this ? new Point(w.Pencuri.X, w.Pencuri.Y - 60) : w.Kursor)) - new Point(X, Y - 66); lihat = arah.Length < 420 || pandang != null ? arah / Math.Max(1, arah.Length) : new Vector(Hadap * 0.7, 0);
        Gerakkan(); Kain(); Jejak();
    }
    void Jalankan() {
        for (int i = 0; i < 20 && naskah.Count > 0; i++) {
            var s = naskah.Peek();
            if (s.MoveNext()) { if (s.Current is IEnumerator) { naskah.Push((IEnumerator)s.Current); continue; } return; }
            if (naskah.Count > 0 && naskah.Peek() == s) naskah.Pop();
        }
        if (naskah.Count == 0) naskah.Push(Hidup());
    }
    void Fisika() {
        if (Di != null) {
            X += Vx * dt; Vx *= Math.Exp(-7 * dt); Tepi_();
            if (X < Di.X0 - 3 || X > Di.X1 + 3) { Di = null; Vy = 0; }
            return;
        }
        double y0 = Y; Vy += G * dt; X += Vx * dt; Y += Vy * dt; Tepi_();
        var p = Vy > 0 ? w.Injak(X, y0, Y) : null;
        if (p != null) { Di = p; Y = p.Y; Mendarat(Vy); Vy = 0; Vx *= 0.25; }
        else if (Y > w.T + 150) { Y = -20; X = w.Acak(60, w.L - 60); Vy = 0; }
    }
    void Tepi_() { if (Terpenjara && !Kurungan.Longgar) { double kx = Math.Max(Kurungan.X - 30, Math.Min(Kurungan.X + 30, X)); if (kx != X) { X = kx; Vx = 0; } } if (X < 16) { X = 16; Vx = Math.Abs(Vx) * 0.5; } if (X > w.L - 16) { X = w.L - 16; Vx = -Math.Abs(Vx) * 0.5; } }
    /// Jendela tempat berdiri bisa bergeser atau hilang.
    public void Ikut(List<Plat> baru) {
        var sama = baru.Where(p => p.Id == Di.Id).ToList();
        if (sama.Count > 0) { double dx = sama[0].Ox - Di.Ox, dy = sama[0].Oy - Di.Oy; if (Math.Abs(dx) < 160 && Math.Abs(dy) < 120) {
            var q = sama.FirstOrDefault(p => X + dx >= p.X0 - 3 && X + dx <= p.X1 + 3); if (q != null) { X += dx; GeserKaki(dx); Y = q.Y; Di = q; return; } } }
        if (!panjat) { Di = null; Vy = 0; }
    }

    // ---------- kursor ----------
    double tungguSampai = -1; /// Diam di tempat paling lama sekian detik; 0 berarti boleh bergerak lagi.
    public void Tunggui(double detik) { tungguSampai = detik > 0 ? w.Waktu + detik : -1; }
    public void Pegang() { if (Muncul < 1) return; if (Terpenjara) { Kurungan = null; caraKini = null; Catat("dibebaskan"); } if (w.Pencuri == this) w.Kembalikan("Iya, iya! Ini kursormu."); Mulai(Hidup()); Dipegang = true; Di = null; ayun = ayunV = 0; kursorLama = w.KursorV; Catat("dipegang"); }
    public void Lepas() { if (!Dipegang) return; Dipegang = false; Lempar(); }
    void Lempar() { Vx = Math.Max(-1100, Math.Min(1100, w.KursorV.X * 0.7 + ayunV * 40)); Vy = Math.Max(-1000, Math.Min(500, w.KursorV.Y * 0.7)); Di = null; Mulai(Math.Abs(Vx) > 420 ? Terpental() : Jatuh()); }
    void Ayun() {
        double L = 80; var a = (w.KursorV - kursorLama) / Math.Max(dt, 0.004); kursorLama = w.KursorV;
        ayunV += (-G / L * 0.55 * Math.Sin(ayun) - Math.Max(-9000, Math.Min(9000, a.X)) / L * 0.45 * Math.Cos(ayun) - 2.2 * ayunV) * dt; ayunV = Math.Max(-14, Math.Min(14, ayunV)); ayun += ayunV * dt;
        if (Math.Abs(ayun) > 1.5) { ayun = Math.Sign(ayun) * 1.5; ayunV *= -0.3; }
        X = w.Kursor.X - Math.Sin(ayun) * L; Y = w.Kursor.Y + Math.Cos(ayun) * L; laju = 14;
        double s = Math.Sin(w.Waktu * (Dipegang ? 13 : 4)) * (Dipegang ? .5 : .18);
        mau = Dipegang ? P(0, 0, .4 + s, .5, -.3 - s, .4, .9 - s, .5, -.9 - s, .4) : P(0, .2, .15 + s, .3, -.1 + s, .4, 2.6, .95, 3.68, -.95);
    }

    // ---------- naskah ----------
    IEnumerator Tunggu(double t) { while (t > 0) { t -= dt; yield return null; } }
    IEnumerator Hidup() {
        yield return null;
        while (true) {
            if (Di == null) yield break; memimpin = false; rekan = null; if (Terpenjara) { yield return DiPenjara(); yield return null; continue; }
            if (w.Pencuri == this) { yield return Kabur(); yield return Tunggu(.05); continue; }
            if (w.Disuruh == this) { if (w.Waktu > w.BatasSuruh || !w.BolehCuri || w.Pencuri != null) { w.Disuruh = null; if (w.Pencuri == null) Ucap("Kursormu gesit banget!"); } else { yield return Curi(); yield return Tunggu(.2); continue; } }
            if (MauPindah()) { yield return Nyusup(sasaran > w.Ke); yield return null; continue; }
            if (pesan != null) { // disuruh lewat menu: diingat sampai sempat dikerjakan
                bool siap = pesan == "folder" ? FolderTerjangkau() != null : Y > w.Lantai - 5;
                if (!siap && Y < w.Lantai - 5 && cobaPesan++ < 5) { yield return Jalankan(new Langkah { Apa = "turun" }); if (Di != null && Y < w.Lantai - 5) { Y += 4; Di = null; } yield return null; continue; }
                if (!siap && w.Tangga != null && cobaPesan++ < 25) { yield return Tunggu(1); continue; }
                var suruhan = pesan; pesan = null; yield return suruhan == "folder" ? SembunyiFolder() : suruhan == "balok" ? IkutMain() : suruhan == "pulang" ? MasukKe(w.Rumahs[tujuan], false, 90) : Bangun(); yield return Tunggu(.05); continue;
            }
            if (w.Bacaan != null && !w.Bacaan.Selesai && sudahBaca != w.Bacaan) { yield return Membaca(w.Bacaan); yield return Tunggu(.05); continue; }
            if (PerluTidur && w.Pencuri == null) { yield return TidurMalam(); yield return null; continue; }
            if (w.Pencuri == null && (paksa >= 0 || w.Waktu > jedaUrus) && Perlu(.75) >= 0) { var singgah = RumahSinggah(); if (singgah != null) { yield return Mengurus(singgah); yield return null; continue; } }
            if (w.Menganggur > 90 && w.Waktu > 90) { yield return Tidur(); continue; }
            if (rencana.Count > 0) { menjalankan = true; langkahKini = rencana.Dequeue(); yield return Jalankan(langkahKini); menjalankan = false; laju = 16; yield return Tunggu(.1); continue; }
            var pilih = new List<KeyValuePair<double, Func<IEnumerator>>>(); Action<double, Func<IEnumerator>> tambah = (b, f) => pilih.Add(new KeyValuePair<double, Func<IEnumerator>>(b, f));
            var bola = w.Bola; var tangga = w.Tangga; var dekat = w.Tokohs.Where(t => t != this && !t.Sibuk && !t.AdaRencana && t.Di.Id == Di.Id && t.X >= Di.X0 && t.X <= Di.X1 && Math.Abs(t.X - X) < 520).ToList(); var lawan = dekat.Count > 0 ? dekat[w.R.Next(dekat.Count)] : null;
            bool ribut = !w.Tenang; tambah(ribut ? 1.2 : 4, Santai); tambah(2, Jalan); tambah(.5, Lambai); if (!ribut) tambah(1.2, DudukSebentar);
            tambah((C.Sifat == 1 ? 5 : 1.6) * (ribut ? 1 : .22), Lompat);
            if (ribut && C.Sifat == 2 && w.Waktu > w.JedaTab && TabTerjangkau() != null) tambah(9, JahilTab);
            if (Garapan() != null) tambah(Nama == Milik.Oren ? 45 : C.Sifat == 2 ? 11 : 24, Bangun); if (ribut && C.Sifat == 2 && Incaran() != null) tambah(4, CabutBalok);
            if (w.Waktu > w.JedaSembunyi && FolderTerjangkau() != null) tambah(ribut ? 14 : 3, SembunyiFolder);
            var mampir = Mampiran(); if (mampir != null) tambah(6, () => MasukKe(mampir, false, w.Acak(35, 75)));
            double suka = SukaNyusup(); if (suka > 0) tambah(suka, NyusupSendiri);
            if (ribut && KursorDekat()) tambah(C.Sifat == 2 ? 9 : 1.5, Kejar);
            if (lawan != null && !ribut) { double s = C.Sifat == 3 ? 1.6 : 1; tambah(5, () => Ngobrol(lawan)); tambah(1 * s, () => Berdua(lawan, 0)); tambah(.5 * s, () => Berdua(lawan, 1)); tambah(2 * s, () => Berdua(lawan, 2)); }
            if (lawan != null && ribut) { tambah(C.Sifat == 2 ? 1.2 : .3, () => Tarung(lawan, 0)); tambah((C.Sifat == 2 ? 1.6 : .45) + (Bawaan != null ? 5 : 0), () => Tarung(lawan, w.R.Next(1, 3))); tambah(C.Sifat == 2 ? .6 : .25, () => Memanah(lawan)); tambah(C.Sifat == 2 ? .3 : .08, () => LemparBom(lawan)); double s = C.Sifat == 3 ? 2.2 : 1; tambah(1.6 * s, () => Berdua(lawan, 0)); tambah(.9 * s, () => Berdua(lawan, 1)); tambah(.9 * s, () => Berdua(lawan, 2)); }
            if (ribut && w.BolehCuri && C.Sifat == 2 && w.KursorAda && w.Pencuri == null && w.Waktu > w.JedaCuri && w.KursorDiam > .3) tambah(7, Curi);
            if (w.Pencuri != null) tambah(16, KejarMaling);
            var barang = Bawaan == null ? w.Bendas.OfType<Barang>().FirstOrDefault(b => b.Pemegang == null && !b.Diseret && Math.Abs(b.Y - Y) < 5 && b.X > Di.X0 && b.X < Di.X1) : null; if (barang != null) tambah(9, () => Ambil(barang));
            var susah = w.Tokohs.FirstOrDefault(t => t != this && t.Dipegang && Math.Abs(t.X - X) < 420); if (susah != null) tambah(12, () => Khawatir(susah));
            var jatuh = w.Tokohs.FirstOrDefault(t => t != this && t.rebah && !t.ditolong && t.Di != null && t.Di.Id == Di.Id && t.X >= Di.X0 && t.X <= Di.X1 && Math.Abs(t.X - X) < 420); if (jatuh != null) tambah(C.Sifat == 3 || C.Sifat == 5 ? 25 : 9, () => Tolong(jatuh));
            if (w.Tamu != null && w.Tamu != this && !w.Tamu.Mati && w.Waktu - w.TamuSejak < 9 && w.Tamu.Di != null && w.Tamu.Di.Id == Di.Id) tambah(25, () => Sambut(w.Tamu));
            if (dekat.Count == 0 && w.Tokohs.Count > 1) { var kawan = w.Tokohs[w.R.Next(w.Tokohs.Count)]; if (kawan != this && kawan.Di != null && kawan.Di.Id != Di.Id && kawan.Y > Y) tambah(1.5, () => Susul(kawan)); }
            if (bola != null && bola.Umur > .5 && Math.Abs(bola.Y - Y) < 40 && bola.X > Di.X0 && bola.X < Di.X1) tambah((C.Sifat == 4 ? 10 : 3) * (ribut ? 1 : .4), Sepak);
            if (tangga != null && tangga.Siap && tangga.Umur < 24 && Math.Abs(tangga.Bawah - Y) < 3 && tangga.X > Di.X0 && tangga.X < Di.X1) tambah(8, () => Naik(tangga));
            if (Gambaris || w.Tokohs.All(t => !t.Gambaris)) { if (bola == null) tambah(1.6, GambarBola); if (tangga == null) tambah(ribut ? 3.5 : 1.4, GambarTangga); } else if (C.Sifat == 4 && bola == null) tambah(1.2, GambarBola);
            double n = w.R.NextDouble() * pilih.Sum(p => p.Key); Func<IEnumerator> f2 = pilih[0].Value;
            foreach (var p in pilih) { n -= p.Key; if (n <= 0) { f2 = p.Value; break; } }
            yield return f2(); laju = 16;
        }
    }
    IEnumerator Jalan() { Catat("jalan"); yield return Pergi(X + w.Acak(120, 420) * (w.R.Next(2) * 2 - 1), w.R.Next(3) == 0); }
    /// Berjalan atau berlari di pijakan sekarang.
    IEnumerator Pergi(double tuju, bool lari) {
        if (Di == null) yield break;
        double kec = w.Tenang ? lari ? 135 : 74 : lari ? 270 : 95, v = 0, lama = 0; tuju = Math.Max(Math.Max(Di.X0 + 10, 20), Math.Min(Math.Min(Di.X1 - 10, w.L - 20), tuju));
        while (Di != null && Math.Abs(tuju - X) > 5 && lama < (w.Tenang ? 18 : 9)) {
            lama += dt; Hadap = Math.Sign(tuju - X); v = Math.Min(Math.Min(kec, v + kec * 5 * dt), Math.Max(w.Tenang ? 32 : 45, Math.Abs(tuju - X) * (w.Tenang ? 3 : 6)));
            double gerak = Math.Min(v * dt, Math.Abs(tuju - X)); X += gerak * Hadap; Langkahkan(gerak, v > 170); yield return null;
        }
        laju = 16; mau = Diri;
    }
    public IEnumerator Lambai() { Catat("lambai"); double t = 1.6; laju = 20; while (t > 0) { t -= dt; double s = Math.Sin(w.Waktu * 13); berat = 2.5; mau = P(-.05 + .02 * s, .1 + .04 * s, .13, .06, -.13, .1, 2.55 + .12 * s, .4 + .55 * s, -.2, .35); yield return null; } }
    IEnumerator Tidur() {
        Catat("tidur"); mau = Duduk; yield return Tunggu(1); tidur = 1; mau = P(.25, .7, 1.62, .15, 1.45, .3, .5, .3, .35, .3);
        while (w.Menganggur > 5 && Di != null) yield return null;
        tidur = 0; mau = Loncat; yield return Tunggu(.35); mau = Diri; yield return Tunggu(.3);
    }
    IEnumerator Jatuh() {
        urusUdara = true; laju = 14; double lama = 0;
        while (Di == null) { lama += dt; double s = Math.Sin(w.Waktu * 17) * Math.Min(1, lama * 3); mau = P(-.05, .1, .5 + .4 * s, .7, -.4 + .4 * s, .6, 2.3 + .6 * s, .3, 2.3 - .6 * s, .3); yield return null; }
        yield return Daratkan();
    }
    public IEnumerator Lompat() {
        // pijakan lain yang terjangkau: naik sampai 175, turun bebas
        var tujuan = w.Plats.Where(p => p != Di && p.X1 - p.X0 > 50 && Y - p.Y < 175 && Y - p.Y > -900 && p.X0 < X + 420 && p.X1 > X - 420).ToList();
        if (tujuan.Count == 0) { Catat("lompat di tempat"); yield return Melompat(Math.Max(Di.X0 + 10, Math.Min(Di.X1 - 10, X + 110 * Hadap)), Y, C.Sifat == 1); yield break; }
        var q = tujuan[w.R.Next(tujuan.Count)]; double x = Math.Max(q.X0 + 22, Math.Min(q.X1 - 22, X + w.Acak(-90, 90)));
        if (Math.Abs(x - X) > 170) yield return Pergi(x - Math.Sign(x - X) * 150, true);
        if (Di == null) yield break;
        Catat(q.Y < Y ? "lompat ke jendela" : "lompat turun"); yield return Melompat(x, q.Y, Math.Abs(q.Y - Y) > 90 || C.Sifat == 1);
    }
    bool KursorDekat() { double naik = Y - w.Kursor.Y; return Di != null && w.KursorAda && w.Pencuri == null && w.KursorDiam > .4 && naik > 55 && naik < 250 && w.Kursor.X > Di.X0 - 60 && w.Kursor.X < Di.X1 + 60 && Math.Abs(w.Kursor.X - X) < 700 && w.Tokohs.All(t => !t.Gelantung && !t.Dipegang); }
    IEnumerator Kejar() {
        Catat("kejar kursor"); yield return Pergi(w.Kursor.X, true); if (Di == null || !KursorDekat() || Math.Abs(w.Kursor.X - X) > 70) yield break;
        laju = 28; mau = Jongkok; yield return Tunggu(.18); if (Di == null) yield break;
        double naik = Math.Max(20, Y - (w.Kursor.Y + 80)); urusUdara = true; Vy = -Math.Sqrt(2 * G * naik) - 40; Vx = (w.Kursor.X - X) / (-Vy / G); Di = null; Y -= 1; mau = P(0, .2, .2, .4, -.3, .5, 3.05, 0, 3.2, 0);
        while (Di == null) {
            if (Math.Abs(w.Kursor.X - X) < 26 && Math.Abs(Y - 80 - w.Kursor.Y) < 24) {
                Catat("gelantungan"); Gelantung = true; ayun = 0; ayunV = Vx / 90; kursorLama = w.KursorV; double t = w.Acak(3, 6);
                while (t > 0 && Math.Abs(ayun) < 1.42 && w.KursorV.Length < 3800) { t -= dt; yield return null; }
                Gelantung = false; Lempar(); yield break;
            }
            yield return null;
        }
        yield return Daratkan();
    }
    bool Bisa(Tokoh b) { return Di != null && b.Di != null && b.wayang && !b.Dipegang; }
    IEnumerator Ditantang() { double t = 12; while (t > 0) { t -= dt; if (t < 11.99 && !wayang) yield break; yield return null; } wayang = false; }
    IEnumerator Menang(Tokoh kalah) { wayang = false; laju = 18; for (int i = 0; i < 2; i++) { mau = P(-.08, -.1, .2, .1, -.2, .1, 2.7, .1, 2.6, .1); yield return Tunggu(.3); mau = P(.1, 0, .3, .5, -.2, .4, 1.6, 1.6, 1.5, 1.6); yield return Tunggu(.18); }
        // cuma main-main: yang menang membantu yang kalah berdiri
        double t = 1.2; while (t > 0 && !kalah.rebah) { t -= dt; yield return null; } if (kalah.rebah && !kalah.ditolong && Di != null && kalah.Di != null && kalah.Di.Id == Di.Id) yield return Tolong(kalah);
    }

    // ---------- persahabatan ----------
    void Ajak(Tokoh b) { b.Mulai(b.Ditantang()); b.wayang = true; b.rekan = this; rekan = b; memimpin = true; }
    void Hati(double x, double y) { efek.Add(new double[] { 2, x, y, 0 }); }
    IEnumerator Dekati(Tokoh b, double jarak) { double sisi = X < b.X ? -1 : 1; yield return Pergi(b.X + sisi * jarak, true); if (Di == null || !Bisa(b) || Math.Abs(X - b.X) > jarak + 30) { b.wayang = false; yield break; } Hadap = X < b.X ? 1 : -1; b.Hadap = -Hadap; }
    /// 0 tos, 1 peluk, 2 duduk berdua
    public IEnumerator Berdua(Tokoh b, int apa) {
        Ajak(b); yield return Dekati(b, apa == 1 ? 19 : apa == 2 ? 27 : 36); if (!Bisa(b)) yield break; Catat(apa == 0 ? "tos" : apa == 1 ? "peluk" : "duduk berdua"); laju = b.laju = 24;
        if (apa == 0) {
            mau = b.mau = P(-.1, 0, .25, .3, -.3, .2, .3, 1.5, -.2, .4); yield return Tunggu(.22); mau = b.mau = P(.12, -.1, .3, .1, -.35, .05, 2.25, .1, -.5, .4); laju = b.laju = 45; yield return Tunggu(.09);
            if (!Bisa(b)) yield break; efek.Add(new double[] { 0, Hadap * Math.Abs(b.X - X) / 2, -70, 0 }); yield return Tunggu(.35); laju = b.laju = 16;
        } else if (apa == 1) {
            mau = b.mau = P(.14, .25, .2, .1, -.25, .1, 1.35, .45, 1.15, .6); yield return Tunggu(.3); if (!Bisa(b)) yield break; Hati(Hadap * Math.Abs(b.X - X) / 2, -74); double t = 1.4; while (t > 0 && Bisa(b)) { t -= dt; double s = Math.Sin(w.Waktu * 5) * .05; mau = P(.14 + s, .25, .2, .1, -.25, .1, 1.35, .45, 1.15, .6); b.mau = P(.14 - s, .25, .2, .1, -.25, .1, 1.35, .45, 1.15, .6); yield return null; }
        } else {
            b.Hadap = Hadap; double t = w.Acak(4, 8); bool hati = false;
            while (t > 0 && Bisa(b)) { t -= dt; double s = Math.Sin(w.Waktu * 2.4) * .07; mau = P(-.1 + s, .12, 1.62, .15, 1.45, .3 + 2 * s, 1.1, .35, -.4, .1); b.mau = P(-.1 + s, .12, 1.62, .15 + 2 * s, 1.45, .3, -.5, .1, -.4, .1); laju = b.laju = 9; if (t < 2.5 && !hati) { hati = true; Hati(Hadap * 13, -58); } yield return null; }
        }
        b.wayang = false; mau = Diri; if (b.Di != null) b.mau = Diri; laju = 16; yield return Tunggu(.25);
    }
    IEnumerator Khawatir(Tokoh t) {
        Catat("khawatir"); yield return Pergi(t.X + w.Acak(-50, 50), true); laju = 24; double lama = 5;
        while (t.Dipegang && Di != null && lama > 0) { lama -= dt; if (Math.Abs(t.X - X) > 90) { yield return Pergi(t.X, true); continue; } Hadap = t.X > X ? 1 : -1; double s = Math.Sin(w.Waktu * 16 + X), n = Math.Abs(Math.Sin(w.Waktu * 8)); mau = P(-.12, -.35, .2 + .6 * n, .3 + 1.1 * n, -.2 + .5 * n, .3 + .9 * n, 2.6 + .4 * s, .1, 2.6 - .4 * s, .1); yield return null; }
        laju = 16;
    }
    IEnumerator Sambut(Tokoh t) { Catat("sambut"); yield return Pergi(t.X + (X < t.X ? -1 : 1) * w.Acak(38, 120), true); if (Di == null) yield break; Hadap = t.X > X ? 1 : -1; for (int i = 0; i < 3; i++) { mau = P(-.05, 0, .3, .5, -.2, .4, 2.7, .1, 2.6, .1); laju = 24; yield return Tunggu(.16); mau = P(-.05, 0, .13, .06, -.13, .06, 2.6, .6, 1.2, .8); yield return Tunggu(.24); } if (!t.Sibuk && Di != null && t.Di.Id == Di.Id) yield return Berdua(t, w.R.Next(2)); }
    IEnumerator Susul(Tokoh t) { Catat("menyusul teman"); double x = Di.X0 > 30 && (t.X < X || Di.X1 > w.L - 30) ? Di.X0 : Di.X1; if (x < 20 || x > w.L - 20) yield break; yield return Pergi(x, true); if (Di != null) yield return Melompat(Math.Max(20, Math.Min(w.L - 20, X + Math.Sign(x - (Di.X0 + Di.X1) / 2) * 60)), Y, C.Sifat == 1); }
    IEnumerator Tolong(Tokoh t) {
        t.ditolong = true; memimpin = true; Catat("menolong"); yield return Pergi(t.X + (X < t.X ? -1 : 1) * 30, true); if (Di == null || !t.rebah) { t.ditolong = false; yield break; }
        Hadap = t.X > X ? 1 : -1; laju = 18; mau = P(.75, -.2, .5, .7, -.3, .5, 1.1, .1, -.6, .4); yield return Tunggu(.45); t.rebah = false; mau = P(-.1, 0, .3, .2, -.3, .2, 1.5, .3, -.4, .4); yield return Tunggu(1.0);
        memimpin = false; if (Di != null && !t.Sibuk && t.Di.Id == Di.Id) yield return Berdua(t, w.R.Next(3) == 0 ? 1 : 0);
    }
    IEnumerator Terpental() {
        urusUdara = true; laju = 18; double arah = Vx >= 0 ? 1 : -1; Hadap = -arah; mau = Kena; double p = 0;
        while (Di == null) { p += dt * 8; Putar = putarMau = arah * p; yield return null; }
        urusUdara = false; Vx = arah * 170; Putar = putarMau = arah * Math.PI / 2; mau = Baring; laju = 12; rebah = true; double lama = w.Acak(1.4, 2.4); while (rebah && Di != null && (lama > 0 || (ditolong && lama > -5))) { lama -= dt; yield return null; } rebah = ditolong = false;
        putarMau = 0; mau = Duduk; yield return Tunggu(.45); mau = Jongkok; yield return Tunggu(.2); mau = Diri; yield return Tunggu(.25);
    }
    IEnumerator Sepak() {
        var b = w.Bola; if (b == null) yield break; var teman = w.Tokohs.Where(t => t != this && t.Di != null && Di != null && t.Di.Id == Di.Id && Math.Abs(t.X - b.X) > 90).OrderBy(t => w.R.Next()).FirstOrDefault(); // dioper ke teman kalau ada
        double arah = teman != null ? Math.Sign(teman.X - b.X) : b.X > w.L * .8 ? -1 : b.X < w.L * .2 ? 1 : (w.R.Next(2) * 2 - 1);
        double batas = 3; while (batas > 0 && Di != null && !b.Mati && Math.Abs(b.X - arah * 20 - X) > 9) { batas -= dt; double d = b.X - arah * 20 - X; Hadap = Math.Sign(d); double g = Math.Min(Math.Abs(d), 285 * dt); X += g * Hadap; Tepi_(); if (X < Di.X0 || X > Di.X1) yield break; Langkahkan(g, true); yield return null; }
        if (Di == null || b.Mati || batas <= 0) yield break;
        Hadap = arah; laju = 34; mau = P(-.1, 0, -.9, 1.1, .1, .1, .8, .5, -.6, .4); yield return Tunggu(.1); mau = P(-.35, .1, 1.35, .05, -.15, .1, -.8, .4, 1.1, .4); laju = 55; yield return Tunggu(.05);
        if (Math.Abs(b.X - X) < 60 && Math.Abs(b.Y - Y) < 60) { b.Tendang(arah * w.Acak(260, 560), -w.Acak(280, 720)); Catat("sepak bola"); } yield return Tunggu(.25); laju = 16; mau = Diri; yield return Tunggu(.2);
    }
    IEnumerator Menggambar(double lama) { while (lama > 0) { lama -= dt; double s = Math.Sin(w.Waktu * 11), c = Math.Cos(w.Waktu * 7); laju = 20; mau = P(-.05, -.25, .16, .06, -.16, .06, 2.1 + .35 * s, .3 + .3 * c, -.2, .5); yield return null; } }
    public IEnumerator GambarBola() { Catat("gambar bola"); Hadap = X > w.L / 2 ? -1 : 1; yield return Menggambar(.9); if (Di != null && w.Bola == null) w.Bendas.Add(new Bola(X + Hadap * 42, Y - 60)); yield return Menggambar(.3); mau = Diri; yield return Tunggu(.3); }
    public IEnumerator GambarTangga() {
        var q = Atasan().OrderBy(p => w.R.Next()).FirstOrDefault(); if (q == null) yield break;
        double x = Math.Max(Math.Max(q.X0, Di.X0) + 30, Math.Min(Math.Min(q.X1, Di.X1) - 30, X + w.Acak(-200, 200)));
        yield return Pergi(x - Math.Sign(x - X + .1) * 46, true); if (Di == null || w.Tangga != null) yield break;
        Hadap = Math.Sign(x - X); var t = new Tangga(x, q.Y, Y); w.Bendas.Add(t); Catat("gambar tangga"); yield return Menggambar(Tangga.Jadi + .1); if (Di != null) yield return Naik(t);
    }
    IEnumerator Naik(Tangga t) {
        yield return Pergi(t.X, true); if (Di == null || !t.Siap || Math.Abs(X - t.X) > 12) yield break;
        panjat = true; Di = null; X = t.X; laju = 26; bool kebut = false;
        while (Y > t.Atas && t.Siap) { Y -= (Y - t.Atas > 260 || kebut ? 230 : 115) * dt; kebut = Y - t.Atas > 60 && (kebut || Y - t.Atas > 260); fase = Y / 14; double s = Math.Sin(fase); mau = P(.12, -.3, .75 + .5 * s, 1.35, .75 - .5 * s, 1.35, 2.3 - .45 * s, .6, 2.3 + .45 * s, .6); yield return null; }
        Y = Math.Max(Y, t.Atas); Di = w.Plats.FirstOrDefault(p => Math.Abs(p.Y - Y) < 4 && X >= p.X0 && X <= p.X1); panjat = false; Vx = Vy = 0;
        if (Di == null) yield break; Y = Di.Y; Catat("naik tangga"); yield return Daratkan();
    }

    // ---------- gambar ----------
    void Kain() {
        rangka = Susun(); if (kain.Length == 0) return; var a = C.Hias == 1 ? rangka.Leher : rangka.Kepala + new Vector(-Hadap * 9, -2); kain[0] = new Point(X + a.X, Y + a.Y);
        for (int i = 1; i < kain.Length; i++) { var v = (kain[i] - kainLama[i]) * .9; if (v.Length > 40) v *= 40 / v.Length; kainLama[i] = kain[i]; kain[i] += v + new Vector(-Hadap * 60 + Math.Sin(w.Waktu * 5 + i) * 90, 620) * dt * dt; }
        for (int k = 0; k < 4; k++) for (int i = 1; i < kain.Length; i++) { var d = kain[i] - kain[i - 1]; double n = Math.Max(.01, d.Length); kain[i] = kain[i - 1] + d * (5 / n); }
    }
    public override Rect Kotak() { return new Rect(X - 100, Y - 125, 200, 190); }
    public override void Gambar(DrawingContext d) { if (DiRumah >= 0) return; if (tembus > 0 && ambangKini != null) { GambarTembus(d); return; } if (dalam <= 0) { Gambarkan(d); return; } d.PushOpacity(1 - dalam * dalam); d.PushTransform(new ScaleTransform(1 - .24 * dalam, 1 - .24 * dalam, X, Y)); Gambarkan(d); d.Pop(); d.Pop(); }
    void Gambarkan(DrawingContext d) { if (Tersembunyi) return; if (tenggelam > 0) d.PushClip(new RectangleGeometry(new Rect(X - 100, Y - 200, 200, 200 + bibir))); if (tenggelam > 0 || naikan != 0) d.PushTransform(new TranslateTransform(0, tenggelam * (92 + bibir) - naikan)); Lukis(d); if (tenggelam > 0 || naikan != 0) d.Pop(); if (tenggelam > 0) d.Pop(); }
    void Lukis(DrawingContext d) {
        if (rangka == null) rangka = Susun(); var r = rangka; if (Muncul <= 0) return;
        d.PushTransform(new TranslateTransform(X, Y));
        if (Muncul < 1) { Lahir(d, r); d.Pop(); return; }
        GambarJejak(d, jejakTangan); GambarJejak(d, jejakKaki); var batang = r.Batang; var jauh = new[] { Lunak(r.Tangan[1]), Lunak(r.Kaki[1]) }; var dekat = Lunak(r.Tangan[0]); var semua = new List<Point[]> { batang, Lunak(r.Kaki[0]) }; var redup = Pena(Gelap(C.Warna), 5); // anggota badan yang jauh lebih gelap
        Garis(d, Raba, batang); d.DrawLine(Raba, r.Leher, r.Kepala);
        var kainnya = kain.Select(p => p - new Vector(X, Y)).ToList();
        if (Gambaris) { if (w.Tangga == null || w.Tangga.Umur > Tangga.Jadi) Pensil(d, r.Pinggul + new Vector(-muka * 9, 6), -Hadap * 16); }
        if (C.Hias == 2) { Garis(d, Pena("#20242b", 5.5), kainnya); Garis(d, Pena("#2f7fd0", 3), kainnya); }
        // siluet sendiri: badan berisi dan bersepatu
        var sepatu = r.Kaki.Select((k, i) => { var arah = k[2] - k[1]; double miring = telapak[i].Bebas ? Math.Atan2(arah.Y, arah.X) - Math.PI / 2 : -telapak[i].H * .05 * muka; var v = new Vector(Math.Cos(miring), Math.Sin(miring)) * 6.5 * muka; return new[] { k[2] - v * .25 + new Vector(0, -1), k[2] + v + new Vector(0, -1) }; }).ToArray();
        foreach (var s in jauh) Garis(d, Tepi, s); Garis(d, Pena("#20242b", 8.5), sepatu[1]); foreach (var s in jauh) Garis(d, redup, s); Garis(d, Pena("#d8d1bd", 4.6), sepatu[1]);
        foreach (var s in semua) Garis(d, Tepi, s); Garis(d, Pena("#20242b", 13), batang); Garis(d, Pena("#20242b", 8.5), sepatu[0]); if (C.Cincin) d.DrawEllipse(Raba.Brush, Tepi, r.Kepala, Kepala - 2.2, Kepala - 2.2); else d.DrawEllipse(Tepi.Brush, null, r.Kepala, Kepala + 1.8, Kepala + 1.8);
        foreach (var s in semua) Garis(d, pena, s); Garis(d, Pena(C.Warna, 9.5), batang); Garis(d, Pena("#f4efe2", 4.6), sepatu[0]); if (C.Cincin) d.DrawEllipse(null, pena, r.Kepala, Kepala - 2.2, Kepala - 2.2); else d.DrawEllipse(isi, null, r.Kepala, Kepala, Kepala);
        if (C.Hias == 1) { var lilit = new[] { r.Leher + new Vector(-4, 0), r.Leher + new Vector(4, 0) }; Garis(d, Pena("#20242b", 8), kainnya); Garis(d, Pena("#20242b", 9), lilit); Garis(d, Pena("#e2552a", 5), kainnya); Garis(d, Pena("#e2552a", 6), lilit); }
        if (C.Hias == 6) { // tas selempang di badan, kepalanya tetap polos
            var tas = r.Pinggul + new Vector(-muka * 7, -3); var bahu = r.Leher + new Vector(muka * 3.5, 5); d.DrawLine(Pena("#20242b", 5), bahu, tas); d.DrawLine(Pena("#2f5d8c", 2.6), bahu, tas); d.DrawRoundedRectangle(Warna("#2f5d8c"), Pena("#20242b", 2), new Rect(tas.X - 6.5, tas.Y - 3, 13, 11), 3, 3); d.DrawLine(Pena("#f2dfb0", 2), tas + new Vector(-3, 1.5), tas + new Vector(3, 1.5)); }
        Garis(d, Tepi, dekat.Skip(1).ToArray()); Garis(d, pena, dekat);
        var atas = r.Kepala - r.Leher; atas.Normalize(); var samping = new Vector(-atas.Y, atas.X);
        if (C.Hias == 2) d.DrawLine(Pena("#2f7fd0", 4), r.Kepala + atas * 4.5 - samping * 8.5, r.Kepala + atas * 4.5 + samping * 8.5);
        if (C.Hias == 3) foreach (var k in new[] { -.6, 0, .6 }) { var a = r.Kepala + atas * 9 + samping * k * 6; var b = r.Kepala + atas * 18 + samping * (k * 11 - Hadap * 3); d.DrawLine(Pena("#20242b", 6), a, b); d.DrawLine(Pena(C.Warna, 3), a, b); }
        if (C.Hias == 5) { // topi dengan lidah di depan
            var depan = samping * (muka >= 0 ? 1 : -1) * Math.Max(.35, Math.Abs(muka)); var kiri = r.Kepala + atas * 3.5 - samping * 11; var kanan = r.Kepala + atas * 3.5 + samping * 11; var t = new StreamGeometry(); using (var g = t.Open()) { g.BeginFigure(kiri, true, true); g.BezierTo(kiri + atas * 13, kanan + atas * 13, kanan, true, true); }
            d.DrawGeometry(Warna("#2f6f8f"), Pena("#20242b", 2.6), t); var a = r.Kepala + atas * 4 + depan * 7; var b = r.Kepala + atas * 3 + depan * 19; d.DrawLine(Pena("#20242b", 6.4), a, b); d.DrawLine(Pena("#2f6f8f", 3), a, b); }
        if (C.Hias == 4) { var p = r.Kepala + atas * 21; double g = w.Waktu * .9, n = 5.5 + Math.Sin(w.Waktu * 3.2); for (int i = 0; i < 4; i++) { var v = new Vector(Math.Cos(g + i * Math.PI / 4), Math.Sin(g + i * Math.PI / 4)) * n; d.DrawLine(Pena("#20242b", 5), p - v, p + v); } for (int i = 0; i < 4; i++) { var v = new Vector(Math.Cos(g + i * Math.PI / 4), Math.Sin(g + i * Math.PI / 4)) * n; d.DrawLine(Pena("#ffd9a8", 2.4), p - v, p + v); } }
        bool pejam = kedip < 0 || tidur > 0; var mata = r.Kepala + samping * muka * 2.6 + lihat * 2.6 - atas * .5;
        if (C.Mata) foreach (var k in new[] { -3.3, 3.3 }) { var m = mata + samping * k; if (pejam) d.DrawLine(new Pen(mataKuas, 1.6), m - samping * 1.7, m + samping * 1.7); else d.DrawEllipse(mataKuas, null, m, 1.7, 2.5); }
        Wajah(d, mata, atas, samping, pejam);
        GambarSenjata(d, r); GambarBawaan(d, r); if (w.Pencuri == this) PanahKursor(d, r.Tangan[0][2] + new Vector(-2, -20));
        foreach (var e in efek) {
            if (e[0] == 0) for (int i = 0; i < 6; i++) { double s = i * Math.PI / 3 + .3, a = 5 + e[3] * 60; var v = new Vector(Math.Cos(s), Math.Sin(s)); var c = new Point(e[1], e[2]); d.DrawLine(Pena("#20242b", 5), c + v * a, c + v * (a + 7)); d.DrawLine(Pena("#ffcf3f", 2.6), c + v * a, c + v * (a + 7)); }
            else if (e[0] == 3) GambarDebu(d, e);
            else if (e[0] == 2) {
                double q = Math.Min(1, e[3] * 6), x = e[1], y = e[2] - e[3] * 10; d.PushOpacity(Math.Max(0, Math.Min(1, (1.8 - e[3]) * 2))); var h = new StreamGeometry();
                using (var g = h.Open()) { g.BeginFigure(new Point(x, y + 7 * q), true, true); g.BezierTo(new Point(x - 14 * q, y - 3 * q), new Point(x - 5 * q, y - 11 * q), new Point(x, y - 3 * q), true, true); g.BezierTo(new Point(x + 5 * q, y - 11 * q), new Point(x + 14 * q, y - 3 * q), new Point(x, y + 7 * q), true, true); }
                d.DrawGeometry(Warna("#f0506e"), Pena("#20242b", 2), h); d.Pop();
            }
            else { double n = 6 + e[3] * 4, x = e[1] + e[3] * 9, y = e[2] - e[3] * 26; var z = new[] { new Point(x, y), new Point(x + n, y), new Point(x, y + n), new Point(x + n, y + n) }; d.PushOpacity(Math.Max(0, 1 - e[3] / 1.8)); Garis(d, Pena("#f4efe2", 5), z); Garis(d, Pena("#2f5d8c", 2.6), z); d.Pop(); }
        }
        if (Sorot || Dipegang) { var t = Teks(w.Asal.AdaRumah ? Nama + "  \u00b7  " + Kata.T(NamaEmosi[Emosi]) : Nama, 13); var p = new Point(r.Kepala.X - t.Width / 2, r.Kepala.Y - 38); d.DrawRoundedRectangle(Warna("#20242b"), null, new Rect(p.X - 7, p.Y - 2, t.Width + 14, t.Height + 4), 6, 6); d.DrawText(t, p); }
        d.Pop();
    }
#pragma warning disable 618
    public static FormattedText Teks(string s, double n) { return new FormattedText(s, System.Globalization.CultureInfo.InvariantCulture, FlowDirection.LeftToRight, new Typeface("Segoe UI Semibold"), n, Warna("#fff8e8")); }
#pragma warning restore 618
    /// Awal: pensil menggambar tokohnya garis demi garis.
    void Lahir(DrawingContext d, Rangka r) {
        var g = new List<Point[]> { r.Kaki[0].Reverse().ToArray(), r.Kaki[1], new[] { r.Pinggul, r.Leher }, r.Tangan[0], r.Tangan[1], Enumerable.Range(0, 25).Select(i => r.Kepala + new Vector(Math.Sin(i * Math.PI / 12), Math.Cos(i * Math.PI / 12)) * Kepala).ToArray() };
        Func<Point[], double> panjang = s => Enumerable.Range(1, s.Length - 1).Sum(i => (s[i] - s[i - 1]).Length); double sisa = g.Sum(panjang) * Muncul; Point ujung = g[0][0]; var jadi = new List<List<Point>>();
        foreach (var s in g) { if (sisa <= 0) break; var t = new List<Point> { s[0] }; for (int i = 1; i < s.Length && sisa > 0; i++) { double n = (s[i] - s[i - 1]).Length; ujung = s[i - 1] + (s[i] - s[i - 1]) * Math.Min(1, sisa / Math.Max(.01, n)); t.Add(ujung); sisa -= n; } jadi.Add(t); }
        foreach (var t in jadi) Garis(d, SketsaTepi, t); foreach (var t in jadi) Garis(d, Sketsa, t); Pensil(d, ujung, 28);
    }
}
