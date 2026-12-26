// Bersembunyi di folder: ikon folder di desktop dan jendela folder yang sedang terbuka.
// Yang dibaca hanya LETAK ikon dan apakah ikon itu folder. Nama dan isi foldernya tidak dibaca, dan foldernya tidak dibuka atau digeser.
using System; using System.Collections; using System.Collections.Generic; using System.Linq; using System.Runtime.InteropServices; using System.Threading; using System.Windows; using System.Windows.Media;

static partial class IkonFolder {
    [ComImport, Guid("85CB6900-4D95-11CF-960C-0080C7F4EE85"), InterfaceType(ComInterfaceType.InterfaceIsDual)] interface IShellWindows { void a(); void b(); void c(); void d(); void e(); void f(); void g(); void h(); [return: MarshalAs(UnmanagedType.IDispatch)] object FindWindowSW([In] ref object tempat, [In] ref object akar, int kelas, out int h, int pilihan); }
    [ComImport, Guid("6D5140C1-7436-11CE-8034-00AA006009FA"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface ILayanan { void QueryService([In] ref Guid s, [In] ref Guid i, [MarshalAs(UnmanagedType.IUnknown)] out object o); }
    [ComImport, Guid("000214E2-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IShellBrowser { void a(); void b(); void c(); void d(); void e(); void f(); void g(); void h(); void i(); void j(); void k(); void l(); void QueryActiveShellView([MarshalAs(UnmanagedType.IUnknown)] out object v); }
    [ComImport, Guid("000214E3-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IShellView { void GetWindow(out IntPtr h); }
    [ComImport, Guid("cde725b0-ccc9-4519-917e-325d72fab4ce"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IFolderView { void a(); void b(); void GetFolder([In] ref Guid i, [MarshalAs(UnmanagedType.IUnknown)] out object o); void Item(int n, out IntPtr pidl); void ItemCount(uint apa, out int n); void c(); void d(); void e(); void GetItemPosition(IntPtr pidl, out Win.POINT p); void GetSpacing(out Win.POINT p); void g(); [PreserveSig] int GetAutoArrange(); void h(); void SelectAndPositionItems(uint n, [In, MarshalAs(UnmanagedType.LPArray)] IntPtr[] pidl, [In, MarshalAs(UnmanagedType.LPArray)] Win.POINT[] p, uint cara); }
    [ComImport, Guid("000214E6-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IShellFolder { void a(); void b(); void c(); void d(); [PreserveSig] int CompareIDs(IntPtr cara, IntPtr p, IntPtr q); void f(); void GetAttributesOf(uint n, [In, MarshalAs(UnmanagedType.LPArray)] IntPtr[] pidl, ref uint sifat); }
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr FindWindowEx(IntPtr induk, IntPtr sesudah, string kelas, string judul);
    [DllImport("user32.dll")] static extern bool ClientToScreen(IntPtr h, ref Win.POINT p);
    static volatile List<Rect> hasil = new List<Rect>(); static Thread jalan; public static List<Rect> Semua { get { return hasil; } } public static string Galat;
    /// Dibaca di utas sendiri supaya gambar tidak tersendat kalau Windows lambat menjawab.
    public static void Mulai(double skala) { if (jalan != null) return; jalan = new Thread(() => { while (true) { try { Kerjakan(skala); hasil = Baca(skala); Galat = null; } catch (Exception e) { hasil = new List<Rect>(); Galat = e.GetType().Name + ": " + e.Message; } ada.WaitOne(5000); } }) { IsBackground = true }; jalan.SetApartmentState(ApartmentState.STA); jalan.Start(); }
    static int Ukuran() { using (var k = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\Shell\Bags\1\Desktop")) { var v = k == null ? null : k.GetValue("IconSize"); return v is int && (int)v >= 16 && (int)v <= 256 ? (int)v : 48; } }
    class Meja { public IFolderView Isi; public IShellFolder Folder; public IntPtr Ikon; }
    static Meja BukaMeja() {
        object kosong = null, nol = 0, o; int h; var toko = (IShellWindows)Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("9BA05972-F6A8-11CF-A442-00A0C90A8F39"))); var meja = toko.FindWindowSW(ref nol, ref kosong, 8, out h, 1); if (meja == null) return null;
        Guid atas = new Guid("4C96BE40-915C-11CF-99D3-00AA004AE837"), browser = typeof(IShellBrowser).GUID, map = typeof(IShellFolder).GUID; ((ILayanan)meja).QueryService(ref atas, ref browser, out o); object pandang; ((IShellBrowser)o).QueryActiveShellView(out pandang);
        IntPtr jendela; ((IShellView)pandang).GetWindow(out jendela); var ikon = FindWindowEx(jendela, IntPtr.Zero, "SysListView32", null); if (ikon == IntPtr.Zero || !Win.IsWindowVisible(ikon)) return null; // ikon desktop sedang disembunyikan
        var isi = (IFolderView)pandang; object f; isi.GetFolder(ref map, out f); return new Meja { Isi = isi, Folder = (IShellFolder)f, Ikon = ikon };
    }
    static List<Rect> Baca(double skala) {
        var daftar = new List<Rect>(); var meja = BukaMeja(); if (meja == null) return daftar; var isi = meja.Isi; var folder = meja.Folder; var ikon = meja.Ikon; int n; isi.ItemCount(2, out n); double u = Ukuran();
        for (int i = 0; i < n && i < 400 && daftar.Count < 14; i++) { IntPtr p; isi.Item(i, out p); try { uint sifat = 0x60400000; folder.GetAttributesOf(1, new[] { p }, ref sifat); if ((sifat & 0x60400000) != 0x60000000) continue; Win.POINT t; isi.GetItemPosition(p, out t); ClientToScreen(ikon, ref t); daftar.Add(new Rect(t.X / skala, t.Y / skala, u, u)); } finally { Marshal.FreeCoTaskMem(p); } } // folder sungguhan, bukan berkas zip
        return daftar;
    }
}

public partial class Dunia { public double JedaSembunyi = 8; }

public partial class Tokoh {
    string pesan; int cobaPesan; public void Pesan(string apa) { pesan = apa; cobaPesan = 0; Bangunkan(apa == "pulang" ? 45 : 150); }
    double tenggelam, naikan, bibir; public bool Tersembunyi { get { return tenggelam > .97; } }
    /// Memasang tangga ke pijakan di atas, lalu naik. Berhasil kalau setelahnya Di adalah pijakan itu.
    IEnumerator PanjatKe(Plat p, double x, string kata) {
        double sisi = X; yield return Pergi(x - 40 * Hadap, true); if (Di == null || w.Tangga != null) yield break; if (Math.Abs(X - x) < 8) yield return Pergi(x + (x > w.L / 2 ? -40 : 40), false); if (Di == null || w.Tangga != null) yield break;
        Hadap = x >= X ? 1 : -1; var t = new Tangga(x, p.Y, Y); w.Bendas.Add(t); if (kata != null) Ucap(kata); yield return Menggambar(Tangga.Jadi + .1); if (Di != null) yield return Naik(t);
    }
    double Mulut(Plat p) { return p.X1 - p.X0 < 130 ? (p.X0 + p.X1) / 2 : Jepit(X, p.X0 + 60, p.X1 - 60); }
    Plat FolderTerjangkau() {
        if (Di == null) return null; if (Di.Folder) return Di; if (w.Tangga != null) return null;
        var c = w.Plats.Where(p => p.Folder && Y - p.Y > 90 && Y - p.Y < 1100 && Mulut(p) > Di.X0 + 14 && Mulut(p) < Di.X1 - 14 && !w.Tokohs.Any(t => t != this && t.tenggelam > 0 && t.Di != null && t.Di.Id == p.Id)).ToList(); return c.Count == 0 ? null : c[w.R.Next(c.Count)];
    }
    /// Naik ke folder, melompat masuk, mengintip sebentar, lalu keluar lagi.
    public IEnumerator SembunyiFolder() {
        var p = FolderTerjangkau(); if (p == null) { Ucap(w.Tangga != null ? "Tunggu, tangganya masih dipakai." : "Tidak ada folder yang bisa kumasuki. Tertutup jendela, ya?"); yield return Lambai(); yield break; }
        memimpin = true; w.JedaSembunyi = w.Waktu + 20; Catat("incar folder"); if (p.Id != Di.Id) { yield return PanjatKe(p, Mulut(p), w.R.Next(2) == 0 ? "Aku mau sembunyi. Jangan bilang-bilang!" : null); if (Di == null || Di.Id != p.Id) yield break; } else yield return Pergi(Mulut(p), false); if (Di == null) yield break;
        memimpin = true; bibir = Di.X1 - Di.X0 < 130 ? 16 : 0; double q = 0; laju = 30; mau = P(.45, -.2, .95, 1.5, .8, 1.5, -.7, .3, -.9, .3); yield return Tunggu(.2); // ancang-ancang
        while (q < 1 && Di != null) { q = Math.Min(1, q + dt / .28); naikan = 30 * Math.Sin(q * Math.PI / 2); mau = P(-.05, -.1, .5, .9, .2, .8, 2.8, .2, 2.6, .2); yield return null; } q = 0;
        while (q < 1 && Di != null) { q = Math.Min(1, q + dt / .3); naikan = 30 * (1 - q); tenggelam = q * q; mau = P(0, .1, .15, .1, -.1, .1, 2.95, .1, 2.85, .1); yield return null; }
        if (Di != null) { tenggelam = 1; Catat("sembunyi di folder"); var teman = w.Tokohs.Where(t => t != this && !t.Sibuk).OrderBy(t => Math.Abs(t.X - X)).FirstOrDefault(); yield return Tunggu(1.2); if (teman != null && !teman.Sibuk) teman.Ucap(new[] { "Lho, " + Nama + " ke mana?", Nama + "? Kamu di mana?", "Tadi " + Nama + " di sini, kan?" }[w.R.Next(3)]); }
        for (int i = w.R.Next(2, 5); i > 0 && Di != null; i--) { yield return Tunggu(w.Acak(1.2, 2.8)); mau = P(0, .1, .3, .5, .1, .5, 2.2, 1.9, 2.0, 1.9); Hadap = -Hadap; yield return Geserkan(.6, .25); if (Di != null) Catat("mengintip dari folder"); yield return Tunggu(w.Acak(.7, 1.3)); yield return Geserkan(1, .15); }
        if (Di == null) yield break; yield return Tunggu(.8); mau = P(-.05, -.1, .3, .4, -.2, .3, 2.7, .2, -2.5, .2); laju = 34; yield return Geserkan(0, .22); if (Di == null) yield break; naikan = bibir = 0; memimpin = false; Ucap(new[] { "Cilukba!", "Aku di sini!", "Tidak ketemu, kan?" }[w.R.Next(3)]); Catat("keluar dari folder"); laju = 16; yield return Lompat();
    }
    IEnumerator Geserkan(double ke, double lama) { double dari = tenggelam, q = 0; while (q < 1 && Di != null) { q = Math.Min(1, q + dt / lama); double s = q * q * (3 - 2 * q); tenggelam = dari + (ke - dari) * s; naikan = ke == 0 ? 18 * Math.Sin(q * Math.PI) : 0; yield return null; } }
}
