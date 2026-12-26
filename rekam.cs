// Perekam video. Layar pengguna TIDAK dipotret: yang direkam hanya tokoh dan benda gambarnya, digambar ulang di atas latar polos.
// Jendela yang diinjak tokoh digambar sebagai kotak kosong. Hasilnya MP4 tegak 1080 x 1920 di folder Video, tanpa suara dan tanpa internet.
using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Runtime.InteropServices; using System.Threading; using System.Windows; using System.Windows.Media; using System.Windows.Media.Imaging; using WF = System.Windows.Forms;

/// Rekaman satu tokoh: potongan gambarnya disimpan sebagai garis, bukan titik warna, jadi ringan. Baru dijadikan video setelah selesai.
public class Rekaman {
    public const int Lebar = 1080, Tinggi = 1920, Laju = 30; public const double Skala = 3.1; class Potong { public double T, X, Y; public Drawing G; }
    readonly List<Potong> isi = new List<Potong>(); readonly Dunia w; public readonly Tokoh Siapa; readonly double paling, lantai; public double Lama { get { return isi.Count < 2 ? 0 : isi[isi.Count - 1].T - isi[0].T; } }
    /// paling = berapa detik terakhir yang diingat.
    public Rekaman(Dunia d, Tokoh t, double detik) { w = d; Siapa = t; paling = detik; lantai = d.Lantai; }
    static bool Boleh(Benda b) { return b is Rumah || b is Balon || b is Bola || b is Tangga || b is Peluru || b is Cipratan || b is Barang || b is Kurungan || b is Surat || b is Asap; } // huruf berhamburan memuat potongan layar, jadi tidak pernah ikut
    public void Ambil() {
        if (isi.Count > 0 && w.Waktu - isi[isi.Count - 1].T < 1.0 / Laju - .004) return; double kiri = Siapa.X - 460, kanan = Siapa.X + 460; Func<Benda, bool> dekat = b => { var k = b.Kotak(); return k.Right > kiri && k.Left < kanan; }; var g = new DrawingGroup();
        using (var d = g.Open()) {
            foreach (var p in w.Plats.Where(p => p.X1 > kiri && p.X0 < kanan)) { if (p.Id.ToInt64() > 0) { double b = Math.Min(lantai, p.Y + 250); d.DrawRectangle(Benda.Warna("#fbfaf6"), Benda.Pena("#33454f", 2), new Rect(p.X0, p.Y, p.X1 - p.X0, Math.Max(10, b - p.Y))); d.DrawRectangle(Benda.Warna("#c9d6da"), null, new Rect(p.X0 + 1, p.Y + 1, Math.Max(1, p.X1 - p.X0 - 2), 20)); } else if (p.Id.ToInt64() <= -9000) { d.DrawRoundedRectangle(Benda.Warna("#d99a20"), null, new Rect(p.X0 + 8, p.Y - 5, 22, 12), 3, 3); d.DrawRoundedRectangle(Benda.Warna("#f2bf4b"), null, new Rect(p.X0 + 6, p.Y, p.X1 - p.X0 - 12, 38), 4, 4); } }
            foreach (var b in w.Bendas.Where(b => b is Rumah && dekat(b))) b.Gambar(d); bool terkurung = w.Bendas.Any(b => b is Kurungan); foreach (var b in w.Bendas.Where(b => Boleh(b) && !(b is Rumah)).Concat(w.Tokohs).Where(dekat).OrderBy(b => UrutanGambar.Ke(b, terkurung))) b.Gambar(d);
        }
        if (g.CanFreeze) g.Freeze(); else return; var su = w.Bendas.OfType<Surat>().LastOrDefault(s => Math.Abs(s.X - Siapa.X) < 420); double sela = Lebar / Skala / 2 - 106, px = su == null ? Siapa.X : Math.Max(su.X - sela, Math.Min(su.X + sela, Siapa.X)); // suratnya harus terbaca utuh
        isi.Add(new Potong { T = w.Waktu, X = px, Y = Siapa.Y, G = g }); while (isi.Count > 2 && isi[isi.Count - 1].T - isi[0].T > paling) isi.RemoveAt(0);
    }
    /// Membuat videonya. Boleh dijalankan di benang lain asalkan benangnya STA dan tidak ada yang memanggil Ambil lagi.
    public int Tulis(string berkas) {
        if (isi.Count < 10) throw new InvalidOperationException("Rekamannya kosong."); int n = (int)(Lama * Laju); double L = Lebar / Skala, T = Tinggi / Skala; var kx = Halus(isi.Select(p => p.X).ToArray(), .06); var ky = Halus(isi.Select(p => Math.Min(lantai - T * .74, p.Y - T * .56)).ToArray(), .06); // kamera menyusul pelan, tidak ikut bergetar
        var rtb = new RenderTargetBitmap(Lebar, Tinggi, 96, 96, PixelFormats.Pbgra32); var piksel = new byte[Lebar * Tinggi * 4]; var latar = new LinearGradientBrush(Color.FromRgb(118, 186, 200), Color.FromRgb(232, 240, 226), 90); latar.Freeze(); var cap = Tokoh.Teks("Coretan Hidup", 12); int i = 0;
        using (var v = new Mp4(berkas, Lebar, Tinggi, Laju)) for (int k = 0; k < n; k++) {
            double t = isi[0].T + k / (double)Laju; while (i + 1 < isi.Count && Math.Abs(isi[i + 1].T - t) <= Math.Abs(isi[i].T - t)) i++; var gambar = new DrawingVisual();
            using (var d = gambar.RenderOpen()) {
                d.DrawRectangle(latar, null, new Rect(0, 0, Lebar, Tinggi)); d.PushTransform(new MatrixTransform(Skala, 0, 0, Skala, -Skala * (kx[i] - L / 2), -Skala * ky[i])); d.DrawDrawing(isi[i].G); d.DrawRectangle(Benda.Warna("#1d2430"), null, new Rect(kx[i] - L, lantai, L * 2, T)); d.Pop();
                d.PushTransform(new MatrixTransform(Skala, 0, 0, Skala, 0, 0)); d.DrawText(cap, new Point((L - cap.Width) / 2, Math.Min(T - 26, lantai - ky[i] + 12))); d.Pop();
            }
            rtb.Clear(); rtb.Render(gambar); rtb.CopyPixels(piksel, Lebar * 4, 0); v.Gambar(piksel);
        }
        return n;
    }
    static double[] Halus(double[] a, double k) { var b = (double[])a.Clone(); for (int i = 1; i < b.Length; i++) b[i] = b[i - 1] + (b[i] - b[i - 1]) * k; for (int i = b.Length - 2; i >= 0; i--) b[i] = b[i + 1] + (b[i] - b[i + 1]) * k; return b; }
}

/// Penulis MP4 (H.264) memakai penyandi video bawaan Windows, Media Foundation.
public sealed class Mp4 : IDisposable {
    [ComImport, Guid("44ae0fa8-ea31-4109-8d2e-4cae4997c555"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IJenis { }
    [ComImport, Guid("2cd2d921-c447-44a7-a13c-4adabfc247e3"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface ISifat {
        void A0(); void A1(); void A2(); void A3(); void A4(); void A5(); void A6(); void A7(); void A8(); void A9(); void B0(); void B1(); void B2(); void B3(); void B4(); void B5(); void B6(); void B7();
        void Angka([In] ref Guid k, uint v); void Angka2([In] ref Guid k, ulong v); void C0(); void Tanda([In] ref Guid k, [In] ref Guid v);
    }
    [ComImport, Guid("c40a00f2-b93a-4d80-ae8c-5a1c634f58e4"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IContoh {
        void A0(); void A1(); void A2(); void A3(); void A4(); void A5(); void A6(); void A7(); void A8(); void A9(); void B0(); void B1(); void B2(); void B3(); void B4(); void B5(); void B6(); void B7(); void B8(); void B9(); void C0(); void C1(); void C2(); void C3(); void C4(); void C5(); void C6(); void C7(); void C8(); void C9();
        void D0(); void D1(); void D2(); void Saat(long t); void D4(); void Lamanya(long t); void D6(); void D7(); void D8(); void Tambah(IWadah b);
    }
    [ComImport, Guid("045FA593-8799-42b8-BC8D-8968C6453507"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IWadah { void Kunci(out IntPtr p, out int paling, out int kini); void Buka(); void Panjang(out int n); void AturPanjang(int n); }
    [ComImport, Guid("3137f1cd-fe5e-4805-a5d8-fb477448cb3d"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IPenulis { void TambahAliran(IJenis t, out int ke); void AturMasukan(int ke, IJenis t, IntPtr s); void Mulai(); void Tulis(int ke, IContoh c); void E0(); void E1(); void E2(); void E3(); void Selesai(); }
    [DllImport("mfplat.dll", PreserveSig = false)] static extern void MFStartup(int v, int f); [DllImport("mfplat.dll")] static extern int MFShutdown(); [DllImport("mfplat.dll", PreserveSig = false)] static extern void MFCreateMediaType(out IJenis t); [DllImport("mfplat.dll", PreserveSig = false)] static extern void MFCreateSample(out IContoh c); [DllImport("mfplat.dll", PreserveSig = false)] static extern void MFCreateMemoryBuffer(int n, out IWadah b);
    [DllImport("mfreadwrite.dll", PreserveSig = false)] static extern void MFCreateSinkWriterFromURL([MarshalAs(UnmanagedType.LPWStr)] string f, IntPtr aliran, IntPtr sifat, out IPenulis p);
    static Guid G(string s) { return new Guid(s); } readonly IPenulis penulis; readonly int ke; readonly long satu; long ke_; bool selesai;
    static IJenis Jenis(string sub, int l, int t, int laju, uint bit) {
        IJenis j; MFCreateMediaType(out j); var a = (ISifat)j; Action<string, string> tanda = (k, v) => { var x = G(k); var y = G(v); a.Tanda(ref x, ref y); }; Action<string, uint> angka = (k, v) => { var x = G(k); a.Angka(ref x, v); }; Action<string, uint, uint> dua = (k, p, q) => { var x = G(k); a.Angka2(ref x, ((ulong)p << 32) | q); };
        tanda("48eba18e-f8c9-4687-bf11-0a74c9f96a8f", "73646976-0000-0010-8000-00AA00389B71"); tanda("f7e34c9a-42e8-4714-b74b-cb29d72c35e5", sub); angka("e2724bb8-e676-4806-b4b2-a8d6efb44ccd", 2); dua("1652c33d-d6b2-4012-b834-72030849a37d", (uint)l, (uint)t); dua("c459a2e8-3d2c-4e44-b132-fee5156c7bb0", (uint)laju, 1); dua("c6376a1e-8d0a-4027-be45-6d9a0ad39bb6", 1, 1); if (bit > 0) angka("20332624-fb0d-4d9e-bd0d-cbf6786c102e", bit); else angka("644b4e48-1e02-4516-b0eb-c01ca9d49ac6", (uint)(l * 4)); return j;
    }
    public Mp4(string berkas, int l, int t, int laju) {
        satu = 10000000L / laju; MFStartup(0x20070, 0); try { MFCreateSinkWriterFromURL(berkas, IntPtr.Zero, IntPtr.Zero, out penulis); penulis.TambahAliran(Jenis("34363248-0000-0010-8000-00AA00389B71", l, t, laju, 8000000), out ke); penulis.AturMasukan(ke, Jenis("00000016-0000-0010-8000-00AA00389B71", l, t, laju, 0), IntPtr.Zero); penulis.Mulai(); } catch { if (penulis != null) Marshal.ReleaseComObject(penulis); MFShutdown(); throw; }
    }
    public void Gambar(byte[] bgra) {
        IWadah b; MFCreateMemoryBuffer(bgra.Length, out b); IntPtr p; int x, y; b.Kunci(out p, out x, out y); Marshal.Copy(bgra, 0, p, bgra.Length); b.Buka(); b.AturPanjang(bgra.Length); IContoh c; MFCreateSample(out c); c.Tambah(b); c.Saat(ke_ * satu); c.Lamanya(satu); ke_++; penulis.Tulis(ke, c); Marshal.ReleaseComObject(c); Marshal.ReleaseComObject(b);
    }
    public void Dispose() { if (selesai) return; selesai = true; try { penulis.Selesai(); } finally { Marshal.ReleaseComObject(penulis); MFShutdown(); } }
}

public partial class Program {
    /// rekam = yang sedang diminta pengguna; kabur = otomatis selama ada yang dipenjara, 20 detik terakhir saja.
    static Rekaman rekam, kabur, kaburJadi; static Kurungan bekas; internal static string FolderVideo = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyVideos), "Coretan Hidup"); internal static bool TampilkanVideo = true; static double rekamSampai, kaburSampai; static volatile string kabarVideo; static bool membuat; static Tokoh sutradara;
    const string AdaVideo = "Videonya jadi! Ada di folder Video.";
    static void UrusRekam() {
        var d = baris.Kini; if (kabarVideo != null) { var s = kabarVideo; kabarVideo = null; membuat = false; var t = sutradara != null && !sutradara.Dihapus && !sutradara.Mati ? sutradara : d.Tokohs.FirstOrDefault(); if (t != null) t.Ucap(s); }
        if (rekam != null) { if (rekam.Siapa.Dihapus || !d.Tokohs.Contains(rekam.Siapa) || d.Waktu > rekamSampai) { var r = rekam; rekam = null; BuatVideo(r); } else rekam.Ambil(); }
        if (kabur == null) { var t = d.Tokohs.FirstOrDefault(x => x.Terpenjara); if (t != null) { kabur = new Rekaman(d, t, 20); kaburSampai = 0; } }
        else if (kabur.Siapa.Dihapus || !d.Tokohs.Contains(kabur.Siapa)) kabur = null;
        else { kabur.Ambil(); if (kabur.Siapa.Terpenjara) { kaburSampai = 0; bekas = kabur.Siapa.Kurungan; } else if (kaburSampai == 0) { if (bekas == null || !bekas.Terbuka) kabur = null; /* dilepaskan pengguna, bukan kabur */ else kaburSampai = d.Waktu + 6; } else if (d.Waktu > kaburSampai) { kaburJadi = kabur; kabur = null; } }
    }
    /// Untuk tes: jalur yang sama dengan menunya, tanpa jendela.
    internal static Action[] SiapkanUji(Dunia d, string folder) { w = d; baris = new Barisan(d); FolderVideo = folder; TampilkanVideo = false; rekam = kabur = kaburJadi = null; return new Action[] { UrusRekam, SimpanKabur, () => MulaiRekam(d.Tokohs[1]) }; }
    static void MulaiRekam(Tokoh t) { if (rekam != null || membuat || t.DiRumah >= 0) return; var d = baris.Kini; if (!d.Tokohs.Contains(t)) return; rekam = new Rekaman(d, t, 16); rekamSampai = d.Waktu + 15; }
    static void SimpanKabur() { if (membuat) return; var r = kaburJadi ?? (kaburSampai > 0 ? kabur : null); if (r == null) { var t = baris.Kini.Tokohs.FirstOrDefault(x => !x.Dihapus && x.DiRumah < 0); if (t != null) t.Ucap("Belum ada yang kabur. Penjarakan satu tokoh dulu."); return; } if (r == kabur) kabur = null; BuatVideo(r); }
    static void BuatVideo(Rekaman r) {
        if (membuat || r.Lama < 1) return; membuat = true; sutradara = r.Siapa; r.Siapa.Ucap("Videonya sedang dibuat. Tunggu sebentar, ya.");
        var b = new Thread(() => {
            string f = null; try { Directory.CreateDirectory(FolderVideo); f = Path.Combine(FolderVideo, "Coretan Hidup " + DateTime.Now.ToString("yyyy-MM-dd HH.mm.ss") + ".mp4"); r.Tulis(f); kabarVideo = AdaVideo; if (TampilkanVideo) try { System.Diagnostics.Process.Start("explorer.exe", "/select,\"" + f + "\""); } catch (System.ComponentModel.Win32Exception) { } }
            catch (Exception) { try { if (f != null && File.Exists(f)) File.Delete(f); } catch (IOException) { } catch (UnauthorizedAccessException) { } kabarVideo = "Videonya gagal dibuat di komputer ini."; } // Windows edisi N tidak punya penyandi video; tokohnya tetap harus jalan
        }) { IsBackground = true, Priority = ThreadPriority.BelowNormal }; b.SetApartmentState(ApartmentState.STA); b.Start();
    }
    static void PilihanRekam(System.Windows.Controls.ContextMenu m, Tokoh t) {
        var a = new System.Windows.Controls.MenuItem { Header = Kata.T("Rekam video 15 detik") }; a.Click += delegate { MulaiRekam(t); }; m.Items.Add(a); var b = new System.Windows.Controls.MenuItem { Header = Kata.T("Simpan video kaburnya") }; b.Click += delegate { SimpanKabur(); }; m.Items.Add(b);
        m.Opened += delegate { a.IsEnabled = rekam == null && !membuat; a.Header = Kata.T(rekam == null ? "Rekam video 15 detik" : "Merekam... tinggal " + Math.Max(0, (int)Math.Ceiling(rekamSampai - baris.Kini.Waktu)) + " detik"); b.IsEnabled = !membuat && (kaburJadi != null || (kabur != null && kaburSampai > 0)); };
    }
    static void IkonRekam(WF.ContextMenuStrip m) { m.Items.Add(Kata.T("Simpan video kaburnya"), null, delegate { SimpanKabur(); }); }
}
