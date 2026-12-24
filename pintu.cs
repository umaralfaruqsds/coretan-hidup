// Barisan desktop dan pintu di antaranya. Tiap desktop Windows punya dunianya sendiri, dan tiap tokoh hanya ada di satu dunia.
// Untuk pindah, ia sungguh berjalan lewat pintu di tepi layar. Gambar pintunya dibuat oleh pintu/ (pelacak cahaya, rancangan sendiri).
using System; using System.Collections; using System.Collections.Generic; using System.Linq; using System.Windows; using System.Windows.Media; using System.Windows.Media.Imaging;

/// Benda yang menetap di latar: digambar di belakang jendela pengguna kalau tersentuh jendela.
public interface IMenetap { bool Belakang { get; } }

/// Desktop-desktop Windows dari kiri ke kanan. Yang pertama adalah rumah mereka.
public class Barisan {
    public readonly List<Dunia> Semua = new List<Dunia>(); List<Guid> nomor = new List<Guid>(); public int Dilihat; public double JedaNyusup = 45;
    public Barisan(Dunia asal) { Semua.Add(asal); asal.Baris = this; }
    public Dunia Asal { get { return Semua[0]; } } public Dunia Kini { get { return Semua[Math.Max(0, Math.Min(Dilihat, Semua.Count - 1))]; } } public IEnumerable<Tokoh> Tokohs { get { return Semua.SelectMany(d => d.Tokohs); } }
    /// Menyamakan barisan dengan desktop yang ada di Windows. Desktop yang ditutup: penghuninya pindah ke sebelah kirinya, seperti jendela-jendela Windows.
    public void Susun(IList<Guid> kini) {
        if (kini.Count == 0) kini = new[] { Guid.Empty }; if (kini.SequenceEqual(nomor)) return; var asal = Asal; var lama = Semua.ToList(); var nomorLama = nomor; var baru = new List<Dunia> { asal };
        for (int i = 1; i < kini.Count; i++) { int j = nomorLama.IndexOf(kini[i]); Dunia d; if (j > 0) d = lama[j]; else { d = new Dunia(asal.L, asal.T, asal.Lantai) { Baris = this, R = new Random(asal.R.Next()) }; d.Samakan(asal); d.Waktu = asal.Waktu; d.PasangPlat(new List<Plat>()); } baru.Add(d); }
        Semua.Clear(); Semua.AddRange(baru); nomor = kini.ToList();
        for (int j = 1; j < lama.Count; j++) if (!baru.Contains(lama[j])) { bool jadiAsal = j < nomorLama.Count && nomorLama[j] == kini[0]; var ke = baru[jadiAsal ? 0 : Math.Min(j - 1, baru.Count - 1)]; foreach (var t in lama[j].Tokohs.ToList()) t.PindahDunia(ke, t.X); }
        foreach (var d in Semua) d.AturPintu();
    }
    public void Langkah(double dt) {
        double t0 = Asal.Waktu; Asal.Langkah(dt);
        for (int i = 1; i < Semua.Count; i++) { var d = Semua[i]; d.Samakan(Asal); d.Waktu = t0; if (d.Sepi) d.Waktu += dt; else d.Langkah(dt); }
    }
}

public partial class Dunia {
    public Barisan Baris; public readonly PenjagaPijakan Pijak = new PenjagaPijakan();
    public int Ke { get { return Baris == null ? 0 : Math.Max(0, Baris.Semua.IndexOf(this)); } } public Dunia Asal { get { return Baris == null ? this : Baris.Asal; } } public IEnumerable<Tokoh> Seluruh { get { return Baris == null ? Tokohs : Baris.Tokohs; } }
    /// Tidak ada siapa-siapa dan pintunya diam: tidak perlu dihitung.
    public bool Sepi { get { return Tokohs.Count == 0 && Bendas.All(b => b is PintuDesktop && ((PintuDesktop)b).Diam); } }
    public void Samakan(Dunia a) { Malam = a.Malam; MalamSejak = a.MalamSejak; Tenang = a.Tenang; Menganggur = a.Menganggur; IkutWallpaper = a.IkutWallpaper; BolehRumah = a.BolehRumah; Lantai = a.Lantai; BolehCuri = a.BolehCuri; }
    public PintuDesktop Pintu(bool kanan) { return Bendas.OfType<PintuDesktop>().FirstOrDefault(p => p.Kanan == kanan); }
    /// Pintu kanan menuju desktop berikutnya, pintu kiri menuju yang sebelumnya. Tidak ada tetangga = tidak ada pintu.
    public void AturPintu() { int ke = Ke, n = Baris == null ? 1 : Baris.Semua.Count; foreach (var kanan in new[] { false, true }) { var p = Pintu(kanan); bool perlu = kanan ? ke < n - 1 : ke > 0; if (!perlu) { if (p != null) Bendas.Remove(p); } else { if (p == null) Bendas.Insert(0, p = new PintuDesktop(this, kanan)); p.Menuju(ke + (kanan ? 2 : 0)); } } }
}

public class PintuDesktop : Benda, IMenetap {
    public const double Lebar = 132, Tinggi = Lebar * 352 / 288; const int Gambar_ = 24, Kolom = 8; const double Dasar = .9896;
    // letak ambang dan papan nomor di dalam gambar, dihitung oleh perendernya: kiri bawah, kanan bawah, kanan atas, kiri atas
    static readonly Point[] ambang = { new Point(.4293, .9114), new Point(.8299, .9569), new Point(.8299, .1580), new Point(.4293, .1829) }, papan = { new Point(.5272, .1678), new Point(.6731, .1584), new Point(.6731, .0879), new Point(.5272, .0996) };
    readonly Dunia w; public readonly bool Kanan; double buka, sampai = -1; int nomor, dilukis = -1; public bool Belakang { get; private set; }
    public PintuDesktop(Dunia d, bool kanan) { w = d; Kanan = kanan; }
    public void Menuju(int n) { if (n != nomor) dilukis = -1; nomor = n; } public int Tujuan { get { return nomor; } }
    public bool Diam { get { return buka <= 0 && w.Waktu > sampai; } } public bool Terbuka { get { return buka > .82; } }
    public void Tahan(double detik) { sampai = Math.Max(sampai, w.Waktu + detik); }
    double Kiri { get { return Kanan ? w.L - Lebar : 0; } } double Atas { get { return w.Lantai - Tinggi * Dasar; } }
    Point Titik(Point p) { return new Point(Kiri + (Kanan ? p.X : 1 - p.X) * Lebar, Atas + p.Y * Tinggi); }
    public Point[] Ambang { get { return ambang.Select(Titik).ToArray(); } } public double Tengah { get { return (Titik(ambang[0]).X + Titik(ambang[1]).X) / 2; } } public double Naik { get { return w.Lantai - (Titik(ambang[0]).Y + Titik(ambang[1]).Y) / 2; } }
    public Rect Badan { get { return new Rect(Kiri + (Kanan ? .23 : 0) * Lebar, Atas, Lebar * .77, Tinggi); } }
    /// Sedang dipakai: selalu di depan, supaya kelihatan siapa yang lewat.
    public void Halangi(IEnumerable<Rect> jendela) { Belakang = Diam && jendela.Any(j => j.IntersectsWith(Badan)); }
    public void Langkah(double dt) { buka = Math.Max(0, Math.Min(1, buka + (w.Waktu < sampai ? dt / .85 : -dt / .7))); if (!Diam) Belakang = false; }
    int Bingkai { get { double q = buka * buka * (3 - 2 * buka); return (int)Math.Round(q * (Gambar_ - 1)); } }
    public override bool Berubah { get { if (Bingkai == dilukis) return false; dilukis = Bingkai; return true; } }
    public override Rect Kotak() { return new Rect(Kiri, Atas, Lebar, Tinggi); }
    static ImageSource[] gambar;
    static ImageSource[] Muat() {
        if (gambar != null) return gambar; using (var s = typeof(PintuDesktop).Assembly.GetManifestResourceStream("pintu.png")) { if (s == null) return gambar = new ImageSource[0]; var g = BitmapFrame.Create(s, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad); g.Freeze(); int l = g.PixelWidth / Kolom, t = g.PixelHeight / (Gambar_ / Kolom); return gambar = Enumerable.Range(0, Gambar_).Select(i => { var c = new CroppedBitmap(g, new Int32Rect(i % Kolom * l, i / Kolom * t, l, t)); c.Freeze(); return (ImageSource)c; }).ToArray(); }
    }
    public override void Gambar(DrawingContext d) {
        var g = Muat(); if (g.Length == 0) { d.DrawRectangle(Warna("#6b3f22"), Tepi, Badan); return; } double kiri = Kiri, atas = Atas; if (!Kanan) d.PushTransform(new ScaleTransform(-1, 1, kiri + Lebar / 2, 0)); d.DrawImage(g[Bingkai], new Rect(kiri, atas, Lebar, Tinggi)); if (!Kanan) d.Pop();
        // nomor desktop tujuan, dicetak miring mengikuti papannya
        var q = papan.Select(Titik).ToArray(); if (!Kanan) q = new[] { q[1], q[0], q[3], q[2] }; var u = q[1] - q[0]; var v = q[3] - q[0]; var t = Tokoh.Teks(nomor.ToString(), 20); t.SetForegroundBrush(Warna("#3a2208")); double s = 1 / t.Height * 1.16; var tengah = q[0] + u / 2 + v / 2;
        double rasio = v.Length / Math.Max(1, u.Length) / 1.0; d.PushTransform(new MatrixTransform(u.X * s * rasio, u.Y * s * rasio, -v.X * s, -v.Y * s, tengah.X, tengah.Y)); d.DrawText(t, new Point(-t.Width / 2, -t.Height / 2)); d.Pop();
    }
}

public partial class Tokoh {
    int sasaran = -1; bool diundang; double pulangPada = double.MaxValue, tiba = -99, tembus; PintuDesktop ambangKini; int cobaPintu;
    public Dunia Tempat { get { return w; } } public bool DiAmbang { get { return tembus > 0; } }
    /// Disuruh pengguna pergi ke desktop nomor sekian (0 = rumah).
    public void PergiKe(int ke) { if (w.Baris == null) return; ke = Math.Max(0, Math.Min(ke, w.Baris.Semua.Count - 1)); if (ke == w.Ke) { sasaran = -1; pulangPada = ke > 0 ? w.Waktu + 180 : double.MaxValue; return; } sasaran = ke; diundang = true; cobaPintu = 0; Bangunkan(200); keluarkan = DiRumah >= 0; }
    /// Pindah dunia. Yang dibawanya ikut, dan tidak ada yang tertinggal di dunia lama.
    public void PindahDunia(Dunia d, double x) {
        if (d == w) return; var lama = w; lama.Tokohs.Remove(this); foreach (var b in lama.Bendas.OfType<Balon>().Where(b => b.Siapa == this)) b.Mati = true; if (Bawaan != null && lama.Bendas.Remove(Bawaan)) d.Bendas.Add(Bawaan); if (lama.Disuruh == this) lama.Disuruh = null; if (lama.Tamu == this) lama.Tamu = null;
        double y = Y; w = d; d.Tokohs.Add(this); X = xLama = Math.Max(20, Math.Min(d.L - 20, x)); Y = d.Lantai; Di = d.Plats.FirstOrDefault(p => p.Id == IntPtr.Zero); Vx = Vy = 0; Sorot = false; telapak[0].Bebas = telapak[1].Bebas = true; var geser = new Vector(0, 0); if (kain.Length > 0) geser = new Point(X, Y - 66) - kain[0]; for (int i = 0; i < kain.Length; i++) { kain[i] += geser; kainLama[i] = kain[i]; } efek.Clear();
    }
    /// Apakah sekarang waktunya ke desktop lain? Kebutuhan badan dan malam selalu berarti pulang.
    bool MauPindah() {
        if (w.Baris == null) return false; int ke = w.Ke; bool adaRumah = w.Asal.AdaRumah && w.Asal.Rumahs.Any(r => r.BisaDimasuki);
        if (ke > 0 && (pesan == "pulang" || pesan == "rumah" || pesan == "balok" || paksa >= 0 || (w.Waktu > tiba + 20 && ((adaRumah && Perlu(.75) >= 0) || w.Waktu > pulangPada || (PerluTidur && w.Waktu > terjaga))))) { sasaran = 0; diundang = false; }
        if (sasaran >= w.Baris.Semua.Count) sasaran = w.Baris.Semua.Count - 1; if (sasaran == ke) sasaran = -1; return sasaran >= 0;
    }
    /// Kadang-kadang menyusup sendiri: lebih suka ke desktop yang sedang dilihat pengguna. Paling banyak dua yang merantau, yang lain tetap di rumah.
    double SukaNyusup() { var b = w.Baris; if (b == null || b.Semua.Count < 2 || w.Malam || w.Waktu < b.JedaNyusup || Perlu(.5) >= 0 || w.Pencuri != null) return 0; if (w.Ke == 0 && b.Tokohs.Count(t => t.w != b.Asal || t.sasaran > 0) >= 2) return 0; return b.Dilihat != w.Ke ? 3 : w.Ke == 0 ? 1.4 : .6; }
    IEnumerator NyusupSendiri() { var b = w.Baris; b.JedaNyusup = w.Waktu + w.Acak(50, 110); int ke = w.Ke, n = b.Semua.Count; sasaran = b.Dilihat != ke && b.Dilihat < n && w.R.Next(4) > 0 ? b.Dilihat : ke + 1 < n && (ke == 0 || w.R.Next(3) > 0) ? ke + 1 : ke - 1; diundang = false; cobaPintu = 0; yield return null; }

    IEnumerator Nyusup(bool kanan) {
        if (Y < w.Lantai - 5 && cobaTurun++ < 6) { yield return Jalankan(new Langkah { Apa = "turun" }); if (Di != null && Y < w.Lantai - 5) { Y += 4; Di = null; } yield break; } cobaTurun = 0;
        var p = w.Pintu(kanan); if (p == null || ++cobaPintu > 6) { sasaran = -1; cobaPintu = 0; yield break; }
        memimpin = true; int arah = kanan ? 1 : -1; double depan = p.Tengah - arah * 66; int akhir = sasaran; Catat("nyusup"); if (w.Ke == 0 && akhir > 0) Ucap(new[] { "Ssst. Aku mau mengintip Desktop " + (akhir + 1) + ".", "Desktop " + (akhir + 1) + " ada apa, ya?", "Aku jalan-jalan sebentar, ya." }[w.R.Next(3)]); else if (akhir == 0) Ucap(new[] { "Aku pulang dulu.", "Waktunya kembali ke Desktop 1." }[w.R.Next(2)]);
        for (int i = 0; i < 5 && Di != null && Math.Abs(depan - X) > 6; i++) yield return Pergi(depan, false); if (Di == null || Math.Abs(depan - X) > 9 || Y < w.Lantai - 5) yield break;
        if (akhir > 0) { Hadap = -arah; laju = 11; mau = P(.16, -.1, .2, .35, -.15, .35, .7, 1.5, .4, 1.6); yield return Tunggu(.55); } // menoleh dulu: ada yang melihat?
        Hadap = arah; laju = 15; mau = P(.12, -.05, .22, .15, -.12, .12, 1.35, .25, -.1, .4); yield return Tunggu(.22); double sabar = 3; while (!p.Terbuka && sabar > 0 && Di != null) { p.Tahan(3.2); sabar -= dt; yield return null; } if (Di == null || !p.Terbuka) yield break; // tangan di gagang, lalu pintunya terbuka
        p.Tahan(3.2); yield return KeAmbang(p, depan, arah, true); if (Di == null || w.Pintu(kanan) != p) { tembus = 0; ambangKini = null; yield break; }
        // sungguh pindah: mulai baris ini ia ada di dunia sebelah
        p.Tahan(.35); int tuju = w.Ke + arah; if (tuju < 0 || tuju >= w.Baris.Semua.Count) { tembus = 0; ambangKini = null; yield break; } var sebelah = w.Baris.Semua[tuju]; var q = sebelah.Pintu(!kanan); if (q == null) { tembus = 0; ambangKini = null; yield break; }
        PindahDunia(sebelah, q.Tengah); tiba = w.Waktu; ambangKini = q; tembus = 1; Catat("tiba di desktop lain"); Hadap = arah; sabar = 3; while (!q.Terbuka && sabar > 0) { q.Tahan(2.2); sabar -= dt; yield return null; }
        q.Tahan(1.9); yield return KeAmbang(q, q.Tengah + arah * 66, arah, false); tembus = 0; ambangKini = null; cobaPintu = 0; q.Tahan(.25); if (Di == null) yield break;
        if (w.Ke == akhir) { sasaran = -1; pulangPada = akhir == 0 ? double.MaxValue : w.Waktu + (diundang ? 200 : w.Acak(60, 140)); jedaRumah = w.Waktu + 20; for (int i = 0; i < 2 && akhir > 0; i++) { Hadap = -Hadap; laju = 10; mau = P(.05, -.12, .14, .1, -.14, .1, i == 0 ? 2.3 : .1, 1.7, -.1, .3); yield return Tunggu(.6); } mau = Diri; Ucap(akhir == 0 ? new[] { "Aku sudah pulang!", "Rumah, akhirnya." }[w.R.Next(2)] : w.Baris.Dilihat == akhir ? new[] { "Cilukba! Ini Desktop " + (akhir + 1) + ", kan?", "Ketemu! Kamu di sini rupanya." }[w.R.Next(2)] : "Wah, Desktop " + (akhir + 1) + "!"); Rasakan(akhir == 0 ? 1 : 7, 8); }
        memimpin = false;
    }
    /// Melangkah melewati ambang pintu, masuk atau keluar.
    IEnumerator KeAmbang(PintuDesktop p, double sisi, int arah, bool masuk) {
        ambangKini = p; double dalamnya = p.Tengah + (masuk ? arah : -arah) * 7, dari = masuk ? sisi : dalamnya, ke = masuk ? dalamnya : sisi, panjang = Math.Abs(ke - dari), jalan = 0; Hadap = arah; X = dari;
        while (jalan < panjang && Di != null) { double g = Math.Min(panjang - jalan, 52 * dt); jalan += g; X = dari + arah * jalan; Langkahkan(g, false); double s = Math.Sin(w.Waktu * 7) * .08; mau = P(.34, -.3, mau[2], mau[3], mau[4], mau[5], .8 + s, 1.3, .5 - s, 1.4); double d = Math.Abs(dalamnya - X), q = 1 - Jepit(d / 46, 0, 1); tembus = Math.Max(.001, q); yield return null; }
        if (!masuk) mau = Diri;
    }
    /// Badan yang sedang melewati ambang: makin ke dalam makin kecil, tertutup kusen, lalu hilang di cahaya lorongnya.
    void GambarTembus(DrawingContext d) {
        var a = ambangKini.Ambang; double q = tembus, kiri = Math.Min(a[0].X, a[1].X), kanan = Math.Max(a[0].X, a[1].X); bool diKanan = ambangKini.Kanan; if (q >= 1) return; var lubang = new StreamGeometry(); using (var g = lubang.Open()) { g.BeginFigure(a[0], true, true); g.PolyLineTo(new[] { a[1], a[2], a[3] }, true, false); } Geometry potong = lubang;
        if (q < .62) { var luar = new RectangleGeometry(diKanan ? new Rect(kiri - 400, a[0].Y - 500, 401, 900) : new Rect(kanan - 1, a[0].Y - 500, 401, 900)); potong = Geometry.Combine(lubang, luar, GeometryCombineMode.Union, null); }
        double s = 1 - .2 * q, naik = ambangKini.Naik * Math.Min(1, q * 2.2); d.PushClip(potong); d.PushOpacity(q < .7 ? 1 : (1 - q) / .3); d.PushTransform(new TranslateTransform(0, -naik)); d.PushTransform(new ScaleTransform(s, s, X, Y)); Gambarkan(d); d.Pop(); d.Pop(); d.Pop(); d.Pop();
    }
}
