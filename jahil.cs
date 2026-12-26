// Jahil sungguhan di desktop, hanya untuk tokoh Claude di laptop pembuatnya dan hanya selama "Jahil banget" menyala.
// Ikon folder: hanya LETAKNYA yang digeser, lalu dipulangkan sendiri. Folder dan isinya tidak dibuka, dipindah, atau diubah, dan namanya tidak dibaca.
// Layar retak: hanya gambar. Tidak ada berkas, setelan, atau jendela yang dirusak.
using System; using System.Collections; using System.Collections.Generic; using System.Globalization; using System.IO; using System.Linq; using System.Runtime.InteropServices; using System.Threading; using System.Windows; using System.Windows.Media;

static partial class IkonFolder {
    class Pindahan { public byte[] Tanda; public Win.POINT Asal, Kini; public double Sampai; }
    public const double Lama = 45; public const int Paling = 3; static readonly List<Pindahan> pindah = new List<Pindahan>(); static readonly System.Diagnostics.Stopwatch jamIkon = System.Diagnostics.Stopwatch.StartNew(); static readonly System.Collections.Concurrent.ConcurrentQueue<Action<Meja, double>> perintah = new System.Collections.Concurrent.ConcurrentQueue<Action<Meja, double>>(); static readonly AutoResetEvent ada = new AutoResetEvent(false);
    static readonly string berkas = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "ikon-asal.txt"); static readonly Random undi = new Random(); static bool dimuat;
    [DllImport("shell32.dll")] static extern uint ILGetSize(IntPtr p); [DllImport("user32.dll")] static extern bool GetClientRect(IntPtr h, out Win.RECT r);
    static byte[] Salin(IntPtr p) { var b = new byte[ILGetSize(p)]; Marshal.Copy(p, b, 0, b.Length); return b; }
    /// Letak aslinya ditulis SEBELUM ikonnya digeser, jadi walau laptopnya mati mendadak, ikonnya tetap bisa dipulangkan.
    static void Tulis() { if (pindah.Count == 0) { if (File.Exists(berkas)) File.Delete(berkas); return; } File.WriteAllLines(berkas, pindah.Select(p => string.Join("|", Convert.ToBase64String(p.Tanda), p.Asal.X, p.Asal.Y, p.Kini.X, p.Kini.Y))); }
    static void MuatPindahan() { dimuat = true; if (!File.Exists(berkas)) return; foreach (var s in File.ReadAllLines(berkas).Take(20)) { var k = s.Split('|'); int a, b, c, d; if (k.Length != 5 || !int.TryParse(k[1], out a) || !int.TryParse(k[2], out b) || !int.TryParse(k[3], out c) || !int.TryParse(k[4], out d)) continue; try { pindah.Add(new Pindahan { Tanda = Convert.FromBase64String(k[0]), Asal = new Win.POINT { X = a, Y = b }, Kini = new Win.POINT { X = c, Y = d } }); } catch (FormatException) { } } }
    static bool Dekat(Win.POINT a, Win.POINT b, Win.POINT kisi) { return Math.Abs(a.X - b.X) < kisi.X * .6 && Math.Abs(a.Y - b.Y) < kisi.Y * .6; }
    static bool Pegang { get { return System.Windows.Forms.Control.MouseButtons != System.Windows.Forms.MouseButtons.None; } } // jangan berebut dengan pengguna yang sedang menyeret sesuatu
    static void Taruh(Meja m, IntPtr p, Win.POINT ke) { m.Isi.SelectAndPositionItems(1, new[] { p }, new[] { ke }, 0x80); }
    /// Tiap ikon di desktop: penandanya dan letaknya. Penandanya harus dibebaskan pemanggil.
    static List<KeyValuePair<IntPtr, Win.POINT>> Daftar(Meja m) { var h = new List<KeyValuePair<IntPtr, Win.POINT>>(); int n; m.Isi.ItemCount(2, out n); for (int i = 0; i < n && i < 400; i++) { IntPtr p; m.Isi.Item(i, out p); Win.POINT t; m.Isi.GetItemPosition(p, out t); h.Add(new KeyValuePair<IntPtr, Win.POINT>(p, t)); } return h; }
    /// Menggeser folder yang ada di titik itu ke petak kosong yang tidak jauh. Dikerjakan di utas ikon, jadi gambar tidak tersendat.
    public static void Geser(Point di) {
        perintah.Enqueue((m, skala) => {
            if (pindah.Count >= Paling || Pegang || m.Isi.GetAutoArrange() == 0) return; var semua = Daftar(m); try {
                Win.POINT kisi; m.Isi.GetSpacing(out kisi); if (kisi.X < 20 || kisi.Y < 20) return; Win.RECT r; GetClientRect(m.Ikon, out r); double u = Ukuran(); int bawah = Math.Min(r.B, System.Windows.Forms.Screen.PrimaryScreen.WorkingArea.Bottom);
                var pilih = semua.Where(q => { var t = q.Value; ClientToScreen(m.Ikon, ref t); return Math.Abs(t.X / skala + u / 2 - di.X) < 60 && Math.Abs(t.Y / skala + u / 2 - di.Y) < 60; }).ToList(); if (pilih.Count == 0) return; var i = pilih[0]; if (pindah.Any(x => Sama(m, x.Tanda, i.Key))) return;
                var kosong = new List<Win.POINT>(); for (int a = -4; a <= 4; a++) for (int b = -3; b <= 3; b++) { if (Math.Abs(a) + Math.Abs(b) < 2) continue; var t = new Win.POINT { X = i.Value.X + a * kisi.X, Y = i.Value.Y + b * kisi.Y }; if (t.X < 0 || t.Y < 0 || t.X > r.R - kisi.X || t.Y > bawah - kisi.Y || semua.Any(q => Dekat(q.Value, t, kisi)) || pindah.Any(q => Dekat(q.Asal, t, kisi))) continue; kosong.Add(t); }
                if (kosong.Count == 0) return; var ke = kosong[undi.Next(kosong.Count)]; var d = new Pindahan { Tanda = Salin(i.Key), Asal = i.Value, Kini = ke, Sampai = jamIkon.Elapsed.TotalSeconds + Lama }; pindah.Add(d); Tulis(); Taruh(m, i.Key, ke); Win.POINT jadi; m.Isi.GetItemPosition(i.Key, out jadi); d.Kini = jadi; Tulis();
            } finally { foreach (var q in semua) Marshal.FreeCoTaskMem(q.Key); }
        }); ada.Set();
    }
    static bool Sama(Meja m, byte[] tanda, IntPtr p) { var h = GCHandle.Alloc(tanda, GCHandleType.Pinned); try { return (short)(m.Folder.CompareIDs((IntPtr)0x10000000, h.AddrOfPinnedObject(), p) & 0xFFFF) == 0; } finally { h.Free(); } }
    /// Kalau pengguna sudah memindahkan ikonnya sendiri, letak pilihannya yang berlaku.
    static void Pulangkan(Meja m, bool semuanya) {
        if (!dimuat) MuatPindahan(); if (pindah.Count == 0 || Pegang) return; var waktunya = pindah.Where(p => semuanya || jamIkon.Elapsed.TotalSeconds > p.Sampai).ToList(); if (waktunya.Count == 0) return; var semua = Daftar(m);
        try { Win.POINT kisi; m.Isi.GetSpacing(out kisi); foreach (var d in waktunya) { foreach (var q in semua) if (Sama(m, d.Tanda, q.Key)) { if (Dekat(q.Value, d.Kini, kisi)) Taruh(m, q.Key, d.Asal); break; } pindah.Remove(d); Tulis(); } } finally { foreach (var q in semua) Marshal.FreeCoTaskMem(q.Key); }
    }
    /// Memulangkan semua sekarang juga. Menunggu paling lama tiga detik, dipakai saat program ditutup.
    public static bool PulangkanSemua() { if (jalan == null) return true; var beres = new ManualResetEvent(false); perintah.Enqueue((m, s) => { Pulangkan(m, true); beres.Set(); }); ada.Set(); return beres.WaitOne(3000); }
    public static int Tergeser { get { return pindah.Count; } }
    static void Kerjakan(double skala) { if (perintah.IsEmpty && dimuat && pindah.Count == 0) return; if (!dimuat && !File.Exists(berkas) && perintah.IsEmpty) { dimuat = true; return; } var m = BukaMeja(); if (m == null) return; Pulangkan(m, false); Action<Meja, double> a; while (perintah.TryDequeue(out a)) a(m, skala); }
}

/// Retakan di layar: hanya gambar tembus klik. Sembuh sendiri, atau lebih cepat kalau pengguna mulai bekerja.
public class Retakan : Benda, IDetik {
    public const double R = 150, Lama = 13; readonly Point p; readonly List<List<Point>> garis = new List<List<Point>>(); readonly Dunia w; double umur; public Func<bool> Batal;
    public Retakan(Dunia d, Point di) {
        w = d; p = new Point(Math.Max(R + 6, Math.Min(d.L - R - 6, di.X)), Math.Max(R + 6, Math.Min(d.Lantai - R - 6, di.Y))); int n = 11; var jari = new List<List<Point>>();
        for (int i = 0; i < n; i++) { double a = Math.PI * 2 * (i + d.Acak(-.3, .3)) / n, l = R * d.Acak(.62, .98); var g = new List<Point> { p }; for (int k = 1; k <= 5; k++) { a += d.Acak(-.13, .13); g.Add(p + new Vector(Math.Cos(a), Math.Sin(a)) * l * k / 5); } jari.Add(g); garis.Add(g); if (d.R.Next(2) == 0) { double b = a + d.Acak(.4, .8) * (d.R.Next(2) * 2 - 1); garis.Add(new List<Point> { g[3], g[3] + new Vector(Math.Cos(b), Math.Sin(b)) * l * .3 }); } }
        foreach (int k in new[] { 1, 3 }) for (int i = 0; i < n; i++) if (d.R.Next(4) > 0) garis.Add(new List<Point> { jari[i][k], jari[(i + 1) % n][k] });
    }
    public void Detik(double dt) { umur += dt; if (Batal != null && umur > .6 && umur < Lama - .8 && Batal()) umur = Lama - .8; if (umur > Lama) Mati = true; }
    public override Rect Kotak() { return new Rect(p.X - R - 5, p.Y - R - 5, R * 2 + 10, R * 2 + 10); }
    public override void Gambar(DrawingContext d) {
        double tumbuh = Math.Min(1, umur / .14), pulih = Math.Max(0, Math.Min(1, (umur - (Lama - 1.6)) / 1.5)); d.PushOpacity(1 - pulih); d.PushTransform(new ScaleTransform(tumbuh, tumbuh, p.X, p.Y)); foreach (var g in garis) { Garis(d, Pena("#c8101418", 3.2), g); } d.PushTransform(new TranslateTransform(1.2, 1.2)); foreach (var g in garis) Garis(d, Pena("#e6ffffff", 1.3), g); d.Pop(); d.DrawEllipse(Warna("#55ffffff"), null, p, 13, 11); d.Pop(); d.Pop();
        if (pulih > 0 && pulih < 1) for (int i = 0; i < 6; i++) { double a = i * 1.047 + umur; d.DrawEllipse(Warna("#f7cf2e"), Pena("#20242b", 1.4), p + new Vector(Math.Cos(a), Math.Sin(a)) * R * .55 * (1 - pulih), 3.4, 3.4); }
    }
}

public partial class Dunia { /* sakelar pengguna */ public static bool JahilMati; public static Action<Point> PenggeserIkon; public static Func<Point, Benda> Peretak; public static bool BolehUsil() { return Mengganggu == null || !Mengganggu(); } public static Func<bool> Mengganggu; }

public partial class Tokoh {
    List<Plat> IkonTampak() { return w.Plats.Where(p => p.Folder && p.Id.ToInt64() <= -9000).ToList(); }
    /// Mendekat, menggambar panah ke arah ikonnya, lalu ikonnya pindah sungguhan.
    IEnumerator PindahIkon(string kata) {
        var ada = IkonTampak(); if (Dunia.PenggeserIkon == null || ada.Count == 0 || Di == null || !Dunia.BolehUsil()) { yield return Santai(); yield break; } var p = ada[w.R.Next(ada.Count)]; double x = (p.X0 + p.X1) / 2; if (Math.Abs(x - X) > 130 && Di != null) yield return Pergi(Math.Max(Di.X0 + 16, Math.Min(Di.X1 - 16, x - Math.Sign(x - X) * 60)), true); if (Di == null) yield break;
        Hadap = x >= X ? 1 : -1; pandang = new Point(x, p.Y + 20); yield return Menggambar(.9); if (Di == null || !Dunia.BolehUsil()) { pandang = null; yield break; } Dunia.PenggeserIkon(new Point(x, p.Y + 17)); Catat("pindah ikon"); if (kata.Length > 0) Katakan(kata); double t = 1.6; while (t > 0 && Di != null) { t -= dt; double s = Math.Sin(w.Waktu * 15) * .2; mau = P(-.08, -.2, .14, .06, -.14, .06, 2.5 + s, .3, 2.3 - s, .3); yield return null; } pandang = null;
    }
    /// Satu ketukan ke layar, lalu layarnya tampak retak.
    IEnumerator Retakkan(Langkah l) {
        if (Dunia.Peretak == null || Di == null || !Dunia.BolehUsil() || w.Bendas.OfType<Retakan>().Any()) { yield return Santai(); yield break; } double x = l.X > 0 ? l.X : X + 90 * Hadap; if (Math.Abs(x - X) > 150) yield return Pergi(Math.Max(Di.X0 + 16, Math.Min(Di.X1 - 16, x - Math.Sign(x - X) * 90)), true); if (Di == null) yield break; Hadap = x >= X ? 1 : -1; pandang = new Point(X + 80 * Hadap, Y - 130);
        double t = .5; laju = 14; while (t > 0 && Di != null) { t -= dt; mau = P(-.2, -.1, .2, .1, -.3, .2, -1.1, 1.2, .5, .6); yield return null; } laju = 34; mau = P(.25, 0, .4, .3, -.4, .2, 1.9, .1, -.5, .4); yield return Tunggu(.12); if (Di == null) yield break; var b = Dunia.Peretak(new Point(X + 95 * Hadap, Y - 150)); if (b != null) { w.Bendas.Add(b); Catat("retakkan layar"); if (l.Kata.Length > 0) Katakan(l.Kata); } laju = 16; mau = Kena; yield return Tunggu(1.3); pandang = null;
    }
}

/// Mengecilkan atau mendorong jendela, lalu mengembalikannya. Tidak pernah menutup, mengklik, atau mengetik di dalamnya.
public interface IUsilJendela { /* tengah jendela yang bisa diusili, null = tidak ada */ Rect? Pilih(bool geser); bool Lakukan(bool geser, int arah); }
public class UsilJendela : IUsilJendela {
    [StructLayout(LayoutKind.Sequential)] struct Sentuhan { public uint Ukuran, Waktu; } [DllImport("user32.dll")] static extern bool GetLastInputInfo(ref Sentuhan s);
    static double DiamDetik() { var s = new Sentuhan { Ukuran = 8 }; return GetLastInputInfo(ref s) ? unchecked((uint)Environment.TickCount - s.Waktu) / 1000.0 : 0; }
    /// Bisa diganti tes supaya hasilnya tidak bergantung pada mouse pengguna.
    public Func<bool> Dipegang = () => System.Windows.Forms.Control.MouseButtons != System.Windows.Forms.MouseButtons.None; public Func<IntPtr> Depan = Win.GetForegroundWindow; public Func<double> Diam = DiamDetik;
    [DllImport("user32.dll")] static extern bool ShowWindowAsync(IntPtr h, int cara); [DllImport("user32.dll")] static extern bool IsWindow(IntPtr h); [DllImport("user32.dll")] static extern bool IsZoomed(IntPtr h); [DllImport("user32.dll")] static extern IntPtr GetWindow(IntPtr h, uint apa); [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetWindowText(IntPtr h, System.Text.StringBuilder s, int n);
    public const double LamaKecil = 14, LamaGeser = 22, JedaKecil = 40, JedaGeser = 25;
    /// Permainan dan rapat: mengecilkannya bisa merugikan pengguna sungguhan. Selama salah satunya di depan, semua jendela dibiarkan.
    static readonly string[] jangan = { "robloxplayerbeta", "javaw", "minecraft", "zoom", "teams", "ms-teams", "obs64", "duniabalok", "rumah3d", "coretanhidup" };
    readonly double skala; readonly Func<double> jam; readonly Func<bool> sibuk; public Func<IntPtr, bool> Saring; IntPtr incaran; double kecilLalu = -1e9, geserLalu = -1e9;
    IntPtr kecil, sesudah; double kecilSampai; bool kecilPenuh; IntPtr geser; Win.RECT asal; int dari, ke; double geserMulai, geserSampai; bool pulang, goyang;
    public UsilJendela(double s, Func<double> j, Func<bool> b) { skala = s; jam = j; sibuk = b; }
    static string Nama(IntPtr h) { uint p; Win.GetWindowThreadProcessId(h, out p); try { using (var q = System.Diagnostics.Process.GetProcessById((int)p)) return q.ProcessName.ToLowerInvariant(); } catch (ArgumentException) { return ""; } catch (InvalidOperationException) { return ""; } }
    bool Pegang { get { return Dipegang(); } }
    List<IntPtr> Calon(bool untukGeser) {
        var h = new List<IntPtr>(); var layar = System.Windows.Forms.Screen.PrimaryScreen.WorkingArea; if (Saring == null && jangan.Contains(Nama(Depan()))) return h;
        Win.EnumWindows((w, l) => {
            if (h.Count >= 4 || !Win.IsWindowVisible(w) || Win.IsIconic(w) || w == kecil || w == geser) return true; if (Saring != null && !Saring(w)) return true; int tutup; if (Win.DwmGetWindowAttribute(w, 14, out tutup, 4) == 0 && tutup != 0) return true;
            int gaya = Win.GetWindowLong(w, -16), lebih = Win.GetWindowLong(w, -20); if ((gaya & 0x20000) == 0 || (lebih & 0x80) != 0 || (lebih & 0x08000000) != 0 || GetWindow(w, 4) != IntPtr.Zero) return true; var k = Win.Kelas(w); if (k == "Progman" || k == "WorkerW" || k == "Shell_TrayWnd") return true; // kotak pertanyaan dan jendela bantu dibiarkan
            Win.RECT r; Win.GetWindowRect(w, out r); if (r.R - r.L < 160 || r.B - r.T < 100 || (untukGeser && (IsZoomed(w) || r.R - r.L > layar.Width - 90))) return true; var s = new System.Text.StringBuilder(200); GetWindowText(w, s, 200); var n = Nama(w); if (n == "" || jangan.Contains(n) || Mata.TampakRahasia(s.ToString(), n)) return true; h.Add(w); return true;
        }, IntPtr.Zero); return h;
    }
    public Rect? Pilih(bool g) {
        incaran = IntPtr.Zero; double t = jam(); if (sibuk() || Pegang || (g ? geser != IntPtr.Zero || t - geserLalu < JedaGeser : kecil != IntPtr.Zero || t - kecilLalu < JedaKecil)) return null; var c = Calon(g); if (c.Count == 0) return null;
        // Membuka lagi jendela yang dikecilkan mengambil fokus. Karena itu yang dikecilkan hanya jendela yang memang sedang dipakai, atau yang teratas kalau desktopnya yang di depan.
        var depan = Depan(); var k = Win.Kelas(depan); incaran = g || k == "Progman" || k == "WorkerW" ? c[0] : c.Contains(depan) ? depan : IntPtr.Zero; if (incaran == IntPtr.Zero) return null; Win.RECT r; Win.GetWindowRect(incaran, out r); return new Rect(r.L / skala, r.T / skala, (r.R - r.L) / skala, (r.B - r.T) / skala);
    }
    public bool Lakukan(bool g, int arah) {
        var h = incaran; incaran = IntPtr.Zero; if (h == IntPtr.Zero || !IsWindow(h) || Win.IsIconic(h) || sibuk() || Pegang) return false; double t = jam();
        if (!g) { kecilPenuh = IsZoomed(h); if (!ShowWindowAsync(h, 6)) return false; kecil = h; sesudah = IntPtr.Zero; kecilLalu = t; kecilSampai = t + LamaKecil; return true; }
        goyang = false; var layar = System.Windows.Forms.Screen.PrimaryScreen.WorkingArea; Win.GetWindowRect(h, out asal); if (arah == 0) { geser = h; geserMulai = geserLalu = t; goyang = true; return true; } int jauh = (int)(230 * skala), kanan = layar.Right - asal.R, kiri = asal.L - layar.Left; int d = arah > 0 ? Math.Min(jauh, kanan) : -Math.Min(jauh, kiri); if (Math.Abs(d) < 40) d = arah > 0 ? -Math.Min(jauh, kiri) : Math.Min(jauh, kanan); if (Math.Abs(d) < 40) return false;
        geser = h; dari = asal.L; ke = asal.L + d; geserMulai = geserLalu = t; geserSampai = t + LamaGeser; pulang = false; return true;
    }
    static void Taruh(IntPtr h, int x, int y) { Win.SetWindowPos(h, IntPtr.Zero, x, y, 0, 0, 0x1 | 0x4 | 0x10 | 0x200 | 0x4000); } // letaknya saja: ukuran, urutan, dan fokus tidak berubah
    /// Dipanggil tiap detak.
    public void Detik() {
        double t = jam(); if (kecil != IntPtr.Zero && sesudah == IntPtr.Zero && t > kecilLalu + .8) sesudah = Depan(); if (kecil != IntPtr.Zero) { if (!IsWindow(kecil) || (t > kecilSampai - LamaKecil + 1.5 && !Win.IsIconic(kecil))) kecil = IntPtr.Zero; /* pengguna sudah membukanya sendiri */ else if (t > kecilSampai && !sibuk() && !Pegang && (Depan() == sesudah || Diam() > 4)) KembalikanKecil(); /* sudah pindah ke jendela lain: tunggu sampai laptopnya didiamkan */ }
        if (geser == IntPtr.Zero) return; if (!IsWindow(geser) || Win.IsIconic(geser) || IsZoomed(geser)) { geser = IntPtr.Zero; return; } Win.RECT r; Win.GetWindowRect(geser, out r);
        if (goyang) { double u = (t - geserMulai) / 1.5; if (u >= 1 || Pegang) { Taruh(geser, asal.L, asal.T); geser = IntPtr.Zero; goyang = false; return; } Taruh(geser, asal.L + (int)Math.Round(20 * skala * Math.Sin(u * 60) * (1 - u)), asal.T); return; }
        double q = (t - geserMulai) / 1.1; if (q <= 1.25) { if (Pegang) { geser = IntPtr.Zero; return; } double s = Math.Min(1, q); s = s * s * (3 - 2 * s); Taruh(geser, (int)Math.Round(dari + (ke - dari) * s), asal.T); return; }
        if (Math.Abs(r.L - ke) > 3 || Math.Abs(r.T - asal.T) > 3) { geser = IntPtr.Zero; return; } // pengguna memindahkannya sendiri: letak pilihannya yang berlaku
        if (pulang) { geser = IntPtr.Zero; return; } if (t > geserSampai && !sibuk() && !Pegang) { pulang = true; int a = ke; ke = asal.L; dari = a; geserMulai = t; }
    }
    void KembalikanKecil() { if (IsWindow(kecil) && Win.IsIconic(kecil)) { ShowWindowAsync(kecil, kecilPenuh ? 9 : 4); } kecil = IntPtr.Zero; }
    /// Mengembalikan semuanya sekarang juga: saat program ditutup atau jahilnya dimatikan.
    public void Kembalikan() { if (kecil != IntPtr.Zero) KembalikanKecil(); if (geser != IntPtr.Zero && IsWindow(geser)) { Win.RECT r; Win.GetWindowRect(geser, out r); if (Math.Abs(r.T - asal.T) <= 3) Taruh(geser, asal.L, asal.T); geser = IntPtr.Zero; } }
    public bool Kosong { get { return kecil == IntPtr.Zero && geser == IntPtr.Zero; } }
}
public partial class Dunia { public static IUsilJendela Jendela; }
public partial class Tokoh {
    /// Mendekati jendelanya, lalu menariknya ke bawah (mengecil) atau mendorongnya ke samping.
    IEnumerator UsiliJendela(bool geser, string kata) {
        var j = Dunia.Jendela; Rect? r = j == null || Di == null || !Dunia.BolehUsil() ? null : j.Pilih(geser); if (r == null) { yield return Santai(); yield break; } double x = r.Value.X + r.Value.Width / 2; int arah = x < w.L / 2 ? 1 : -1; if (geser) x = arah > 0 ? r.Value.X : r.Value.Right;
        x = Math.Max(Di.X0 + 16, Math.Min(Di.X1 - 16, x)); if (Math.Abs(x - X) > 40) yield return Pergi(x, true); if (Di == null) yield break; Hadap = geser ? arah : X < w.L / 2 ? 1 : -1; pandang = new Point(X + 60 * Hadap, Y - 160); laju = 16; double t = .7; while (t > 0 && Di != null) { t -= dt; mau = geser ? P(.3, .1, .5, .5, -.5, .2, 1.6, .2, 1.4, .2) : P(-.1, -.25, .15, .06, -.15, .06, 2.9, .1, 2.8, .1); yield return null; }
        if (Di == null || !Dunia.BolehUsil() || !j.Lakukan(geser, arah)) { pandang = null; yield break; } Catat(geser ? "geser jendela" : "kecilkan jendela"); if (kata.Length > 0) Katakan(kata); laju = 26; t = 1.2; while (t > 0 && Di != null) { t -= dt; double s = Math.Sin(w.Waktu * 14) * .1; mau = geser ? P(.45 + s, .1, .7, .6, -.6, .3, 1.6, .05, 1.5, .05) : P(.35, .1, .8, 1.3, .5, 1.3, .8 + s, .3, .7 - s, .3); yield return null; } laju = 16; pandang = null;
    }
}

/// Menu klik kanan: menandai sakelar yang sedang menyala, dan sesekali tulisannya tampak berantakan sebentar.
/// Hanya tulisannya yang diacak. Semua tombol tetap berfungsi, dan tombol untuk mematikan tidak pernah ikut diacak.
public static class MenuUsil {
    public const double Lama = 1.4, Jeda = 60; static readonly string[] sakelar = { "Jahil banget: nyala/mati", "Gerak sendiri: nyala/mati", "Boleh lihat layar: nyala/mati", "Tutup Coretan Hidup", "Penjarakan / lepaskan Claude" }; static readonly System.Diagnostics.Stopwatch jam = System.Diagnostics.Stopwatch.StartNew(); static double lalu = -1e9;
    public static Func<string, bool?> Menyala; public static Random Undi = new Random();
    public static bool Penting(string s) { return sakelar.Any(q => s == q || s == Kata.T(q)); }
    static string Acak(string s) { var h = s.ToCharArray(); for (int i = h.Length - 1; i > 0; i--) { int k = Undi.Next(i + 1); var c = h[i]; h[i] = h[k]; h[k] = c; } return new string(h); }
    /// Mengacak tulisan menu; hasilnya dipanggil untuk memulihkan.
    public static Action Berantakan(System.Windows.Controls.ContextMenu m) {
        var asli = m.Items.OfType<System.Windows.Controls.MenuItem>().Where(i => i.Header is string && !Penting((string)i.Header)).Select(i => new KeyValuePair<System.Windows.Controls.MenuItem, string>(i, (string)i.Header)).ToList(); foreach (var q in asli) q.Key.Header = Acak(q.Value); return () => { foreach (var q in asli) q.Key.Header = q.Value; asli.Clear(); };
    }
    public static void Pasang(System.Windows.Controls.ContextMenu m, Tokoh t) {
        Action pulih = null; System.Windows.Threading.DispatcherTimer jeda = null; Action beres = () => { if (jeda != null) jeda.Stop(); if (pulih != null) pulih(); pulih = null; };
        m.Opened += delegate {
            foreach (var i in m.Items.OfType<System.Windows.Controls.MenuItem>()) { var s = i.Header as string; var n = s == null || Menyala == null ? null : Menyala(s); if (n != null) i.IsChecked = n.Value; }
            if (t == null || !Otak.JahilBanget || jam.Elapsed.TotalSeconds - lalu < Jeda) return; lalu = jam.Elapsed.TotalSeconds; beres(); pulih = Berantakan(m); t.Ucap(new[] { "Menunya kenapa? Bukan aku, lho.", "Eh, hurufnya kabur!", "Klik kananmu bersin, kayaknya." }[Undi.Next(3)]);
            jeda = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromSeconds(Lama) }; jeda.Tick += delegate { beres(); }; jeda.Start();
        }; m.Closed += delegate { beres(); };
    }
}
