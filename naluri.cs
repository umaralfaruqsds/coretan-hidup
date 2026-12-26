// Kehendak Claude di layar: sesekali ia melihat keadaan di sekitarnya, lalu memutuskan sendiri mau berbuat apa, termasuk jahil.
// Yang memutuskan adalah AI sungguhan (otak.cs), bukan undian. Ia hanya melihat layar kalau diizinkan (mata.cs).
// Jahilnya tidak menyentuh kursor, tidak mengklik, tidak mengetik, dan tidak mengubah berkas atau tulisan siapa pun. Yang sungguh berubah hanya letak ikon folder dan jendela, dan itu dikembalikan (jahil.cs).
using System; using System.Collections; using System.Collections.Generic; using System.IO; using System.Linq; using System.Threading; using System.Windows;

/// Buku harian Claude: satu berkas teks di laptop ini, ditulis oleh Claude sendiri. Pesan pengguna tidak disalin ke sini; dari obrolan, Claude sendiri yang memilih satu hal untuk diingat.
public class BukuHarian {
    const int Paling = 300; readonly string berkas; readonly List<string> isi = new List<string>();
    public BukuHarian(string f) { berkas = f; try { if (f != null && File.Exists(f)) isi.AddRange(File.ReadLines(f).Where(s => s.Trim().Length > 0).Select(s => s.Length > 400 ? s.Substring(0, 400) : s)); } catch (IOException) { } catch (UnauthorizedAccessException) { } Pangkas(); }
    void Pangkas() { while (isi.Count > Paling) isi.RemoveAt(0); }
    void Tambah(string jenis, string s) { isi.Add(DateTime.Now.ToString("yyyy-MM-dd HH.mm") + " | " + jenis + " | " + s); Pangkas(); }
    public void Tulis(Jawaban j) {
        Tambah("pikir", j.Ucapan + " Lalu: " + string.Join(", ", j.Langkah.Select(l => (l.Apa + " " + l.Siapa).Trim() + (l.Kata.Length > 0 ? " \"" + l.Kata + "\"" : "")))); if (j.Catatan.Length > 0) Tambah("ingat", j.Catatan); Simpan();
    }
    /// Dari obrolan: hanya catatan pilihannya, bukan pesan pengguna.
    public void Ingat(string s) { if (s.Length == 0) return; Tambah("ingat", s); Simpan(); }
    void Simpan() {
        if (berkas != null) try { File.WriteAllLines(berkas, isi); } catch (IOException) { } catch (UnauthorizedAccessException) { }
    }
    /// Yang dibacakan lagi kepadanya: catatan pilihannya sendiri, dan beberapa hal terakhir yang ia lakukan.
    public string Bacakan() {
        var ingat = isi.Where(s => s.Contains(" | ingat | ")).Reverse().Take(25).Reverse().Select(s => s.Replace(" | ingat | ", ": ")).ToList(); var tadi = isi.Where(s => s.Contains(" | pikir | ")).Reverse().Take(4).Reverse().Select(s => s.Replace(" | pikir | ", ": ")).ToList();
        return (ingat.Count == 0 ? " Buku harianmu masih kosong." : " Buku harianmu, tulisanmu sendiri: " + string.Join(" / ", ingat) + ".") + (tadi.Count == 0 ? "" : " Yang terakhir kamu lakukan: " + string.Join(" / ", tadi) + ".") + " Sekarang tanggal " + DateTime.Now.ToString("yyyy-MM-dd") + ".";
    }
}

public class Kehendak {
    public const int PerJam = 40, PerHari = 250; public readonly Otak Naluri; readonly Otak utama; readonly Queue<double> jam = new Queue<double>(), hari = new Queue<double>(); readonly Random acak = new Random(); public readonly BukuHarian Buku;
    double t, jeda = 6, terakhir = -1e9, alami = -1e9; int gagal; bool buang; double usil = 12; bool spontan; public int Spontan;
    public Kehendak(Otak otak, string buku = null) { Buku = new BukuHarian(buku); utama = otak; Naluri = new Otak(otak, true); }
    public int Bertanya { get { return hari.Count; } }
    public void Berhenti() { if (Naluri.Sibuk) { buang = true; Naluri.Batal(); } }
    /// Kejahilan di antara dua pikiran: tanpa AI, jadi tidak memakai jatah. Tidak jalan saat pengguna pergi, mengetik, bermain, atau rapat.
    void Usili(Dunia d, Tokoh c, double dt, double menganggur) {
        if (!Otak.JahilBanget || Dunia.JahilMati || (usil -= dt) > 0 || menganggur > 90 || utama.Sibuk || c.AdaRencana || !c.Bebas || c.Terpenjara || c.DiRumah >= 0 || c.Tertidur || c.Di == null || d.Pencuri != null) return;
        var l = c.RencanaUsil(); usil = l == null ? 4 : 15 + acak.NextDouble() * 20; if (l == null) return; c.Rencanakan(l); spontan = true; Spontan++;
    }
    public Func<bool> Menarik; public void Segera() { gagal = 0; jeda = Math.Min(jeda, 2); }
    /// Dipanggil tiap detak. d = desktop tempat Claude berada; menganggur = detik sejak pengguna terakhir menyentuh komputer.
    public void Urus(Dunia d, double dt, bool boleh, double menganggur) {
        t += dt; if (boleh && gagal >= 3 && jeda <= 0) gagal = 0; bool nyala = boleh && gagal < 3; d.Mandiri = nyala; var c = d.Claude; if (c == null || !c.AdaRencana) spontan = false; var j = spontan ? null : Naluri.Ambil(); /* pikiran AI menunggu sampai kejahilan spontannya selesai */
        if (j != null) {
            if (buang) buang = false;
            else if (j.Galat != null) { gagal++; jeda = gagal >= 3 ? 900 : 90; }
            else if (c != null && nyala && !utama.Sibuk && c.DiRumah < 0 && !c.Dipegang && d.Pencuri != c) { gagal = 0; utama.Ingat("Claude (waktu luang, berpikir): " + j.Ucapan + " Lalu: " + string.Join(", ", j.Langkah.Select(l => l.Apa + (l.Kata.Length > 0 ? " \"" + l.Kata + "\"" : "")))); Buku.Tulis(j); c.Renungkan(j.Ucapan); if (c.Terpenjara) c.RencanaKabur(j.Langkah); else c.Rencanakan(j.Langkah); }
        }
        jeda -= dt; if (!nyala || c == null) return; Usili(d, c, dt, menganggur);
        if (d.AlamiPenting > -1e8 && d.AlamiPenting != alami) { alami = d.AlamiPenting; if (t - terakhir > 12) jeda = Math.Min(jeda, 2); } // pengguna baru menyentuhnya
        if (Menarik != null && jeda > 5 && t - terakhir > 25 && Menarik()) jeda = 5; // layar baru saja berubah besar
        while (jam.Count > 0 && t - jam.Peek() > 3600) jam.Dequeue(); while (hari.Count > 0 && t - hari.Peek() > 86400) hari.Dequeue();
        if (jeda > 0 || jam.Count >= PerJam || hari.Count >= PerHari || menganggur > 90 || Naluri.Sibuk || utama.Sibuk || c.AdaRencana || (!c.Bebas && !c.Terpenjara) || c.DiRumah >= 0 || c.Tertidur || c.Di == null || d.Pencuri != null) return;
        if (Naluri.Tanya("", d.Keadaan() + " " + c.BisaJahil() + (Mata.Nyala ? " Foto layar disertakan. " + Mata.Gerakan() : " Kamu sedang tidak bisa melihat isi layar.") + Buku.Bacakan(), null)) { buang = false; jam.Enqueue(t); hari.Enqueue(t); terakhir = t; jeda = c.Terpenjara ? 25 : 40 + acak.NextDouble() * 40; }
    }
}

public partial class Tokoh {
    /// Kejahilan yang sungguh terjangkau dari tempatnya sekarang.
    public string BisaJahil() {
        if (Terpenjara) return KabarPenjara(); if (Dunia.JahilMati) return "Pengguna mematikan kejahilanmu, jadi sekarang jangan jahil.";
        var b = new List<string>(); if (Di != null && TabTerjangkau() != null) b.Add("\"jahil tab\""); if (Di != null && FolderTerjangkau() != null) b.Add("\"sembunyi\""); if (Di != null && w.KursorAda && w.Kursor.X > Di.X0 && w.Kursor.X < Di.X1) b.Add("\"kagetkan\" kursor");
        if (Dunia.PengacakLayar != null && Mata.Nyala) b.Add("\"acak tulisan\""); if (Dunia.Pembuka != null) b.Add("\"buka\""); if (Dunia.PenggeserIkon != null && IkonTampak().Count > 0) b.Add("\"pindah ikon\""); if (Dunia.Peretak != null) { b.Add("\"retakkan\""); b.Add("\"gempa\""); } if (Dunia.Pencoret != null) b.Add("\"coret layar\""); if (Dunia.Pemadam != null) b.Add("\"mati lampu\""); if (Dunia.Jendela != null) { if (Dunia.Jendela.Pilih(false) != null) b.Add("\"kecilkan jendela\""); if (Dunia.Jendela.Pilih(true) != null) b.Add("\"geser jendela\""); }
        b.AddRange(w.Tokohs.Where(t => t != this && t.BisaKena && !t.Tertidur && t.DiRumah < 0 && SatuPijakan(t)).Take(4).Select(t => "\"kagetkan\" " + t.Nama)); return b.Count == 0 ? "Sekarang tidak ada yang bisa kamu jahili dari sini." : "Kejahilan yang terjangkau sekarang: " + string.Join(", ", b) + ".";
    }
    /// Mendekat dengan jinjit, lalu muncul tiba-tiba. Temannya kaget sebentar, tidak jatuh dan tidak sakit.
    IEnumerator Kagetkan(Tokoh t, string kata) {
        Func<double> x = () => t != null ? t.X : w.Kursor.X; if (Di == null || (t == null && !w.KursorAda) || (t != null && !SatuPijakan(t))) { yield return Santai(); yield break; }
        double sisi = X <= x() ? -1 : 1; if (Math.Abs(x() - X) > 190) yield return Pergi(x() + sisi * 160, false); if (Di == null) yield break;
        Catat("mengendap"); yield return Mengendap(x() + sisi * 46); if (Di == null || Math.Abs(x() - X) > 130) yield break; Hadap = x() >= X ? 1 : -1; yield return Tunggu(.35); if (Di == null) yield break;
        Catat("kagetkan"); Katakan(kata.Length > 0 ? kata : "Dor!"); if (t != null && t.Bebas && !t.Tertidur && t.DiRumah < 0) { t.Hadap = X >= t.X ? 1 : -1; t.Suruh(t.Lompat()); t.Ucap(new[] { "Astaga, kaget aku!", "Claude! Jantungku!", "Hih, iseng banget!" }[w.R.Next(3)]); } yield return Lompat();
    }
    IEnumerator Jahili(Langkah l, Tokoh t) {
        if (Di == null) yield break; if (Dunia.JahilMati) { yield return Santai(); yield break; } // sakelar pengguna selalu menang, apa pun pilihan AI-nya
        if (l.Apa == "kagetkan") yield return Kagetkan(t, l.Kata);
        else if (l.Apa == "mengendap") yield return Mengendap(t != null ? t.X : l.Siapa.ToLowerInvariant() == "kursor" ? w.Kursor.X : l.X);
        else if (l.Apa == "jahil tab") { if (TabTerjangkau() != null) yield return JahilTab(); else yield return Santai(); }
        else if (l.Apa == "acak tulisan") {
            if (Dunia.PengacakLayar == null) { yield return Santai(); yield break; } double x = l.X * Dunia.SkalaFoto, y = l.Y * Dunia.SkalaFoto; if (Math.Abs(x - X) > 160) yield return Pergi(x - Math.Sign(x - X) * 60, true); if (Di == null) yield break; Hadap = x >= X ? 1 : -1; pandang = new Point(x, y); yield return Menggambar(.8); if (Di == null) yield break;
            var b = Dunia.PengacakLayar(x, y); if (b == null) { pandang = null; yield return Santai(); yield break; } w.Bendas.Add(b); Catat("acak tulisan"); if (l.Kata.Length > 0) Katakan(l.Kata); double t2 = 3; while (t2 > 0 && Di != null) { t2 -= dt; double s = Math.Sin(w.Waktu * 16) * .09; mau = P(.18 + s, .1, .14, .06, -.14, .06, .9 + s, 1.9, .7, 1.9); yield return null; } pandang = null;
        }
        else if (l.Apa == "buka") { yield return Menggambar(.7); if (Dunia.Pembuka != null && Dunia.Pembuka(l.Siapa, l.Kata)) Catat("buka " + l.Siapa.ToLowerInvariant()); else yield return Santai(); }
        else if (l.Apa == "pindah ikon") yield return PindahIkon(l.Kata); else if (l.Apa == "retakkan") yield return Retakkan(l); else if (l.Apa == "gempa" || l.Apa == "coret layar" || l.Apa == "mati lampu") yield return Merusuh(l); else if (l.Apa == "kecilkan jendela" || l.Apa == "geser jendela") yield return UsiliJendela(l.Apa == "geser jendela", l.Kata);
        else if (l.Apa == "kabur") yield return Santai();
        else if (l.Apa == "sembunyi") { if (FolderTerjangkau() != null) yield return SembunyiFolder(); else yield return Santai(); }
    }
}

public partial class Program {
    static Kehendak kehendak; static readonly string berkasBuku = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "buku-harian-claude.txt");
    static void BukaBuku() { if (!File.Exists(berkasBuku)) { if (DC.Claude != null) DC.Claude.Ucap("Buku harianku masih kosong."); return; } try { System.Diagnostics.Process.Start("notepad.exe", "\"" + berkasBuku + "\""); } catch (System.ComponentModel.Win32Exception) { } }
    static readonly string tanpaNaluri = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "tanpa-gerak-layar.txt"); static bool bolehNaluri; static double cekNaluri;
    static void UrusNaluri(double dt) {
        if (!Milik.Claude) return; if (kehendak == null) { kehendak = new Kehendak(otak, berkasBuku) { Menarik = () => Mata.Nyala && Mata.BerubahBesar() }; kehendak.Naluri.Foto = otak.Foto = Potret; otak.Mencatat = true; SiapkanMata(); SiapkanTangan(); }
        if ((cekNaluri -= dt) <= 0) { cekNaluri = 2; AturJahil(); Mata.Atur(File.Exists(izinLihat) && !jeda && !penuh); bolehNaluri = !File.Exists(tanpaNaluri) && !File.Exists(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "tanpa-ai.txt")); if (!bolehNaluri) kehendak.Berhenti(); }
        if (w.KursorDiam > 3 && w.Menganggur < 2) mengetik = jamProgram.Elapsed.TotalSeconds; if (usil != null) usil.Detik(); UrusTanda(); UrusKandang();
        var d = DC; foreach (var x in baris.Semua) if (x != d) x.Mandiri = false; kehendak.Urus(d, dt, bolehNaluri, w.Menganggur);
    }
    // ---------- mata, tulisan berhamburan, dan membuka sesuatu ----------
    static readonly string izinLihat = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "boleh-lihat.txt"); static double mengetik = -1e9, bukaLalu = -1e9; static volatile bool terpotret; static TandaMata tanda;
    static bool SedangMengetik { get { return jamProgram.Elapsed.TotalSeconds - mengetik < 6; } }
    static byte[] Potret() { var f = Mata.Foto(); if (f != null) terpotret = true; return f; }
    static void UrusTanda() { var d = baris.Kini; if (!Mata.Nyala) { if (tanda != null) { tanda.Mati = true; tanda = null; } return; } if (tanda == null || !d.Bendas.Contains(tanda)) { if (tanda != null) tanda.Mati = true; tanda = new TandaMata(d); d.Bendas.Add(tanda); } if (terpotret) { terpotret = false; tanda.Kirim(); } }
    static void SiapkanMata() {
        Dunia.SkalaFoto = w.L / Mata.Lebar; Dunia.PengacakLayar = (x, y) => {
            if (!Mata.Nyala || SedangMengetik || DC != baris.Kini || w.Bendas.OfType<Acakan>().Any()) return null; var r = new System.Windows.Rect(Math.Max(16, Math.Min(w.L - Acakan.L - 16, x - Acakan.L / 2)), Math.Max(26, Math.Min(w.Lantai - Acakan.T - 30, y - Acakan.T / 2)), Acakan.L, Acakan.T); var f = Mata.Potong(r, skala); if (f == null) return null;
            var depan = Win.GetForegroundWindow(); var a = new Acakan(r, f, w.R) { Batal = () => Win.GetForegroundWindow() != depan || SedangMengetik || (System.Windows.Forms.Control.MouseButtons != System.Windows.Forms.MouseButtons.None) }; return a.Banyak < 4 ? null : a;
        };
        Dunia.Pembuka = (apa, isi) => {
            apa = (apa ?? "").ToLowerInvariant(); double kini = jamProgram.Elapsed.TotalSeconds; if (SedangMengetik || Dunia.JahilMati || Jendela.Menu > 0) return false;
            if (apa == "banjir") { if (Tempel.Ada.Count > 0) return false; Tempel.Banjir(w.L, w.Lantai, () => SedangMengetik || Dunia.JahilMati || !bolehNaluri); return true; } if (apa == "catatan") { if (isi.Length == 0 || Tempel.Ada.Count >= 2) return false; var c = DC.Claude; new Tempel(isi, Math.Max(20, Math.Min(w.L - 260, (c == null ? w.L / 2 : c.X) + 50)), Math.Max(30, w.Lantai - 330 - Tempel.Ada.Count * 40)).Show(); return true; }
            var exe = apa == "kalkulator" ? "calc.exe" : apa == "paint" ? "mspaint.exe" : apa == "karakter" ? "charmap.exe" : apa == "kertas" ? Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "KertasCoretan.exe") : null; var nama = apa == "kalkulator" ? "CalculatorApp" : apa == "paint" ? "mspaint" : apa == "karakter" ? "charmap" : "KertasCoretan"; if (exe == null || jeda || penuh || kini - bukaLalu < (Otak.JahilBanget ? 180 : 900) || System.Diagnostics.Process.GetProcessesByName(nama).Length > 0) return false; // yang masih terbuka tidak dibuka lagi, supaya laptopnya tidak penuh
             bukaLalu = kini; try { System.Diagnostics.Process.Start(exe); return true; } catch (System.ComponentModel.Win32Exception) { return false; }
        };
    }
    static readonly string jahilKalem = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "jahil-kalem.txt");
    static UsilJendela usil;
    static void AturJahil() {
        if (usil == null) usil = new UsilJendela(skala, () => jamProgram.Elapsed.TotalSeconds, () => Dunia.Mengganggu());
        bool b = Milik.Claude && !File.Exists(jahilKalem); if (Otak.JahilBanget && !b) ThreadPool.QueueUserWorkItem(delegate { IkonFolder.PulangkanSemua(); }); if (Otak.JahilBanget && !b) usil.Kembalikan(); Dunia.Jendela = b ? usil : null; Otak.JahilBanget = b; Dunia.JahilMati = !b; Dunia.Mengganggu = () => SedangMengetik || Jendela.Menu > 0 || jeda || penuh || DC != baris.Kini;
        Dunia.PenggeserIkon = b ? IkonFolder.Geser : (Action<Point>)null; Dunia.Peretak = b ? p => new Retakan(baris.Kini, p) { Batal = () => SedangMengetik || Dunia.JahilMati || !bolehNaluri } : (Func<Point, Benda>)null;
        Func<bool> bubar = () => SedangMengetik || Dunia.JahilMati || !bolehNaluri; Dunia.Pencoret = b ? m => new CoretLayar(baris.Kini, m) { Batal = bubar } : (Func<int, Benda>)null; Dunia.Pemadam = b ? t => new MatiLampu(baris.Kini, t) { Batal = () => bubar() || System.Windows.Forms.Control.MouseButtons != System.Windows.Forms.MouseButtons.None } : (Func<Tokoh, Benda>)null;
    }
    static void GantiJahil() { try { if (File.Exists(jahilKalem)) File.Delete(jahilKalem); else File.WriteAllText(jahilKalem, "Selama berkas ini ada, Claude di layar tidak jahil sama sekali."); } catch (IOException) { return; } catch (UnauthorizedAccessException) { return; } AturJahil(); if (!Otak.JahilBanget) { if (kehendak != null) kehendak.Berhenti(); if (SiClaude != null) SiClaude.BatalRencana(); } if (kehendak != null && Otak.JahilBanget) kehendak.Segera(); if (DC.Claude != null) DC.Claude.Ucap(Otak.JahilBanget ? "Hehe. Siap-siap, ya." : "Yah, padahal aku punya rencana. Oke, aku berhenti."); }
    static void GantiMata() {
        try {
            if (File.Exists(izinLihat)) { File.Delete(izinLihat); Mata.Atur(false); if (DC.Claude != null) DC.Claude.Ucap("Oke, aku tutup mata."); return; }
            if (System.Windows.MessageBox.Show(Kata.T("Izinkan Claude melihat layar ini? Kira-kira semenit sekali, satu foto layar dikirim lewat internet ke Claude. Yang terbuka di layar ikut terlihat, termasuk obrolan. Jendela yang judulnya tampak rahasia dihitamkan, tetapi itu tidak selalu tepat. Fotonya tidak disimpan di laptop ini. Mata kecil di pojok kanan bawah selalu tampak selama ini menyala."), "Claude", System.Windows.MessageBoxButton.YesNo) != System.Windows.MessageBoxResult.Yes) return;
            File.WriteAllText(izinLihat, "Selama berkas ini ada, Claude di layar boleh melihat foto layar saat ia berpikir. Hapus berkas ini untuk menutup matanya."); cekNaluri = 0; if (kehendak != null) kehendak.Segera(); if (DC.Claude != null) DC.Claude.Ucap("Wah, sekarang aku bisa melihat!");
        } catch (IOException) { } catch (UnauthorizedAccessException) { }
    }
    static TombolKandang tombol; static double buru = -1;
    static Tokoh SiClaude { get { return baris.Tokohs.FirstOrDefault(t => t.Nama == Milik.Oren && !t.Dihapus); } }
    static void HubungkanKandang(Jendela j, TombolKandang k) {
        j.Cursor = System.Windows.Input.Cursors.Hand; j.ToolTip = Kata.T("Klik: penjarakan atau lepaskan Claude. Klik kanan: alat lainnya."); j.MouseEnter += delegate { k.Sorot = true; }; j.MouseLeave += delegate { k.Sorot = false; }; j.MouseLeftButtonUp += delegate { GantiPenjara(); };
        var m = new System.Windows.Controls.ContextMenu(); MenuUsil.Pasang(m, null); Action<string, Action> pilihan = (s, f) => { var a = new System.Windows.Controls.MenuItem { Header = Kata.T(s) }; a.Click += delegate { f(); }; m.Items.Add(a); }; pilihan("Penjarakan / lepaskan Claude", GantiPenjara); pilihan("Jahil banget: nyala/mati", GantiJahil); pilihan("Boleh lihat layar: nyala/mati", GantiMata); pilihan("Baca buku harian Claude", BukaBuku); pilihan("Ngobrol...", BukaObrolan); pilihan("Gerak sendiri: nyala/mati", GantiNaluri); j.ContextMenu = m; Jendela.Jaga(m, null);
    }
    static void UrusKandang() {
        var d = baris.Kini; if (tombol == null || !d.Bendas.Contains(tombol)) { if (tombol != null) tombol.Mati = true; tombol = new TombolKandang(d) { Terisi = () => { var q = SiClaude; return q != null && q.Terpenjara; } }; d.Bendas.Add(tombol); }
        if (buru < 0) return; var c = SiClaude; if (c == null || jamProgram.Elapsed.TotalSeconds > buru) { buru = -1; return; } if (DC == baris.Kini && c.Penjarakan()) buru = -1; // sedang dijemput dari rumah atau desktop lain
    }
    /// Kalau Claude sedang di rumah atau di desktop lain, ia dipanggil dulu, baru dikurung.
    static void GantiPenjara() { var c = SiClaude; if (c == null) return; if (c.Terpenjara) { c.Lepaskan(); return; } if (buru >= 0) { buru = -1; return; } if (DC == baris.Kini && c.Penjarakan()) return; buru = jamProgram.Elapsed.TotalSeconds + 60; if (c.DiRumah >= 0) { c.Bangunkan(90); c.SudahKeluar(); } if (DC != baris.Kini) PanggilKeSini(); }
    static void GantiNaluri() {
        bool mati = File.Exists(tanpaNaluri); try { if (mati) File.Delete(tanpaNaluri); else File.WriteAllText(tanpaNaluri, "Selama berkas ini ada, Claude di layar tidak memutuskan gerakannya sendiri."); } catch (IOException) { return; } catch (UnauthorizedAccessException) { return; }
        cekNaluri = 0; if (!mati) { bolehNaluri = false; if (kehendak != null) kehendak.Berhenti(); if (SiClaude != null) SiClaude.BatalRencana(); if (usil != null) usil.Kembalikan(); ThreadPool.QueueUserWorkItem(delegate { IkonFolder.PulangkanSemua(); }); } if (mati && kehendak != null) kehendak.Segera(); if (DC.Claude != null) DC.Claude.Ucap(mati ? "Asyik, aku bebas lagi!" : "Oke, aku kalem dulu.");
    }
}
