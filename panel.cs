// Panel "Bikin tokoh": pilih warna, sifat, dan hiasan, lihat contohnya bergerak, lalu pensil menggambarnya di layar.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using WF = System.Windows.Forms;

public class Contoh : FrameworkElement {
    public Dunia D;
    protected override void OnRender(DrawingContext d) {
        d.PushClip(new RectangleGeometry(new Rect(RenderSize))); d.DrawRectangle(Benda.Warna("#dbe9e4"), null, new Rect(RenderSize)); d.DrawRectangle(Benda.Warna("#20242b"), null, new Rect(0, ActualHeight - 26, ActualWidth, 26));
        if (D != null) { double s = 1.3; d.PushTransform(new MatrixTransform(s, 0, 0, s, ActualWidth / 2 - D.Tokohs[0].X * s, ActualHeight - 26 - D.Lantai * s)); D.Tokohs[0].Gambar(d); d.Pop(); }
        d.Pop();
    }
}

public class Panel_ : Window {
    readonly Dunia w; readonly Action simpan; Ciri c; readonly Contoh contoh = new Contoh { Height = 150 }; readonly TextBox nama = new TextBox(); readonly TextBlock jumlah = new TextBlock(), kabar = new TextBlock();
    readonly List<Action> segarkan = new List<Action>(); readonly StackPanel isi = new StackPanel { Margin = new Thickness(18, 14, 18, 16) }; readonly WrapPanel daftar = new WrapPanel(); string daftarLama = "";
    static readonly Brush tinta = Benda.Warna("#20242b"), kertas = Benda.Warna("#fbf6ea"), redup = Benda.Warna("#5a6069"), kuning = Benda.Warna("#f7cf2e"), putih = Benda.Warna("#ffffff");

    public Panel_(Dunia dunia, Action s) {
        w = dunia; simpan = s; c = Ciri.Acak(w.R); Title = Kata.T("Bikin tokoh - Coretan Hidup"); Width = 440; SizeToContent = SizeToContent.Height; ResizeMode = ResizeMode.CanMinimize; Background = kertas; Foreground = tinta; FontFamily = new FontFamily("Segoe UI"); FontSize = 14; WindowStartupLocation = WindowStartupLocation.CenterScreen; MaxHeight = SystemParameters.WorkArea.Height;
        Content = new ScrollViewer { Content = isi, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        isi.Children.Add(contoh);
        nama.FontSize = 18; nama.Padding = new Thickness(8, 6, 8, 6); nama.MaxLength = 14; nama.BorderBrush = tinta; nama.TextChanged += delegate { c.Nama = Ciri.Rapikan(nama.Text); }; Baris("Nama", nama); segarkan.Add(() => { if (Ciri.Rapikan(nama.Text) != c.Nama) nama.Text = c.Nama; });
        var warna = new WrapPanel(); foreach (var x in Ciri.Warnas) { var hex = x; warna.Children.Add(Tombol("", () => c.Warna == hex, () => c.Warna = hex, Benda.Warna(hex), 30)); }
        warna.Children.Add(Tombol("Lainnya", () => !Ciri.Warnas.Contains(c.Warna), () => { using (var p = new WF.ColorDialog { FullOpen = true }) if (p.ShowDialog() == WF.DialogResult.OK) c.Warna = string.Format("#{0:x2}{1:x2}{2:x2}", p.Color.R, p.Color.G, p.Color.B); }, null, 0)); Baris("Warna", warna);
        Baris("Sifat", Pilihan(Ciri.Sifats, () => c.Sifat, i => c.Sifat = i)); Baris("Hiasan", Pilihan(Ciri.Hiass, () => c.Hias, i => c.Hias = i));
        var dua = new UniformGrid { Columns = 2 }; var kiri = new StackPanel(); var kanan = new StackPanel(); dua.Children.Add(kiri); dua.Children.Add(kanan); isi.Children.Add(dua);
        Baris("Kepala", Pilihan(new[] { "Penuh", "Cincin" }, () => c.Cincin ? 1 : 0, i => c.Cincin = i == 1), kiri); Baris("Mata", Pilihan(new[] { "Ada", "Tidak" }, () => c.Mata ? 0 : 1, i => c.Mata = i == 0), kanan);
        var aksi = new UniformGrid { Columns = 2, Margin = new Thickness(0, 14, 0, 0) }; var gambar = Besar("Gambar!", kuning, () => Tambah(new[] { c.Salin() })); aksi.Children.Add(gambar); aksi.Children.Add(Besar("Acak", putih, () => { c = Ciri.Acak(w.R); Ubah(); })); isi.Children.Add(aksi);
        var lain = new WrapPanel { Margin = new Thickness(0, 8, 0, 0) }; lain.Children.Add(Tombol("+5 acak", null, () => Tambah(Enumerable.Range(0, 5).Select(i => Ciri.Acak(w.R)).ToArray()), null, 0)); lain.Children.Add(Tombol("Geng lima warna", null, () => Tambah(Ciri.Geng().Where(g => !w.Seluruh.Any(t => t.Nama == g.Nama && !t.Dihapus)).ToArray()), null, 0)); lain.Children.Add(Tombol("Sisakan geng lima", null, () => { w.SisakanGeng(); kabar.Text = Kata.T("Tinggal " + Milik.Oren + ", Saga, Daun, Nila, dan Kunyit."); simpan(); }, null, 0)); isi.Children.Add(lain);
        kabar.Foreground = redup; kabar.TextWrapping = TextWrapping.Wrap; kabar.Margin = new Thickness(0, 4, 0, 0); isi.Children.Add(kabar);
        jumlah.FontWeight = FontWeights.SemiBold; jumlah.Margin = new Thickness(0, 10, 0, 6); isi.Children.Add(jumlah); isi.Children.Add(new ScrollViewer { Content = daftar, MaxHeight = 104, VerticalScrollBarVisibility = ScrollBarVisibility.Auto });
        Ubah();
    }
    void Tambah(Ciri[] baru) {
        int n = 0; double x = w.Acak(80, w.L - 80); foreach (var b in baru) if ((w.Baris == null ? w : w.Baris.Kini).Tambah(b, x + n * 60 > w.L - 50 ? w.Acak(60, w.L - 60) : x + n * 60) != null) n++;
        kabar.Text = Kata.T(baru.Length == 0 ? "Kelimanya sudah ada di layar." : n < baru.Length ? "Layar sudah penuh: paling banyak " + Dunia.Paling + " tokoh, supaya komputermu tidak berat. Hapus beberapa dulu." : n == 1 ? baru[0].Nama + " sedang digambar di lantai layarmu." : n + " tokoh sedang digambar.");
        simpan();
    }
    void Ubah() { foreach (var f in segarkan) f(); var d = new Dunia(400, 300, 200); d.PasangPlat(new List<Plat>()); d.Kursor = new Point(260, 120); var t = new Tokoh(d, c, 200, 0) { Muncul = 0.999 }; d.Tokohs.Add(t); contoh.D = d; }
    void Baris(string judul, UIElement apa, Panel ke = null) { ke = ke ?? isi; ke.Children.Add(new TextBlock { Text = Kata.T(judul), FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 9, 0, 4) }); ke.Children.Add(apa); System.Windows.Automation.AutomationProperties.SetName(apa, Kata.T(judul)); }
    UIElement Pilihan(string[] nama, Func<int> kini, Action<int> pilih) { var p = new WrapPanel(); for (int i = 0; i < nama.Length; i++) { int k = i; p.Children.Add(Tombol(nama[i], () => kini() == k, () => pilih(k), null, 0)); } return p; }
    internal static ControlTemplate Bentuk(double sudut) {
        var b = new FrameworkElementFactory(typeof(Border), "b"); b.SetValue(Border.CornerRadiusProperty, new CornerRadius(sudut)); foreach (var p in new[] { new KeyValuePair<DependencyProperty, DependencyProperty>(Border.BackgroundProperty, Control.BackgroundProperty), new KeyValuePair<DependencyProperty, DependencyProperty>(Border.BorderBrushProperty, Control.BorderBrushProperty), new KeyValuePair<DependencyProperty, DependencyProperty>(Border.BorderThicknessProperty, Control.BorderThicknessProperty), new KeyValuePair<DependencyProperty, DependencyProperty>(Border.PaddingProperty, Control.PaddingProperty) }) b.SetValue(p.Key, new TemplateBindingExtension(p.Value));
        var i = new FrameworkElementFactory(typeof(ContentPresenter)); i.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center); i.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center); b.AppendChild(i);
        var t = new ControlTemplate(typeof(Button)) { VisualTree = b }; foreach (var p in new[] { UIElement.IsMouseOverProperty, ButtonBase.IsPressedProperty }) { var g = new Trigger { Property = p, Value = true }; g.Setters.Add(new Setter(UIElement.OpacityProperty, p == ButtonBase.IsPressedProperty ? .6 : .82, "b")); t.Triggers.Add(g); } return t;
    }
    Button Tombol(string teks, Func<bool> dipilih, Action klik, Brush warna, double lebar) {
        var b = new Button { Content = Kata.T(teks), Template = Bentuk(8), Margin = new Thickness(0, 0, 6, 6), Padding = new Thickness(10, 5, 10, 5), Background = warna ?? putih, BorderBrush = tinta, Foreground = tinta, BorderThickness = new Thickness(1.5), Cursor = Cursors.Hand }; if (lebar > 0) { b.Width = b.Height = lebar; b.Padding = new Thickness(0); }
        b.Click += delegate { klik(); if (dipilih != null) Ubah(); };
        if (dipilih != null) segarkan.Add(() => { bool ya = dipilih(); b.BorderThickness = new Thickness(ya ? 3.5 : 1.5); if (warna == null) { b.Background = ya ? tinta : putih; b.Foreground = ya ? kertas : tinta; } else b.BorderBrush = ya ? tinta : Benda.Warna("#a9a79c"); }); return b;
    }
    Button Besar(string teks, Brush warna, Action klik) { var b = Tombol(teks, null, klik, warna, 0); b.FontSize = 17; b.FontWeight = FontWeights.Bold; b.Padding = new Thickness(10, 9, 10, 9); return b; }
    public void Perbarui(double dt) {
        if (!IsVisible || WindowState == WindowState.Minimized) return; contoh.D.Langkah(dt); contoh.InvalidateVisual(); Gambarkan(w);
    }
    public void Gambarkan(Dunia w) {
        var hidup = w.Seluruh.Where(t => !t.Dihapus).ToList(); var tanda = string.Join("|", hidup.Select(t => t.GetHashCode() + t.Nama)); if (tanda == daftarLama) return; daftarLama = tanda;
        jumlah.Text = Kata.T("Di layar: " + hidup.Count + " dari " + Dunia.Paling + (hidup.Count > 0 ? " (klik nama untuk menghapus)" : "")); daftar.Children.Clear();
        foreach (var t in hidup) { var x = t; var b = Tombol("", null, () => { x.Dihapus = true; simpan(); kabar.Text = Kata.T(x.Nama + " dihapus."); }, null, 0); b.Content = t.Nama; b.BorderBrush = Benda.Warna(t.C.Warna); b.BorderThickness = new Thickness(3); b.Padding = new Thickness(8, 3, 8, 3); daftar.Children.Add(b); }
    }
}
