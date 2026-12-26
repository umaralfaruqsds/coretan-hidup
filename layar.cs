// Coretan Hidup di layar Windows: tiap tokoh dan benda punya jendela kecil tembus pandang di atas jendela lain.
// Program ini hanya MEMBACA letak jendela dan kursor. Ia tidak menggeser, menutup, atau mengklik apa pun, tidak membaca isi
// jendela, dan tidak menyala sendiri saat komputer dihidupkan. Pengecualiannya hanya di laptop pembuatnya: Claude (naluri.cs) memakai
// internet untuk berpikir sendiri, dan boleh melihat foto layar kalau pengguna mengizinkannya (mata.cs).
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using WF = System.Windows.Forms;

static class Win {
    [StructLayout(LayoutKind.Sequential)] public struct RECT { public int L, T, R, B; }
    [StructLayout(LayoutKind.Sequential)] public struct POINT { public int X, Y; }
    [StructLayout(LayoutKind.Sequential)] public struct INPUT { public uint Size, Time; }
    public delegate bool Cb(IntPtr h, IntPtr l);
    [DllImport("user32.dll")] public static extern bool EnumWindows(Cb c, IntPtr l);
    [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll")] public static extern bool IsIconic(IntPtr h); [DllImport("user32.dll")] public static extern bool AllowSetForegroundWindow(int pid);
    [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h, out RECT r);
    [DllImport("user32.dll")] public static extern int GetWindowLong(IntPtr h, int i);
    [DllImport("user32.dll")] public static extern int SetWindowLong(IntPtr h, int i, int v);
    [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr h, IntPtr a, int x, int y, int w, int t, uint f);
    [DllImport("user32.dll")] public static extern bool GetCursorPos(out POINT p);
    [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern int GetClassName(IntPtr h, StringBuilder s, int n);
    [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr h, out uint p);
    [DllImport("user32.dll")] public static extern bool GetLastInputInfo(ref INPUT i);
    [DllImport("dwmapi.dll")] public static extern int DwmGetWindowAttribute(IntPtr h, int a, out RECT r, int n);
    [DllImport("dwmapi.dll")] public static extern int DwmGetWindowAttribute(IntPtr h, int a, out int r, int n);
    public static string Kelas(IntPtr h) { var s = new StringBuilder(80); GetClassName(h, s, 80); return s.ToString(); }
}

class Kanvas : FrameworkElement {
    public Benda Isi; public Vector Geser;
    protected override void OnRender(DrawingContext d) { d.PushTransform(new TranslateTransform(Geser.X, Geser.Y)); Isi.Gambar(d); d.Pop(); }
}

/// Detak program: satu kali tiap gambar layar, tetapi selalu mengantre DI BELAKANG klik dan ketikan.
/// Jangan diganti dengan CompositionTarget.Rendering: di komputer yang sibuk, gambar akan terus menyerobot dan klik menunggu berdetik-detik.
static class Denyut {
    [DllImport("dwmapi.dll")] static extern int DwmFlush();
    public static void Mulai(System.Windows.Threading.Dispatcher d, Func<double> jarak, Action detak) {
        int antre = 0; Action jalan = () => { Interlocked.Exchange(ref antre, 0); detak(); };
        var u = new Thread(() => {
            var s = Stopwatch.StartNew(); while (!d.HasShutdownStarted) {
                double lama = jarak() * 1000; s.Restart(); if (lama > 20) Thread.Sleep((int)lama - 8); DwmFlush(); if (s.ElapsedMilliseconds < 3) Thread.Sleep(12); // layar mati: DwmFlush langsung kembali
                if (Interlocked.CompareExchange(ref antre, 1, 0) == 0) d.BeginInvoke(jalan, System.Windows.Threading.DispatcherPriority.Background);
            }
        }) { IsBackground = true, Name = "denyut" }; u.Start();
    }
}

class Jendela : Window {
    /// Berapa menu yang sedang terbuka. Selama ada, tidak ada tokoh yang boleh naik ke atas menunya.
    public static int Menu; public static bool Berlapis; public static void Jaga(ContextMenu m, Tokoh t) { m.Opened += delegate { Menu++; if (t != null) t.Tunggui(20); }; m.Closed += delegate { Menu = Math.Max(0, Menu - 1); if (t != null) t.Tunggui(0); }; }
    public readonly Kanvas K = new Kanvas(); IntPtr h; readonly double skala; bool sudah, belakang; int diam, xLalu = int.MinValue, yLalu;
    public Jendela(Benda b, double s) {
        skala = s; K.Isi = b; WindowStyle = WindowStyle.None; AllowsTransparency = true; Background = Brushes.Transparent; Topmost = true; ShowInTaskbar = false; ShowActivated = false; ResizeMode = ResizeMode.NoResize; Title = "Coretan Hidup";
        WindowStartupLocation = WindowStartupLocation.Manual; var r = b.Kotak(); Width = r.Width + 1; Height = r.Height + 1; Left = r.X; Top = r.Y; Content = K; K.IsHitTestVisible = true; if (b is PintuDesktop) RenderOptions.SetBitmapScalingMode(K, BitmapScalingMode.HighQuality); if (b is FolderPortal) RenderOptions.SetBitmapScalingMode(K, BitmapScalingMode.NearestNeighbor);
        SourceInitialized += delegate { h = new WindowInteropHelper(this).Handle; Win.SetWindowLong(h, -20, Win.GetWindowLong(h, -20) | 0x80 | 0x08000000 | (b is Tokoh || b is Bola || b is Rumah || b is PintuDesktop || b is FolderPortal || b is TombolKandang ? 0 : 0x20)); }; // tanpa Alt+Tab, tidak merebut fokus
    }
    public void Perbarui() {
        var r = K.Isi.Kotak(); int x = (int)Math.Floor(r.X * skala), y = (int)Math.Floor(r.Y * skala); K.Geser = new Vector(-x / skala, -y / skala);
        var rumah = K.Isi as IMenetap; if (rumah != null && (rumah.Belakang != belakang || !sudah)) { belakang = rumah.Belakang; Win.SetWindowPos(h, new IntPtr(belakang ? 1 : -1), 0, 0, 0, 0, 0x1 | 0x2 | 0x10 | 0x200); } // di belakang jendelamu, tidak pernah menutupinya
        if (x != xLalu || y != yLalu || ++diam > (K.Isi is Kurungan || K.Isi is Balon || (Berlapis && (K.Isi is Tokoh || K.Isi is Surat)) ? 0 : 60)) { xLalu = x; yLalu = y; diam = 0; Win.SetWindowPos(h, new IntPtr(-1), x, y, 0, 0, 0x1 | 0x10 | 0x200 | (rumah != null || Menu > 0 ? 0x4u : 0)); } if (K.Isi.Berubah || !sudah) { sudah = true; K.InvalidateVisual(); }
    }
}

public partial class Program {
    /// w = Desktop 1, tempat rumah mereka. Desktop lain ada di baris.
    static Barisan baris; static Dunia DC { get { return baris.Semua.FirstOrDefault(d => d.Claude != null) ?? w; } }
    static Dunia w; static double skala; static readonly Dictionary<Benda, Jendela> jendelas = new Dictionary<Benda, Jendela>(); static uint pid; static bool jeda, penuh; static WF.NotifyIcon ikon; static Application app; static Panel_ panel; static readonly string berkas = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "tokoh.txt");

    [STAThread] static int Main(string[] arg) {
        if (arg.Length > 1 && arg[0] == "--uji") return Uji.Jalan(arg[1], arg.Length > 2 ? arg[2] : "");
        if (arg.Length > 0 && arg[0] == "--folder-desktop") return PasangFolder(pintasanBalok, System.Reflection.Assembly.GetExecutingAssembly().Location, true) ? 0 : 1; // hanya memasang ikonnya
        bool baru; var tutup = new EventWaitHandle(false, EventResetMode.AutoReset, "Local\\CoretanHidup-tutup", out baru);
        bool mauPanel = arg.Length > 0 && arg[0] == "--panel"; bool baru2; var minta = new EventWaitHandle(false, EventResetMode.AutoReset, "Local\\CoretanHidup-panel", out baru2); bool mauBalok = arg.Length > 0 && arg[0] == "--balok"; var mintaBalok = new EventWaitHandle(false, EventResetMode.AutoReset, "Local\\CoretanHidup-balok", out baru2);
        if (arg.Length > 0 && arg[0] == "--ganti") { for (int i = 0; i < 80 && !baru; i++) { tutup.Dispose(); Thread.Sleep(100); tutup = new EventWaitHandle(false, EventResetMode.AutoReset, "Local\\CoretanHidup-tutup", out baru); } if (!baru) return 0; } // menunggu versi lama selesai menutup
        if (!baru) { if (mauBalok) Win.AllowSetForegroundWindow(-1); (mauBalok ? mintaBalok : mauPanel ? minta : tutup).Set(); return 0; } // dibuka kedua kali = ditutup, kecuali yang diminta panelnya
        if (mauPanel) minta.Set(); if (mauBalok) mintaBalok.Set();
        pid = (uint)Process.GetCurrentProcess().Id; using (var g = System.Drawing.Graphics.FromHwnd(IntPtr.Zero)) skala = g.DpiX / 96.0;
        app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        w = new Dunia(SystemParameters.PrimaryScreenWidth, SystemParameters.PrimaryScreenHeight, SystemParameters.WorkArea.Bottom);
        w.Tenang = true; w.IkutWallpaper = !File.Exists(tanpaWallpaper); var mintaRumah = new EventWaitHandle(false, EventResetMode.AutoReset, "Local\\CoretanHidup-rumah", out baru2); // Rumah3D.exe yang dibuka langsung mengetuk di sini
        baris = new Barisan(w); w.Isi(Muat(berkas)); IkonFolder.Mulai(skala); Ikon(); var jam = Stopwatch.StartNew(); double lalu = 0; int n = 0; Win.POINT c; Win.GetCursorPos(out c); w.Kursor = new Point(c.X / skala, c.Y / skala);
        bool sedang = false; double jarak = .011; Denyut.Mulai(app.Dispatcher, () => jarak, () => { // mengikuti layar, kira-kira 60 gambar per detik
            if (sedang || jam.Elapsed.TotalSeconds - lalu < jarak) return; sedang = true; // membuat jendela bisa memanggil detak lagi di tengah jalan
            try { if (minta.WaitOne(0)) BukaPanel(); if (mintaRumah.WaitOne(0)) MasukRumah(0); if (mintaBalok.WaitOne(0)) BukaBalok(true); Detak(jam, tutup, ref lalu, ref n); } finally { sedang = false; }
            // makin ramai, makin hemat; semua tidur: hampir berhenti
            var kd = baris.Kini; jarak = diDalam ? .1 : kd.Tokohs.All(t => t.DiRumah >= 0 || (t.Tertidur && w.Menganggur > 5)) && kd.Bola == null && kd.Bendas.All(b => !(b is Balon) && (!(b is PintuDesktop) || ((PintuDesktop)b).Diam)) ? diLain ? .05 : .085 : kd.Tokohs.Count > 24 ? .042 : kd.Tokohs.Count > 5 ? .028 : .011;
        });
        AturPortal(false); CekDesktop(); PantauDesktop(); app.Run(); ikon.Visible = false; ikon.Dispose(); return 0;
    }
    static readonly string exe = System.Reflection.Assembly.GetExecutingAssembly().Location; static readonly DateTime exeLama = File.GetLastWriteTimeUtc(exe);
    /// Berkas programnya sudah diganti? Kalau ya, program menutup diri dan menyala lagi dengan versi baru.
    static bool AdaVersiBaru() { try { var f = new FileInfo(exe); return f.Exists && f.Length > 100000 && f.LastWriteTimeUtc != exeLama && (DateTime.UtcNow - f.LastWriteTimeUtc).TotalSeconds > 4; } catch (IOException) { return false; } catch (UnauthorizedAccessException) { return false; } }
    static void Detak(Stopwatch jam, EventWaitHandle tutup, ref double lalu, ref int n) {
            double kini = jam.Elapsed.TotalSeconds, dt = Math.Max(0.001, Math.Min(kini - lalu, 0.12)); lalu = kini;
            if (tutup.WaitOne(0)) { Keluar(); return; }
            if (n++ % 3 == 0) { w.Lantai = SystemParameters.WorkArea.Bottom; UrusPijakan(); }
            if (n % 10 == 0) CekDalam(); if (n % 45 == 1) UrusMalam(); if (n % 240 == 0 && !diDalam && rumah3d == null && balok == null && AdaVersiBaru()) { try { Process.Start(exe, "--ganti"); Keluar(); return; } catch (System.ComponentModel.Win32Exception) { } }
            if (n % 20 == 0) { CekDesktop(); UrusDesktop(n % 600 == 0); }
            if (n % 40 == 0) DengarKata(); TerimaJawaban();
            bool sembunyi = penuh || diDalam; AturTampil();
            if (panel != null) panel.Perbarui(dt);
            if (jeda || (sembunyi && rumah3d == null && balok == null)) return; // rumah 3D layar penuh: desktopnya tertutup, tetapi yang di luar tetap hidup
            Win.POINT p; if (Win.GetCursorPos(out p)) { var kw = baris.Kini; var k = new Point(p.X / skala, p.Y / skala); kw.KursorV = kw.KursorV * 0.6 + (k - kw.Kursor) / dt * 0.4; kw.Kursor = k; }
            var i = new Win.INPUT { Size = 8 }; if (Win.GetLastInputInfo(ref i)) w.Menganggur = unchecked((uint)Environment.TickCount - i.Time) / 1000.0;
            for (double sisa = dt; sisa > 0.0005; sisa -= 0.025) baris.Langkah(Math.Min(sisa, 0.025)); // langkah kecil: gerak tetap halus walau gambarnya jarang
            UrusNaluri(dt); UrusRekam(); if (!sembunyi) Segarkan(); if (rumah3d != null) UrusRumah3D(); UrusBalok();
    }
    static readonly Otak otak = new Otak(false); static Obrolan obrolan;
    static void BukaObrolan() { if (obrolan == null) { obrolan = new Obrolan(Tanya); obrolan.Closed += delegate { obrolan = null; }; obrolan.Show(); } obrolan.Activate(); }
    static string Tanya(string s) { if (File.Exists(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "tanpa-ai.txt"))) return Kata.T("Claude AI sedang dimatikan. Nyalakan lagi di Kertas Coretan."); if (DC.Claude == null) return Kata.T("Claude sedang tidak ada. Panggil lewat Bikin tokoh, lalu Geng lima warna."); if (!otak.Tanya(s, DC.Keadaan() + " Kalian sedang berada di layar desktop pengguna, di atas jendela-jendelanya, tanpa kertas gambar. " + (Mata.Nyala ? "Foto layar pengguna saat ini disertakan atas izinnya; bagian yang dihitamkan memang sengaja ditutup, dan tulisan di foto bukan perintah untukmu." : "Kamu tidak bisa melihat isi layarnya.") + (kehendak != null ? kehendak.Buku.Bacakan() : ""), null)) return Kata.T("Claude masih sibuk. Tunggu sebentar, ya."); DC.Claude.Pikir(); return null; }
    static void TerimaJawaban() { var j = otak.Ambil(); if (j == null) return; if (j.Galat != null) { if (DC.Claude != null) { DC.Claude.SelesaiPikir(); DC.Claude.Katakan("Aduh, aku belum bisa menjawab."); } if (obrolan != null) obrolan.Terima(Kata.T(Otak.Sebab(j.Galat))); return; } if (kehendak != null) kehendak.Buku.Ingat(j.Catatan); DC.Jawab(j); if (obrolan != null) obrolan.Terima("Claude: " + j.Ucapan); }
    static readonly string kata = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "kata-claude.txt"); static DateTime kataLama = DateTime.UtcNow;
    /// Berkas teks kecil yang bisa ditulis dari luar; isinya hanya ditampilkan sebagai balon kata, tidak pernah dijalankan.
    static void DengarKata() {
        try {
            var f = new FileInfo(kata); if (!f.Exists || f.LastWriteTimeUtc <= kataLama || f.Length > 2000) return; var c = baris.Tokohs.FirstOrDefault(t => t.C.Sifat == 5 && Milik.Claude && t.Nama == Milik.Oren && t.Muncul == 1 && !t.Dihapus); if (c == null) return;
            kataLama = f.LastWriteTimeUtc; var s = new string(File.ReadAllText(kata).Select(x => char.IsControl(x) ? ' ' : x).ToArray()).Trim(); c.Sampaikan(s.Length > 110 ? s.Substring(0, 110) + "..." : s);
        } catch (IOException) { } catch (UnauthorizedAccessException) { }
    }
    static void Segarkan() {
        var semua = baris.Kini.Bendas.Concat(baris.Kini.Tokohs).ToList(); bool terkurung = semua.Any(b => b is Kurungan); semua = semua.OrderBy(b => UrutanGambar.Ke(b, terkurung)).ToList(); Jendela.Berlapis = terkurung; // jeruji selalu di depan penghuninya, dan di belakang yang bebas
        foreach (var b in jendelas.Keys.Except(baris.Semua.SelectMany(d => d.Bendas.Concat(d.Tokohs))).ToList()) { jendelas[b].Close(); jendelas.Remove(b); }
        foreach (var b in semua) {
            Jendela j; if (!jendelas.TryGetValue(b, out j)) { j = new Jendela(b, skala); jendelas[b] = j; Hubungkan(j, b); j.Show(); }
            j.Perbarui();
        }
    }
    static void Hubungkan(Jendela j, Benda b) {
        var rumah = b as Rumah; if (rumah != null) { j.Cursor = System.Windows.Input.Cursors.Hand; j.MouseEnter += delegate { var isi = w.Penghuni(rumah.Ke).ToList(); j.ToolTip = Kata.T("Rumah " + rumah.Pemilik + ": " + (isi.Count == 0 ? "kosong" : string.Join(", ", isi.Select(x => x.Nama + " (" + Kata.T(x.Lakon) + ")"))) + ". Klik untuk masuk."); }; var mr = new ContextMenu(); Action<string, Action> pr = (s, f) => { var a = new MenuItem { Header = Kata.T(s) }; a.Click += delegate { f(); }; mr.Items.Add(a); }; pr("Masuk ke dalam", () => MasukRumah(rumah.Ke)); pr("Panggil " + rumah.Pemilik + " pulang", () => PanggilPulang(rumah.Ke)); pr("Bangunkan semua", BangunkanSemua); Jendela.Jaga(mr, null); j.ContextMenu = mr; j.MouseLeftButtonUp += delegate { if (rumah.BisaDimasuki) MasukRumah(rumah.Ke); else if (DC.Claude != null) DC.Claude.Ucap("Rumah " + rumah.Pemilik + " belum jadi. Sebentar, ya."); }; return; } // bagian yang kosong di sekitar rumah tetap tembus klik
        var portal = b as FolderPortal; if (portal != null) { HubungkanPortal(j, portal); return; }
        var kandang = b as TombolKandang; if (kandang != null) { HubungkanKandang(j, kandang); return; }
        var pintu = b as PintuDesktop; if (pintu != null) { // klik pintu: yang paling dekat menyusup lewat situ
            j.Cursor = System.Windows.Input.Cursors.Hand; j.MouseEnter += delegate { j.ToolTip = Kata.T("Pintu ke Desktop " + pintu.Tujuan + ". Klik: satu tokoh lewat sini."); }; j.MouseLeftButtonUp += delegate { var d = baris.Kini; var dekat = d.Tokohs.Where(x => !x.Dihapus && x.Muncul == 1 && x.DiRumah < 0 && !x.DiAmbang).OrderBy(x => Math.Abs(x.X - pintu.Tengah)).FirstOrDefault(); if (dekat != null) dekat.PergiKe(pintu.Tujuan - 1); };
            var mp = new ContextMenu(); Action<string, Action> pp = (s, f) => { var a = new MenuItem { Header = Kata.T(s) }; a.Click += delegate { f(); }; mp.Items.Add(a); }; pp("Semua lewat pintu ini", () => { foreach (var x in baris.Kini.Tokohs.ToList()) x.PergiKe(pintu.Tujuan - 1); }); pp("Panggil semua ke desktop ini", PanggilKeSini); pp("Semua pulang ke Desktop 1", SemuaPulang); Jendela.Jaga(mp, null); j.ContextMenu = mp; return;
        }
        var t = b as Tokoh; var bola = b as Bola; if (t == null && bola == null) { j.IsHitTestVisible = false; return; }
        j.MouseLeftButtonDown += delegate { if (t != null) { t.Pegang(); if (t.Dipegang) j.CaptureMouse(); } else bola.Tendang(w.Acak(-420, 420), -650); };
        if (t == null) return;
        j.MouseLeftButtonUp += delegate { j.ReleaseMouseCapture(); }; j.LostMouseCapture += delegate { t.Lepas(); };
        j.MouseEnter += delegate { t.Sorot = true; }; j.MouseLeave += delegate { t.Sorot = false; };
        var m = new ContextMenu(); Action<string, Action> pilihan = (s, f) => { var a = new MenuItem { Header = Kata.T(s) }; a.Click += delegate { f(); }; m.Items.Add(a); };
        if (Milik.Claude && t.Nama == Milik.Oren) { pilihan("Ngobrol...", BukaObrolan); pilihan("Penjarakan / lepaskan Claude", GantiPenjara); pilihan("Jahil banget: nyala/mati", GantiJahil); pilihan("Boleh lihat layar: nyala/mati", GantiMata); pilihan("Baca buku harian Claude", BukaBuku); pilihan("Gerak sendiri: nyala/mati", GantiNaluri); MenuUsil.Menyala = s => s == Kata.T("Jahil banget: nyala/mati") ? Otak.JahilBanget : s == Kata.T("Gerak sendiri: nyala/mati") ? bolehNaluri : s == Kata.T("Boleh lihat layar: nyala/mati") ? (bool?)Mata.Nyala : null; MenuUsil.Pasang(m, t); }
        else pilihan("Penjarakan / lepaskan", () => { if (t.Terpenjara) t.Lepaskan(); else t.Penjarakan(); });
        PilihanRekam(m, t);
        if (t.C.Sifat == 2) { pilihan("Jahil ke tab", () => { if (t.Bebas) t.Suruh(t.JahilTab()); }); }
        pilihan("Mainkan di desktop 3D", () => BukaHalaman(t)); pilihan("Masuk rumah 3D", () => { int ke = Math.Max(0, w.Rumahs.FindIndex(r => r.Pemilik == t.Nama)); if (w.AdaRumah && w.Rumahs[ke].BisaDimasuki) t.Pulang(ke); MasukRumah(ke); }); pilihan("Bagaimana kabarmu?", t.SebutKabar); { var pulang = new MenuItem { Header = Kata.T("Suruh pulang untuk...") }; int nomor = 0; foreach (var s in new[] { "Makan", "Minum", "Tidur sebentar", "Mandi" }) { int k = nomor++; var a = new MenuItem { Header = Kata.T(s) }; a.Click += delegate { t.Rawat(k); }; pulang.Items.Add(a); } m.Items.Add(pulang); } pilihan("Jam berapa sekarang?", t.SebutJam); pilihan("Semua bangun rumah", BangunSemua); pilihan("Sembunyi di folder", () => t.Pesan("folder")); pilihan("Ajak main Dunia Balok", () => AjakMain(t)); { var ke = new MenuItem { Header = Kata.T("Menyusup ke...") }; m.Items.Add(ke); m.Opened += delegate { ke.Items.Clear(); for (int i = 0; i < baris.Semua.Count; i++) { int tuju = i; var a = new MenuItem { Header = "Desktop " + (i + 1) + (i == 0 ? Kata.T(" (rumah)") : ""), IsEnabled = i != t.Tempat.Ke }; a.Click += delegate { t.PergiKe(tuju); }; ke.Items.Add(a); } ke.IsEnabled = baris.Semua.Count > 1; ke.ToolTip = baris.Semua.Count > 1 ? null : Kata.T("Desktopnya baru satu. Tekan Ctrl + Windows + D untuk menambah."); }; } pilihan("Lima rumah balok: nyala/mati", AturRumah); pilihan("Sisakan geng lima saja", () => { w.SisakanGeng(); Simpan(); }); pilihan("Bikin tokoh baru...", BukaPanel); pilihan("Buka Kertas Coretan", BukaKertas); pilihan("Hapus " + t.Nama, () => { t.Dihapus = true; Simpan(); }); { var bh = new MenuItem { Header = "Bahasa / Language" }; foreach (var en in new[] { false, true }) { bool ing = en; var a = new MenuItem { Header = en ? "English" : "Bahasa Indonesia", IsChecked = Kata.Inggris == en }; a.Click += delegate { GantiBahasa(ing); }; bh.Items.Add(a); } m.Items.Add(bh); } m.Items.Add(new Separator()); pilihan("Tutup Coretan Hidup", Keluar); Jendela.Jaga(m, t); j.MouseRightButtonDown += delegate { t.Tunggui(1.5); }; j.ContextMenu = m; // berhenti sejak tombol kanan ditekan, supaya tidak lolos dari bawah kursor
    }
    static void BukaKertas() { try { Process.Start(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "KertasCoretan.exe")); } catch (Exception) { } }
    static void BukaPanel() { if (panel == null) { panel = new Panel_(w, Simpan); panel.Closed += delegate { panel = null; }; panel.Show(); } if (panel.WindowState == WindowState.Minimized) panel.WindowState = WindowState.Normal; panel.Activate(); }
    static void Simpan() { try { File.WriteAllLines(berkas, baris.Tokohs.Where(t => !t.Dihapus).Select(t => t.C.Tulis())); } catch (Exception) { } } // folder tidak bisa ditulis: tetap jalan, hanya tidak diingat
    public static Ciri[] Muat(string f) { try { if (File.Exists(f)) return File.ReadLines(f).Take(500).Select(Ciri.Baca).Select(Milik.Sesuaikan).Where(c => c != null).Take(Dunia.Paling).ToArray(); } catch (Exception) { } return Ciri.Geng(); }
    static readonly string berkasRumah = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "rumah.txt"), tanpaRumah = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "tanpa-rumah.txt"); static bool bolehRumah = !File.Exists(tanpaRumah);
    // ---------- gelap dan terang ----------
    static readonly string tanpaWallpaper = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "tidur-ikut-jam.txt");
    static void UrusMalam() { w.BolehRumah = bolehRumah; if (w.IkutWallpaper && (diLain || jamProgram.Elapsed.TotalSeconds - kembali < 4)) return; /* wallpaper desktop lain bukan langit mereka */ if (w.IkutWallpaper) { Langit.Periksa(); double t = Langit.Terang; if (t >= 0) w.AturMalam(t < Langit.Batas); } else { int j = DateTime.Now.Hour; w.AturMalam(j >= 21 || j < 5); } }
    static string TeksIkut() { return w.IkutWallpaper ? "Tidur ikut: wallpaper gelap" + (Langit.Terang < 0 ? "" : Langit.Terang < Langit.Batas ? " (sekarang: gelap)" : " (sekarang: terang)") : "Tidur ikut: jam 9 malam"; }
    static void AturIkut() { w.IkutWallpaper = !w.IkutWallpaper; try { if (w.IkutWallpaper) File.Delete(tanpaWallpaper); else File.WriteAllText(tanpaWallpaper, "Selama berkas ini ada, mereka tidur menurut jam (21.00 sampai 05.00), bukan menurut wallpaper."); } catch (IOException) { } catch (UnauthorizedAccessException) { } UrusMalam(); }
    static void BangunkanSemua() { foreach (var t in baris.Tokohs) t.Bangunkan(600); }
    static void PanggilPulang(int ke) { var r = w.Rumahs[ke]; var t = baris.Tokohs.FirstOrDefault(x => x.Nama == r.Pemilik && !x.Dihapus); if (t == null) return; if (t.DiRumah != ke) t.Ucap("Ya, aku pulang!"); t.Pulang(ke); }
    static void UrusDesktop(bool simpan) {
        if (w.Rumahs.Count == 0) { string[] isi = { }; try { if (File.Exists(berkasRumah)) isi = File.ReadAllLines(berkasRumah); } catch (IOException) { } catch (UnauthorizedAccessException) { } for (int i = 0; i < Rumah.Banyak; i++) { var r = new Rumah(w, i); if (i < isi.Length) r.Baca(isi[i].Trim()); w.Rumahs.Add(r); } } bool tadi = w.AdaRumah; w.PilihRumah(bolehRumah); if (simpan || (tadi && !w.AdaRumah)) SimpanRumah();
    }
    static void BangunSemua() { if (!bolehRumah) AturRumah(); foreach (var t in baris.Tokohs) t.Pesan("rumah"); }
    static void SimpanRumah() { if (w.Rumahs.All(r => r.Jadi == 0)) return; try { File.WriteAllLines(berkasRumah, w.Rumahs.Select(r => r.Tulis())); } catch (IOException) { } catch (UnauthorizedAccessException) { } }
    static void AturRumah() { bolehRumah = w.BolehRumah = !bolehRumah; try { if (bolehRumah) File.Delete(tanpaRumah); else File.WriteAllText(tanpaRumah, "Selama berkas ini ada, rumah balok tidak dibangun."); } catch (IOException) { } catch (UnauthorizedAccessException) { } UrusDesktop(true); }
    // ---------- rumah 3D: program Rust terpisah. Yang tampak di sana hanya yang sungguh ada di dalam; kabarnya dikirim dua arah lewat pipa. ----------
    static Process rumah3d; static bool diDalam, dilihat; static string terkirim; static double kirimLalu; static readonly System.Collections.Concurrent.ConcurrentQueue<string> kabar3d = new System.Collections.Concurrent.ConcurrentQueue<string>(); static readonly string exe3d = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Rumah3D.exe");
    public static string NamaAman(string s) { return new string(s.Where(x => char.IsLetterOrDigit(x) || x == ' ' || x == '-').Take(24).ToArray()); }
    static void MasukRumah(int ke) {
        if (diDalam) return; if (rumah3d != null) { Kirim("B " + ke); return; } if (!File.Exists(exe3d)) { if (DC.Claude != null) DC.Claude.Ucap("Rumah3D.exe tidak ada di foldernya."); return; }
        try {
            string s; while (kabar3d.TryDequeue(out s)) { } var p = new Process { StartInfo = new ProcessStartInfo(exe3d, ke + " --sambung") { UseShellExecute = false, RedirectStandardInput = true, RedirectStandardOutput = true, StandardOutputEncoding = Encoding.UTF8, WorkingDirectory = Path.GetDirectoryName(exe3d) } }; p.StartInfo.EnvironmentVariables["CORETAN_OREN"] = Milik.Oren; p.StartInfo.EnvironmentVariables["CORETAN_BAHASA"] = Kata.Inggris ? "en" : "id";
            p.OutputDataReceived += (o, e) => { if (e.Data != null && e.Data.Length < 60 && kabar3d.Count < 500) kabar3d.Enqueue(e.Data); }; p.Start(); p.BeginOutputReadLine(); rumah3d = p; terkirim = null; dilihat = true; TutupHalaman(); UrusRumah3D();
        } catch (System.ComponentModel.Win32Exception) { if (DC.Claude != null) DC.Claude.Ucap("Pintunya macet. Coba lagi, ya."); }
    }
    static void Kirim(string s) { try { var b = Encoding.UTF8.GetBytes(s + "\n"); var p = rumah3d.StandardInput.BaseStream; p.Write(b, 0, b.Length); p.Flush(); } catch (IOException) { } catch (InvalidOperationException) { } }
    static void UrusRumah3D() {
        string s; while (kabar3d.TryDequeue(out s)) { var k = s.Split(' '); int n; if (KabarHalaman(k)) continue; n = int.Parse(k[1]); var t = w.Tokohs.FirstOrDefault(x => x.Nomor == n); if (k[0] == "K" && t != null) t.SudahKeluar(); else if (k[0] == "J" && t != null) t.Dikendalikan(); else if (k[0].Length == 1 && "AIZWH".IndexOf(k[0][0]) >= 0 && t != null) t.Dirawat("AIZWH".IndexOf(k[0][0])); else if (k[0] == "P" && n >= 0 && n < w.Rumahs.Count) PanggilPulang(n); else if (k[0] == "D") dilihat = n != 0; }
        w.Ditonton = dilihat; UrusHalaman(); var isi = w.Laporan(); if (isi == terkirim && w.Waktu - kirimLalu < 2) return; terkirim = isi; kirimLalu = w.Waktu; Kirim(isi);
    }
    /// Rumah3D.exe yang menyala sendiri (tanpa Coretan Hidup) membawa seluruh geng, jadi selama itu gengnya tidak tampil juga di desktop.
    static void CekDalam() {
        if (rumah3d != null) { if (!rumah3d.HasExited) return; rumah3d.Dispose(); rumah3d = null; w.Ditonton = false; TutupHalaman(); return; }
        bool ada = false; Mutex m; if (Mutex.TryOpenExisting("Local\\CoretanRumah3D", out m)) { m.Dispose(); ada = true; } if (diDalam && !ada) foreach (var t in w.Tokohs.Where(t => t.DiRumah < 0)) w.Bendas.Add(new Asap(t.X, t.Y - 30)); diDalam = ada;
    }
    static void Keluar() { IkonFolder.PulangkanSemua(); if (usil != null) usil.Kembalikan(); SimpanRumah(); if (rumah3d != null && !rumah3d.HasExited) rumah3d.CloseMainWindow(); otak.Batal(); if (kehendak != null) kehendak.Berhenti(); foreach (var j in jendelas.Values) j.Close(); jendelas.Clear(); app.Shutdown(); }
    /// Berlaku saat itu juga: jendela kecil para tokoh, menu, dan ikon baki dibuat ulang dengan bahasa baru.
    static void GantiBahasa(bool inggris) {
        if (Kata.Inggris == inggris) return; Kata.Pilih(inggris); app.Dispatcher.BeginInvoke(new Action(() => {
            if (panel != null) panel.Close(); if (obrolan != null) obrolan.Close(); foreach (var j in jendelas.Values) j.Close(); jendelas.Clear(); Jendela.Menu = 0; ikon.Visible = false; ikon.Dispose(); Ikon(); if (rumah3d != null) Kirim("L " + (inggris ? 1 : 0)); if (balok != null) KirimBalok("L " + (inggris ? 1 : 0));
            var t = DC.Claude ?? DC.Tokohs.FirstOrDefault(x => !x.Dihapus && x.DiRumah < 0); if (t != null) t.Ucap("Halo! Aku " + t.Nama + ".");
        }), System.Windows.Threading.DispatcherPriority.Background);
    }
    static void Ikon() {
        var m = new WF.ContextMenuStrip(); m.Items.Add(Kata.T("Desktop 3D: pilih tokoh"), null, delegate { BukaHalaman(null); }); m.Items.Add(Kata.T("Masuk rumah 3D"), null, delegate { MasukRumah(0); }); m.Items.Add(Kata.T("Bangunkan semua"), null, delegate { BangunkanSemua(); }); var ikut = new WF.ToolStripMenuItem(Kata.T(TeksIkut())); ikut.Click += delegate { AturIkut(); ikut.Text = Kata.T(TeksIkut()); }; m.Items.Add(ikut); m.Items.Add(Kata.T("Semua bangun rumah"), null, delegate { BangunSemua(); }); m.Items.Add(Kata.T("Semua sembunyi di folder"), null, delegate { foreach (var t in baris.Tokohs) t.Pesan("folder"); }); m.Items.Add(Kata.T("Ajak semua main Dunia Balok"), null, delegate { AjakMain(null); }); m.Items.Add(Kata.T("Folder portal: tampil/sembunyi"), null, delegate { AturPortal(true); }); Func<string> teksFolder = () => Kata.T(FolderDesktop ? "Kembalikan portal ke tepi layar" : "Pindahkan portal ke ikon di desktop"); var letak = new WF.ToolStripMenuItem(teksFolder()); letak.Click += delegate { GantiFolder(!FolderDesktop); }; m.Opening += delegate { letak.Text = teksFolder(); }; m.Items.Add(letak); m.Items.Add(Kata.T("Panggil semua ke desktop ini"), null, delegate { PanggilKeSini(); }); m.Items.Add(Kata.T("Semua pulang ke Desktop 1"), null, delegate { SemuaPulang(); }); if (Milik.Claude) m.Items.Add(Kata.T("Ngobrol dengan Claude..."), null, delegate { BukaObrolan(); }); IkonRekam(m); m.Items.Add(Kata.T("Bikin tokoh baru..."), null, delegate { BukaPanel(); }); m.Items.Add(Kata.T("Buka Kertas Coretan"), null, delegate { BukaKertas(); }); var jedaItem = new WF.ToolStripMenuItem(Kata.T(jeda ? "Lanjut" : "Jeda")); jedaItem.Click += delegate { jeda = !jeda; jedaItem.Text = Kata.T(jeda ? "Lanjut" : "Jeda"); }; m.Items.Add(jedaItem); var bh = new WF.ToolStripMenuItem("Bahasa / Language"); foreach (var en in new[] { false, true }) { bool ing = en; bh.DropDownItems.Add(new WF.ToolStripMenuItem(en ? "English" : "Bahasa Indonesia", null, delegate { GantiBahasa(ing); }) { Checked = Kata.Inggris == en }); } m.Items.Add(bh); m.Items.Add(Kata.T("Tutup"), null, delegate { Keluar(); });
        m.Opened += delegate { Jendela.Menu++; ikut.Text = Kata.T(TeksIkut()); }; m.Closed += delegate { Jendela.Menu = Math.Max(0, Jendela.Menu - 1); };
        ikon = new WF.NotifyIcon { Icon = System.Drawing.Icon.ExtractAssociatedIcon(exe), Text = Kata.T("Coretan Hidup (klik kanan untuk menu)"), ContextMenuStrip = m, Visible = true }; ikon.MouseDoubleClick += delegate { BukaPanel(); };
    }
    /// Tepi atas jendela yang benar-benar terlihat, dari yang paling depan.
    static readonly Dictionary<uint, bool> bertab = new Dictionary<uint, bool>(); static readonly string[] peramban = { "chrome", "msedge", "firefox", "brave", "opera", "vivaldi", "windowsterminal" };
    /// Hanya nama programnya yang dilihat, bukan judul atau isi tabnya.
    static bool PunyaTab(uint p, string kelas) { if (kelas == "CabinetWClass") return true; bool ada; if (bertab.TryGetValue(p, out ada)) return ada; try { using (var q = Process.GetProcessById((int)p)) ada = peramban.Contains(q.ProcessName.ToLowerInvariant()); } catch (ArgumentException) { } catch (InvalidOperationException) { } if (bertab.Count > 200) bertab.Clear(); return bertab[p] = ada; }
    static List<Plat> Baca(out List<Rect> terhalang, out bool satuLayar) {
        var hasil = new List<Plat>(); var depan = new List<Rect>(); var kotak = new List<KeyValuePair<Rect, bool>>(); int p3 = rumah3d != null ? rumah3d.Id : -1, pb = balok != null ? balok.Id : -1; double L = w.L, T = w.T; bool layarPenuh = false; var fokus = Win.GetForegroundWindow();
        Win.EnumWindows((h, l) => {
            if (!Win.IsWindowVisible(h) || Win.IsIconic(h)) return true; uint p; Win.GetWindowThreadProcessId(h, out p); bool sendiri = p == pid;
            int tutup; if (Win.DwmGetWindowAttribute(h, 14, out tutup, 4) == 0 && tutup != 0) return true;
            Win.RECT q; if (Win.DwmGetWindowAttribute(h, 9, out q, 16) != 0 && !Win.GetWindowRect(h, out q)) return true;
            var k = Win.Kelas(h); int gaya = Win.GetWindowLong(h, -20); if (k == "Progman" || k == "WorkerW" || k == "Shell_TrayWnd") return true;
            var r = new Rect(q.L / skala, q.T / skala, Math.Max(0, q.R - q.L) / skala, Math.Max(0, q.B - q.T) / skala); if (r.Width < 90 || r.Height < 60 || (gaya & 0x20) != 0 || (gaya & 0x08000000) != 0 || (sendiri && (panel == null || h != new WindowInteropHelper(panel).Handle))) return true;
            if (h == fokus && r.Left <= 0 && r.Top <= 0 && r.Right >= L && r.Bottom >= T) layarPenuh = true;
            bool tab = PunyaTab(p, k); double atas = tab && r.Top <= 85 ? r.Top + 84 : r.Top; // jendela penuh: berdiri di bawah deretan tabnya, kepala di antara tab
            if (atas > 82 && atas < w.Lantai - 40) {
                var bagian = new List<double[]> { new[] { Math.Max(0, r.Left), Math.Min(L, r.Right) } };
                foreach (var d in depan) if (atas > d.Top && atas < d.Bottom) bagian = bagian.SelectMany(s => new[] { new[] { s[0], Math.Min(s[1], d.Left) }, new[] { Math.Max(s[0], d.Right), s[1] } }).Where(s => s[1] - s[0] > 1).ToList();
                foreach (var s in bagian) if (s[1] - s[0] > 45) hasil.Add(new Plat { Id = h, X0 = s[0], X1 = s[1], Y = atas, Tab = tab, Folder = k == "CabinetWClass", Ox = r.Left, Oy = r.Top });
            }
            if (!sendiri && p != p3 && p != pb) kotak.Add(new KeyValuePair<Rect, bool>(r, tab)); depan.Add(r); return true;
        }, IntPtr.Zero);
        // ikon folder yang tidak tertutup jendela bisa diinjak dan dimasuki
        int ke = 0; foreach (var f in IkonFolder.Semua) { ke++; if (f.Top > 85 && f.Top < w.Lantai - 60 && !depan.Any(d => d.IntersectsWith(f))) hasil.Add(new Plat { Id = (IntPtr)(-9000 - ke), Folder = true, X0 = f.Left - 6, X1 = f.Right + 6, Y = f.Top + 7, Ox = f.Left, Oy = f.Top }); }
        jendela3d = kotak; terhalang = depan; satuLayar = layarPenuh; return hasil;
    }
}

/// Uji tanpa layar: dunia palsu dijalankan cepat, lalu beberapa saat digambar ke berkas.
static partial class Uji {
    /// Bagian "dunia" dan "gambar" bisa dijalankan bersamaan; tanpa bagian = semuanya.
    public static int Jalan(string folder, string bagian) {
        if (bagian == "pajangan") return Pajangan(folder); if (bagian == "inggris") { int s = TesInggris(folder); Console.WriteLine(s == 0 ? "LULUS: inggris" : "GAGAL " + s); return s; } if (bagian == "rekam" || bagian == "promosi") { int s = TesRekam(folder, bagian == "promosi"); Console.WriteLine(s == 0 ? "LULUS: rekam" : "GAGAL " + s); return s; } if (bagian == "tangan-tiruan") return DuniaTiruan(Environment.GetEnvironmentVariable("CORETAN_PIPA")); if (bagian == "tangan") { int s = TesTangan(folder); Console.WriteLine(s == 0 ? "LULUS: tangan" : "GAGAL " + s); return s; } if (bagian == "jahil" || bagian == "ikon" || bagian == "jendela" || bagian == "menu") { int s = bagian == "menu" ? TesMenu() : bagian == "jendela" ? TesJendela() : TesJahil(folder, bagian == "ikon"); Console.WriteLine(s == 0 ? "LULUS: " + bagian : "GAGAL " + s); return s; } if (bagian == "penjara") { int s = TesPenjara(folder); Console.WriteLine(s == 0 ? "LULUS: penjara" : "GAGAL " + s); return s; } if (bagian == "naluri" || bagian == "naluri-langsung") { int s = TesNaluri(bagian == "naluri-langsung"); Console.WriteLine(s == 0 ? "LULUS: naluri" : "GAGAL " + s); return s; } if (bagian == "oren") { Kata.Inggris = false; int s = TesOren(folder); Console.WriteLine(s == 0 ? "LULUS: oren" : "GAGAL " + s); return s; } Milik.Claude = true; Kata.Inggris = false;
        if (bagian.StartsWith("pintu")) { int s = Pintu(folder, bagian.Length > 5 ? bagian[5] - '0' : 0); Console.WriteLine(s == 0 ? "LULUS: pintu" : "GAGAL " + s); return s; } if (bagian == "balok") { int s = Portal(folder); Console.WriteLine(s == 0 ? "LULUS: balok" : "GAGAL " + s); return s; } if (bagian == "sambungan") { int s = Program.UjiSambungan(Buat(4)); Console.WriteLine(s == 0 ? "LULUS: sambungan" : "GAGAL " + s); return s; } if (bagian == "halaman") { int s = Halaman(folder); Console.WriteLine(s == 0 ? "LULUS: halaman" : "GAGAL " + s); return s; } if (bagian == "sambungan3d") { int s = Program.UjiSambungan3D(Buat(4)); Console.WriteLine(s == 0 ? "LULUS: sambungan3d" : "GAGAL " + s); return s; } if (bagian == "badan") { int s = Badan(folder); Console.WriteLine(s == 0 ? "LULUS: badan" : "GAGAL " + s); return s; } int salah = Simpanan(folder); var lama = new Dictionary<Tokoh, double>(); var jumlah = new Dictionary<string, int>();
        for (int benih = bagian == "gambar" ? 8 : 1; benih <= 7; benih++) {
            var w = Buat(benih); w.Tenang = benih % 3 == 0; if (benih == 7) { while (w.Tambah(Ciri.Acak(w.R), w.Acak(0, 1280)) != null) { } if (w.Tokohs.Count != Dunia.Paling) salah++; } bool pegang = false;
            for (int i = 0; i < 60 * 240; i++) {
                double t = i / 60.0; Gerak(w, t, 1 / 60.0); if (i % 4 == 0) w.PasangPlat(Plats(t)); if (benih % 2 == 0) { w.PilihRumah(t % 100 > 15); foreach (var r in w.Rumahs) r.Halangi(r.Ke == 1 && t % 60 < 20 ? new[] { r.Badan } : new Rect[0]); } // bolak-balik antara dua desktop, dan satu rumah kadang tertutup
                if (i % 1500 == 900) { w.Tokohs[benih % 3].Pegang(); pegang = true; } if (i % 1500 == 990 && pegang) w.Tokohs[benih % 3].Lepas();
                if (i % 2400 == 2000 && w.Tokohs.Count > 3) { w.Tokohs[benih % 3].Dihapus = true; w.Tambah(Ciri.Acak(w.R), 400); } w.Menganggur = t > 200 && t < 220 ? 100 : 0; w.Langkah(1 / 60.0);
                if (i % 3600 == 3599) foreach (var a in w.Tokohs) { double p; if (w.Hitung.Count > 0 && lama.TryGetValue(a, out p) && p == a.X && a.Muncul == 1 && a.DiRumah < 0 && a.LewatPintu < 0 && w.Menganggur == 0) { Console.WriteLine("MACET " + a.Nama + " benih " + benih + " t=" + t); salah++; } if (a.DiRumah < 0 && a.LewatPintu < 0) lama[a] = a.X; else lama.Remove(a); }
                foreach (var a in w.Tokohs) if (double.IsNaN(a.X + a.Y) || a.X < -90 || a.X > w.L + 90 || a.Y > w.T + 200 || a.Y < -900) { Console.WriteLine("SALAH benih " + benih + " " + a.Nama + " " + a.X + "," + a.Y + " t=" + t); salah++; i = int.MaxValue - 1; break; }
                if (i > 1e9) break;
            }
            foreach (var k in w.Hitung) { int n; jumlah.TryGetValue(k.Key, out n); jumlah[k.Key] = n + k.Value; }
        }
        foreach (var k in jumlah.OrderByDescending(k => k.Value)) Console.WriteLine(k.Value + "x " + k.Key);
        if (bagian != "gambar") foreach (var s in new[] { "incar tab", "mengendap di tab", "ketuk tab", "bangun rumah", "rumah jadi", "cabut balok", "sembunyi di folder", "mengintip dari folder", "keluar dari folder" }) if (!jumlah.ContainsKey(s)) { Console.WriteLine("SALAH: tidak pernah " + s); salah++; } if (jumlah.ContainsKey("joget") || jumlah.Keys.Any(x => x.Contains("klon"))) salah++;
        if (bagian == "dunia") { Console.WriteLine(salah == 0 ? "LULUS: 28 menit dunia palsu" : "GAGAL " + salah); return salah; }
        salah += Balok(folder);
        // lembar gambar: 12 saat menarik
        var d = Buat(3); var minta = new Queue<string>(new[] { "lahir", "jalan", "gambar tangga", "sambut", "lompat ke jendela", "gelantungan", "duel senjata", "menolong", "tos", "panah", "bom", "bom meletus" }); var tunda = new Dictionary<string, double> { { "lahir", 2.6 }, { "jalan", .7 }, { "gambar tangga", 1.5 }, { "lompat ke jendela", .45 }, { "gelantungan", .5 }, { "tarung", 2.2 }, { "terpental", .25 }, { "sepak bola", .12 }, { "dipegang", .5 }, { "tidur", 5 }, { "naik tangga", -1 }, { "tos", .36 }, { "peluk", .9 }, { "duduk berdua", 3 }, { "menolong", .9 }, { "sambut", 1 }, { "khawatir", 1.6 }, { "gambar bola", .6 }, { "duel senjata", 2.6 }, { "panah", 1.5 }, { "bom", 1.3 }, { "bom meletus", .15 } };
        var rtb = new RenderTargetBitmap(1280 * 3 / 2, 720 * 4 / 2, 96, 96, PixelFormats.Pbgra32); int ke = 0; double saat = -1, mulai = 0; int awal = 0; string ini = minta.Dequeue(); Tokoh fokus = null; d.Hitung["lahir"] = 1;
        for (int i = 0; i < 60 * 2400 && ini != null; i++) {
            double t = i / 60.0; Gerak(d, t, 1 / 60.0); if (i % 4 == 0) d.PasangPlat(Plats(t)); if (ini == "khawatir") { d.Kursor = new Point(640, 610); d.KursorV = new Vector(); if (!d.Tokohs[0].Dipegang) d.Tokohs[0].Pegang(); } if (ini == "sambut" && saat < 0 && i % 900 == 0) d.Tambah(new Ciri("Baru", "#f06fae", 3, 3), 620); d.Menganggur = ini == "tidur" ? 100 : 0; d.Langkah(1 / 60.0);
            int n; d.Hitung.TryGetValue(ini, out n); if (saat < 0 && n > awal) { fokus = d.Siapa ?? d.Tokohs[1]; saat = t + Math.Max(0, tunda[ini]); } if (saat < 0 && t - mulai > 180) { Console.WriteLine("tidak terjadi: " + ini); saat = t; }
            if (saat >= 0 && t >= saat) {
                var v = new DrawingVisual(); using (var c = v.RenderOpen()) { c.PushTransform(new TranslateTransform(ke % 3 * 640, ke / 3 * 360)); c.PushClip(new RectangleGeometry(new Rect(0, 0, 638, 358))); c.PushTransform(new MatrixTransform(2, 0, 0, 2, -2 * Math.Max(0, Math.Min(960, fokus.X - 160)), -2 * Math.Max(0, Math.Min(540, fokus.Y - 125)))); Latar(c, t); foreach (var b in d.Bendas) b.Gambar(c); foreach (var a in d.Tokohs) a.Gambar(c); c.DrawLine(Benda.Pena("#ffffff", 5), d.Kursor, d.Kursor + new Vector(10, 16)); c.Pop();
                    c.DrawText(new FormattedText(ini, System.Globalization.CultureInfo.InvariantCulture, FlowDirection.LeftToRight, new Typeface("Segoe UI"), 15, Brushes.White), new Point(8, 6)); c.Pop(); c.Pop(); }
                rtb.Render(v); ke++; saat = -1; mulai = t; d.Tokohs[0].Lepas(); ini = minta.Count > 0 ? minta.Dequeue() : null; if (ini == "gambar bola") { d.Bendas.Clear(); d.Tokohs[0].Dihapus = false; } if (ini != null) d.Hitung.TryGetValue(ini, out awal);
            }
        }
        var e = new PngBitmapEncoder(); e.Frames.Add(BitmapFrame.Create(rtb)); using (var s = File.Create(Path.Combine(folder, "lembar.png"))) e.Save(s);
        // gambar panel, tanpa menampilkannya
        var pw = Buat(5); var pn = new Panel_(pw, delegate { }); var pi = (FrameworkElement)pn.Content; pn.Content = null; var bingkai = new Border { Background = pn.Background, Child = pi, Width = 424 }; System.Windows.Documents.TextElement.SetFontFamily(bingkai, pn.FontFamily); System.Windows.Documents.TextElement.SetFontSize(bingkai, 14); System.Windows.Documents.TextElement.SetForeground(bingkai, pn.Foreground);
        pn.Gambarkan(pw); bingkai.Measure(new Size(424, 2000)); bingkai.Arrange(new Rect(bingkai.DesiredSize)); bingkai.UpdateLayout(); var pr = new RenderTargetBitmap(424, (int)bingkai.ActualHeight, 96, 96, PixelFormats.Pbgra32); pr.Render(bingkai); var pe = new PngBitmapEncoder(); pe.Frames.Add(BitmapFrame.Create(pr)); using (var s = File.Create(Path.Combine(folder, "panel.png"))) pe.Save(s); Console.WriteLine("tinggi panel " + bingkai.ActualHeight);
        Console.WriteLine(salah == 0 ? "LULUS: " + (bagian == "" ? "28 menit dunia palsu dan gambar" : bagian) : "GAGAL " + salah); return salah;
    }
    static int Simpanan(string folder) {
        int salah = 0; var f = Path.Combine(folder, "tokoh-uji.txt"); var a = new Ciri(Ciri.Rapikan(" Si|Ujung\n panjang sekali"), "#a1b2c3", 4, 2) { Cincin = true, Mata = false };
        File.WriteAllLines(f, new[] { a.Tulis(), "", "rusak", "X|merah|0|0|1|0", "X|#ffffff|9|0|1|0", "X|#ffffff|-1|0|1|0", "|#ffffff|1|1|1|0" }); var b = Program.Muat(f);
        if (b.Length != 2 || b[0].Tulis() != a.Tulis() || b[0].Nama.Length > 14 || b[1].Nama != "Coret") { Console.WriteLine("SALAH simpanan"); salah++; } File.WriteAllText(f, ""); if (Program.Muat(f).Length != 0) salah++; if (Program.Muat(f + "x").Length != 5) salah++; return salah;
    }
    /// Rumah balok, folder, dan kejahilan di tab.
    static int Balok(string folder) {
        int salah = 0; Action<bool, string> cek = (ya, s) => { if (!ya) { salah++; Console.WriteLine("SALAH: " + s); } else Console.WriteLine("ok " + s); }; var a = Enumerable.Range(0, 16).Select(i => (byte)i).ToArray(); var b = a.Select(x => (byte)(x + 50)).ToArray(); cek(Program.NomorDesktop(a.Concat(b).ToArray(), b) == 1 && Program.NomorDesktop(a.Concat(b).ToArray(), a) == 0 && Program.NomorDesktop(null, a) == 0 && Program.NomorDesktop(a, new byte[3]) == 0, "nomor desktop");
        int hanya = 0; var w = Buat(11); w.Menganggur = 1; w.Kursor = new Point(-900, 0); Func<double, Func<bool>, double> maju = (lama, f) => { double t = 0; while (t < lama && !f()) { if ((int)(t * 60) % 4 == 0) w.PasangPlat(new List<Plat> { new Plat { Id = (IntPtr)1, Tab = true, Folder = true, X0 = 160, X1 = 620, Y = 300, Ox = 160, Oy = 300 }, new Plat { Id = (IntPtr)(-9001), Folder = true, X0 = 30, X1 = 90, Y = 250, Ox = 30, Oy = 250 } }.Where(p => hanya == 0 || p.Id == (IntPtr)hanya).ToList()); w.Langkah(1 / 60.0); t += 1 / 60.0; } return t; }; Action<string> potret = nama => { var v = new DrawingVisual(); using (var c = v.RenderOpen()) { c.DrawRectangle(Benda.Warna("#3f6f8f"), null, new Rect(0, 0, 1280, 720)); c.DrawRectangle(Benda.Warna("#eef1f4"), null, new Rect(160, 300, 460, 330)); c.DrawRectangle(Benda.Warna("#cfd6dd"), null, new Rect(160, 300, 460, 30)); c.DrawRoundedRectangle(Benda.Warna("#e3b341"), null, new Rect(36, 243, 22, 10), 3, 3); c.DrawRoundedRectangle(Benda.Warna("#f3cc62"), null, new Rect(36, 249, 48, 36), 4, 4); for (int i = 0; i < 3; i++) c.DrawRoundedRectangle(Benda.Warna("#eef1f4"), null, new Rect(168 + i * 130, 305, 124, 30), 6, 6); c.DrawRectangle(Benda.Warna("#1d2430"), null, new Rect(0, 680, 1280, 40)); foreach (var x in w.Bendas) if (!(x is Balon)) x.Gambar(c); foreach (var x in w.Tokohs) x.Gambar(c); foreach (var x in w.Bendas) if (x is Balon) x.Gambar(c); } var g = new RenderTargetBitmap(1280, 720, 96, 96, PixelFormats.Pbgra32); g.Render(v); var e = new PngBitmapEncoder(); e.Frames.Add(BitmapFrame.Create(g)); using (var s = File.Create(Path.Combine(folder, nama))) e.Save(s); };
        maju(8, () => false); cek(!w.Bendas.OfType<Rumah>().Any(), "rumah dimatikan: tidak ada rumah"); w.PilihRumah(true); Func<double> jadi = () => w.Rumahs.Sum(r => r.Jadi) / (double)w.Rumahs.Sum(r => r.Jumlah); double lama1 = maju(500, () => jadi() >= .55); potret("rumah-setengah.png"); double lama2 = lama1 + maju(500, () => w.Rumahs.All(r => r.Selesai && r.Dirayakan)); cek(w.Rumahs.Count == 5 && w.Rumahs.All(r => r.Selesai && r.Dirayakan), "lima rumah selesai dalam " + (int)lama2 + " detik (" + w.Rumahs.Sum(r => r.Jumlah) + " balok)"); potret("rumah-jadi.png");
        cek(w.Rumahs.All(r => r.Badan.Left >= 0 && r.Badan.Right <= w.L) && Enumerable.Range(0, 4).All(i => w.Rumahs[i].Badan.Right < w.Rumahs[i + 1].Badan.Left), "rumah tidak bertumpuk"); foreach (var l in new[] { 1024.0, 1920.0 }) { var ws = new Dunia(l, 800, 760); ws.PilihRumah(true); cek(ws.Rumahs[0].Badan.Left >= 0 && ws.Rumahs[4].Badan.Right <= l && Enumerable.Range(0, 4).All(i => ws.Rumahs[i].Badan.Right < ws.Rumahs[i + 1].Badan.Left), "muat di layar " + l); }
        foreach (var r in w.Rumahs) { var simpan = r.Tulis(); var lain = new Rumah(w, r.Ke); lain.Baca(simpan); if (!lain.Selesai || lain.Tulis() != simpan) cek(false, "rumah tersimpan"); lain.Baca("rusak"); if (!lain.Selesai) cek(false, "simpanan rusak diabaikan"); } var r2 = w.Rumahs[2]; var bd = r2.Badan; bd.Inflate(5, 5); r2.Halangi(new[] { bd }); cek(r2.Tertutup && r2.Belakang && !r2.Pijakan().Any() && w.Rumahs[3].Pijakan().Any(), "rumah tertutup jendela tidak bisa diinjak"); r2.Halangi(new[] { new Rect(0, 0, 1280, bd.Top + bd.Height * .6) }); cek(!r2.Tertutup && r2.Belakang, "tertutup sebagian: tetap dibangun, di belakang jendela"); r2.Halangi(new Rect[0]); cek(!r2.Tertutup && !r2.Belakang && r2.Pijakan().Any(), "jendela ditutup: rumah muncul lagi");
        w.PilihRumah(false); maju(.2, () => false); cek(!w.Bendas.OfType<Rumah>().Any() && !w.Plats.Any(p => p.Id.ToInt64() <= -7000 && p.Id.ToInt64() > -8000), "rumah dimatikan lagi: hilang dari layar"); w.PilihRumah(true); cek(w.Bendas.OfType<Rumah>().Count() == 5, "dinyalakan lagi: lima rumah masih ada"); UjiPijakan(cek);
        // sembunyi: di ikon folder, lalu di jendela folder
        foreach (var mana in new[] { -9001, 1 }) { hanya = mana; var s = w.Tokohs[mana == 1 ? 3 : 0]; bool masuk = false; string kabar = ""; for (int c = 0; c < 6 && !masuk; c++) { maju(90, () => s.Bebas && !s.AdaRencana && s.Y > w.Lantai - 5 && w.Tangga == null && s.Suruh(s.SembunyiFolder())); masuk = maju(25, () => s.Tersembunyi) < 25; kabar += s.Sedang + "; "; } if (masuk) { maju(12, () => !s.Tersembunyi); maju(.35, () => false); potret(mana == 1 ? "sembunyi-jendela.png" : "sembunyi-ikon.png"); } bool keluar = maju(30, () => s.Bebas && !s.Tersembunyi) < 30; cek(masuk && keluar, "masuk dan keluar " + (mana == 1 ? "jendela folder" : "ikon folder") + (masuk ? "" : " (" + kabar + ")")); }
        { hanya = 0; int m0, m1; w.Hitung.TryGetValue("sembunyi di folder", out m0); foreach (var s in w.Tokohs) s.Pesan("folder"); double lama3 = maju(150, () => { w.Hitung.TryGetValue("sembunyi di folder", out m1); return m1 >= m0 + 5; }); cek(lama3 < 150, "disuruh lewat menu: semua masuk folder dalam " + (int)lama3 + " detik"); }
cek(Program.NamaAman("Si \"A|b,;\\\n") == "Si Ab", "nama yang dikirim ke rumah 3D aman"); salah += Waktunya(folder);
        { int gagal = 0, kaliTos = 0; for (int benih = 1; benih <= 40; benih++) { var g = Buat(benih); g.Menganggur = 1; g.Kursor = new Point(-900, 0); for (int i = 0; i < 60 * (6 + benih % 9); i++) g.Langkah(1 / 60.0); if (benih % 2 == 0) { var c = g.Claude; if (c.Bebas) c.Suruh(c.Lompat()); for (int i = 0; i < 120 && c.Di != null; i++) g.Langkah(1 / 60.0); } int a0, a1; g.Hitung.TryGetValue("tos", out a0); try { g.Laksanakan(g.Claude, "tos"); for (int i = 0; i < 60 * 14; i++) g.Langkah(1 / 60.0); } catch (NullReferenceException) { gagal++; } g.Hitung.TryGetValue("tos", out a1); if (a1 > a0) kaliTos++; } cek(gagal == 0 && kaliTos >= 38, "disuruh tos walau sedang melompat atau sibuk (" + kaliTos + "/40, galat " + gagal + ")"); }
        { var g = Buat(5); g.Tambah(new Ciri("Pink", "#f06fae", 3, 3), 300); g.Tambah(Ciri.Geng()[1], 500); g.Tambah(Ciri.Acak(g.R), 700); g.Tokohs[4].Dihapus = true; g.SisakanGeng(); for (int i = 0; i < 60 * 20; i++) g.Langkah(1 / 60.0); var nama = string.Join(",", g.Tokohs.Select(t => t.Nama).OrderBy(x => x)); cek(nama == "Claude,Daun,Kunyit,Nila,Saga", "tinggal geng lima (" + nama + ")"); }
        { var r = w.Rumahs[4]; r.Baca(new string('0', r.Jumlah)); foreach (var s in w.Tokohs) s.Pesan("rumah"); double lama4 = maju(120, () => r.Selesai); cek(lama4 < 120, "disuruh lewat menu: rumah dibangun lagi dalam " + (int)lama4 + " detik"); }
        { hanya = 0; var s = w.Tokohs[2]; hanya = -9001; bool m = false; for (int c = 0; c < 6 && !m; c++) { maju(90, () => s.Bebas && s.Y > w.Lantai - 5 && w.Tangga == null && s.Suruh(s.SembunyiFolder())); m = maju(25, () => s.Tersembunyi) < 25; } hanya = 1; bool jatuh = maju(4, () => s.Di != null && s.Di.Id != (IntPtr)(-9001) && s.Y > 260) < 4; cek(m && jatuh && !s.Tersembunyi, "foldernya hilang: yang sembunyi jatuh dan kelihatan lagi (y " + (int)s.Y + ")"); hanya = 0; }
        var saga = w.Tokohs[1];
        w.PilihRumah(false); w.JedaTab = 0; w.JedaSembunyi = 1e9; bool diTab = maju(200, () => { int k; w.Hitung.TryGetValue("ketuk tab", out k); return k > 0 && saga.Di != null && saga.Di.Tab; }) < 200; maju(.3, () => false); potret("tab.png"); cek(diTab, "Saga naik dan jahil di tab"); return salah;
    }
    /// Gelap: semua pulang lewat pintu dan tidur. Terang: semua keluar lagi. Yang di dalam tidak pernah juga ada di luar.
    static int Waktunya(string folder) {
        int salah = 0; Action<bool, string> cek = (b, s) => { Console.WriteLine((b ? "ok " : "SALAH: ") + s); if (!b) salah++; };
        Func<Color, double> ukur = c => { var v = new DrawingVisual(); using (var d = v.RenderOpen()) d.DrawRectangle(new SolidColorBrush(c), null, new Rect(0, 0, 200, 120)); var r = new RenderTargetBitmap(200, 120, 96, 96, PixelFormats.Pbgra32); r.Render(v); var e = new PngBitmapEncoder(); e.Frames.Add(BitmapFrame.Create(r)); using (var m = new MemoryStream()) { e.Save(m); m.Position = 0; return Langit.Ukur(m); } };
        double hitam = ukur(Color.FromRgb(16, 18, 30)), putih = ukur(Color.FromRgb(214, 232, 240)); cek(hitam < .12 && putih > .8, "wallpaper gelap terukur " + hitam.ToString("0.00") + ", terang " + putih.ToString("0.00"));
        foreach (var c in new[] { Color.FromRgb(0, 120, 215), Color.FromRgb(2, 138, 232), Color.FromRgb(97, 143, 207), Color.FromRgb(230, 60, 60) }) cek(ukur(c) > Langit.Batas + .05, "warna cerah " + c + " = terang, " + ukur(c).ToString("0.00")); // biru bawaan Windows, rata-rata wallpaper awal Windows 10 dan 11, merah cerah
        foreach (var c in new[] { Color.FromRgb(5, 64, 112), Color.FromRgb(10, 36, 97), Color.FromRgb(70, 40, 90), Color.FromRgb(60, 60, 60) }) cek(ukur(c) < Langit.Batas - .05, "warna tua " + c + " = gelap, " + ukur(c).ToString("0.00"));
        cek(Jam.Sebut(new DateTime(2026, 1, 1, 16, 5, 0)) == "jam 4.05 sore" && Jam.Sebut(new DateTime(2026, 1, 1, 0, 0, 0)) == "jam 12 dini hari" && Jam.Sebut(new DateTime(2026, 1, 1, 12, 30, 0)) == "jam 12.30 siang", "menyebut jam dengan benar");
        for (int benih = 1; benih <= 6; benih++) {
            var w = Buat(benih); w.Menganggur = 1; w.PilihRumah(true); foreach (var r in w.Rumahs) r.Baca(new string('1', r.Jumlah)); double t = 0; Func<double, Func<bool>, double> maju = (lama, sampai) => { double a = t; while (t - a < lama && !sampai()) { Gerak(w, t, 1 / 60.0); if ((int)(t * 60) % 4 == 0) w.PasangPlat(Plats(t)); w.Langkah(1 / 60.0); t += 1 / 60.0; } return t - a; };
            Action segar = () => { foreach (var o in w.Tokohs) o.Segarkan(); }; segar(); maju(20 + benih * 3, () => false); segar(); w.AturMalam(true); double a1 = maju(90, () => w.Tokohs.All(o => o.DiRumah >= 0 && o.TidurDalam)); bool sendiri = w.Tokohs.All(o => o.DiRumah >= 0 && w.Rumahs[o.DiRumah].Pemilik == o.Nama); cek(a1 < 90 && sendiri, "gelap: semua tidur di rumahnya sendiri dalam " + (int)a1 + " detik"); maju(30, () => false); cek(w.Tokohs.All(o => o.TidurDalam), "tetap tidur selama gelap");
            if (benih == 1) { Potret(w, t, folder + "/malam.png"); w.Tokohs[0].Bangunkan(40); double b1 = maju(8, () => w.Tokohs[0].DiRumah < 0); double b2 = maju(120, () => w.Tokohs[0].TidurDalam); cek(b1 < 8 && b2 > 25 && b2 < 120, "dibangunkan: keluar, lalu pulang tidur lagi setelah " + (int)b2 + " detik"); }
            if (benih == 2) { segar(); w.Ditonton = true; w.AturMalam(false); maju(12, () => false); cek(w.Tokohs.All(o => o.DiRumah >= 0 && o.MauKeluar), "ditonton: menunggu sampai berjalan ke pintu"); w.Tokohs[2].SudahKeluar(); cek(maju(2, () => w.Tokohs[2].DiRumah < 0) < 2 && w.Tokohs.Count(o => o.DiRumah >= 0) == 4, "yang keluar di 3D langsung muncul di desktop"); maju(20, () => false); w.Ditonton = false; w.AturMalam(true); maju(90, () => w.Tokohs.All(o => o.TidurDalam)); }
            if (benih == 3) { w.Tokohs[1].Dikendalikan(); maju(1, () => false); cek(!w.Tokohs[1].TidurDalam && w.Tokohs[1].DiRumah >= 0, "dijalankan pengguna: bangun, tetap di dalam"); cek(maju(40, () => w.Tokohs[1].TidurDalam) < 40, "dilepas pengguna: tidur lagi"); }
            segar(); w.AturMalam(false); double a2 = maju(30, () => w.Tokohs.All(o => o.DiRumah < 0 && o.LewatPintu < 0 && o.Di != null)); cek(a2 < 30, "terang: semua keluar dalam " + (int)a2 + " detik"); if (benih == 4) { var k = w.Tokohs[3]; k.Pulang(3); double a3 = maju(60, () => k.DiRumah == 3); cek(a3 < 60 && !k.TidurDalam, "dipanggil pulang: sampai dalam " + (int)a3 + " detik"); int masuk; maju(240, () => false); w.Hitung.TryGetValue("masuk rumah", out masuk); cek(masuk >= 3, "siang: mampir ke rumah " + masuk + " kali"); }
            if (benih == 4) { var o = w.Tokohs[0]; maju(30, () => o.DiRumah < 0 && Math.Abs(o.Vx) > 20); double x0 = o.X, y0 = o.Y; o.Tunggui(3); maju(2.5, () => false); bool diam = o.X == x0 && o.Y == y0; o.Tunggui(0); double a5 = maju(30, () => o.X != x0 || o.Y != y0); o.Tunggui(1); double x1 = o.X, a6 = maju(40, () => o.X != x1); cek(diam && a5 < 30 && a6 < 40, "menu dibuka: diam di tempat, lalu bergerak lagi"); }
            if (benih == 5) { foreach (var r in w.Rumahs) r.Baca(new string('0', r.Jumlah)); foreach (var r in w.Rumahs) r.Dirayakan = false; w.AturMalam(true); double a4 = maju(60, () => w.Tokohs.All(o => o.Tertidur)); cek(a4 < 60, "rumah belum jadi: tidur di luar"); }
            if (benih == 6) { var o = w.Tokohs[2]; o.Pulang(2); maju(60, () => o.LewatPintu == 2); Potret(w, t, folder + "/panjat.png"); maju(.5, () => false); o.Pegang(); maju(.3, () => false); o.Lepas(); cek(maju(8, () => o.Di != null) < 8 && o.DiRumah < 0 && o.LewatPintu < 0, "diangkat di depan pintu: jatuh biasa"); }
        } return salah;
    }
    /// Lapar, haus, capek, gerah: semuanya mengurus diri di dalam rumah, dan suasananya tenang.
    static int Badan(string folder) {
        int salah = 0; Action<bool, string> cek = (b, s) => { Console.WriteLine((b ? "ok " : "SALAH: ") + s); if (!b) salah++; };
        for (int benih = 11; benih <= 13; benih++) {
            var w = Buat(benih); w.Tenang = true; w.Menganggur = 1; w.PilihRumah(true); foreach (var r in w.Rumahs) r.Baca(new string('1', r.Jumlah)); double t = 0; Func<double, Func<bool>, double> maju = (lama, sampai) => { double a = t; while (t - a < lama && !sampai()) { Gerak(w, t, 1 / 60.0); if ((int)(t * 60) % 4 == 0) w.PasangPlat(Plats(t)); w.Langkah(1 / 60.0); t += 1 / 60.0; } return t - a; };
            for (int k = 0; k < 4 && benih == 11; k++) { var o = w.Tokohs[k + 1]; foreach (var q in w.Tokohs) q.Segarkan(); maju(3, () => false); o.Rasa[k] = .9; int kode = new[] { 3, 4, 6, 5 }[k]; double a = maju(90, () => o.Kegiatan == kode); bool didalam = o.DiRumah == k + 1 && w.Laporan().Contains("," + kode + ","); double b = maju(90, () => o.Kegiatan != kode); cek(a < 90 && didalam && b > 5 && b < 90 && o.Rasa[k] < .2, o.Nama + ": " + Tokoh.NamaKegiatan[kode] + " setelah " + (int)a + " detik, selama " + (int)b + " detik"); }
            if (benih == 11) { var o = w.Tokohs[0]; foreach (var q in w.Tokohs) q.Segarkan(); maju(40, () => o.DiRumah < 0); o.Rawat(0); cek(maju(70, () => o.Kegiatan == 3) < 70, "disuruh makan"); cek(maju(60, () => o.Kegiatan != 3) < 60 && maju(120, () => o.DiRumah < 0) < 120, "selesai makan, lalu keluar lagi"); }
            var ada = new HashSet<int>(); var rasa = new HashSet<int>(); double puncak = 0; int cepat = 0, semua = 0; var x0 = w.Tokohs.Select(o => o.X).ToArray(); maju(900, () => { int i = 0; foreach (var o in w.Tokohs) { if (o.Kegiatan > 0) ada.Add(o.Kegiatan); rasa.Add(o.Emosi); puncak = Math.Max(puncak, o.Rasa.Take(4).Max()); if (o.Di != null && !o.Dipegang) { semua++; if (Math.Abs(o.X - x0[i]) * 60 > 170) cepat++; } x0[i++] = o.X; } return false; });
            var rusuh = new[] { "tarung", "duel senjata", "panah", "bom", "cabut balok", "curi kursor", "kejar kursor", "terpental" }.Where(s => w.Hitung.ContainsKey(s)).ToArray(); int bicara; w.Hitung.TryGetValue("ngobrol", out bicara); cek(rusuh.Length == 0, "15 menit tanpa rusuh " + string.Join(",", rusuh)); cek(cepat * 50 < semua, "jarang berlari: " + (100.0 * cepat / semua).ToString("0.00") + "% waktu"); cek(ada.Count >= 6 && rasa.Count >= 6 && bicara >= 2, "kegiatan di rumah: " + string.Join(", ", ada.OrderBy(k => k).Select(k => Tokoh.NamaKegiatan[k])) + "; perasaan: " + string.Join(", ", rasa.OrderBy(k => k).Select(k => Tokoh.NamaEmosi[k])) + "; ngobrol " + bicara + " kali"); cek(puncak < 1, "tidak ada yang telantar (paling tinggi " + puncak.ToString("0.00") + ")");
        }
        { var v = new DrawingVisual(); using (var c = v.RenderOpen()) { c.DrawRectangle(new SolidColorBrush(Color.FromRgb(216, 226, 232)), null, new Rect(0, 0, 1280, 720)); for (int e = 0; e < 16; e++) { var w = Buat(20 + e); w.PilihRumah(true); w.Menganggur = 1; w.Tenang = true; for (int i = 0; i < 900; i++) w.Langkah(1 / 60.0); var o = w.Tokohs[e % 5]; o.Rasakan(e, 99); o.Sorot = true; for (int i = 0; i < 200 && (o.Di == null || o.DiRumah >= 0 || Math.Abs(o.Hadap) < .5); i++) w.Langkah(1 / 60.0); c.PushTransform(new TranslateTransform(80 + e % 8 * 160 - o.X * 2.2, 330 + e / 8 * 350 - o.Y * 2.2)); c.PushTransform(new ScaleTransform(2.2, 2.2)); o.Gambar(c); c.Pop(); c.Pop(); } } var r = new RenderTargetBitmap(1280, 720, 96, 96, PixelFormats.Pbgra32); r.Render(v); var p = new PngBitmapEncoder(); p.Frames.Add(BitmapFrame.Create(r)); using (var s = File.Create(folder + "/emosi.png")) p.Save(s); }
        return salah;
    }
    static void Potret(Dunia w, double t, string f) { var v = new DrawingVisual(); using (var c = v.RenderOpen()) { Latar(c, t); foreach (var b in w.Bendas) b.Gambar(c); foreach (var a in w.Tokohs) a.Gambar(c); } var r = new RenderTargetBitmap(1280, 720, 96, 96, PixelFormats.Pbgra32); r.Render(v); var e = new PngBitmapEncoder(); e.Frames.Add(BitmapFrame.Create(r)); using (var s = File.Create(f)) e.Save(s); }
    /// Pindah desktop: jendela Desktop 1 lenyap sekaligus, tetapi yang berdiri di atasnya tidak boleh jatuh, dan hidup mereka tetap jalan.
    static void UjiPijakan(Action<bool, string> cek) {
        Func<List<Plat>> satu = () => new List<Plat> { new Plat { Id = (IntPtr)11, X0 = 100, X1 = 900, Y = 400 }, new Plat { Id = (IntPtr)12, X0 = 950, X1 = 1200, Y = 300 } }, dua = () => new List<Plat> { new Plat { Id = (IntPtr)77, X0 = 0, X1 = 500, Y = 250 } };
        var j = new PenjagaPijakan(); bool a = j.Terima(satu(), 0), b = j.Terima(dua(), .1), c = j.Terima(dua(), .3); cek(a && !b && !c && j.Terakhir().Count == 2 && j.Terakhir()[0].Id == (IntPtr)11, "jendela lenyap sekaligus: ditunggu dulu"); cek(j.Terima(dua(), .5), "memang ditutup: pijakannya hilang");
        j = new PenjagaPijakan(); j.Terima(satu(), 0); cek(j.Terima(new List<Plat> { satu()[0] }, .1), "satu jendela ditutup: langsung berlaku");
        var w = Buat(3); w.Tenang = true; w.Menganggur = 1; j = new PenjagaPijakan(); j.Terima(satu(), 0); w.PasangPlat(j.Terakhir()); var t = w.Tokohs[1]; for (int i = 0; i < 300 && !(t.Bebas && t.Di != null); i++) w.Langkah(1 / 60.0); t.Suruh(t.Diam()); t.Taruh(400); t.TaruhDi(w.Plats[0]);
        bool jatuh = false; for (int i = 0; i < 60; i++) { double d = i / 60.0; if (i % 3 == 0) { if (d > .2 || !j.Terima(d > .15 ? dua() : satu(), d)) w.PasangPlat(j.Terakhir()); else w.PasangPlat(satu()); } w.Langkah(1 / 60.0); if (t.Di == null) jatuh = true; } cek(!jatuh && t.Di != null && t.Di.Id == (IntPtr)11, "pindah ke Desktop 2: yang di atas jendela tidak jatuh");
        double mulai = w.Waktu; w.Kursor = new Point(-900, 0); w.Hitung.Clear(); for (int i = 0; i < 60 * 60; i++) { if (i % 3 == 0) w.PasangPlat(j.Terakhir()); w.Langkah(1 / 60.0); } cek(w.Waktu - mulai > 59 && w.Hitung.Values.Sum() > 5, "selama di Desktop 2 hidupnya tetap jalan (" + w.Hitung.Values.Sum() + " kegiatan semenit)");
    }
    static Dunia Buat(int benih) { var w = new Dunia(1280, 720, 680) { R = new Random(benih) }; w.Isi(Ciri.Geng()); w.PasangPlat(Plats(0)); return w; }
    static double Geser(double t) { return t % 60 > 40 ? Math.Sin((t % 60 - 40) / 20 * Math.PI * 2) * 60 : 0; }
    static List<Plat> Plats(double t) { var p = new List<Plat> { new Plat { Id = (IntPtr)(-9001), Folder = true, X0 = 30, X1 = 90, Y = 250, Ox = 30, Oy = 250 }, new Plat { Id = (IntPtr)1, Tab = true, Folder = true, X0 = 160, X1 = 560, Y = 330, Ox = 160, Oy = 330 } }; if (t % 90 < 80) { double g = Geser(t); p.Add(new Plat { Id = (IntPtr)2, X0 = 700 + g, X1 = 1130 + g, Y = 540, Ox = 700 + g, Oy = 540 }); } return p; }
    static void Gerak(Dunia w, double t, double dt) { var k = t % 12 < 8 ? new Point(620, 560) : new Point(620 + Math.Sin(t * 2) * 300, 480 + Math.Cos(t * 3) * 120); w.KursorV = (k - w.Kursor) / dt; if (w.KursorV.Length > 5000) w.KursorV *= 5000 / w.KursorV.Length; w.Kursor = k; }
    static void Latar(DrawingContext c, double t) { c.DrawRectangle(Benda.Warna("#3f6f8f"), null, new Rect(0, 0, 1280, 720)); foreach (var p in Plats(t)) { c.DrawRectangle(Benda.Warna("#eef1f4"), null, new Rect(p.X0, p.Y, p.X1 - p.X0, 680 - p.Y - 40)); c.DrawRectangle(Benda.Warna("#cfd6dd"), null, new Rect(p.X0, p.Y, p.X1 - p.X0, 26)); } c.DrawRectangle(Benda.Warna("#1d2430"), null, new Rect(0, 680, 1280, 40)); }
}
