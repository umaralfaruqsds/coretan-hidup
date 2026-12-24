// Tokoh oren. Di laptop pembuatnya ia bernama Claude dan boleh memakai AI. Di komputer lain namanya Oren, dan bagian AI tidak pernah jalan:
// AI itu memakai akun Claude Code komputer yang bersangkutan, jadi tidak boleh menyala tanpa pemiliknya tahu.
using System.Reflection; using Microsoft.Win32;
[assembly: AssemblyTitle("Coretan Hidup")] [assembly: AssemblyProduct("Coretan Hidup")] [assembly: AssemblyDescription("Orang-orangan garis yang hidup di layar Windows")] [assembly: AssemblyVersion(Milik.Versi + ".0")] [assembly: AssemblyFileVersion(Milik.Versi + ".0")]

public static class Milik {
    public const string Versi = "1.4.0";
    /// Penandanya satu angka di catatan Windows milik pengguna ini: HKCU\Software\CoretanHidup, Claude = 1. Tidak ada penanda = Oren, tanpa AI.
    public static bool Claude = Baca();
    public static string Oren { get { return Claude ? "Claude" : "Oren"; } }
    static bool Baca() { try { using (var k = Registry.CurrentUser.OpenSubKey(@"Software\CoretanHidup")) { var v = k == null ? null : k.GetValue("Claude"); return v is int && (int)v == 1; } } catch (System.Security.SecurityException) { return false; } catch (System.IO.IOException) { return false; } catch (System.UnauthorizedAccessException) { return false; } }
    /// Simpanan dari komputer lain: tokoh orennya memakai nama yang berlaku di sini.
    public static Ciri Sesuaikan(Ciri c) { if (c != null && c.Sifat == 5 && c.Hias == 4 && (c.Nama == "Claude" || c.Nama == "Oren")) c.Nama = Oren; return c; }
}
