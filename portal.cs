// Folder portal di sisi kanan Desktop 1, pintu masuk ke permainan Dunia Balok (program Rust di balok3d/).
// Tokoh yang diajak main sungguh masuk ke sana: selama ikut main ia tidak ada di desktop, dan ia kembali lewat portal yang sama.
using System; using System.Collections; using System.Collections.Generic; using System.Diagnostics; using System.IO; using System.Linq; using System.Text; using System.Windows; using System.Windows.Controls; using System.Windows.Media; using System.Windows.Media.Imaging;

public partial class Dunia { public FolderPortal Portal { get { return Bendas.OfType<FolderPortal>().FirstOrDefault(); } } /** Permainannya sedang terbuka. */ public bool BalokBuka; }

public class FolderPortal : Benda, IMenetap {
    public const int U = 4, Kol = 54, Bar = 60; public const double Lebar = Kol * U, Tinggi = Bar * U; readonly Dunia w; double ukuran = 1, sinar = -1; int bingkai = -1, sorot; bool segar = true; static int[] dasar; readonly WriteableBitmap papan = new WriteableBitmap(Kol, Bar, 96, 96, PixelFormats.Bgra32, null);
    public bool Terbuka = true; public bool Belakang { get; private set; }
    public FolderPortal(Dunia d) { w = d; }
    double Kiri { get { return w.L - Lebar - 18; } } double Atas { get { return Math.Max(70, w.Lantai - 200 - Tinggi); } }
    public double Tengah { get { return Kiri + Lebar / 2; } } /** Ketinggian telapak saat tokoh berada di tengah portal. */ public double Mulut { get { return Atas + 146; } }
    static readonly Rect ajak = new Rect(16, 166, 184, 32), sendiri = new Rect(16, 203, 184, 28), kecilkan = new Rect(172, 0, 44, 36), lubang = new Rect(48, 48, 120, 112);
    public void Halangi(IEnumerable<Rect> jendela) { var b = Kotak(); Belakang = jendela.Any(j => j.IntersectsWith(b)); }
    public override Rect Kotak() { return new Rect(Kiri, Atas, Lebar, Tinggi); }
    public void Langkah(double dt) { ukuran += ((Terbuka ? 1 : .4) - ukuran) * (1 - Math.Exp(-16 * dt)); if (Math.Abs(ukuran - (Terbuka ? 1 : .4)) < .004) ukuran = Terbuka ? 1 : .4; }
    /// Cahaya dari portal sampai ke lantai, selama ada yang naik atau turun.
    public void Sinari(double detik) { sinar = Math.Max(sinar, w.Waktu + detik); if (!w.Bendas.OfType<Sinar>().Any()) w.Bendas.Add(new Sinar(w, this)); } public bool Bersinar { get { return w.Waktu < sinar; } }
    bool Bergerak { get { return ukuran != 1 && ukuran != .4; } }
    /// Pusarannya cukup 12 gambar per detik, dan diam kalau tertutup jendela.
    public override bool Berubah { get { int b = (int)(w.Waktu * 12); if (Bergerak || segar || (b != bingkai && !Belakang && Terbuka)) { bingkai = b; segar = false; return true; } return false; } }
    int Kena(Point p) { p = new Point(p.X - Kiri, p.Y - Atas); return !Terbuka ? 4 : ajak.Contains(p) ? 1 : sendiri.Contains(p) || lubang.Contains(p) ? 2 : kecilkan.Contains(p) ? 3 : 0; }
    public void Sorot(Point p) { int s = Kena(p); if (s != sorot) { sorot = s; segar = true; } } public void Lepas() { sorot = 0; segar = true; }
    /// 1 = ajak main, 2 = masuk sendiri, 0 = tidak ada (foldernya dibuka atau dikecilkan).
    public int Klik(Point p) { int s = Kena(p); if (s >= 3) { Terbuka = !Terbuka; sorot = 0; segar = true; return 0; } return s; }

    // ---------- gambarnya dibuat titik demi titik, rancangan sendiri ----------
    static double Butir(int x, int y, int b) { unchecked { uint n = (uint)(x * 374761393 + y * 668265263 + b * 974711); n = (n ^ (n >> 13)) * 1274126177; return ((n ^ (n >> 16)) & 1023) / 1023.0; } }
    static int Gelap(int c, double q) { Func<int, int> f = s => Math.Max(0, Math.Min(255, (int)((c >> s & 255) * q))); return unchecked((int)0xff000000) | f(16) << 16 | f(8) << 8 | f(0); }
    static int[] Lukis() {
        var d = new int[Kol * Bar]; Action<int, int, int> t = (x, y, c) => { if (x >= 0 && y >= 0 && x < Kol && y < Bar) d[y * Kol + x] = c | unchecked((int)0xff000000); };
        for (int y = 0; y < 9; y++) for (int x = 0; x < 26; x++) if (!((x == 0 || x == 25) && y == 0)) t(x, y, y == 0 || x == 0 || x == 25 ? 0x211c2b : Gelap(0xd69e52, .97 + Butir(x / 2, y / 2, 1) * .06)); // lidah folder
        for (int y = 8; y < Bar; y++) for (int x = 0; x < Kol; x++) { if ((x == 0 || x == Kol - 1) && (y == 8 || y == Bar - 1)) continue; bool tepi = x == 0 || x == Kol - 1 || y == 8 || y == Bar - 1; t(x, y, tepi ? 0x211c2b : Gelap(y < 11 ? 0xfae2ac : 0xf0cd8a, .97 + Butir(x / 3, y / 2, 7) * .05)); } // kertas tebal
        foreach (var sisi in new[] { -1, 1 }) for (int n = 0; n <= 120; n++) { double q = n / 120.0, cx = 26.5 + sisi * (15.5 - 18.5 * q), cy = 41 - 38 * q; int c = q < .1 ? 0xe58a9a : q < .17 ? 0xd9dee6 : q < .8 ? (sisi < 0 ? 0xee9440 : 0x4f9e57) : q < .94 ? 0xf2d3a0 : 0x211c2b; double r = q < .8 ? 1.7 : 1.7 * (1.05 - q) / .25; for (int y = -3; y <= 3; y++) for (int x = -3; x <= 3; x++) { double e = Math.Sqrt(x * x + y * y); int px = (int)Math.Round(cx) + x, py = (int)Math.Round(cy) + y; if (e <= r) t(px, py, c); else if (e <= r + 1 && py >= 0 && py < Bar && (d[py * Kol + px] & 0xffffff) != 0xee9440 && (d[py * Kol + px] & 0xffffff) != 0x4f9e57 && (d[py * Kol + px] & 0xffffff) != 0xf2d3a0 && (d[py * Kol + px] & 0xffffff) != 0xe58a9a && (d[py * Kol + px] & 0xffffff) != 0xd9dee6) t(px, py, 0x211c2b); } } // dua pensil bersandar
        for (int y = 12; y < 40; y++) for (int x = 12; x < 42; x++) { double r = Jauh(x, y); if (r < 1.27) t(x, y, r < 1.12 && r >= 1 ? 0xeafff8 : 0x211c2b); }
        return d;
    }
    static readonly int[] tinta = { 0x143350, 0x1b5a72, 0x248f97, 0x35c9c0, 0x9be8d6, 0xfff1cf }; static double Jauh(int x, int y) { double a = (x - 26.5) / 10.6, b = (y - 25.5) / 10.6; return Math.Sqrt(a * a + b * b); }
    void Pusar(double t) {
        if (dasar == null) dasar = Lukis(); papan.WritePixels(new Int32Rect(0, 0, Kol, Bar), dasar, Kol * 4, 0); var q = new int[22 * 20];
        for (int y = 0; y < 20; y++) for (int x = 0; x < 22; x++) { double u = (x - 10.5) / 11, v = (y - 9.5) / 10, r = Math.Sqrt(u * u + v * v), a = Math.Atan2(v, u); double n = Math.Sin(a * 2 + r * 7 - t * 2.3) * .5 + Math.Sin(a * 3 - r * 5 + t * 1.6) * .28 + Butir(x, y, (int)(t * 3)) * .22 + (1 - r) * .75; q[y * 22 + x] = Jauh(x + 16, y + 16) >= 1 ? dasar[(y + 16) * Kol + x + 16] : tinta[Math.Max(0, Math.Min(5, (int)((n + .75) * 2.6)))] | unchecked((int)0xff000000); }
        papan.WritePixels(new Int32Rect(16, 16, 22, 20), q, 22 * 4, 0);
    }
    static void Tombol(DrawingContext d, Rect r, string s, bool utama, bool kena) { d.DrawRectangle(Warna("#211c2b"), null, new Rect(r.X - 3, r.Y - 3, r.Width + 6, r.Height + 6)); d.DrawRectangle(Warna(utama ? kena ? "#ffb868" : "#ee9440" : kena ? "#ffffff" : "#fdf4e0"), null, r); d.DrawRectangle(new SolidColorBrush(Color.FromArgb(80, 255, 255, 255)), null, new Rect(r.X, r.Y, r.Width, 3)); d.DrawRectangle(new SolidColorBrush(Color.FromArgb(70, 0, 0, 0)), null, new Rect(r.X, r.Bottom - 3, r.Width, 3)); var t = Tokoh.Teks(Kata.T(s), utama ? 16.5 : 14); t.SetForegroundBrush(Warna("#211c2b")); d.DrawText(t, new Point(r.X + (r.Width - t.Width) / 2, r.Y + (r.Height - t.Height) / 2)); }
    public override void Gambar(DrawingContext d) {
        Pusar(w.Waktu); d.PushTransform(new ScaleTransform(ukuran, ukuran, Kiri + Lebar, Atas + Tinggi)); d.PushTransform(new TranslateTransform(Kiri, Atas)); d.DrawImage(papan, new Rect(0, 0, Lebar, Tinggi));
        if (ukuran > .95) { var j = Tokoh.Teks(Kata.T("Dunia Balok"), 14); j.SetForegroundBrush(Warna("#211c2b")); d.DrawText(j, new Point(9, 7)); Tombol(d, ajak, "Ajak main", true, sorot == 1); Tombol(d, sendiri, w.BalokBuka ? "Lihat gamenya" : "Main sendiri", false, sorot == 2); d.DrawRectangle(Warna(sorot == 3 ? "#ee9440" : "#211c2b"), null, new Rect(188, 38, 14, 4)); }
        d.Pop(); d.Pop();
    }
}

/// Cahaya lembut dari portal ke lantai, dengan titik-titik yang melayang naik.
public class Sinar : Benda {
    readonly Dunia w; readonly FolderPortal p; double kuat; public Sinar(Dunia d, FolderPortal f) { w = d; p = f; }
    public void Langkah(double dt) { kuat = Math.Max(0, Math.Min(1, kuat + (p.Bersinar ? dt : -dt) / .3)); if (kuat <= 0 && !p.Bersinar) Mati = true; }
    double Dari { get { return p.Kotak().Bottom - 4; } } public override Rect Kotak() { return new Rect(p.Tengah - 78, Dari, 156, Math.Max(20, w.Lantai - Dari)); }
    public override void Gambar(DrawingContext d) {
        var k = Kotak(); var g = new StreamGeometry(); using (var c = g.Open()) { c.BeginFigure(new Point(p.Tengah - 36, k.Y), true, true); c.LineTo(new Point(p.Tengah + 36, k.Y), false, false); c.LineTo(new Point(k.Right, k.Bottom), false, false); c.LineTo(new Point(k.X, k.Bottom), false, false); }
        d.DrawGeometry(new LinearGradientBrush(Color.FromArgb((byte)(150 * kuat), 53, 201, 192), Color.FromArgb((byte)(26 * kuat), 255, 241, 207), 90), null, g);
        for (int i = 0; i < 16; i++) { double u = (w.Waktu * (.32 + i % 5 * .07) + i * .137) % 1, x = p.Tengah + Math.Sin(i * 2.4 + w.Waktu) * (70 - 38 * u), y = k.Bottom - u * k.Height; d.DrawRectangle(new SolidColorBrush(Color.FromArgb((byte)(210 * kuat * Math.Sin(u * Math.PI)), 234, 255, 248)), null, new Rect(Math.Round(x / 4) * 4, Math.Round(y / 4) * 4, 4, 4)); }
    }
}

public partial class Tokoh {
    /// Bukan nomor rumah: sedang ikut main di dalam Dunia Balok.
    public const int DiBalok = 90; int cobaMain; public bool IkutBalok { get { return DiRumah == DiBalok; } }
    /// Kabar dari permainan: ia sudah keluar dari sana.
    public void PulangBalok() { if (IkutBalok) keluarkan = true; } public bool MauPulangBalok { get { return keluarkan; } }
    IEnumerator IkutMain() {
        var p = w.Portal; if (p == null || !w.BalokBuka) yield break; Catat("ikut main"); memimpin = true; if (cobaMain == 0 && !w.Bendas.OfType<Balon>().Any()) Ucap(new[] { "Aku ikut main!", "Asyik, dunia balok!", "Tunggu, aku ikut!" }[w.R.Next(3)]);
        double tx = p.Tengah + (Nomor % 5 - 2) * 16; for (int i = 0; i < 5 && Di != null && Math.Abs(tx - X) > 8; i++) yield return Pergi(tx, i == 0 && Math.Abs(tx - X) > 420); if (!w.BalokBuka || w.Portal != p) { cobaMain = 0; yield break; }
        if (Di == null || Math.Abs(tx - X) > 10 || Y < w.Lantai - 5) { if (++cobaMain < 5) pesan = "balok"; else cobaMain = 0; yield break; } cobaMain = 0;
        p.Sinari(2); laju = 12; mau = P(-.1, -.45, .14, .1, -.12, .1, 2.2, .5, .3, .3); yield return Tunggu(.4); if (Di == null) yield break;
        double x0 = X, y0 = Y, q = 0; panjat = true; Di = null; Vx = Vy = 0; while (q < 1) { q = Math.Min(1, q + dt / 1.3); p.Sinari(.4); Melayang(x0, y0, p.Tengah, p.Mulut, q); dalam = Math.Max(0, (q - .74) / .26); yield return null; }
        w.Bendas.Add(new Asap(X, Y - 46)); yield return DiDalamMain();
    }
    /// Dipilih pengguna untuk dimainkannya sendiri: seketika itu juga hilang dari desktop, dari rumahnya, atau dari desktop lain, karena sekarang ia ada di dalam permainan.
    public bool Dimainkan() {
        if (Dihapus || Mati) return false; if (IkutBalok) { keluarkan = false; pesan = null; return true; }
        Rebut(); Mulai(DiDalamMain()); DiRumah = DiBalok; keluarkan = false; return true;
    }
    IEnumerator DiDalamMain() {
        // ---- di dalam permainan. Program mengabarkan namanya ke sana, dan di desktop ia sungguh tidak ada.
        double q; panjat = true; Di = null; DiRumah = DiBalok; keluarkan = false; Vx = Vy = 0; Catat("main Dunia Balok"); while (w.BalokBuka && !keluarkan && pesan == null) yield return null; if (!w.BalokBuka) yield return Tunggu(.1 + Nomor % 5 * .45);
        var p = w.Portal; double tengah = p != null ? p.Tengah : w.L - 126, mulut = p != null ? p.Mulut : w.Lantai - 294; DiRumah = -1; keluarkan = false; X = tengah; Y = mulut; dalam = 1; Catat("pulang dari Dunia Balok"); double x1 = tengah - 30 - Nomor % 5 * 38; q = 0;
        while (q < 1) { q = Math.Min(1, q + dt / 1.1); if (p != null) p.Sinari(.3); Melayang(tengah, mulut, x1, w.Lantai, q); dalam = Math.Max(0, 1 - q / .3); yield return null; }
        dalam = 0; X = x1; Y = w.Lantai; Di = w.Plats.FirstOrDefault(a => a.Id == IntPtr.Zero); panjat = memimpin = false; mau = Jongkok; laju = 20; Rasakan(1, 25); Rasa[4] = 0; jedaRumah = w.Waktu + 20; Bangunkan(12); yield return Tunggu(.22); mau = Diri; if (!w.Bendas.OfType<Balon>().Any()) Ucap(new[] { "Seru!", "Tadi semuanya kotak, lho.", "Kapan-kapan main lagi, ya." }[w.R.Next(3)]); yield return Tunggu(.5);
    }
    void Melayang(double x0, double y0, double x1, double y1, double q) { double e = q * q * (3 - 2 * q), s = Math.Sin(w.Waktu * 6 + Nomor); X = x0 + (x1 - x0) * e + Math.Sin(q * Math.PI * 3) * 12 * (1 - q) * q * 4; Y = y0 + (y1 - y0) * e; laju = 9; mau = P(.12 * s, -.1, .5 + .28 * s, .5, -.35 - .28 * s, .6, 1.9 + .35 * s, .45, -1.7 + .35 * s, .45); }
}

public partial class Program {
    static Process balok; static readonly HashSet<int> diBalok = new HashSet<int>(); static readonly System.Collections.Concurrent.ConcurrentQueue<string> kabarBalok = new System.Collections.Concurrent.ConcurrentQueue<string>(); static readonly string exeBalok = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "DuniaBalok.exe"), tanpaPortal = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "tanpa-portal.txt"), pintasanBalok = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "Dunia Balok.lnk"); static bool diajakMain; static double balokTutup;
    /// Ikon folder "Dunia Balok" di desktop. Membukanya langsung menampilkan gerbangnya, dan folder di tepi layar tidak perlu lagi.
    static bool FolderDesktop { get { return File.Exists(pintasanBalok); } }
    static object Pintasan(string lnk, out Type jenis) { jenis = Type.GetTypeFromProgID("WScript.Shell"); return jenis.InvokeMember("CreateShortcut", System.Reflection.BindingFlags.InvokeMethod, null, Activator.CreateInstance(jenis), new object[] { lnk }); }
    /// Hanya ikon yang menuju program ini yang boleh diganti atau dihapus.
    static bool MilikKita(string lnk) { Type j; var l = Pintasan(lnk, out j); return string.Equals(Path.GetFileName((string)l.GetType().InvokeMember("TargetPath", System.Reflection.BindingFlags.GetProperty, null, l, null)), "CoretanHidup.exe", StringComparison.OrdinalIgnoreCase); }
    public static bool PasangFolder(string lnk, string exe, bool mau) {
        try {
            if (File.Exists(lnk) && !MilikKita(lnk)) return false; if (!mau) { File.Delete(lnk); return true; }
            var folder = Path.GetDirectoryName(exe); var ikon = Path.Combine(folder, "dunia-balok", "ikon-folder.ico"); Directory.CreateDirectory(Path.GetDirectoryName(ikon)); using (var a = typeof(Program).Assembly.GetManifestResourceStream("folder.ico")) using (var b = File.Create(ikon)) a.CopyTo(b);
            Type j; var l = Pintasan(lnk, out j); Action<string, object> atur = (n, v) => l.GetType().InvokeMember(n, System.Reflection.BindingFlags.SetProperty, null, l, new[] { v }); atur("TargetPath", exe); atur("Arguments", "--balok"); atur("WorkingDirectory", folder); atur("IconLocation", ikon + ",0"); atur("Description", Kata.T("Buka gerbang Dunia Balok")); l.GetType().InvokeMember("Save", System.Reflection.BindingFlags.InvokeMethod, null, l, null); return File.Exists(lnk);
        } catch (IOException) { return false; } catch (UnauthorizedAccessException) { return false; } catch (System.Runtime.InteropServices.COMException) { return false; } catch (System.Reflection.TargetInvocationException) { return false; }
    }
    static void GantiFolder(bool mau) { if (!PasangFolder(pintasanBalok, System.Reflection.Assembly.GetExecutingAssembly().Location, mau)) BicaraBalok("Ikonnya tidak bisa diubah. Coba lagi, ya."); AturPortal(false); }
    static void AturPortal(bool ganti) { if (ganti) try { if (File.Exists(tanpaPortal)) File.Delete(tanpaPortal); else File.WriteAllText(tanpaPortal, "Selama berkas ini ada, folder portal tidak ditampilkan."); } catch (IOException) { } catch (UnauthorizedAccessException) { } bool mau = (!File.Exists(tanpaPortal) && !FolderDesktop) || (diajakMain && w.BalokBuka); var p = w.Portal; if (mau && p == null) w.Bendas.Insert(0, new FolderPortal(w)); else if (!mau && p != null) w.Bendas.Remove(p); }
    static void BicaraBalok(string s) { var c = DC.Claude ?? DC.Tokohs.FirstOrDefault(t => !t.Dihapus && t.DiRumah < 0); if (c != null) c.Ucap(s); }
    static bool BukaBalok(bool gerbang = false) {
        if (balok != null && !balok.HasExited) { KirimBalok("B 1"); return true; } if (!File.Exists(exeBalok)) { BicaraBalok("DuniaBalok.exe tidak ada di foldernya."); return false; }
        try {
            string s; while (kabarBalok.TryDequeue(out s)) { } var p = new Process { StartInfo = new ProcessStartInfo(exeBalok, gerbang ? "--sambung --gerbang" : "--sambung") { UseShellExecute = false, RedirectStandardInput = true, RedirectStandardOutput = true, StandardOutputEncoding = Encoding.UTF8, WorkingDirectory = Path.GetDirectoryName(exeBalok) } }; p.StartInfo.EnvironmentVariables["CORETAN_BAHASA"] = Kata.Inggris ? "en" : "id";
            p.OutputDataReceived += (o, e) => { if (e.Data != null && e.Data.Length < 60 && kabarBalok.Count < 500) kabarBalok.Enqueue(e.Data); }; p.Start(); p.BeginOutputReadLine(); balok = p; daftarKini = null; daftarLalu = -9; diBalok.Clear(); w.BalokBuka = true; AturPortal(false); return true;
        } catch (System.ComponentModel.Win32Exception) { BicaraBalok("Portalnya macet. Coba lagi, ya."); return false; }
    }
    static string daftarKini; static double daftarLalu;
    static string Kartu(Tokoh t) { return t.Nomor + "," + NamaAman(t.Nama) + "," + t.C.Warna.TrimStart('#') + "," + t.C.Hias; }
    /// Semua tokoh di semua desktop, untuk layar pilih tokoh di permainan.
    public static string DaftarBalok(IEnumerable<Tokoh> semua) { return "G " + string.Join(";", semua.Where(t => !t.Dihapus && !t.Mati).OrderBy(t => t.Nomor).Take(60).Select(Kartu)); }
    static void KirimBalok(string s) { try { var b = Encoding.UTF8.GetBytes(s + "\n"); var a = balok.StandardInput.BaseStream; a.Write(b, 0, b.Length); a.Flush(); } catch (IOException) { } catch (InvalidOperationException) { } }
    static void AjakMain(Tokoh satu) { if (!BukaBalok()) return; diajakMain = true; AturPortal(false); foreach (var t in satu != null ? new List<Tokoh> { satu } : baris.Tokohs.Where(t => !t.Dihapus && !t.IkutBalok).Take(8).ToList()) if (!t.IkutBalok) t.Pesan("balok"); }
    /// Yang benar adalah desktop: siapa pun yang sedang di dalam portal ada di permainan, dan yang tidak, tidak.
    static void UrusBalok() {
        if (balok == null) { if (diajakMain && w.Waktu > balokTutup + 6 && !DC.Tokohs.Any(t => t.IkutBalok)) { diajakMain = false; AturPortal(false); } return; } if (balok.HasExited) { balok.Dispose(); balok = null; diBalok.Clear(); w.BalokBuka = false; balokTutup = w.Waktu; return; }
        string s; while (kabarBalok.TryDequeue(out s)) { var k = s.Split(' '); int n; if (k.Length != 2 || !int.TryParse(k[1], out n)) continue; if (k[0] == "A") AjakMain(null); else if (k[0] == "M") { var t = baris.Tokohs.FirstOrDefault(x => x.Nomor == n); if (t == null || !t.Dimainkan()) KirimBalok("K " + n); } else if (k[0] == "P") { diBalok.Remove(n); var t = w.Tokohs.FirstOrDefault(x => x.Nomor == n); if (t != null) t.PulangBalok(); } }
        if (w.Waktu > daftarLalu + 1 || w.Waktu < daftarLalu) { daftarLalu = w.Waktu; s = DaftarBalok(baris.Tokohs); if (s != daftarKini) { daftarKini = s; KirimBalok(s); } }
        foreach (var t in w.Tokohs) if (t.IkutBalok && !t.Dihapus && !t.MauPulangBalok && diBalok.Add(t.Nomor)) KirimBalok("T " + Kartu(t)); foreach (var n in diBalok.Where(n => !w.Tokohs.Any(t => t.Nomor == n && t.IkutBalok && !t.Dihapus)).ToList()) { diBalok.Remove(n); KirimBalok("K " + n); }
    }
    static void HubungkanPortal(Jendela j, FolderPortal p) {
        Func<System.Windows.Input.MouseEventArgs, Point> di = e => { var a = e.GetPosition(j.K); var k = p.Kotak(); return new Point(a.X + k.X, a.Y + k.Y); }; Action<int> kerjakan = n => { if (n == 1) AjakMain(null); else if (n == 2) BukaBalok(); };
        j.Cursor = System.Windows.Input.Cursors.Hand; j.MouseMove += (o, e) => p.Sorot(di(e)); j.MouseLeave += delegate { p.Lepas(); }; j.MouseLeftButtonUp += (o, e) => kerjakan(p.Klik(di(e))); j.MouseEnter += delegate { j.ToolTip = Kata.T(p.Terbuka ? "Portal ke Dunia Balok. Ajak main: teman-teman ikut masuk." : "Buka folder portal Dunia Balok"); };
        var m = new ContextMenu(); Action<string, Action> pilih = (s, f) => { var a = new MenuItem { Header = Kata.T(s) }; a.Click += delegate { f(); }; m.Items.Add(a); }; pilih("Ajak main", () => AjakMain(null)); pilih("Main sendiri", () => BukaBalok()); pilih("Panggil semua keluar dari portal", () => { foreach (var t in w.Tokohs) t.PulangBalok(); }); pilih("Pindahkan portal ke ikon di desktop", () => GantiFolder(true)); pilih("Sembunyikan folder portal", () => AturPortal(true)); Jendela.Jaga(m, null); j.ContextMenu = m;
    }
}
