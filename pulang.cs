// Waktu, terang wallpaper, dan pintu rumah: siapa yang ada di dalam rumah selalu yang sungguh-sungguh masuk lewat pintunya.
using System; using System.Collections; using System.Collections.Generic; using System.IO; using System.Linq; using System.Threading; using System.Windows; using System.Windows.Media; using System.Windows.Media.Imaging;

/// Alat resmi Windows untuk menanyakan wallpaper tiap monitor. Hanya dipakai membaca.
[System.Runtime.InteropServices.ComImport, System.Runtime.InteropServices.Guid("B92B56A9-8B55-4E14-9A89-0199BBB6F93B"), System.Runtime.InteropServices.InterfaceType(System.Runtime.InteropServices.ComInterfaceType.InterfaceIsIUnknown)]
interface IWallpaper {
    void JanganDipakai(); [return: System.Runtime.InteropServices.MarshalAs(System.Runtime.InteropServices.UnmanagedType.LPWStr)] string Gambar([System.Runtime.InteropServices.MarshalAs(System.Runtime.InteropServices.UnmanagedType.LPWStr)] string monitor);
    [return: System.Runtime.InteropServices.MarshalAs(System.Runtime.InteropServices.UnmanagedType.LPWStr)] string Monitor(uint ke); uint JumlahMonitor(); Win.RECT Letak([System.Runtime.InteropServices.MarshalAs(System.Runtime.InteropServices.UnmanagedType.LPWStr)] string monitor);
}
[System.Runtime.InteropServices.ComImport, System.Runtime.InteropServices.Guid("C2CF3110-460E-4fc1-B9D0-8A1C0C9CC4BD")] class WallpaperWindows { }

/// Seberapa terang wallpaper-nya: 0 hitam, 1 putih. Gambarnya hanya dirata-ratakan di komputer ini, tidak disimpan atau dikirim.
public static class Langit {
    public const double Batas = .45; static volatile string sidik = ""; static int sedang; static double terang = -1; static readonly object kunci = new object();
    /// Terang menurut mata. Rumus terang biasa menilai biru cerah hampir segelap malam, padahal mata melihatnya terang; jadi dirata-ratakan dengan warna terkuatnya.
    public static double Nilai(double r, double g, double b) { return (.2126 * r + .7152 * g + .0722 * b + Math.Max(r, Math.Max(g, b))) / 2; }
    /// Gambar di monitor utama, atau null. Salinan TranscodedWallpaper bisa basi kalau ada dua monitor, jadi Windows ditanya dulu.
    static string DiMonitorUtama() {
        try {
            var w = (IWallpaper)new WallpaperWindows(); uint n = w.JumlahMonitor(); string g = null;
            for (uint i = 0; i < n; i++) { try { var m = w.Monitor(i); var q = w.Letak(m); if (q.L <= 0 && q.T <= 0 && q.R > 0 && q.B > 0) g = w.Gambar(m); } catch (Exception) { } } // monitor yang sudah dicabut
            return string.IsNullOrEmpty(g) || !File.Exists(g) ? null : g;
        } catch (Exception) { return null; }
    }
    /// Pengguna memilih latar satu warna, bukan gambar. Catatan "WallPaper" yang kosong saja belum tentu berarti begitu.
    static bool WarnaPolos() { using (var k = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Explorer\Wallpapers")) { var v = k == null ? null : k.GetValue("BackgroundType"); return v is int && (int)v == 1; } }
    /// -1 selama belum terukur.
    public static double Terang { get { lock (kunci) return terang; } }
    public static double Ukur(Stream s) {
        var g = new BitmapImage(); g.BeginInit(); g.CacheOption = BitmapCacheOption.OnLoad; g.CreateOptions = BitmapCreateOptions.IgnoreColorProfile; g.DecodePixelWidth = 64; g.StreamSource = s; g.EndInit(); var f = new FormatConvertedBitmap(g, PixelFormats.Bgr32, null, 0); int l = f.PixelWidth, t = f.PixelHeight; var b = new byte[l * t * 4]; f.CopyPixels(b, l * 4, 0); double n = 0; for (int i = 0; i < b.Length; i += 4) n += Nilai(b[i + 2], b[i + 1], b[i]); return n / (l * t * 255.0);
    }
    /// Dipanggil berkala; gambarnya hanya dibaca ulang kalau wallpaper-nya berganti.
    public static void Periksa() {
        if (Interlocked.CompareExchange(ref sedang, 1, 0) != 0) return;
        ThreadPool.QueueUserWorkItem(delegate {
            try {
                string gambar, warna; using (var k = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Control Panel\Desktop")) gambar = k == null ? "" : k.GetValue("WallPaper") as string ?? ""; using (var k = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Control Panel\Colors")) warna = k == null ? "" : k.GetValue("Background") as string ?? "";
                var f = new FileInfo(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), @"Microsoft\Windows\Themes\TranscodedWallpaper")); if (gambar.Length > 0 && !f.Exists && File.Exists(gambar)) f = new FileInfo(gambar); bool pakai = gambar.Length > 0 && f.Exists;
                var utama = WarnaPolos() ? null : DiMonitorUtama(); if (utama != null) { var fu = new FileInfo(utama); var su = "utama " + fu.LastWriteTimeUtc.Ticks + "|" + fu.Length + "|" + utama; if (su == sidik) return; try { double u; using (var s = new FileStream(utama, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete)) u = Ukur(s); lock (kunci) terang = u; sidik = su; return; } catch (Exception) { } } // jenis gambarnya tidak dikenal: pakai salinan Windows
                var baru = pakai ? f.LastWriteTimeUtc.Ticks + "|" + f.Length + "|" + gambar : "warna " + warna; if (baru == sidik) return; double n;
                if (pakai) using (var s = new FileStream(f.FullName, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete)) n = Ukur(s); else { var c = warna.Split(' ').Select(x => { int v; return int.TryParse(x, out v) ? v : 0; }).ToArray(); n = c.Length == 3 ? Nilai(c[0], c[1], c[2]) / 255 : 0; }
                lock (kunci) terang = n; sidik = baru;
            } catch (Exception) { } finally { Interlocked.Exchange(ref sedang, 0); } // sedang ditulis Windows atau tidak terbaca: dicoba lagi nanti
        });
    }
}

/// Menyebut waktu seperti orang berbicara.
public static class Jam {
    public static string Bagian(DateTime t) { int j = t.Hour; return j < 4 ? "dini hari" : j < 11 ? "pagi" : j < 15 ? "siang" : j < 18 ? "sore" : "malam"; }
    public static string Sebut(DateTime t) { int j = t.Hour % 12; if (Kata.Inggris) return (j == 0 ? 12 : j) + ":" + t.Minute.ToString("00") + " " + Kata.T(Bagian(t)); return "jam " + (j == 0 ? 12 : j) + (t.Minute > 0 ? "." + t.Minute.ToString("00") : "") + " " + Bagian(t); }
}

public partial class Dunia {
    /// Malam = waktunya tidur. Dari wallpaper gelap, atau dari jam kalau pengguna memilih begitu.
    public bool Malam, BolehRumah = true, Ditonton, IkutWallpaper = true; public double MalamSejak = -99; int jamLalu = -1;
    public void AturMalam(bool m) { if (m == Malam) return; Malam = m; MalamSejak = Waktu; Catat(m ? "jadi gelap" : "jadi terang"); }
    public IEnumerable<Tokoh> Penghuni(int ke) { return Tokohs.Where(t => t.DiRumah == ke); }
    void UrusWaktu() { var t = DateTime.Now; if (t.Hour == jamLalu) return; bool awal = jamLalu < 0; jamLalu = t.Hour; if (awal || t.Minute > 1) return; var c = Tokohs.Where(x => x.Bebas && !x.Tertidur).ToList(); if (c.Count > 0) c[R.Next(c.Count)].Ucap("Sekarang " + Jam.Sebut(t) + "."); }
    /// Isi rumah untuk jendela 3D: apa adanya, tidak ditambah dan tidak dikurangi.
    public string Laporan() { return "S " + (Malam ? 1 : 0) + string.Concat(Tokohs.Where(t => t.DiRumah >= 0 && t.DiRumah < Rumah.Banyak && !t.Dihapus).Select(t => ";" + t.Nomor + "," + Program.NamaAman(t.Nama) + "," + t.C.Warna.TrimStart('#') + "," + t.C.Hias + "," + t.DiRumah + "," + (t.MauKeluar ? 2 : t.Kegiatan > 0 ? t.Kegiatan : t.TidurDalam ? 1 : 0) + "," + t.Emosi)); }
}

public partial class Tokoh {
    static int nomorLalu; public readonly int Nomor = ++nomorLalu; public int DiRumah = -1, LewatPintu = -1; public bool TidurDalam, MauKeluar; bool keluarkan; double dalam, terjaga = -1, dikendali = -1, jedaRumah = 25; int tujuan = -1, cobaTurun;
    /// Tidak tidur dulu selama beberapa detik walaupun gelap.
    public void Bangunkan(double detik) { terjaga = Math.Max(terjaga, w.Waktu + detik); }
    /// Pulang sekarang juga: ke rumah nomor sekian.
    public void Pulang(int ke) { if (DiRumah == ke) return; tujuan = ke; Bangunkan(45); Pesan("pulang"); }
    /// Kabar dari dalam rumah 3D: ia baru saja keluar lewat pintu, atau sedang dijalankan pengguna.
    public void SudahKeluar() { if (DiRumah >= 0) keluarkan = true; } public void Dikendalikan() { if (DiRumah >= 0) dikendali = w.Waktu + 6; }
    Rumah RumahKu() { return w.AdaRumah ? w.Rumahs.FirstOrDefault(r => r.Pemilik == Nama && r.BisaDimasuki) : null; }
    double Giliran { get { return Nomor * 2.7 % 9; } } // supaya tidak semuanya bergerak di detik yang sama
    bool PerluTidur { get { return w.Malam && w.Waktu > terjaga && w.Waktu - w.MalamSejak > Giliran; } }
    void UcapkanWaktu(bool tidurnya) {
        if (w.Tokohs.Any(t => t != this && w.Bendas.OfType<Balon>().Any(b => b.Siapa == t && !b.Mati)) && Nama != Milik.Oren) return; var j = Jam.Sebut(DateTime.Now);
        if (tidurnya) Ucap(w.IkutWallpaper ? new[] { "Wallpapernya gelap. Aku tidur dulu, ya.", "Gelap. Waktunya pulang.", "Hoaahm. Selamat tidur." }[w.R.Next(3)] : "Sudah " + j + ". Aku tidur dulu, ya."); else Ucap(w.IkutWallpaper && !w.Malam ? "Wallpapernya terang! Sekarang " + j + "." : "Aku bangun. Sekarang " + j + ".");
    }
    public void SebutJam() { Ucap("Sekarang " + Jam.Sebut(DateTime.Now) + "."); }

    /// Pulang lalu tidur di dalam. Yang tidak punya rumah tidur di tempatnya.
    IEnumerator TidurMalam() {
        var r = RumahKu(); if (r != null && Y < w.Lantai - 5 && cobaTurun++ < 6) { yield return Jalankan(new Langkah { Apa = "turun" }); if (Di != null && Y < w.Lantai - 5) { Y += 4; Di = null; } yield break; } cobaTurun = 0;
        if (r != null && Y > w.Lantai - 5) { UcapkanWaktu(true); laju = 9; mau = P(-.12, -.35, .1, .05, -.1, .05, 2.75, .5, 2.6, .5); yield return Tunggu(.9); yield return MasukKe(r, true, 0); yield break; }
        Catat("tidur"); mau = Duduk; yield return Tunggu(1); tidur = 1; mau = P(.25, .7, 1.62, .15, 1.45, .3, .5, .3, .35, .3); while (w.Malam && w.Waktu > terjaga && pesan == null && Di != null && RumahKu() == null) yield return null; tidur = 0; mau = Loncat; yield return Tunggu(.35); mau = Diri; yield return Tunggu(.3);
    }
    /// Siang hari: mampir ke rumah sendiri atau rumah teman.
    Rumah Mampiran() { if (!w.AdaRumah || w.Waktu < jedaRumah || Di == null || Y < w.Lantai - 5) return null; var c = w.Rumahs.Where(r => r.BisaDimasuki && w.Penghuni(r.Ke).Count() < 3).ToList(); if (c.Count == 0) return null; var ku = c.FirstOrDefault(r => r.Pemilik == Nama); return ku != null && w.R.Next(3) > 0 ? ku : c[w.R.Next(c.Count)]; }

    public IEnumerator MasukKe(Rumah r, bool mauTidur, double lama) {
        Catat("pulang"); memimpin = true; double tx = r.Pintu.X + r.Pintu.Width / 2; for (int i = 0; i < 4 && Di != null && Math.Abs(tx - X) > 6; i++) yield return Pergi(tx, false); if (Di == null || Math.Abs(tx - X) > 8 || Y < w.Lantai - 5 || !w.AdaRumah) yield break;
        double dasar = Y, tuju = r.Pintu.Bottom, h = dasar - tuju, q = 0; X = tx; panjat = true; Di = null; Vx = Vy = 0; LewatPintu = r.Ke;
        if (h > 70) { laju = 26; while (Y > tuju) { Y = Math.Max(tuju, Y - 105 * dt); fase = Y / 14; double s = Math.Sin(fase); mau = P(.12, -.3, .75 + .5 * s, 1.35, .75 - .5 * s, 1.35, 2.3 - .45 * s, .6, 2.3 + .45 * s, .6); yield return null; } } // rumah pohon: dipanjat dulu
        else if (h > 4) { laju = 22; mau = Jongkok; yield return Tunggu(.14); mau = Loncat; while (q < 1) { q = Math.Min(1, q + dt / .36); Y = dasar - h * q - 70 * q * (1 - q); yield return null; } }
        Y = tuju; laju = 16; mau = Diri; yield return Tunggu(.24); q = 0; while (q < 1) { q = Math.Min(1, q + dt / .55); dalam = q; Langkahkan(60 * dt, false); yield return null; }
        yield return DiDalamRumah(r, mauTidur, lama);
    }
    /// Di dalam rumah. Tidak terlihat di desktop karena memang tidak ada di sana. Selesainya di depan pintu, atau di halaman 3D kalau itu sedang terbuka.
    IEnumerator DiDalamRumah(Rumah r, bool mauTidur, double lama) {
        double q; memimpin = true; panjat = true; Di = null; Vx = Vy = 0; dalam = 1; DiRumah = r.Ke; LewatPintu = -1; TidurDalam = mauTidur; keluarkan = false; dikendali = -1; Catat(mauTidur ? "tidur di rumah" : "masuk rumah"); double sampai = w.Waktu + lama, minta = -1;
        while (true) {
            yield return null; bool rumahku = r.Pemilik == Nama; if (keluarkan) { Bangunkan(60); break; }
            if (dikendali > w.Waktu) { mauTidur = TidurDalam = MauKeluar = false; Berhenti(); jedaKeg = w.Waktu + 3; sampai = Math.Max(sampai, w.Waktu + 8); Bangunkan(8); minta = -1; continue; }
            if (!mauTidur && pesan == null && w.BolehRumah && !MauKeluar && Berkegiatan(rumahku)) continue; // urusan badan diselesaikan dulu
            if (!mauTidur && rumahku && pesan == null && PerluTidur) { Berhenti(); mauTidur = TidurDalam = true; MauKeluar = false; minta = -1; Catat("tidur di rumah"); continue; }
            bool keluar = pesan != null || !w.BolehRumah || (mauTidur ? w.Waktu < terjaga || (!w.Malam && w.Waktu - w.MalamSejak > Giliran * .6) : w.Waktu > sampai || (!rumahku && (PerluTidur || Rasa[2] > .75 && w.Waktu > terjaga && RumahKu() != null)));
            if (keluar && mauTidur && pesan == null && w.BolehRumah && !w.Malam && Perlu(.55) >= 0) { mauTidur = TidurDalam = false; sampai = w.Waktu; continue; } // bangun pagi: makan, minum, dan mandi dulu
            if (!keluar) { MauKeluar = false; minta = -1; continue; } Berhenti(); if (!w.Ditonton) break; // ada yang menonton di dalam: berjalan dulu ke pintunya
            MauKeluar = true; TidurDalam = false; if (minta < 0) minta = w.Waktu; if (w.Waktu - minta > 25) break;
        }
        if (w.HalamanBuka && w.AdaRumah && sasaran < 0 && (pesan == null || pesan == "pulang")) { Berhenti(); X = r.Pintu.X + r.Pintu.Width / 2; jedaRumah = w.Waktu + w.Acak(45, 110); yield return DiDalamHalaman(r.Ke); yield break; }
        bool tadi = mauTidur; X = r.Pintu.X + r.Pintu.Width / 2; Y = r.Pintu.Bottom; DiRumah = -1; LewatPintu = r.Ke; TidurDalam = MauKeluar = keluarkan = false; Berhenti(); dalam = 1; mau = Diri; Catat("keluar rumah"); yield return Tunggu(.24);
        q = 1; while (q > 0) { q = Math.Max(0, q - dt / .45); dalam = q; Langkahkan(60 * dt, false); yield return null; } if (tadi) { UcapkanWaktu(false); laju = 9; mau = P(-.12, -.35, .1, .05, -.1, .05, 2.75, .5, 2.6, .5); yield return Tunggu(.7); } // menggeliat di depan pintu
        jedaRumah = w.Waktu + w.Acak(45, 110); LewatPintu = -1; Hadap = w.R.Next(2) * 2 - 1; Vx = Hadap * 80; Vy = -170; Di = null; panjat = memimpin = false; yield return null;
    }
}
