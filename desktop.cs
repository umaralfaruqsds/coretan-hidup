// Tiap tokoh hanya ada di satu desktop. Windows menganggap jendela tokoh milik semua desktop, jadi program sendiri yang menyembunyikan yang tidak ada di sana.
// Hidup mereka tidak berhenti: di desktop yang tidak dilihat mereka tetap makan, mengobrol, dan membangun; hanya tidak diperlihatkan. Desktop pengguna tidak pernah dipindah atau diubah.
using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Runtime.InteropServices; using System.Threading; using System.Windows;
using Microsoft.Win32; using Microsoft.Win32.SafeHandles;

/// Pijakan yang tenang saat berganti desktop. Windows menyembunyikan jendela Desktop 1 sedikit lebih dulu daripada mengabarkan perpindahannya;
/// tanpa ini, tokoh yang berdiri di atas jendela akan jatuh setiap kali pengguna berpindah desktop.
public class PenjagaPijakan {
    List<Plat> lama = new List<Plat>(); double hilang = -1; public const double Sabar = .35;
    static bool Jendela(Plat p) { return p.Id.ToInt64() > 0; }
    public List<Plat> Terakhir() { return new List<Plat>(lama); }
    /// true = daftar baru dipakai; false = semua jendela lenyap sekaligus, tunggu dulu.
    public bool Terima(List<Plat> baru, double t) {
        var tadi = new HashSet<IntPtr>(lama.Where(Jendela).Select(p => p.Id)); if (tadi.Count > 0 && !baru.Any(p => tadi.Contains(p.Id))) { if (hilang < 0) hilang = t; if (t - hilang < Sabar) return false; }
        hilang = -1; lama = new List<Plat>(baru); return true;
    }
}

public partial class Program {
    const string kunciDesktop = @"Software\Microsoft\Windows\CurrentVersion\Explorer\VirtualDesktops";
    [DllImport("advapi32.dll")] static extern int RegNotifyChangeKeyValue(SafeRegistryHandle k, bool anak, int apa, SafeWaitHandle kabar, bool tanpaMenunggu);
    static bool diLain; static double kembali = -99; 

    /// Nomor desktop Windows yang sedang dibuka (0 = yang pertama), dibaca dari catatan Windows.
    public static int NomorDesktop(byte[] semua, byte[] kini) { if (semua == null || kini == null || kini.Length != 16) return 0; for (int i = 0; i + 16 <= semua.Length; i += 16) if (semua.Skip(i).Take(16).SequenceEqual(kini)) return i / 16; return 0; }
    /// Nomor semua desktop yang ada, dari kiri ke kanan, dan yang sedang dibuka.
    static List<Guid> DaftarDesktop(out int kini) {
        kini = 0; var hasil = new List<Guid>(); try { using (var k = Registry.CurrentUser.OpenSubKey(kunciDesktop)) { var semua = k == null ? null : k.GetValue("VirtualDesktopIDs") as byte[]; if (semua != null) { for (int i = 0; i + 16 <= semua.Length && hasil.Count < 64; i += 16) hasil.Add(new Guid(semua.Skip(i).Take(16).ToArray())); kini = NomorDesktop(semua, k.GetValue("CurrentVirtualDesktop") as byte[]); } } } catch (System.Security.SecurityException) { } catch (IOException) { } catch (UnauthorizedAccessException) { } return hasil;
    }
    static void PanggilKeSini() { foreach (var t in baris.Tokohs.ToList()) t.PergiKe(baris.Dilihat); }
    static void SemuaPulang() { foreach (var t in baris.Tokohs.ToList()) t.PergiKe(0); }
    /// Windows membangunkan utas ini begitu desktopnya berganti, jadi tidak perlu menunggu giliran pengecekan.
    static void PantauDesktop() {
        new Thread(() => {
            try { using (var k = Registry.CurrentUser.OpenSubKey(kunciDesktop)) using (var e = new AutoResetEvent(false)) { if (k == null) return; while (!app.Dispatcher.HasShutdownStarted) { if (RegNotifyChangeKeyValue(k.Handle, false, 4, e.SafeWaitHandle, true) != 0) return; app.Dispatcher.BeginInvoke(new Action(CekDesktop), System.Windows.Threading.DispatcherPriority.Send); e.WaitOne(); } } }
            catch (System.Security.SecurityException) { } catch (IOException) { } catch (UnauthorizedAccessException) { } // tidak bisa memantau: pengecekan biasa di Detak tetap jalan
        }) { IsBackground = true, Name = "desktop" }.Start();
    }
    static void CekDesktop() {
        int ke; var daftar = DaftarDesktop(out ke); baris.Susun(daftar); if (ke == baris.Dilihat) return; 
        var tadi = baris.Kini; tadi.Kursor = new Point(-900, 0); tadi.KursorV = new Vector(); penuh = false; // kursornya ada di desktop lain sekarang
        kembali = jamProgram.Elapsed.TotalSeconds; baris.Dilihat = ke; diLain = ke != 0;
        foreach (var q in jendelas) { var j = q.Value; if (j.ContextMenu != null) j.ContextMenu.IsOpen = false; if (j.IsMouseCaptured) j.ReleaseMouseCapture(); var t = q.Key as Tokoh; if (t != null) t.Sorot = false; }
        AturTampil(); SimpanRumah();
    }
    static readonly System.Diagnostics.Stopwatch jamProgram = System.Diagnostics.Stopwatch.StartNew();
    static bool Tampak(Benda b) { var t = b as Tokoh; return (t != null ? t.Tempat == baris.Kini : baris.Kini.Bendas.Contains(b)) && !penuh && !(diDalam && !(b is Rumah)) && !(t != null && t.DiRumah >= 0); }
    static void AturTampil() { foreach (var q in jendelas) { bool ya = Tampak(q.Key); if ((q.Value.Visibility == Visibility.Visible) != ya) q.Value.Visibility = ya ? Visibility.Visible : Visibility.Hidden; } }
    static void UrusPijakan() {
        double t = jamProgram.Elapsed.TotalSeconds; var kini = baris.Kini; foreach (var d in baris.Semua) if (d != kini && d.Tokohs.Count > 0) d.PasangPlat(d.Pijak.Terakhir()); // jendela di desktop lain dianggap tetap di tempatnya
        List<Rect> depan; bool layarPenuh; if (t - kembali < .6) { kini.PasangPlat(kini.Pijak.Terakhir()); return; } var p = Baca(out depan, out layarPenuh); if (!kini.Pijak.Terima(p, t)) { kini.PasangPlat(kini.Pijak.Terakhir()); return; }
        penuh = layarPenuh; foreach (var r in kini.Rumahs) r.Halangi(depan); foreach (var q in kini.Bendas.OfType<PintuDesktop>()) q.Halangi(depan); foreach (var q in kini.Bendas.OfType<FolderPortal>()) q.Halangi(depan); kini.PasangPlat(p);
    }
}
