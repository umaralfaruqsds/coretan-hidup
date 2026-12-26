// Desktop 3D: halaman di luar kelima rumah, dibuka lewat Rumah3D.exe. Pengguna memilih satu tokoh lalu memainkannya; yang lain ikut hidup di sana.
// Tetap berlaku: satu tokoh hanya ada di satu tempat. Yang sedang di desktop 3D tidak ada di desktop biasa, di rumah, atau di Dunia Balok.
using System; using System.Collections; using System.Collections.Generic; using System.Globalization; using System.Linq; using System.Windows;

public partial class Dunia {
    /// Desktop 3D-nya sedang terbuka dan terlihat.
    public bool HalamanBuka;
    /// Penghuni halaman untuk jendela 3D: siapa, di mana, dan rumah mana yang ingin didatanginya.
    public string LaporanHalaman() { var s = string.Join(";", Tokohs.Where(t => t.IkutHalaman && !t.Dihapus && !t.MauPulangBalok).Select(t => t.Nomor + "," + Program.NamaAman(t.Nama) + "," + t.C.Warna.TrimStart('#') + "," + t.C.Hias + "," + (int)(Math.Max(0, Math.Min(1, t.XMasuk / L)) * 1000) + "," + t.Emosi + "," + t.AsalRumah + "," + t.TujuRumah)); return "H " + (s.Length > 0 ? s : "-"); }
    /// Letak rumah, jendela, dan ikon di layar. Dari jendela hanya kotaknya; judul dan isinya tidak dibaca dan tidak dikirim.
    public string TataHalaman(IEnumerable<KeyValuePair<Rect, bool>> jendela, IEnumerable<Rect> ikon) {
        Func<double, string> a = x => ((int)(Math.Round(x / 8) * 8)).ToString(CultureInfo.InvariantCulture); var b = new List<string> { "T " + (int)L + "," + (int)Lantai };
        if (AdaRumah) foreach (var r in Rumahs) b.Add("r," + r.Ke + "," + (int)r.Tengah + "," + (Malam && Penghuni(r.Ke).Any(t => !t.TidurDalam) ? 1 : 0) + "," + (r.BisaDimasuki ? 1 : 0) + "," + r.Tulis());
        foreach (var j in jendela) { var q = Rect.Intersect(j.Key, new Rect(0, 0, L, Lantai)); if (q.IsEmpty || q.Width < 90 || q.Height < 60) continue; b.Add("j," + a(q.Left) + "," + a(q.Right) + "," + a(q.Top) + "," + a(q.Bottom) + "," + (j.Value ? 1 : 0)); if (b.Count > 11) break; }
        foreach (var f in ikon.Where(f => f.Left >= 0 && f.Right <= L).Take(8)) b.Add("f," + a(f.Left + f.Width / 2) + "," + a(f.Top)); return string.Join(";", b);
    }
}

public partial class Tokoh {
    /// Bukan nomor rumah: sedang di desktop 3D.
    public const int DiHalaman = 91; public bool IkutHalaman { get { return DiRumah == DiHalaman; } } public int AsalRumah = -1, TujuRumah = -1; public double XMasuk, XHalaman; int masukKe = -1; double halamanLagi;
    public bool Dimainkan3D { get { return IkutHalaman && dikendali > w.Waktu; } }
    /// Dipilih pengguna untuk dimainkan di tempat lain: dilepas dulu dari kurungan, tangan, rumah, atau desktop mana pun ia berada.
    void Rebut() {
        if (w.Pencuri == this) w.Kembalikan("Iya, iya! Ini kursormu."); if (Terpenjara) { Kurungan = null; caraKini = null; } Muncul = 1; Dipegang = false; rencana.Clear(); pesan = null; sasaran = -1; cobaMain = 0;
        if (DiRumah < 0) w.Bendas.Add(new Asap(X, Y - 46)); foreach (var b in w.Bendas.OfType<Balon>().Where(b => b.Siapa == this)) b.Mati = true; if (w.Baris != null && w != w.Baris.Asal) PindahDunia(w.Baris.Asal, w.Baris.Asal.L - 126);
    }
    /// Masuk ke desktop 3D. Dipaksa = dipilih pengguna; tanpa itu hanya yang sedang bebas di Desktop 1 yang ikut, dan yang dipenjara tetap dipenjara.
    public bool KeHalaman(bool paksa) {
        if (Dihapus || Mati || !w.Asal.HalamanBuka) return false;
        if (IkutHalaman) { if (paksa) { keluarkan = false; pesan = null; TujuRumah = -1; dikendali = w.Waktu + 6; } return true; }
        if (!paksa && (DiRumah >= 0 || LewatPintu >= 0 || w != w.Asal || Terpenjara || Dipegang || Muncul < 1 || Tertidur || AdaRencana || w.Pencuri == this || DiAmbang || sasaran >= 0 || w.Waktu < halamanLagi)) return false;
        int asal = DiRumah >= 0 && DiRumah < Rumah.Banyak ? DiRumah : -1; if (paksa) Rebut(); else { pesan = null; w.Bendas.Add(new Asap(X, Y - 46)); foreach (var b in w.Bendas.OfType<Balon>().Where(b => b.Siapa == this)) b.Mati = true; }
        Mulai(DiDalamHalaman(asal)); DiRumah = DiHalaman; XMasuk = XHalaman = X; AsalRumah = asal; TujuRumah = -1; keluarkan = false; dikendali = paksa ? w.Waktu + 6 : -1; return true;
    }
    /// Kabar dari desktop 3D: ia baru saja melewati pintu rumah nomor sekian.
    public void MasukDariHalaman(int ke) { if (IkutHalaman && ke >= 0 && ke < w.Rumahs.Count && w.AdaRumah && w.Rumahs[ke].BisaDimasuki) masukKe = ke; }
    IEnumerator DiDalamHalaman(int asal) {
        panjat = true; Di = null; DiRumah = DiHalaman; LewatPintu = -1; keluarkan = TidurDalam = MauKeluar = false; Vx = Vy = 0; dalam = 0; mau = Diri; AsalRumah = asal; TujuRumah = masukKe = -1; XMasuk = XHalaman = X; Catat("di desktop 3D"); double sampai = w.Waktu + w.Acak(50, 140), sejak = 0; Rumah ke = null;
        while (w.HalamanBuka) {
            yield return null; if (masukKe >= 0) { ke = w.Rumahs[masukKe]; break; }
            if (dikendali > w.Waktu) { TujuRumah = -1; keluarkan = false; pesan = null; sasaran = -1; Bangunkan(8); sampai = Math.Max(sampai, w.Waktu + 20); continue; } // selama dipegang pengguna, tidak ada yang boleh menariknya keluar
            if (keluarkan) break; if (pesan == "pulang" && w.AdaRumah && tujuan >= 0 && w.Rumahs[tujuan].BisaDimasuki) { pesan = null; TujuRumah = tujuan; sejak = w.Waktu; } if (pesan != null) break;
            if (TujuRumah < 0 && w.AdaRumah && w.BolehRumah) {
                var ku = RumahKu(); if (ku != null && (PerluTidur || Perlu(.55) >= 0)) TujuRumah = ku.Ke; else if (w.Waktu > sampai) { sampai = w.Waktu + w.Acak(60, 150); var c = w.Rumahs.Where(r => r.BisaDimasuki && w.Penghuni(r.Ke).Count() < 3).ToList(); if (c.Count > 0) TujuRumah = ku != null && c.Contains(ku) && w.R.Next(3) > 0 ? ku.Ke : c[w.R.Next(c.Count)].Ke; } sejak = w.Waktu;
            }
            if (TujuRumah >= 0 && (!w.AdaRumah || !w.Rumahs[TujuRumah].BisaDimasuki)) TujuRumah = -1; if (TujuRumah >= 0 && w.Waktu - sejak > 75) { ke = w.Rumahs[TujuRumah]; break; } // jalannya terhalang terlalu lama
        }
        TujuRumah = AsalRumah = masukKe = -1; if (ke != null && w.AdaRumah) { bool tidurnya = dikendali <= w.Waktu && ke.Pemilik == Nama && PerluTidur; yield return DiDalamRumah(ke, tidurnya, 60); yield break; }
        if (!w.HalamanBuka) yield return Tunggu(Nomor % 5 * .12); else halamanLagi = w.Waktu + 15; DiRumah = -1; keluarkan = false; dikendali = -1; X = Math.Max(40, Math.Min(w.L - 40, XHalaman)); Y = w.Lantai; w.Bendas.Add(new Asap(X, Y - 46)); Di = w.Plats.FirstOrDefault(a => a.Id == IntPtr.Zero); panjat = memimpin = false; jedaRumah = w.Waktu + 20; mau = Diri; Catat("pulang dari desktop 3D"); yield return Tunggu(.3);
    }
}

public partial class Program {
    static bool halaman3d; static string tataKini, daftar3d, isi3d; static double tataLalu, isiLalu; static List<KeyValuePair<Rect, bool>> jendela3d = new List<KeyValuePair<Rect, bool>>();
    /// Membuka desktop 3D: langsung sebagai tokoh ini, atau lewat layar pilih kalau tidak disebut.
    static void BukaHalaman(Tokoh t) { if (diDalam) return; jeda = false; MasukRumah(Rumah.Banyak); if (rumah3d == null) return; halaman3d = dilihat = w.HalamanBuka = true; if (t != null) { t.KeHalaman(true); Kirim("M " + t.Nomor); } UrusHalaman(); }
    static void UrusHalaman() {
        w.HalamanBuka = halaman3d && dilihat; if (w.HalamanBuka) foreach (var t in w.Tokohs.ToList()) t.KeHalaman(false);
        if (tataKini == null || w.Waktu > tataLalu + 1 || w.Waktu < tataLalu) { tataLalu = w.Waktu; var s = w.TataHalaman(jendela3d, IkonFolder.Semua); if (s != tataKini) { tataKini = s; Kirim(s); } s = DaftarBalok(baris.Tokohs); if (s != daftar3d) { daftar3d = s; Kirim(s); } }
        var isi = w.LaporanHalaman(); if (isi != isi3d || w.Waktu - isiLalu > 2 || w.Waktu < isiLalu) { isi3d = isi; isiLalu = w.Waktu; Kirim(isi); }
    }
    static void TutupHalaman() { halaman3d = w.HalamanBuka = false; tataKini = daftar3d = isi3d = null; }
    /// Kabar dari jendela 3D tentang halamannya. Benar kalau kabarnya sudah diurus.
    static bool KabarHalaman(string[] k) {
        int n, m; if (k.Length == 3 && int.TryParse(k[1], out n) && int.TryParse(k[2], out m)) { var t = w.Tokohs.FirstOrDefault(x => x.Nomor == n); if (t == null) return true; if (k[0] == "R") t.MasukDariHalaman(m); else if (k[0] == "X" && t.IkutHalaman) t.XHalaman = Math.Max(0, Math.Min(1000, m)) / 1000.0 * w.L; return true; }
        if (k.Length != 2 || !int.TryParse(k[1], out n)) return true; if (k[0] == "O") { halaman3d = true; w.HalamanBuka = dilihat; return true; } if (k[0] == "M") { halaman3d = true; w.HalamanBuka = dilihat; var t = baris.Tokohs.FirstOrDefault(x => x.Nomor == n); if (t != null) t.KeHalaman(true); return true; } return false;
    }
}
