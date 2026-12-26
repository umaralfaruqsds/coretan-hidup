// Tes perekam: merekam dunia palsu, menulis MP4 sungguhan, dan membuat bahan mentah video promosi (bagian "promosi").
using System; using System.Collections.Generic; using System.Globalization; using System.IO; using System.Linq; using System.Threading; using System.Windows;
static partial class Uji {
    /// Satu adegan kabur dari awal sampai suratnya terbaca, tanpa percobaan gagal. Saat tiap kejadian ditulis ke berkas .txt di sebelah videonya.
    static Rekaman Adegan(int benih, string cara, List<string> saat) {
        var d = Buat(benih); d.Tenang = true; d.Menganggur = 1; d.Kursor = new Point(-900, 0); d.PasangPlat(new List<Plat>()); for (int i = 0; i < 60 * 9; i++) d.Langkah(1 / 60.0); var t = d.Tokohs[0]; if (t.X < 330 || t.X > 950 || t.Di == null || d.Tokohs.Any(x => x != t && Math.Abs(x.X - t.X) < 150)) return null;
        var r = new Rekaman(d, t, 60); double t0 = d.Waktu; Action<string> tulis = s => saat.Add(s + " " + (d.Waktu - t0).ToString("0.00", CultureInfo.InvariantCulture)); bool maju = false, buka = false, surat = false; double selesai = 1e9; Kurungan k = null;
        for (int i = 0; i < 60 * 45 && d.Waktu < selesai; i++) {
            if (i == 18) { if (!t.Penjarakan()) return null; k = t.Kurungan; tulis("kurung"); t.RencanaKabur(new List<Langkah> { new Langkah { Apa = "kabur", Siapa = cara } }); } d.Langkah(1 / 60.0); if (i % 2 == 0) r.Ambil(); if (k == null) continue; if (cara != "teman" && d.Tokohs.Any(x => x != t && Math.Abs(x.X - k.X) < 92)) return null;
            if (!maju && k.Maju > 0) { maju = true; if (k.Cara != cara) return null; tulis("mulai"); } if (!buka && k.Terbuka) { buka = true; tulis("buka"); } if (!surat && buka && d.Bendas.OfType<Surat>().Any()) { surat = true; tulis("surat"); selesai = d.Waktu + 6; } int g; if (d.Hitung.TryGetValue("gagal kabur", out g)) return null;
        } return surat ? r : null;
    }
    static int TesRekam(string folder, bool promosi) {
        int salah = 0; Milik.Claude = false; Kata.Inggris = Environment.GetEnvironmentVariable("CORETAN_BAHASA") == "en"; Directory.CreateDirectory(folder); Action<bool, string> cek = (b, s) => { Console.WriteLine((b ? "ok " : "SALAH: ") + s); if (!b) salah++; };
        foreach (var cara in promosi ? (Environment.GetEnvironmentVariable("CORETAN_CARA") ?? string.Join(",", Tokoh.CaraKabur)).Split(',') : new[] { "balon" }) {
            Rekaman r = null; List<string> saat = null; for (int b = 1; b < 300 && r == null; b++) { saat = new List<string>(); r = Adegan(b, cara, saat); } cek(r != null, cara + ": adegannya ketemu"); if (r == null) continue; var f = Path.Combine(folder, "kabur-" + cara + ".mp4"); var jam = System.Diagnostics.Stopwatch.StartNew(); int n = r.Tulis(f);
            File.WriteAllLines(Path.ChangeExtension(f, ".txt"), saat); cek(new FileInfo(f).Length > 100000 && Math.Abs(n / 30.0 - r.Lama) < .1, cara + ": " + n + " gambar, " + r.Lama.ToString("0.0") + " detik, " + new FileInfo(f).Length / 1024 + " KB, dibuat dalam " + jam.Elapsed.TotalSeconds.ToString("0") + " detik; " + string.Join(", ", saat));
        }
        if (promosi) return salah; { var d = Buat(4); var r = new Rekaman(d, d.Tokohs[1], 5); for (int i = 0; i < 60 * 12; i++) { d.Langkah(1 / 60.0); r.Ambil(); } cek(r.Lama <= 5 && r.Lama > 4.8, "yang diingat hanya 5 detik terakhir"); }
        { // jalur menunya: kabur lalu disimpan, dilepaskan (tidak ada videonya), dan rekam 15 detik
            var fd = Path.Combine(folder, "menu-" + DateTime.Now.ToString("HHmmss")); var d = Buat(6); d.Tenang = true; d.Menganggur = 1; d.Kursor = new Point(-900, 0); d.PasangPlat(new List<Plat>()); var a = Program.SiapkanUji(d, fd); Func<string, bool> bilang = s => d.Bendas.OfType<Balon>().Any(b => IsiBalon(b).Contains(Kata.T(s))); Action<double> maju = dt => { for (int i = 0; i < dt * 60; i++) { d.Langkah(1 / 60.0); a[0](); } }; Func<int> ada = () => Directory.Exists(fd) ? Directory.GetFiles(fd, "*.mp4").Length : 0; Func<int, bool> tunggu = n => { for (int i = 0; i < 1200; i++) { Thread.Sleep(50); a[0](); if (bilang("Videonya jadi! Ada di folder Video.")) return ada() == n; if (bilang("Videonya gagal dibuat di komputer ini.")) return false; } return false; };
            maju(8); a[1](); cek(bilang("Belum ada yang kabur. Penjarakan satu tokoh dulu."), "belum ada yang kabur: dijelaskan"); var t = d.Tokohs[2]; t.Penjarakan(); maju(4); t.Lepaskan(); maju(9); a[1](); cek(ada() == 0 && bilang("Belum ada yang kabur. Penjarakan satu tokoh dulu."), "dilepaskan pengguna: tidak dianggap kabur");
            t.Penjarakan(); double lama = 0; while (t.Terpenjara && lama < 400) { maju(1); lama++; } maju(7); a[1](); cek(tunggu(1), "Simpan video kaburnya: jadi satu berkas"); a[2](); maju(15.5); cek(tunggu(2), "Rekam video 15 detik: jadi berkas kedua");
        }
        { var r = new Rekaman(Buat(1), Buat(1).Tokohs[0], 5); bool tolak = false; try { r.Tulis(Path.Combine(folder, "kosong.mp4")); } catch (InvalidOperationException) { tolak = true; } cek(tolak && !File.Exists(Path.Combine(folder, "kosong.mp4")), "rekaman kosong ditolak tanpa meninggalkan berkas"); } return salah;
    }
}
