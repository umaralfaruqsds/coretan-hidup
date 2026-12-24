// Tes bahasa Inggris: semua yang diucapkan tokoh dan semua tulisan di jendela harus sudah diterjemahkan.
using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Windows; using System.Windows.Controls; using System.Windows.Media;
static partial class Uji {
    static int TesInggris(string folder) {
        int salah = 0; Action<bool, string> cek = (b, s) => { Console.WriteLine((b ? "ok " : "SALAH: ") + s); if (!b) salah++; }; Milik.Claude = false;
        Kata.Inggris = false; cek(Kata.T("Tos!") == "Tos!" && Kata.T("Halo, Mata!") == "Halo, Mata!", "Indonesia: kalimat tidak diubah"); Kata.Inggris = true;
        cek(Kata.T("Halo, Mata!") == "Hi, Mata!" && Kata.T("Rumah Nila jadi!") == "Nila's house is done!" && Kata.T("Di layar: 5 dari 40 (klik nama untuk menghapus)") == "On screen: 5 of 40 (click a name to delete)", "nama tokoh tidak ikut diterjemahkan"); cek(Jam.Sebut(new DateTime(2026, 1, 2, 17, 5, 0)) == "5:05 in the afternoon" && Jam.Sebut(new DateTime(2026, 1, 2, 0, 0, 0)) == "12:00 in the early morning", "jam: " + Jam.Sebut(DateTime.Now));
        var kurang = Tokoh.NamaEmosi.Concat(Tokoh.NamaKegiatan).Concat(Ciri.Sifats).Concat(Ciri.Hiass).Where(s => s.Length > 0 && !Kata.Dikenal(s)).ToList(); cek(kurang.Count == 0, "perasaan, kegiatan, sifat, hiasan lengkap " + string.Join(", ", kurang));
        foreach (var p in new[] { "high five", "hug", "jump", "sleep", "ball", "ladder", "sit", "run", "hello", "sword", "hammer", "bow", "bomb", "fight", "stop", "steal cursor", "return", "build a house" }) if (Dunia.Arti(p) == null) cek(false, "perintah dikenal: " + p);
        var ucapan = new HashSet<string>(); Action<Dunia> dengar = w => { foreach (var b in w.Bendas.OfType<Balon>()) ucapan.Add(IsiBalon(b)); };
        for (int benih = 1; benih <= 3; benih++) {
            var w = Buat(benih); w.Tenang = benih == 1; w.BolehCuri = benih == 2; w.Menganggur = 1; w.PilihRumah(true); if (benih > 1) foreach (var r in w.Rumahs) r.Baca(new string('1', r.Jumlah)); var suruh = new[] { "high five", "hug", "ball", "ladder", "house", "steal cursor", "steal cursor", "return", "stop", "blah", "what is this?", "Saga", "sword", "bow", "bomb", "hammer" }; int ke = 0;
            for (int i = 0; i < 60 * 260; i++) {
                double t = i / 60.0; Gerak(w, t, 1 / 60.0); if (i % 4 == 0) w.PasangPlat(Plats(t)); w.Langkah(1 / 60.0); if (i % 15 == 0) dengar(w); if (i < 600) continue; var o = w.Tokohs[i / 97 % 5];
                if (i % 420 == 0) w.Laksanakan(o, suruh[ke++ % suruh.Length]); if (i % 420 == 100) o.SebutKabar(); if (i % 420 == 180) o.SebutJam(); if (i % 420 == 260) o.Rawat(ke % 4); if (i % 1500 == 700) o.Suruh(o.JahilTab()); if (i % 1500 == 1100) o.Pesan("folder"); if (i % 2400 == 1300) o.Pegang(); if (i % 2400 == 1420) o.Lepas(); if (i % 5000 == 4000) w.AturMalam(!w.Malam); if (i == 9000) w.Tambah(new Ciri("Mata", "#123456", 1, 0), 400);
            }
        }
        { var m = Buat(12); m.Tenang = true; m.Menganggur = 1; m.PasangPlat(new List<Plat>()); m.PilihRumah(true); foreach (var r in m.Rumahs) r.Baca(new string('1', r.Jumlah)); var B = new Barisan(m); B.Susun(Enumerable.Range(0, 3).Select(i => Guid.NewGuid()).ToArray()); var o = m.Tokohs[1]; for (int i = 0; i < 60 * 200; i++) { B.Langkah(1 / 60.0); if (i % 15 == 0) foreach (var d in B.Semua) dengar(d); if (i == 600) o.PergiKe(2); if (i == 6000) o.PergiKe(0); if (i == 900) m.Tokohs[2].PergiKe(1); if (i == 7000) m.Tokohs[2].Rawat(0); } }
        cek(ucapan.Count > 60, ucapan.Count + " ucapan berbeda"); File.WriteAllLines(Path.Combine(folder, "ucapan.txt"), ucapan.OrderBy(s => s)); cek(Kata.Kurang.Count == 0, "belum diterjemahkan: " + string.Join(" | ", Kata.Kurang.Take(12)));
        // jendela
        new Application(); var dw = Buat(5); var panel = new Panel_(dw, () => { }); panel.Gambarkan(dw); PeriksaJendela(panel, cek, "bikin tokoh"); Foto(panel, 440, 640, Path.Combine(folder, "panel.png"));
        foreach (bool claude in new[] { false, true }) { Milik.Claude = claude; var d = Path.Combine(folder, "k" + claude); Directory.CreateDirectory(d); foreach (var f in Directory.GetFiles(d)) File.Delete(f); var k = new Kertas(Ciri.Geng(), d); foreach (Alat a in Enum.GetValues(typeof(Alat))) k.Pilih(a); PeriksaJendela(k, cek, "kertas"); if (!claude) Foto(k, 1180, 760, Path.Combine(folder, "kertas.png")); k.Close(); } PeriksaJendela(new Obrolan(s => null), cek, "ngobrol");
        cek(Kata.Kurang.Count == 0, "tulisan jendela lengkap: " + string.Join(" | ", Kata.Kurang.Take(12))); Kata.Inggris = false; return salah;
    }
    static void PeriksaJendela(Window j, Action<bool, string> cek, string nama) {
        var tulisan = new List<string> { j.Title }; foreach (var e in Cari<FrameworkElement>(j)) { var t = e as TextBlock; if (t != null) tulisan.Add(t.Text); var c = e as ContentControl; if (c != null) tulisan.Add(c.Content as string); tulisan.Add(e.ToolTip as string); tulisan.Add(System.Windows.Automation.AutomationProperties.GetName(e)); }
        tulisan.RemoveAll(string.IsNullOrEmpty); var sisa = tulisan.Where(Kata.Tertinggal).Distinct().ToList(); cek(tulisan.Count > 3 && sisa.Count == 0, "jendela " + nama + ", " + tulisan.Count + " tulisan" + (sisa.Count > 0 ? ", tertinggal: " + string.Join(" | ", sisa) : ""));
    }
    static void Foto(Window j, int l, int t, string f) { var isi = (FrameworkElement)j.Content; j.Content = null; var b = new Border { Background = j.Background, Child = isi, Width = l, Height = t }; TextBlock.SetForeground(b, j.Foreground); TextBlock.SetFontFamily(b, j.FontFamily); TextBlock.SetFontSize(b, j.FontSize); b.Measure(new Size(l, t)); b.Arrange(new Rect(0, 0, l, t)); b.UpdateLayout(); Simpan(f, b, l, t); }
}
