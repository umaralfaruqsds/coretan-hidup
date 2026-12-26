// Kejahilan besar: gempa, coretan di seluruh layar, mati lampu, dan banjir catatan. Ditambah kejahilan spontan, yang tidak menunggu AI berpikir.
// Hanya jalan di laptop pembuatnya, dan hanya selama "Jahil banget" dan "Gerak sendiri" menyala. Semuanya tembus klik atau bisa ditutup, hilang sendiri, dan langsung bubar begitu pengguna mengetik.
using System; using System.Collections; using System.Collections.Generic; using System.Linq; using System.Windows; using System.Windows.Media;

public partial class Dunia { public static Func<int, Benda> Pencoret; public static Func<Tokoh, Benda> Pemadam; }

/// Coretan pensil raksasa yang tergambar sedikit demi sedikit di atas layar, lalu terhapus sendiri.
public class CoretLayar : Benda, IDetik {
    public const double Lama = 13, Menulis = 2.6; public const int Macam = 4; readonly List<List<Point>> garis = new List<List<Point>>(); readonly Rect r; readonly string warna; readonly double panjang; double umur; bool perlu = true; public Func<bool> Batal;
    public CoretLayar(Dunia d, int macam) {
        double l = Math.Min(620, d.L * .55), t = Math.Min(330, d.Lantai * .5); r = new Rect(d.Acak(30, Math.Max(31, d.L - l - 30)), d.Acak(40, Math.Max(41, d.Lantai - t - 90)), l, t); warna = new[] { "#e2603a", "#20242b", "#7a3fd0", "#d8322f" }[macam % Macam];
        Action<double, double, double, double, double, double> busur = (x, y, a, b, dari, ke) => { var g = new List<Point>(); for (int i = 0; i <= 26; i++) { double s = dari + (ke - dari) * i / 26; g.Add(Di(x + Math.Cos(s) * a, y + Math.Sin(s) * b)); } garis.Add(g); }; Action<double[]> tarik = p => garis.Add(Enumerable.Range(0, p.Length / 2).Select(i => Di(p[i * 2], p[i * 2 + 1])).ToList()); double P = Math.PI;
        if (macam % Macam == 0) { busur(.5, .5, .24, .46, 0, P * 2); busur(.42, .38, .03, .07, 0, P * 2); busur(.58, .38, .03, .07, 0, P * 2); busur(.5, .56, .13, .22, .1, P - .1); busur(.5, .66, .05, .16, 0, P); } // muka menjulurkan lidah
        else if (macam % Macam == 1) { busur(.3, .32, .14, .24, 0, P * 2); busur(.7, .32, .14, .24, 0, P * 2); tarik(new[] { .44, .3, .56, .3 }); busur(.36, .72, .14, .16, 0, P); busur(.64, .72, .14, .16, 0, P); tarik(new[] { .22, .72, .16, .62 }); tarik(new[] { .78, .72, .84, .62 }); } // kacamata dan kumis
        else if (macam % Macam == 2) { var g = new List<Point>(); for (int i = 0; i <= 150; i++) { double a = i / 150.0 * P * 11, q = i / 150.0 * .47; g.Add(Di(.5 + Math.Cos(a) * q, .5 + Math.Sin(a) * q)); } garis.Add(g); } // pusaran
        else { tarik(new[] { .04, .1, .04, .5 }); tarik(new[] { .2, .1, .2, .5 }); tarik(new[] { .04, .3, .2, .3 }); tarik(new[] { .28, .5, .36, .1, .44, .5 }); tarik(new[] { .31, .34, .41, .34 }); tarik(new[] { .52, .1, .52, .5 }); tarik(new[] { .68, .1, .68, .5 }); tarik(new[] { .52, .3, .68, .3 }); tarik(new[] { .76, .5, .84, .1, .92, .5 }); tarik(new[] { .79, .34, .89, .34 }); tarik(new[] { .05, .68, .25, .62, .45, .7, .65, .62, .93, .7 }); tarik(new[] { .12, .82, .35, .76, .6, .84, .85, .77 }); } // HAHA
        panjang = garis.Sum(g => Panjang(g));
    }
    Point Di(double x, double y) { return new Point(r.X + x * r.Width, r.Y + y * r.Height); }
    static double Panjang(List<Point> g) { double p = 0; for (int i = 1; i < g.Count; i++) p += (g[i] - g[i - 1]).Length; return p; }
    public void Detik(double dt) { double dulu = umur; umur += dt; if (Batal != null && umur < Lama - .6 && Batal()) umur = Lama - .6; if (umur > Lama) Mati = true; perlu = dulu < Menulis + .1 || umur > Lama - .7; }
    public override bool Berubah { get { return perlu; } }
    public override Rect Kotak() { return new Rect(r.X - 14, r.Y - 14, r.Width + 28, r.Height + 28); }
    public override void Gambar(DrawingContext d) {
        d.PushOpacity(Math.Max(0, Math.Min(1, (Lama - umur) / .6))); double sisa = panjang * Math.Min(1, umur / Menulis);
        foreach (var g in garis) { if (sisa <= 0) break; var p = new List<Point> { g[0] }; for (int i = 1; i < g.Count && sisa > 0; i++) { var v = g[i] - g[i - 1]; double n = v.Length; p.Add(n <= sisa || n == 0 ? g[i] : g[i - 1] + v * (sisa / n)); sisa -= n; } if (p.Count > 1) { Garis(d, Pena("#e6ffffff", 15), p); Garis(d, Pena(warna, 9), p); } }
        d.Pop();
    }
}

/// Layar meredup pelan, tinggal sepasang mata yang berkedip. Tidak berkelap-kelip, dan satu klik atau ketikan menyalakannya lagi.
public class MatiLampu : Benda, IDetik {
    public const double Lama = 6; readonly Dunia w; readonly Tokoh siapa; double umur; public Func<bool> Batal; public MatiLampu(Dunia d, Tokoh t) { w = d; siapa = t; }
    public void Detik(double dt) { umur += dt; if (Batal != null && umur < Lama - .4 && Batal()) umur = Lama - .4; if (umur > Lama) Mati = true; }
    public override Rect Kotak() { return new Rect(0, 0, w.L, w.T); }
    public override void Gambar(DrawingContext d) {
        double g = Math.Max(0, Math.Min(1, Math.Min(umur / .7, (Lama - umur) / .4))); d.PushOpacity(g * .9); d.DrawRectangle(Warna("#0b0d13"), null, Kotak()); d.Pop(); if (umur < 1.1 || umur > Lama - .4) return;
        double buka = umur % 1.9 > 1.75 ? .12 : 1, x = siapa.X, y = siapa.Y - 62; foreach (int s in new[] { -1, 1 }) { d.DrawEllipse(Warna("#ffffff"), null, new Point(x + s * 9, y), 6, 7 * buka); if (buka == 1) d.DrawEllipse(Warna("#20242b"), null, new Point(x + s * 9 + siapa.Hadap * 2, y + 1), 2.6, 3); }
    }
}

public partial class Tokoh {
    readonly Queue<string> usilLalu = new Queue<string>();
    static readonly Dictionary<string, string[]> celoteh = new Dictionary<string, string[]> {
        { "gempa", new[] { "Gempaaa! Pegangan!", "Ups, lompatku kekencangan." } }, { "coret layar", new[] { "Layarmu kosong, jadi kuhias.", "Seni itu gratis. Sama-sama, ya." } }, { "mati lampu", new[] { "Siapa yang matikan lampu?", "Token listriknya habis, nih." } }, { "banjir", new[] { "Ada surat! Banyak!", "Pak pos lewat!" } },
        { "retakkan", new[] { "Eh, retak. Bukan aku.", "Layarmu tipis, ya." } }, { "pindah ikon", new[] { "Foldermu kupindah. Cari, ya!", "Tadi di sini, kan? Hehe." } }, { "geser jendela", new[] { "Minggir dulu, aku mau lewat.", "Jendelamu kurang ke sana." } }, { "kecilkan jendela", new[] { "Istirahat dulu, matamu capek.", "Hilang! Sulap." } }, { "kagetkan", new[] { "Dor!", "Baaa!" } }
    };
    Langkah Usil(string apa) { var k = celoteh[apa == "buka" ? "banjir" : apa]; return new Langkah { Apa = apa, Siapa = apa == "buka" ? "banjir" : "", Kata = k[w.R.Next(k.Length)] }; }
    /// Satu sampai tiga kejahilan berturut-turut tanpa bertanya ke AI. Yang baru saja dipakai tidak diulang. null = sedang tidak ada yang bisa dijahili.
    public List<Langkah> RencanaUsil() {
        if (Dunia.JahilMati || !Dunia.BolehUsil() || Di == null) return null; var b = new List<Langkah>();
        if (Dunia.Peretak != null) { b.Add(Usil("gempa")); b.Add(Usil("retakkan")); } if (Dunia.Pencoret != null) b.Add(Usil("coret layar")); if (Dunia.Pemadam != null) b.Add(Usil("mati lampu")); if (Dunia.Pembuka != null) b.Add(Usil("buka")); if (Dunia.PenggeserIkon != null && IkonTampak().Count > 0) b.Add(Usil("pindah ikon"));
        if (Dunia.Jendela != null) { if (Dunia.Jendela.Pilih(true) != null) b.Add(Usil("geser jendela")); if (Dunia.Jendela.Pilih(false) != null) b.Add(Usil("kecilkan jendela")); }
        if (w.KursorAda && w.Kursor.X > Di.X0 && w.Kursor.X < Di.X1) { var k = Usil("kagetkan"); k.Siapa = "kursor"; b.Add(k); } var teman = w.Tokohs.Where(t => t != this && t.BisaKena && !t.Tertidur && t.DiRumah < 0 && SatuPijakan(t)).ToList(); if (teman.Count > 0) { var k = Usil("kagetkan"); k.Siapa = teman[w.R.Next(teman.Count)].Nama; b.Add(k); }
        b = b.Where(l => !usilLalu.Contains(l.Apa)).OrderBy(l => w.R.Next()).ToList(); if (b.Count == 0) { usilLalu.Clear(); return null; } int n = Math.Min(b.Count, w.R.Next(3) == 0 ? 3 : w.R.Next(2) + 1); var pilih = b.Take(n).ToList(); foreach (var l in pilih) { usilLalu.Enqueue(l.Apa); while (usilLalu.Count > 4) usilLalu.Dequeue(); } return pilih;
    }
    IEnumerator Merusuh(Langkah l) {
        if (Di == null || !Dunia.BolehUsil()) { yield return Santai(); yield break; }
        if (l.Apa == "gempa") {
            if (Dunia.Peretak == null || w.Bendas.OfType<Retakan>().Any()) { yield return Santai(); yield break; } laju = 14; double t = .6; while (t > 0 && Di != null) { t -= dt; mau = P(-.2, -.3, .3, .5, -.3, .5, 2.6, .2, 2.4, .2); yield return null; } if (Di == null) yield break; yield return Lompat(); if (Di == null || !Dunia.BolehUsil()) yield break;
            for (int i = 0; i < 3; i++) { var b = Dunia.Peretak(new Point(w.L * (.2 + .3 * i) + w.Acak(-60, 60), w.Lantai * w.Acak(.3, .7))); if (b != null) w.Bendas.Add(b); } if (Dunia.Jendela != null && Dunia.Jendela.Pilih(true) != null) Dunia.Jendela.Lakukan(true, 0); // arah 0: digoyang di tempat, lalu kembali
            Catat("gempa"); Katakan(l.Kata.Length > 0 ? l.Kata : "Gempaaa! Pegangan!"); foreach (var q in w.Tokohs.Where(q => q != this && q.Bebas && !q.Tertidur && q.DiRumah < 0 && !q.AdaRencana).ToList()) q.Suruh(q.Lompat()); yield return Tunggu(1.2);
        } else {
            Hadap = X < w.L / 2 ? 1 : -1; pandang = new Point(w.L / 2, w.Lantai * .4); yield return Menggambar(l.Apa == "coret layar" ? 1.4 : .6); pandang = null; if (Di == null || !Dunia.BolehUsil()) yield break; bool ada = l.Apa == "coret layar" ? w.Bendas.OfType<CoretLayar>().Any() : w.Bendas.OfType<MatiLampu>().Any();
            var b = ada ? null : l.Apa == "coret layar" ? (Dunia.Pencoret == null ? null : Dunia.Pencoret(w.R.Next(CoretLayar.Macam))) : Dunia.Pemadam == null ? null : Dunia.Pemadam(this); if (b == null) { yield return Santai(); yield break; } w.Bendas.Add(b); Catat(l.Apa); if (l.Kata.Length > 0) Katakan(l.Kata); yield return Tunggu(l.Apa == "coret layar" ? 2.4 : 3);
        }
    }
}
