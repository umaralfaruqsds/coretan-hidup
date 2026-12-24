// Kertas Coretan: aplikasi gambar tempat geng Coretan Hidup tinggal. Garis bisa diinjak, tulisan dibaca, gambar bisa jadi senjata.
// Kursor hanya bisa "dicuri" di dalam jendela ini: di luar jendela, dan begitu program ditutup, kursor selalu normal.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using WF = System.Windows.Forms;

public enum Alat { Tangan, Pensil, Kuas, Hapus, Isi, Garis, Kotak, Lingkaran, Teks, Senjata }

public class Lapis : FrameworkElement {
    public Action<DrawingContext> Lukis; protected override void OnRender(DrawingContext d) { if (Lukis != null) Lukis(d); }
}

public class Kertas : Window {
    static readonly string Folder = AppDomain.CurrentDomain.BaseDirectory;
    public readonly Dunia W; public readonly Tinta T = new Tinta(); public readonly Lapis Lapisan = new Lapis { Width = Tinta.L, Height = Tinta.T, ClipToBounds = true, Focusable = true }; readonly Canvas atas = new Canvas { Width = Tinta.L, Height = Tinta.T };
    public Alat Kini = Alat.Pensil; public string Warna = "#20242b"; public int Ukuran = 1; readonly List<Action> segarkan = new List<Action>(); readonly TextBlock petunjuk = new TextBlock(); TextBox kotakTeks; Panel_ panel; readonly string simpanan;
    bool ditekan; Point awal, akhir; Tokoh calon, dipegang; Barang seret; double hitungPlat; public readonly Otak Pikiran = new Otak(true); public readonly Otak Naluri; public bool AI, Mandiri; double jedaMandiri = 10, terakhirMandiri = -1e9; bool buangNaluri; int gagalMandiri; readonly Queue<double> jatah = new Queue<double>(); public const int JatahJam = 40; Obrolan obrolan; readonly Queue<Action> coretan = new Queue<Action>(); double jatahGambar, lajuGambar; readonly string berkasTokoh;
    static readonly Brush tinta = Benda.Warna("#20242b"), meja = Benda.Warna("#f0dfb8"), krem = Benda.Warna("#fbf6ea"), kuning = Benda.Warna("#f7cf2e"), putih = Benda.Warna("#ffffff"); static readonly double[] jaris = { 1.6, 3.2, 6.5, 13 };
    static readonly string[] nama = { "Tangan", "Pensil", "Kuas", "Penghapus", "Isi warna", "Garis", "Kotak", "Lingkaran", "Teks", "Senjata" };
    static readonly string[] arahan = {
        "Klik tokoh untuk tos. Seret untuk mengangkat dan melemparnya. Klik kanan untuk pilihan lain.", "Gambar apa saja. Garis yang datar bisa mereka injak dan panjat.", "Goresan tebal. Coba gambar bukit atau panggung.", "Hapus garis yang mereka injak, lalu lihat mereka jatuh.", "Klik di dalam bentuk yang garisnya tertutup.",
        "Tarik garis lurus. Cocok untuk membuat lantai atau jembatan.", "Tarik untuk membuat kotak.", "Tarik untuk membuat lingkaran.", "Klik kertas, ketik, lalu tekan Enter. Coba: tos, bom, curi kursor." + (Milik.Claude ? " Atau ajak bicara Claude: Claude, gambarkan rumah." : ""), "Gambar senjata dulu, lalu kotaki dengan alat ini. Senjatanya jatuh dan mereka ambil. Gagangnya di bawah atau di kiri." };

    public Kertas(Ciri[] isi, string folder) {
        simpanan = Path.Combine(folder, "kertas-terakhir.dat"); berkasTokoh = Path.Combine(folder, "tokoh.txt"); W = new Dunia(Tinta.L, Tinta.T, Tinta.Dasar) { KursorAda = false, BolehCuri = !File.Exists(Path.Combine(folder, "tanpa-jahil.txt")) }; W.Isi(isi); W.PasangPlat(new List<Plat>()); AI = !File.Exists(Path.Combine(folder, "tanpa-ai.txt")); Mandiri = !File.Exists(Path.Combine(folder, "tanpa-gerak-sendiri.txt")); Naluri = new Otak(Pikiran); W.TanyaAI = s => !Dunia.PerintahPendek(s) && Tanya(s) == null;
        Title = Kata.T("Kertas Coretan"); Background = meja; Foreground = tinta; FontFamily = new FontFamily("Segoe UI"); FontSize = 14; Width = Math.Min(1330, SystemParameters.WorkArea.Width - 40); Height = Math.Min(860, SystemParameters.WorkArea.Height - 30); MinWidth = 900; MinHeight = 690; WindowStartupLocation = WindowStartupLocation.CenterScreen;
        try { if (File.Exists(simpanan)) T.Buka(File.ReadAllBytes(simpanan)); } catch (IOException) { } catch (UnauthorizedAccessException) { }
        var akar = new DockPanel { Margin = new Thickness(12) }; Content = akar; TextOptions.SetTextFormattingMode(akar, TextFormattingMode.Display);
        var bar = new DockPanel { Margin = new Thickness(0, 0, 0, 10), LastChildFill = false }; DockPanel.SetDock(bar, Dock.Top); akar.Children.Add(bar);
        Action<string, string, Action, Dock, Brush> tombol = (s, tip, f, sisi, latar) => { var b = Tombol(Kata.T(s), Kata.T(tip), f, latar); DockPanel.SetDock(b, sisi); b.Margin = sisi == Dock.Left ? new Thickness(0, 0, 8, 0) : new Thickness(8, 0, 0, 0); bar.Children.Add(b); };
        tombol("Urungkan", "Ctrl+Z", () => { BatalGambar(); T.Mundur(); }, Dock.Left, putih); tombol("Ulangi", "Ctrl+Y", () => { T.Maju(); }, Dock.Left, putih); tombol("Kertas baru", "Bisa diurungkan", Baru, Dock.Left, putih); tombol("Buka", "Ctrl+O", Buka, Dock.Left, putih); tombol("Simpan", "Ctrl+S: hanya gambarmu", () => Simpan(false), Dock.Left, putih); tombol("Foto bareng", "Gambarmu beserta para tokoh", () => Simpan(true), Dock.Left, putih);
        tombol("Bikin tokoh", "Tambah teman baru", BukaPanel, Dock.Right, kuning);
        var jahil = new CheckBox { Content = Kata.T("Curi kursor"), IsChecked = W.BolehCuri, VerticalContentAlignment = VerticalAlignment.Center, Margin = new Thickness(2, 8, 0, 0), FontWeight = FontWeights.SemiBold, ToolTip = Kata.T("Kursor hanya hilang di jendela ini, 30 detik. Esc mengembalikannya.") };
        jahil.Click += delegate { W.BolehCuri = jahil.IsChecked == true; if (!W.BolehCuri) W.Kembalikan("Yah... oke, ini kursormu."); try { var f = Path.Combine(folder, "tanpa-jahil.txt"); if (W.BolehCuri) File.Delete(f); else File.WriteAllText(f, "Selama berkas ini ada, tokoh tidak mencuri kursor."); } catch (IOException) { } catch (UnauthorizedAccessException) { } };

        var kiri = new StackPanel { Width = 134, Margin = new Thickness(0, 0, 12, 0) }; DockPanel.SetDock(kiri, Dock.Left); akar.Children.Add(kiri);
        for (int i = 0; i < nama.Length; i++) { var a = (Alat)i; var isiTombol = new StackPanel { Orientation = Orientation.Horizontal, Width = 112 }; var ik = new Lapis { Width = 26, Height = 26, Margin = new Thickness(0, 0, 8, 0) }; isiTombol.Children.Add(ik); isiTombol.Children.Add(new TextBlock { Text = Kata.T(nama[i]), VerticalAlignment = VerticalAlignment.Center, FontWeight = FontWeights.SemiBold }); var b = Tombol(isiTombol, null, () => Pilih(a), putih); System.Windows.Automation.AutomationProperties.SetName(b, Kata.T(nama[i])); b.Margin = new Thickness(0, 0, 0, 5); b.Padding = new Thickness(8, 3, 6, 3); ik.Lukis = d => Ikon(d, a); kiri.Children.Add(b); segarkan.Add(() => { b.Background = Kini == a ? kuning : putih; b.BorderThickness = new Thickness(Kini == a ? 3 : 1.5); b.Padding = Kini == a ? new Thickness(6.5, 1.5, 4.5, 1.5) : new Thickness(8, 3, 6, 3); }); }
        var tebal = new UniformGrid { Columns = 4, Margin = new Thickness(0, 6, 0, 0) }; kiri.Children.Add(new TextBlock { Text = Kata.T("Tebal"), FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 6, 0, 0) }); kiri.Children.Add(tebal);
        for (int i = 0; i < 4; i++) { int k = i; var titik = new Lapis { Width = 22, Height = 22 }; titik.Lukis = d => d.DrawEllipse(tinta, null, new Point(11, 11), 2 + k * 2.6, 2 + k * 2.6); var b = Tombol(titik, null, () => { Ukuran = k; Segar(); }, putih); System.Windows.Automation.AutomationProperties.SetName(b, Kata.T("Tebal " + (k + 1))); b.Padding = new Thickness(0, 4, 0, 4); b.Margin = new Thickness(0, 0, 4, 0); tebal.Children.Add(b); segarkan.Add(() => { b.Background = Ukuran == k ? kuning : putih; }); }

        var ai = new CheckBox { Content = "Claude AI", IsChecked = AI, VerticalContentAlignment = VerticalAlignment.Center, Margin = new Thickness(2, 12, 0, 0), FontWeight = FontWeights.SemiBold, ToolTip = Kata.T("Tokoh Claude menjawab dengan AI sungguhan. Tulisan dan foto kertasmu dikirim ke Claude lewat internet.") }; kiri.Children.Add(ai);
        var sendiri = new CheckBox { Content = Kata.T("Gerak sendiri"), IsChecked = Mandiri, VerticalContentAlignment = VerticalAlignment.Center, Margin = new Thickness(2, 8, 0, 0), FontWeight = FontWeights.SemiBold, ToolTip = Kata.T("Claude memutuskan sendiri mau berbuat apa, kira-kira sekali semenit. Setiap kali, foto kertasmu dikirim ke Claude dan jatah akunnya terpakai sedikit.") }; kiri.Children.Add(sendiri); kiri.Children.Add(jahil); if (!Milik.Claude) { AI = Mandiri = false; ai.IsChecked = sendiri.IsChecked = false; ai.Visibility = sendiri.Visibility = Visibility.Collapsed; }
        sendiri.Click += delegate { Mandiri = sendiri.IsChecked == true; gagalMandiri = 0; jedaMandiri = 2; if (!Mandiri) { buangNaluri = true; Naluri.Batal(); } Kabar(Mandiri ? "Claude bergerak menurut pikirannya sendiri. Foto kertas dikirim kira-kira sekali semenit." : "Claude hanya berpikir kalau kamu menulis kepadanya."); try { var f = Path.Combine(folder, "tanpa-gerak-sendiri.txt"); if (Mandiri) File.Delete(f); else File.WriteAllText(f, "Selama berkas ini ada, tokoh Claude tidak memutuskan gerakannya sendiri."); } catch (IOException) { } catch (UnauthorizedAccessException) { } };
        ai.Click += delegate { AI = ai.IsChecked == true; Kabar(AI ? "Claude AI menyala. Tulisanmu dan foto kertas ini dikirim ke Claude lewat internet." : "Claude AI mati. Tidak ada yang dikirim ke internet."); if (!AI) { Pikiran.Batal(); buangNaluri = true; Naluri.Batal(); BatalGambar(); } try { var f = Path.Combine(folder, "tanpa-ai.txt"); if (AI) File.Delete(f); else File.WriteAllText(f, "Selama berkas ini ada, tokoh Claude tidak memakai AI."); } catch (IOException) { } catch (UnauthorizedAccessException) { } };

        var bawah = new StackPanel { Margin = new Thickness(0, 10, 0, 0) }; DockPanel.SetDock(bawah, Dock.Bottom); akar.Children.Add(bawah);
        var palet = new WrapPanel(); bawah.Children.Add(palet); foreach (var x in new[] { "#20242b" }.Concat(Ciri.Warnas.Where(c => c != "#2a2f38")).Concat(new[] { "#a8d8f0", "#bfe3a0", "#f3c9a5" })) { var hex = x; var b = Tombol("", null, () => { Warna = hex; Segar(); }, Benda.Warna(hex)); System.Windows.Automation.AutomationProperties.SetName(b, Kata.T("Warna " + hex)); b.Width = b.Height = 34; b.Margin = new Thickness(0, 0, 6, 0); palet.Children.Add(b); segarkan.Add(() => { b.BorderThickness = new Thickness(Warna == hex ? 4 : 1.5); b.BorderBrush = Warna == hex && hex == "#20242b" ? kuning : tinta; }); }
        var lain = Tombol(Kata.T("Warna lain"), null, () => { using (var p = new WF.ColorDialog { FullOpen = true }) if (p.ShowDialog() == WF.DialogResult.OK) { Warna = string.Format("#{0:x2}{1:x2}{2:x2}", p.Color.R, p.Color.G, p.Color.B); Segar(); } }, putih); palet.Children.Add(lain); segarkan.Add(() => { lain.Background = palet.Children.OfType<Button>().Any(b => b != lain && System.Windows.Automation.AutomationProperties.GetName(b) == Kata.T("Warna " + Warna)) ? putih : Benda.Warna(Warna); });
        petunjuk.Margin = new Thickness(0, 8, 0, 0); petunjuk.TextWrapping = TextWrapping.Wrap; petunjuk.MinHeight = 20; bawah.Children.Add(petunjuk);

        var lembar = new Grid { Width = Tinta.L, Height = Tinta.T, Background = Benda.Warna("#fffdf6"), ClipToBounds = true }; lembar.Children.Add(new Image { Source = T.Gambar, Width = Tinta.L, Height = Tinta.T }); lembar.Children.Add(Lapisan); lembar.Children.Add(atas);
        akar.Children.Add(new Viewbox { Stretch = Stretch.Uniform, VerticalAlignment = VerticalAlignment.Top, HorizontalAlignment = HorizontalAlignment.Left, Child = new Border { BorderBrush = tinta, BorderThickness = new Thickness(3), Child = lembar } });
        Lapisan.Lukis = Lukis;
        Lapisan.MouseLeftButtonDown += (o, e) => { Lapisan.CaptureMouse(); Tekan(e.GetPosition(Lapisan)); if (kotakTeks == null) Lapisan.Focus(); e.Handled = true; }; Lapisan.MouseMove += (o, e) => { if (ditekan) Geser(e.GetPosition(Lapisan)); }; Lapisan.MouseLeftButtonUp += (o, e) => { Lapisan.ReleaseMouseCapture(); }; Lapisan.LostMouseCapture += (o, e) => { if (ditekan) Lepas(Mouse.GetPosition(Lapisan)); };
        Lapisan.MouseRightButtonUp += (o, e) => { var t = Kena(e.GetPosition(Lapisan)); if (t != null) Menu(t); };
        PreviewKeyDown += Tombolan; Closing += delegate { Pikiran.Batal(); Naluri.Batal(); if (obrolan != null) obrolan.Close(); while (coretan.Count > 0) coretan.Dequeue()(); SimpanAkhir(); if (panel != null) panel.Close(); }; Pilih(Alat.Pensil);
    }
    static Button Tombol(object isi, string tip, Action klik, Brush latar) { var b = new Button { Content = isi, ToolTip = tip, Template = Panel_.Bentuk(8), Background = latar, BorderBrush = tinta, Foreground = tinta, BorderThickness = new Thickness(1.5), Padding = new Thickness(12, 6, 12, 6), Cursor = Cursors.Hand, FontWeight = FontWeights.SemiBold }; b.Click += delegate { klik(); }; return b; }
    void Segar() { foreach (var f in segarkan) f(); }
    public void Pilih(Alat a) { SelesaiTeks(true); Kini = a; petunjuk.Text = Kata.T(arahan[(int)a]); Lapisan.Cursor = a == Alat.Tangan ? Cursors.Hand : a == Alat.Teks ? Cursors.IBeam : a == Alat.Pensil || a == Alat.Kuas ? Cursors.Pen : Cursors.Cross; Segar(); }
    void Kabar(string s) { petunjuk.Text = Kata.T(s); }
    public string Petunjuk { get { return petunjuk.Text; } }

    // ---------- tetikus ----------
    double Jari { get { return Kini == Alat.Hapus ? jaris[Ukuran] * 2.6 : Kini == Alat.Kuas ? jaris[Ukuran] * 2 + 2 : jaris[Ukuran]; } }
    Color Cat { get { return (Color)ColorConverter.ConvertFromString(Warna); } }
    public Tokoh Kena(Point p) { return W.Tokohs.LastOrDefault(t => Pas(t, p)); }
    static bool Pas(Tokoh t, Point p) { return t.Muncul >= 1 && !t.Dihapus && Math.Abs(t.X - p.X) < 24 && p.Y > t.Y - 84 && p.Y < t.Y + 8; }
    public void Tekan(Point p) {
        SelesaiTeks(true); ditekan = true; awal = akhir = p; W.Kursor = p; calon = Kena(p); if (W.Pencuri != null && (calon == W.Pencuri || Pas(W.Pencuri, p))) { W.Kembalikan("Aduh, ketahuan! Ini kursormu."); calon = null; ditekan = false; return; }
        switch (Kini) {
            case Alat.Tangan: if (calon == null) { seret = W.Bendas.OfType<Barang>().LastOrDefault(b => b.Pemegang == null && Rect.Inflate(b.Kotak(), 8, 8).Contains(p)); if (seret != null) seret.Diseret = true; else if (W.Bola != null && Rect.Inflate(W.Bola.Kotak(), 6, 6).Contains(p)) W.Bola.Tendang(W.Acak(-420, 420), -650); } break;
            case Alat.Pensil: case Alat.Kuas: T.Ingat(); T.Gores(p, p, Jari, Cat); break; case Alat.Hapus: T.Ingat(); T.Gores(p, p, Jari, null); break;
            case Alat.Isi: T.Ingat(); T.Isi((int)p.X, (int)p.Y, Cat); ditekan = false; break; case Alat.Teks: ditekan = false; MulaiTeks(p); break;
        }
    }
    public void Geser(Point p) {
        if (!ditekan) return; if (Kini == Alat.Pensil || Kini == Alat.Kuas) T.Gores(akhir, p, Jari, Cat); else if (Kini == Alat.Hapus) T.Gores(akhir, p, Jari, null);
        else if (Kini == Alat.Tangan) { if (calon != null && dipegang == null && (p - awal).Length > 7) { calon.Pegang(); dipegang = calon; } if (seret != null) { seret.X = p.X; seret.Y = p.Y + seret.T / 2; } } akhir = p;
    }
    public void Lepas(Point p) {
        if (!ditekan) return; ditekan = false; int jenis = Kini == Alat.Garis ? 0 : Kini == Alat.Kotak ? 1 : Kini == Alat.Lingkaran ? 2 : -1;
        if (jenis >= 0 && (akhir - awal).Length > 3) { T.Ingat(); T.Lukis(Tinta.Bentuk(jenis, awal, akhir), Jari, Cat); } else if (Kini == Alat.Senjata) JadiSenjata(new Rect(awal, akhir));
        else if (Kini == Alat.Tangan) { if (dipegang != null) dipegang.Lepas(); else if (calon != null) { if (!calon.Suruh(calon.TosPengguna())) Kabar(calon.Nama + " sedang sibuk. Coba lagi sebentar."); } if (seret != null) seret.Diseret = false; } calon = dipegang = null; seret = null;
    }
    public Barang JadiSenjata(Rect k) {
        T.Ingat(); Rect isi; var g = T.Potong(k, out isi); if (g == null) { T.Lupakan(); Kabar("Di dalam kotak itu belum ada gambarnya. Gambar senjata dulu, baru dikotaki."); return null; }
        var ada = W.Bendas.OfType<Barang>().Where(b => !b.Mati).ToList(); if (ada.Count >= 8) (ada.FirstOrDefault(b => b.Pemegang == null) ?? ada[0]).Mati = true; var baru = new Barang(g, isi.Width, isi.Height, isi.X + isi.Width / 2, isi.Bottom); W.Bendas.Add(baru); Kabar("Senjatamu jatuh. Tunggu ada yang mengambil, atau seret ke dekat mereka dengan Tangan."); return baru;
    }
    void Menu(Tokoh t) {
        var m = new ContextMenu(); Action<string, Func<System.Collections.IEnumerator>> suruh = (s, f) => { var a = new MenuItem { Header = Kata.T(s) }; a.Click += delegate { if (!t.Suruh(f())) Kabar(t.Nama + " sedang sibuk. Coba lagi sebentar."); }; m.Items.Add(a); };
        Action<string, Func<Tokoh, System.Collections.IEnumerator>> lawan = (s, f) => suruh(s, () => { var b = t.Terdekat(); if (b != null) return f(b); t.Ucap("Aku butuh teman di dekatku."); return t.Lambai(); });
        if (Milik.Claude && t.Nama == Milik.Oren) { var o = new MenuItem { Header = Kata.T("Ngobrol...") }; o.Click += delegate { BukaObrolan(); }; m.Items.Add(o); }
        suruh("Tos", () => t.TosPengguna()); lawan("Duel pedang", b => t.Tarung(b, 1)); lawan("Duel palu", b => t.Tarung(b, 2)); lawan("Panah", b => t.Memanah(b)); lawan("Bom cat", b => t.LemparBom(b)); m.Items.Add(new Separator()); var h = new MenuItem { Header = Kata.T("Hapus " + t.Nama) }; h.Click += delegate { t.Dihapus = true; SimpanTokoh(); }; m.Items.Add(h); m.PlacementTarget = Lapisan; m.IsOpen = true;
    }

    // ---------- Claude AI ----------
    public void BukaObrolan() { if (obrolan == null) { obrolan = new Obrolan(Tanya) { Owner = this, WindowStartupLocation = WindowStartupLocation.CenterOwner }; obrolan.Closed += delegate { obrolan = null; }; obrolan.Show(); } obrolan.Activate(); }
    /// Null kalau pertanyaannya terkirim, selain itu alasan mengapa tidak.
    public string Tanya(string teks) {
        if (!AI) return Kata.T("Claude AI sedang dimatikan."); var c = W.Claude; if (c == null) return Kata.T("Claude sedang tidak ada. Panggil lewat Bikin tokoh, lalu Geng lima warna."); if (Pikiran.Sibuk || coretan.Count > 0) { Kabar("Claude masih sibuk. Tunggu sebentar, ya."); return Kata.T("Claude masih sibuk. Tunggu sebentar, ya."); }
        if (Naluri.Sibuk) { buangNaluri = true; Naluri.Batal(); } // tulisan pengguna selalu didahulukan
        if (!Pikiran.Tanya(teks, W.Keadaan(), FotoKecil())) return Kata.T("Claude masih sibuk. Tunggu sebentar, ya."); c.Pikir(); Kabar("Claude sedang berpikir..."); return null;
    }
    byte[] FotoKecil() { var kecil = new TransformedBitmap(Potret(true), new ScaleTransform(.6, .6)); var e = new PngBitmapEncoder(); e.Frames.Add(BitmapFrame.Create(kecil)); using (var m = new MemoryStream()) { e.Save(m); return m.ToArray(); } }
    /// Waktu luang: Claude melihat sekitarnya dan menyusun langkahnya sendiri. Berhenti kalau pengguna pergi, dan dibatasi per jam.
    void UrusMandiri(double dt) {
        W.Mandiri = AI && Mandiri; var j = Naluri.Ambil(); var c = W.Claude;
        if (j != null) {
            if (buangNaluri) { buangNaluri = false; jedaMandiri = Math.Max(jedaMandiri, 15); } else if (j.Galat != null) { gagalMandiri++; jedaMandiri = 60; if (gagalMandiri == 3) petunjuk.Text = Kata.T(Otak.Sebab(j.Galat)) + " " + Kata.T("Claude bermain biasa dulu."); }
            else if (c != null && W.Mandiri && !Pikiran.Sibuk) { gagalMandiri = 0; jedaMandiri = 50; Pikiran.Ingat("Claude (waktu luang, berpikir): " + j.Ucapan + " Lalu: " + string.Join(", ", j.Langkah.Select(l => l.Apa + (l.Kata.Length > 0 ? " \"" + l.Kata + "\"" : "")))); c.Renungkan(j.Ucapan); c.Rencanakan(j.Langkah); }
        }
        if (!W.Mandiri || c == null || gagalMandiri >= 3) return; jedaMandiri -= dt; if (W.AlamiPenting > terakhirMandiri && W.Waktu - terakhirMandiri > 20) jedaMandiri = Math.Min(jedaMandiri, 3); // pengguna baru menyentuhnya
        while (jatah.Count > 0 && W.Waktu - jatah.Peek() > 3600) jatah.Dequeue();
        if (jedaMandiri > 0 || jatah.Count >= JatahJam || W.Menganggur > 90 || Naluri.Sibuk || Pikiran.Sibuk || coretan.Count > 0 || c.AdaRencana || !c.Bebas || W.Pencuri != null || ditekan || kotakTeks != null || (W.Bacaan != null && !W.Bacaan.Selesai)) return;
        buangNaluri = false; if (Naluri.Tanya("", W.Keadaan(), FotoKecil())) { jatah.Enqueue(W.Waktu); terakhirMandiri = W.Waktu; jedaMandiri = 50; }
    }
    void TerimaJawaban() {
        var j = Pikiran.Ambil(); if (j == null) return; if (j.Galat != null) { var s = AI ? Otak.Sebab(j.Galat) : "Claude AI dimatikan."; if (W.Claude != null) { W.Claude.SelesaiPikir(); if (AI) W.Claude.Katakan("Aduh, aku belum bisa menjawab."); } Kabar(s); if (obrolan != null) obrolan.Terima(Kata.T(s)); return; }
        W.Jawab(j); Kabar("Claude: " + j.Ucapan); if (obrolan != null) obrolan.Terima("Claude: " + j.Ucapan); if (j.Gambar.Count > 0) MulaiGambar(j.Gambar);
    }
    public bool SedangGambar { get { return coretan.Count > 0; } }
    /// Coretan Claude dipecah jadi potongan pendek supaya pensilnya terlihat bergerak. Satu Urungkan menghapus semuanya.
    public void MulaiGambar(List<Coret> g) {
        BatalGambar(); T.Ingat(); double total = 0; foreach (var c in g) {
            var warna = (Color)ColorConverter.ConvertFromString(c.Warna); double r = c.Tebal / 2 + .4; var x = c.Titik; if (c.Bentuk == "isi") { var p = new Point(x[0], x[1]); coretan.Enqueue(() => { W.UjungGambar = p; T.Isi((int)p.X, (int)p.Y, warna, .4); }); continue; }
            var t = c.Bentuk == "lingkaran" ? Tinta.Bentuk(2, new Point(x[0] - x[2], x[1] - x[3]), new Point(x[0] + x[2], x[1] + x[3])) : Enumerable.Range(0, x.Length / 2).Select(i => new Point(x[2 * i], x[2 * i + 1])).ToArray();
            for (int i = 1; i < t.Length; i++) { double n = (t[i] - t[i - 1]).Length; total += n; int k = Math.Max(1, (int)Math.Ceiling(n / 14)); for (int q = 0; q < k; q++) { Point a = t[i - 1] + (t[i] - t[i - 1]) * ((double)q / k), b = t[i - 1] + (t[i] - t[i - 1]) * ((q + 1.0) / k); coretan.Enqueue(() => { W.UjungGambar = b; T.Gores(a, b, r, warna); }); } }
        }
        lajuGambar = Math.Max(45, coretan.Count / 14.0); jatahGambar = 0; if (coretan.Count == 0) return; W.UjungGambar = new Point(640, 300); if (W.Claude != null) W.Claude.Suruh(W.Claude.IkutGambar());
    }
    void BatalGambar() { coretan.Clear(); W.UjungGambar = null; }

    // ---------- tulisan ----------
    static double Besar(int u) { return new[] { 24.0, 32, 44, 60 }[u]; }
#pragma warning disable 618
    FormattedText Huruf(string s, double x) { return new FormattedText(s, System.Globalization.CultureInfo.InvariantCulture, FlowDirection.LeftToRight, new Typeface(new FontFamily("Segoe Print"), FontStyles.Normal, FontWeights.Bold, FontStretches.Normal), Besar(Ukuran), Benda.Warna(Warna)) { MaxTextWidth = Tinta.L - 24 - x }; }
#pragma warning restore 618
    void MulaiTeks(Point p) {
        double x = Math.Max(12, Math.Min(Tinta.L - 420, p.X)), y = Math.Max(10, Math.Min(Tinta.T - Besar(Ukuran) * 2.4, p.Y - Besar(Ukuran))); kotakTeks = new TextBox { MaxLength = 60, FontFamily = new FontFamily("Segoe Print"), FontWeight = FontWeights.Bold, FontSize = Besar(Ukuran), Foreground = Benda.Warna(Warna), Background = Benda.Warna("#fffdf6"), BorderBrush = tinta, BorderThickness = new Thickness(2), MinWidth = 220, MaxWidth = Tinta.L - 12 - x, Padding = new Thickness(6, 0, 6, 0) };
        System.Windows.Automation.AutomationProperties.SetName(kotakTeks, Kata.T("Tulisan")); Canvas.SetLeft(kotakTeks, x); Canvas.SetTop(kotakTeks, y); atas.Children.Add(kotakTeks); var ini = kotakTeks; ini.KeyDown += (o, e) => { if (e.Key == Key.Enter) { SelesaiTeks(true); e.Handled = true; } }; Dispatcher.BeginInvoke(new Action(() => ini.Focus()), System.Windows.Threading.DispatcherPriority.Input);
    }
    void SelesaiTeks(bool pakai) { if (kotakTeks == null) return; var k = kotakTeks; kotakTeks = null; atas.Children.Remove(k); if (pakai && k.Text.Trim().Length > 0) Tulis(k.Text, new Point(Canvas.GetLeft(k), Canvas.GetTop(k))); Lapisan.Focus(); }
    public void Tulis(string teks, Point p) {
        teks = string.Join(" ", new string(teks.Select(c => char.IsControl(c) ? ' ' : c).ToArray()).Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries)); if (teks.Length == 0) return; T.Ingat(); var f = Huruf(teks, p.X); var v = new DrawingVisual(); using (var d = v.RenderOpen()) d.DrawText(f, p); T.Tempel(v, false);
        var kotaks = new List<Rect>(); int i = 0; foreach (var k in teks.Split(' ')) { var g = f.BuildHighlightGeometry(p, i, k.Length); kotaks.Add(g == null ? new Rect(p, new Size(20, 20)) : g.Bounds); i += k.Length + 1; } var semua = kotaks[0]; foreach (var r in kotaks) semua.Union(r); W.Tulis(teks, semua, kotaks.ToArray());
    }

    // ---------- papan ketik dan berkas ----------
    void Tombolan(object o, KeyEventArgs e) {
        if (e.Key == Key.Escape) { if (W.Pencuri != null) W.Kembalikan("Iya, iya. Ini kursormu."); else SelesaiTeks(false); e.Handled = true; return; }
        if ((Keyboard.Modifiers & ModifierKeys.Control) == 0 || kotakTeks != null) return; e.Handled = true; if (ditekan) return; if (e.Key == Key.Z) { BatalGambar(); T.Mundur(); } else if (e.Key == Key.Y) T.Maju(); else if (e.Key == Key.S) Simpan(false); else if (e.Key == Key.O) Buka(); else if (e.Key == Key.N) Baru(); else e.Handled = false;
    }
    void Baru() { SelesaiTeks(false); if (T.Kosong) { Kabar("Kertasnya sudah kosong."); return; } BatalGambar(); T.Ingat(); T.Bersih(); Kabar("Kertas baru. Kalau tidak sengaja, tekan Urungkan."); }
    void Buka() {
        var d = new Microsoft.Win32.OpenFileDialog { Filter = Kata.T("Gambar") + "|*.png;*.jpg;*.jpeg;*.bmp", Title = Kata.T("Buka gambar") }; if (d.ShowDialog(this) != true) return;
        try { BukaGambar(d.FileName); Kabar("Terbuka. Garis gelap di gambar itu bisa diinjak."); } catch (Exception x) { if (!(x is IOException || x is NotSupportedException || x is FileFormatException || x is ArgumentException || x is UnauthorizedAccessException || x is System.Runtime.InteropServices.COMException || x is OverflowException)) throw; Kabar("Berkas itu tidak bisa dibuka sebagai gambar."); }
    }
    public void BukaGambar(string f) {
        var g = new BitmapImage(); g.BeginInit(); g.CacheOption = BitmapCacheOption.OnLoad; g.CreateOptions = BitmapCreateOptions.IgnoreColorProfile; g.DecodePixelWidth = Tinta.L; g.UriSource = new Uri(Path.GetFullPath(f)); g.EndInit(); double s = Math.Min(Tinta.L / (double)g.PixelWidth, Tinta.T / (double)g.PixelHeight), l = g.PixelWidth * s, t = g.PixelHeight * s;
        var v = new DrawingVisual(); using (var d = v.RenderOpen()) d.DrawImage(g, new Rect((Tinta.L - l) / 2, (Tinta.T - t) / 2, l, t)); BatalGambar(); T.Ingat(); T.Bersih(); T.Tempel(v, true);
    }
    public BitmapSource Potret(bool tokoh) { var v = new DrawingVisual(); using (var d = v.RenderOpen()) { d.DrawRectangle(Benda.Warna("#fffdf6"), null, new Rect(0, 0, Tinta.L, Tinta.T)); d.DrawImage(T.Gambar, new Rect(0, 0, Tinta.L, Tinta.T)); if (tokoh) Penghuni(d); } var r = new RenderTargetBitmap(Tinta.L, Tinta.T, 96, 96, PixelFormats.Pbgra32); r.Render(v); return r; }
    void Simpan(bool tokoh) {
        SelesaiTeks(true); var foto = Potret(tokoh); var d = new Microsoft.Win32.SaveFileDialog { Filter = Kata.T("Gambar PNG") + "|*.png", FileName = Kata.T(tokoh ? "foto bareng" : "coretanku"), InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.MyPictures), Title = Kata.T(tokoh ? "Simpan foto bareng" : "Simpan gambar") }; if (d.ShowDialog(this) != true) return;
        try { var e = new PngBitmapEncoder(); e.Frames.Add(BitmapFrame.Create(foto)); using (var s = File.Create(d.FileName)) e.Save(s); Kabar("Tersimpan: " + d.FileName); } catch (IOException) { Kabar("Gagal menyimpan di sana. Pilih folder lain."); } catch (UnauthorizedAccessException) { Kabar("Folder itu tidak boleh ditulisi. Pilih folder lain."); }
    }
    public void SimpanAkhir() { SelesaiTeks(true); try { File.WriteAllBytes(simpanan, T.Bungkus()); } catch (IOException) { } catch (UnauthorizedAccessException) { } }
    void SimpanTokoh() { try { File.WriteAllLines(berkasTokoh, W.Tokohs.Where(t => !t.Dihapus).Select(t => t.C.Tulis())); } catch (IOException) { } catch (UnauthorizedAccessException) { } }
    void BukaPanel() { if (panel == null) { panel = new Panel_(W, SimpanTokoh) { Owner = this, WindowStartupLocation = WindowStartupLocation.CenterOwner }; panel.Closed += delegate { panel = null; }; panel.Show(); } panel.Activate(); }

    // ---------- waktu ----------
    public void Detak(double dt) {
        TerimaJawaban(); UrusMandiri(dt); if (coretan.Count > 0) { jatahGambar += lajuGambar * dt; while (jatahGambar >= 1 && coretan.Count > 0) { jatahGambar--; coretan.Dequeue()(); } if (coretan.Count == 0) W.UjungGambar = null; }
        if (panel != null) panel.Perbarui(dt); hitungPlat -= dt; if (T.Berubah && hitungPlat <= 0) { hitungPlat = .15; W.PasangPlat(T.Pijakan()); }
        for (double sisa = dt; sisa > .0005; sisa -= .025) W.Langkah(Math.Min(sisa, .025)); bool hilang = W.Pencuri != null; if (hilang != (Cursor == Cursors.None)) { Cursor = hilang ? Cursors.None : null; ForceCursor = hilang; } Lapisan.InvalidateVisual();
    }
    public void Kursor(Point p, bool ada, double dt) { W.KursorAda = ada && !(ditekan && Kini != Alat.Tangan) && kotakTeks == null; if (!ada && !ditekan) { W.KursorV = new Vector(); return; } W.KursorV = W.KursorV * .6 + (p - W.Kursor) / dt * .4; W.Kursor = p; }
    void Penghuni(DrawingContext d) { foreach (var b in W.Bendas) if (!(b is Balon)) b.Gambar(d); foreach (var t in W.Tokohs) t.Gambar(d); foreach (var b in W.Bendas) if (b is Balon) b.Gambar(d); }
    void Lukis(DrawingContext d) {
        d.DrawRectangle(Brushes.Transparent, null, new Rect(0, 0, Tinta.L, Tinta.T)); var b = W.Bacaan; if (b != null && !b.Selesai && b.Ke >= 0 && b.Ke < b.Kotaks.Length) d.DrawRoundedRectangle(Benda.Warna("#80f7cf2e"), null, Rect.Inflate(b.Kotaks[b.Ke], 4, 0), 8, 8);
        Penghuni(d); if (W.UjungGambar != null) Benda.Pensil(d, W.UjungGambar.Value, 28);
        if (ditekan && (akhir - awal).Length > 1) { int j = Kini == Alat.Garis ? 0 : Kini == Alat.Kotak ? 1 : Kini == Alat.Lingkaran ? 2 : -1; if (j >= 0) Benda.Garis(d, Benda.Pena(Warna, Jari * 2), Tinta.Bentuk(j, awal, akhir)); else if (Kini == Alat.Senjata) d.DrawRectangle(Benda.Warna("#22f7cf2e"), new Pen(tinta, 2) { DashStyle = DashStyles.Dash }, new Rect(awal, akhir)); }
        if (W.Pencuri != null) { var t = Tokoh.Teks(Kata.T("Kursormu dibawa " + W.Pencuri.Nama + ": " + Math.Ceiling(W.SisaCuri) + " detik lagi. Esc untuk memintanya kembali."), 19); double l = t.Width + 36, x = (Tinta.L - l) / 2; d.DrawRoundedRectangle(tinta, null, new Rect(x, 14, l, 42), 10, 10); d.DrawText(t, new Point(x + 18, 21)); }
    }
    static void Ikon(DrawingContext d, Alat a) {
        var g = Benda.Pena("#20242b", 2.4); Func<double, double, Point> p = (x, y) => new Point(x, y); Action<double[]> garis = v => Benda.Garis(d, g, Enumerable.Range(0, v.Length / 2).Select(i => new Point(v[2 * i], v[2 * i + 1])).ToList()); var merah = Benda.Warna("#e23b34"); var biru = Benda.Warna("#2f8fe8"); var hijau = Benda.Warna("#35b44a");
        switch (a) {
            case Alat.Tangan: foreach (var x in new[] { 8.0, 12, 16, 20 }) { d.DrawLine(Benda.Pena("#20242b", 5.4), p(x, x == 8 || x == 20 ? 8 : 5), p(x, 17)); } d.DrawRoundedRectangle(Benda.Warna("#f3c9a5"), g, new Rect(7, 12, 14, 11), 5, 5); foreach (var x in new[] { 8.0, 12, 16, 20 }) d.DrawLine(Benda.Pena("#f3c9a5", 2.6), p(x, x == 8 || x == 20 ? 8 : 5), p(x, 16)); d.DrawLine(Benda.Pena("#20242b", 5.4), p(3.5, 14), p(8, 19)); d.DrawLine(Benda.Pena("#f3c9a5", 2.6), p(3.5, 14), p(9, 19)); break;
            case Alat.Pensil: d.PushTransform(new ScaleTransform(.62, .62)); Benda.Pensil(d, p(8, 38), 40); d.Pop(); break;
            case Alat.Kuas: d.DrawLine(Benda.Pena("#20242b", 6), p(22, 4), p(13, 13)); d.DrawLine(Benda.Pena("#f5b82e", 3), p(22, 4), p(13, 13)); d.DrawEllipse(biru, g, p(8.5, 17.5), 5.5, 5.5); garis(new[] { 3.0, 24, 9, 23 }); break;
            case Alat.Hapus: d.PushTransform(new RotateTransform(-35, 13, 13)); d.DrawRoundedRectangle(Benda.Warna("#f06fae"), g, new Rect(3, 8, 20, 11), 3, 3); d.DrawRectangle(putih, g, new Rect(14, 8, 9, 11)); d.Pop(); break;
            case Alat.Isi: d.PushTransform(new RotateTransform(-25, 13, 12)); d.DrawRectangle(hijau, g, new Rect(6, 7, 12, 12)); garis(new[] { 6.0, 7, 12, 1, 18, 7 }); d.Pop(); d.DrawEllipse(hijau, g, p(22, 20), 2.6, 3.6); break;
            case Alat.Garis: d.DrawLine(Benda.Pena("#20242b", 3.6), p(4, 21), p(22, 5)); break; case Alat.Kotak: d.DrawRectangle(null, g, new Rect(4, 6, 18, 14)); break; case Alat.Lingkaran: d.DrawEllipse(null, g, p(13, 13), 9.5, 8); break;
            case Alat.Teks: d.DrawLine(Benda.Pena("#20242b", 3.6), p(5, 6), p(21, 6)); d.DrawLine(Benda.Pena("#20242b", 3.6), p(13, 6), p(13, 22)); break;
            case Alat.Senjata: d.DrawLine(Benda.Pena("#20242b", 6.5), p(7, 19), p(22, 4)); d.DrawLine(Benda.Pena("#eef1f4", 3), p(9, 17), p(22, 4)); d.DrawLine(Benda.Pena("#20242b", 4), p(5, 12), p(14, 21)); d.DrawLine(Benda.Pena("#e23b34", 3), p(4, 22), p(8, 18)); break;
        }
    }
}

public static class KertasProgram {
    [STAThread] static int Main(string[] arg) {
        if (arg.Length > 1 && arg[0] == "--uji") return UjiKertas.Jalan(arg[1]);
        if (arg.Length > 1 && arg[0] == "--tanya") return UjiKertas.TanyaLayar(arg[1]);
        if (arg.Length > 1 && arg[0] == "--film") return UjiKertas.Film(arg[1]);
        if (arg.Length > 1 && arg[0] == "--mandiri") return UjiKertas.LangsungMandiri(arg[1]);
        if (arg.Length > 2 && arg[0] == "--langsung") return UjiKertas.Langsung(arg[1], arg.Skip(2).ToArray());
        bool baru; var maju = new EventWaitHandle(false, EventResetMode.AutoReset, "Local\\KertasCoretan-maju", out baru); if (!baru) { maju.Set(); return 0; }
        // geng yang sama tidak bisa di dua tempat: yang di layar pindah ke kertas dulu, lalu pulang saat kertas ditutup
        string dasar = AppDomain.CurrentDomain.BaseDirectory; EventWaitHandle layar; bool pulang = EventWaitHandle.TryOpenExisting("Local\\CoretanHidup-tutup", out layar); if (pulang) { layar.Set(); layar.Dispose(); }
        var app = new Application(); var k = new Kertas(Program.Muat(Path.Combine(dasar, "tokoh.txt")), dasar); var jam = Stopwatch.StartNew(); double lalu = 0; bool ngobrol = Milik.Claude && arg.Length > 0 && arg[0] == "--ngobrol"; // langsung buka kotak ngobrol setelah Claude muncul
        EventHandler detak = delegate { // mengikuti layar, kira-kira 60 gambar per detik
            if (jam.Elapsed.TotalSeconds - lalu < .012) return;
            if (maju.WaitOne(0)) { if (k.WindowState == WindowState.Minimized) k.WindowState = WindowState.Normal; k.Activate(); } double kini = jam.Elapsed.TotalSeconds, dt = Math.Max(.001, Math.Min(kini - lalu, .12)); lalu = kini; if (k.WindowState == WindowState.Minimized) return;
            var p = Mouse.GetPosition(k.Lapisan); k.Kursor(p, k.IsActive && k.Lapisan.IsMouseOver, dt); var i = new Win.INPUT { Size = 8 }; if (Win.GetLastInputInfo(ref i)) k.W.Menganggur = unchecked((uint)Environment.TickCount - i.Time) / 1000.0; k.Detak(dt); if (ngobrol && k.W.Claude != null) { ngobrol = false; k.BukaObrolan(); }
        };
        k.W.Tenang = true; CompositionTarget.Rendering += detak; app.Run(k); CompositionTarget.Rendering -= detak; if (pulang) try { Process.Start(Path.Combine(dasar, "CoretanHidup.exe")); } catch (System.ComponentModel.Win32Exception) { } return 0;
    }
}
