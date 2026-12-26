// Mata Claude di layar. Hanya menyala setelah pengguna mengizinkannya lewat klik kanan (boleh-lihat.txt), dan hanya di laptop pembuatnya.
// Pemantau: beberapa kali sedetik, gambar sangat kecil dibandingkan di memori untuk tahu bagian mana yang berubah; tidak disimpan, tidak dikirim.
// Foto: hanya saat Claude berpikir, satu foto kecil dikirim ke Claude. Jendela yang tampak rahasia dihitamkan lebih dulu.
using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Runtime.InteropServices; using System.Text; using System.Threading; using System.Windows; using System.Windows.Controls; using System.Windows.Media; using System.Windows.Media.Imaging;
using GD = System.Drawing;

public static class Mata {
    [DllImport("gdi32.dll")] static extern bool StretchBlt(IntPtr a, int x, int y, int l, int t, IntPtr b, int bx, int by, int bl, int bt, uint op);
    [DllImport("gdi32.dll")] static extern int SetStretchBltMode(IntPtr h, int m);
    [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr h);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetWindowText(IntPtr h, StringBuilder s, int n);
    public const int Lebar = 1152; const int GL = 48, GT = 27; public static volatile bool Nyala; static Thread kerja; static readonly double[] zona = new double[9]; static int besar; static readonly object kunci = new object();
    static readonly string[] nama = { "kiri atas", "tengah atas", "kanan atas", "kiri", "tengah", "kanan", "kiri bawah", "tengah bawah", "kanan bawah" };
    /// Judul hanya dicocokkan di laptop ini dengan daftar kata; tidak disimpan dan tidak dikirim.
    static readonly string[] rahasia = { "password", "sandi", "login", "log in", "sign in", "masuk ke", "otp", "bank", "brimo", "livin", "dompet", "paypal", "inprivate", "incognito", "penyamaran", "whatsapp", "telegram", "signal", "messenger", "gmail", "outlook" }, programRahasia = { "keepass", "keepassxc", "1password", "bitwarden", "lastpass", "whatsapp", "telegram", "signal" };
    public static bool TampakRahasia(string judul, string program) { var j = (judul ?? "").ToLowerInvariant(); var p = (program ?? "").ToLowerInvariant(); return rahasia.Any(j.Contains) || programRahasia.Any(p.StartsWith); }
    /// Bagian jendela rahasia yang benar-benar terlihat, setelah dikurangi jendela di depannya. Urutan: paling depan dulu.
    public static List<GD.Rectangle> Tutupan(IEnumerable<KeyValuePair<GD.Rectangle, bool>> jendela) {
        var hasil = new List<GD.Rectangle>(); var depan = new List<GD.Rectangle>(); foreach (var j in jendela) { if (j.Value) { var sisa = new List<GD.Rectangle> { j.Key }; foreach (var f in depan) sisa = sisa.SelectMany(s => Kurangi(s, f)).ToList(); hasil.AddRange(sisa); } else depan.Add(j.Key); } return hasil;
    }
    static IEnumerable<GD.Rectangle> Kurangi(GD.Rectangle a, GD.Rectangle b) {
        var i = GD.Rectangle.Intersect(a, b); if (i.Width <= 0 || i.Height <= 0) { yield return a; yield break; }
        if (i.Top > a.Top) yield return GD.Rectangle.FromLTRB(a.Left, a.Top, a.Right, i.Top); if (i.Bottom < a.Bottom) yield return GD.Rectangle.FromLTRB(a.Left, i.Bottom, a.Right, a.Bottom); if (i.Left > a.Left) yield return GD.Rectangle.FromLTRB(a.Left, i.Top, i.Left, i.Bottom); if (i.Right < a.Right) yield return GD.Rectangle.FromLTRB(i.Right, i.Top, a.Right, i.Bottom);
    }
    static List<KeyValuePair<GD.Rectangle, bool>> Jendela() {
        var h = new List<KeyValuePair<GD.Rectangle, bool>>(); uint aku = (uint)System.Diagnostics.Process.GetCurrentProcess().Id;
        Win.EnumWindows((w, l) => {
            if (!Win.IsWindowVisible(w) || Win.IsIconic(w)) return true; uint p; Win.GetWindowThreadProcessId(w, out p); if (p == aku) return true; int tutup; if (Win.DwmGetWindowAttribute(w, 14, out tutup, 4) == 0 && tutup != 0) return true; var k = Win.Kelas(w); if (k == "Progman" || k == "WorkerW" || (Win.GetWindowLong(w, -20) & 0x20) != 0) return true;
            Win.RECT q; if (Win.DwmGetWindowAttribute(w, 9, out q, 16) != 0 && !Win.GetWindowRect(w, out q)) return true; if (q.R - q.L < 40 || q.B - q.T < 30) return true;
            var s = new StringBuilder(300); GetWindowText(w, s, 300); var program = ""; try { using (var x = System.Diagnostics.Process.GetProcessById((int)p)) program = x.ProcessName; } catch (ArgumentException) { } catch (InvalidOperationException) { }
            h.Add(new KeyValuePair<GD.Rectangle, bool>(GD.Rectangle.FromLTRB(q.L, q.T, q.R, q.B), TampakRahasia(s.ToString(), program))); return true;
        }, IntPtr.Zero); return h;
    }
    static GD.Rectangle Layar { get { return System.Windows.Forms.Screen.PrimaryScreen.Bounds; } }
    /// Foto layar untuk Claude, atau null kalau gagal atau tidak diizinkan.
    public static byte[] Foto() {
        if (!Nyala) return null; try {
            var b = Layar; var tutup = Tutupan(Jendela()); using (var penuh = new GD.Bitmap(b.Width, b.Height, GD.Imaging.PixelFormat.Format24bppRgb)) {
                using (var g = GD.Graphics.FromImage(penuh)) { g.CopyFromScreen(b.Location, GD.Point.Empty, b.Size); foreach (var r in tutup.Concat(Tutupan(Jendela()))) g.FillRectangle(GD.Brushes.Black, r); } // dicek sebelum dan sesudah memotret
                int t = Lebar * b.Height / b.Width; using (var kecil = new GD.Bitmap(Lebar, t, GD.Imaging.PixelFormat.Format24bppRgb)) { using (var g = GD.Graphics.FromImage(kecil)) { g.InterpolationMode = GD.Drawing2D.InterpolationMode.HighQualityBilinear; g.DrawImage(penuh, 0, 0, Lebar, t); } using (var m = new MemoryStream()) { var k = GD.Imaging.ImageCodecInfo.GetImageEncoders().First(c => c.MimeType == "image/jpeg"); var a = new GD.Imaging.EncoderParameters(1); a.Param[0] = new GD.Imaging.EncoderParameter(GD.Imaging.Encoder.Quality, 72L); kecil.Save(m, k, a); return m.ToArray(); } }
            }
        } catch (System.ComponentModel.Win32Exception) { return null; } catch (ExternalException) { return null; } catch (ArgumentException) { return null; }
    }
    /// Sepotong layar untuk diacak di tampilan. Tidak pernah dikirim ke mana pun.
    public static BitmapSource Potong(Rect r, double skala) {
        try { int l = (int)(r.Width * skala), t = (int)(r.Height * skala); using (var b = new GD.Bitmap(l, t, GD.Imaging.PixelFormat.Format32bppRgb)) { using (var g = GD.Graphics.FromImage(b)) g.CopyFromScreen((int)(r.X * skala), (int)(r.Y * skala), 0, 0, new GD.Size(l, t)); var h = b.GetHbitmap(); try { var s = System.Windows.Interop.Imaging.CreateBitmapSourceFromHBitmap(h, IntPtr.Zero, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions()); s.Freeze(); return s; } finally { DeleteObject(h); } } } catch (System.ComponentModel.Win32Exception) { return null; } catch (ExternalException) { return null; } catch (ArgumentException) { return null; }
    }
    public static void Atur(bool nyala) {
        Nyala = nyala; if (!nyala || kerja != null) return; kerja = new Thread(() => { byte[] lalu = null; while (true) { Thread.Sleep(Nyala ? 600 : 1500); if (!Nyala) { lalu = null; continue; } var kini = Kecil(); if (kini != null && lalu != null) Banding(lalu, kini); lalu = kini; } }) { IsBackground = true, Name = "mata", Priority = ThreadPriority.BelowNormal }; kerja.Start();
    }
    static byte[] Kecil() {
        try { var b = Layar; using (var k = new GD.Bitmap(GL, GT, GD.Imaging.PixelFormat.Format32bppRgb)) { using (var layar = GD.Graphics.FromHwnd(IntPtr.Zero)) using (var g = GD.Graphics.FromImage(k)) { var a = g.GetHdc(); var c = layar.GetHdc(); try { SetStretchBltMode(a, 3); StretchBlt(a, 0, 0, GL, GT, c, 0, 0, b.Width, b.Height, 0x00CC0020); } finally { g.ReleaseHdc(a); layar.ReleaseHdc(c); } } var d = k.LockBits(new GD.Rectangle(0, 0, GL, GT), GD.Imaging.ImageLockMode.ReadOnly, k.PixelFormat); var x = new byte[GL * GT * 4]; Marshal.Copy(d.Scan0, x, 0, x.Length); k.UnlockBits(d); return x; } } catch (System.ComponentModel.Win32Exception) { return null; } catch (ExternalException) { return null; } catch (ArgumentException) { return null; }
    }
    public static void Banding(byte[] a, byte[] b) {
        int n = 0; var z = new int[9]; for (int y = 0; y < GT; y++) for (int x = 0; x < GL; x++) { int i = (y * GL + x) * 4; if (Math.Abs(a[i] - b[i]) + Math.Abs(a[i + 1] - b[i + 1]) + Math.Abs(a[i + 2] - b[i + 2]) > 60) { n++; z[y * 3 / GT * 3 + x * 3 / GL]++; } }
        lock (kunci) { for (int i = 0; i < 9; i++) zona[i] = zona[i] * .985 + (z[i] > 7 ? 1 : 0); if (n > GL * GT * .45) besar++; }
    }
    /// Apakah layar baru saja berubah besar-besaran sejak terakhir ditanya.
    public static bool BerubahBesar() { lock (kunci) { bool b = besar > 0; besar = 0; return b; } }
    public static string Gerakan() { lock (kunci) { var r = Enumerable.Range(0, 9).Where(i => zona[i] > 3).OrderByDescending(i => zona[i]).Take(3).Select(i => nama[i] + (zona[i] > 25 ? " (terus bergerak)" : "")).ToList(); return r.Count == 0 ? "Layarnya diam semenit terakhir." : "Yang bergerak di layar semenit terakhir: " + string.Join(", ", r) + "."; } }
}

/// Mata kecil di pojok kanan bawah: selalu tampak selama Claude boleh melihat, dan berkedip hijau saat fotonya dikirim.
public class TandaMata : Benda, IDetik {
    readonly Dunia w; public double Kilat; bool ubah = true; public TandaMata(Dunia d) { w = d; }
    public void Detik(double dt) { bool tadi = Kilat > 0; Kilat = Math.Max(0, Kilat - dt); ubah = tadi != Kilat > 0; }
    public void Kirim() { Kilat = 3; } public override bool Berubah { get { return ubah || Kilat > 2.8; } } public override Rect Kotak() { return new Rect(w.L - 52, w.Lantai - 34, 44, 28); }
    public override void Gambar(DrawingContext d) { var r = Kotak(); var p = new Point(r.X + 22, r.Y + 14); d.DrawEllipse(Warna("#fff8e8"), Pena("#20242b", 2.4), p, 18, 10); d.DrawEllipse(Warna(Kilat > 0 ? "#35b44a" : "#f07a2e"), Pena("#20242b", 1.6), p, 7, 7); d.DrawEllipse(Warna("#20242b"), null, p, 2.8, 2.8); }
}

/// Huruf di sepotong layar tampak berhamburan, lalu kembali. Yang bergerak hanya fotonya; tulisan aslinya tidak disentuh.
public class Acakan : Benda, IDetik {
    public const double L = 340, T = 104, Lama = 6.4; const int SL = 20, ST = 26; readonly Rect r; public double Umur; readonly List<double[]> keping = new List<double[]>(); readonly List<ImageBrush> kuas = new List<ImageBrush>(); readonly Brush alas; public Func<bool> Batal; public int Banyak { get { return keping.Count; } }
    public Acakan(Rect di, BitmapSource foto, Random acak) {
        r = di; int l = foto.PixelWidth, t = foto.PixelHeight; var f = new FormatConvertedBitmap(foto, PixelFormats.Bgr32, null, 0); var x = new byte[l * t * 4]; f.CopyPixels(x, l * 4, 0); double kx = l / r.Width, ky = t / r.Height;
        var hitung = new Dictionary<int, int>(); for (int i = 0; i < x.Length; i += 28) { int w = x[i] >> 3 | x[i + 1] >> 3 << 5 | x[i + 2] >> 3 << 10; int n; hitung.TryGetValue(w, out n); hitung[w] = n + 1; } int u = hitung.OrderByDescending(q => q.Value).First().Key; byte B = (byte)((u & 31) << 3 | 4), G = (byte)((u >> 5 & 31) << 3 | 4), M = (byte)((u >> 10 & 31) << 3 | 4); alas = new SolidColorBrush(Color.FromRgb(M, G, B)); alas.Freeze();
        var tempat = new List<Point>(); for (double y = 0; y + ST <= r.Height; y += ST) for (double q = 0; q + SL <= r.Width; q += SL) {
            int beda = 0, semua = 0; for (int py = (int)(y * ky); py < (int)((y + ST) * ky) && py < t; py += 2) for (int px = (int)(q * kx); px < (int)((q + SL) * kx) && px < l; px += 2) { int i = (py * l + px) * 4; semua++; if (Math.Abs(x[i] - B) + Math.Abs(x[i + 1] - G) + Math.Abs(x[i + 2] - M) > 110) beda++; }
            if (semua == 0 || beda < semua * .04) continue; tempat.Add(new Point(q, y)); var k = new ImageBrush(foto) { ViewboxUnits = BrushMappingMode.RelativeToBoundingBox, Viewbox = new Rect(q / r.Width, y / r.Height, SL / r.Width, ST / r.Height), Stretch = Stretch.Fill }; k.Freeze(); kuas.Add(k);
        }
        var tujuan = tempat.OrderBy(p => acak.Next()).ToList(); for (int i = 0; i < tempat.Count; i++) keping.Add(new[] { tempat[i].X, tempat[i].Y, tujuan[i].X, tujuan[i].Y, acak.NextDouble() * 2 - 1, acak.NextDouble() * .5 });
    }
    public void Detik(double dt) { Umur += dt; if (Batal != null && Batal() && Umur < Lama - .5) Umur = Lama - .5; if (Umur > Lama) Mati = true; }
    public override Rect Kotak() { return new Rect(r.X - 14, r.Y - 24, r.Width + 28, r.Height + 48); }
    public override void Gambar(DrawingContext d) {
        for (int i = 0; i < keping.Count; i++) d.DrawRectangle(alas, null, new Rect(r.X + keping[i][0] - .5, r.Y + keping[i][1] - .5, SL + 1, ST + 1));
        for (int i = 0; i < keping.Count; i++) { var k = keping[i]; double a = Math.Max(0, Math.Min(1, (Umur - k[5]) / .8)), z = Math.Max(0, Math.Min(1, (Lama - .1 - Umur) / .7)), q = Math.Min(a, z); q = q * q * (3 - 2 * q); double x = k[0] + (k[2] - k[0]) * q, y = k[1] + (k[3] - k[1]) * q - 20 * Math.Sin(q * Math.PI) + (q >= 1 ? 1.6 * Math.Sin(Umur * 9 + i) : 0); d.PushTransform(new RotateTransform(k[4] * 26 * q, r.X + x + SL / 2.0, r.Y + y + ST / 2.0)); d.DrawRectangle(kuas[i], null, new Rect(r.X + x, r.Y + y, SL, ST)); d.Pop(); }
    }
}

/// Kertas tempel kecil dari Claude. Tidak merebut fokus, bisa ditutup kapan saja, dan hilang sendiri.
public class Tempel : Window {
    public static readonly List<Tempel> Ada = new List<Tempel>();
    public Tempel(string isi, double x, double y) {
        Title = "Claude"; WindowStyle = WindowStyle.ToolWindow; ResizeMode = ResizeMode.NoResize; ShowInTaskbar = false; ShowActivated = false; Topmost = true; Width = 230; SizeToContent = SizeToContent.Height; Left = x; Top = y; Background = Benda.Warna("#f7e07a");
        Content = new TextBlock { Text = isi, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(16, 14, 16, 20), FontFamily = new FontFamily("Segoe Print"), FontSize = 16, Foreground = Benda.Warna("#20242b") }; Ada.Add(this); Closed += delegate { Ada.Remove(this); }; var j = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromMinutes(3) }; j.Tick += delegate { j.Stop(); Close(); }; j.Start();
    }
    static readonly string[] surat = { "Halo.", "Halo lagi.", "Ini catatan ketiga. Yang keempat lebih penting.", "Bohong. Tidak penting.", "Tutup satu, semuanya ikut pergi. Coba saja.", "Sudah minum air belum?" };
    /// Enam catatan muncul beruntun. Ditutup satu, semuanya ikut tertutup; dibiarkan, hilang sendiri dalam 20 detik; pengguna mengetik, langsung bubar.
    public static void Banjir(double l, double lantai, Func<bool> batal) {
        var acak = new Random(); var semua = new List<Tempel>(); int n = 0; bool beres = false; double umur = 0; var j = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromSeconds(.35) };
        Action bubar = () => { if (beres) return; beres = true; j.Stop(); foreach (var t in semua.ToList()) t.Close(); };
        j.Tick += delegate { umur += .35; if (umur > 20 || batal()) { bubar(); return; } if (n >= surat.Length) return; var t = new Tempel(Kata.T(surat[n]), 30 + (l - 300) * (n % 3 + acak.NextDouble() * .8) / 3, 40 + (lantai - 320) * (n / 3 + acak.NextDouble() * .7) / 2); n++; semua.Add(t); t.Closed += delegate { bubar(); }; t.Show(); }; j.Start();
    }
}

public partial class Dunia {
    /// Diisi versi layar kalau Claude boleh melihat dan membuka sesuatu. Di Kertas Coretan kosong.
    public static Func<double, double, Benda> PengacakLayar; public static Func<string, string, bool> Pembuka; public static double SkalaFoto = 1;
}
