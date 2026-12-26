// Pemasang dan pencopot Coretan Hidup. Hanya untuk pengguna ini: tidak butuh hak administrator, tidak menyentuh folder sistem,
// tidak memakai internet, dan tidak membuat program menyala sendiri saat komputer dihidupkan.
// Berkas yang sama dibangun dua kali: dengan isi (pemasang) dan tanpa isi (Copot.exe).
using System; using System.Collections.Generic; using System.Diagnostics; using System.Globalization; using System.IO; using System.Linq; using System.Reflection; using System.Threading; using System.Windows; using System.Windows.Automation; using System.Windows.Controls; using System.Windows.Input; using System.Windows.Interop; using System.Windows.Media; using System.Windows.Media.Imaging; using Microsoft.Win32;
[assembly: AssemblyTitle("Coretan Hidup Setup")] [assembly: AssemblyProduct("Coretan Hidup")] [assembly: AssemblyVersion(Pasang.Versi + ".0")] [assembly: AssemblyFileVersion(Pasang.Versi + ".0")]

static class Pasang {
    public const string Versi = "1.6.0", Nama = "Coretan Hidup", Kunci = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\CoretanHidup", KunciBahasa = @"Software\CoretanHidup", Acara = "Local\\CoretanHidup-tutup";
    public static readonly string Folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", Nama);
    static readonly string[] program = { "CoretanHidup.exe", "KertasCoretan.exe", "Rumah3D.exe", "DuniaBalok.exe", "Copot.exe" }, bacaan = { "BACA-DULU.txt", "READ-ME-FIRST.txt", "LISENSI-PIHAK-KETIGA.txt" };
    /// Yang dibuat pengguna. Tidak pernah dihapus kecuali ia memintanya saat mencopot.
    static readonly string[] buatan = { "tokoh.txt", "rumah.txt", "kertas-terakhir.dat", "tanpa-rumah.txt", "tanpa-jahil.txt", "tanpa-ai.txt", "tanpa-gerak-sendiri.txt", "tidur-ikut-jam.txt", "tanpa-portal.txt", @"dunia-balok\tanpa-suara.txt", @"dunia-balok\tanpa-musik.txt", @"dunia-balok\kecepatan-mouse.txt", @"dunia-balok\dunia-1.dat", @"dunia-balok\dunia-1.lama", @"dunia-balok\dunia-2.dat", @"dunia-balok\dunia-2.lama", @"dunia-balok\dunia-3.dat", @"dunia-balok\dunia-3.lama" };
    static string IkonDesktop { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), Nama + ".lnk"); } } static string IkonMenu { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), Nama + ".lnk"); } }
    static Stream Isi(string n) { return Assembly.GetExecutingAssembly().GetManifestResourceStream(n); }
    public static bool AdaIsi { get { using (var s = Isi(program[0])) return s != null; } }

    [STAThread] static int Main(string[] arg) {
        Bahasa.Mulai(); bool diam = arg.Contains("--diam"), hapus = arg.Contains("--hapus-buatan"), salinan = arg.Contains("--salinan");
        if (AdaIsi) { if (!diam) { new Application().Run(new Layar(false)); return 0; } return Coba(() => Memasang(true, !arg.Contains("--tanpa-folder"), x => { })); }
        // pencopot tidak bisa menghapus dirinya sendiri, jadi ia bekerja dari salinan di folder sementara
        if (!salinan) { var t = Path.Combine(Path.GetTempPath(), "CoretanHidup-copot-" + Guid.NewGuid().ToString("N").Substring(0, 8)); Directory.CreateDirectory(t); var ke = Path.Combine(t, "Copot.exe"); File.Copy(Assembly.GetExecutingAssembly().Location, ke); File.SetAttributes(ke, FileAttributes.Normal); var p = Process.Start(new ProcessStartInfo(ke, "--salinan" + (diam ? " --diam" : "") + (hapus ? " --hapus-buatan" : "")) { UseShellExecute = false, WorkingDirectory = t }); if (diam) { p.WaitForExit(); return p.ExitCode; } return 0; }
        if (!diam) { new Application().Run(new Layar(true)); return 0; } return Coba(() => Mencopot(hapus, x => { }));
    }
    static int Coba(Action a) { try { a(); return 0; } catch (Exception e) { Console.Error.WriteLine(e.Message); return 1; } }

    /// Menutup program yang terpasang (bukan salinan di folder lain), dengan cara yang membuatnya sempat menyimpan.
    static List<Process> Berjalan() { var h = new List<Process>(); foreach (var n in new[] { "CoretanHidup", "KertasCoretan", "Rumah3D", "DuniaBalok" }) foreach (var p in Process.GetProcessesByName(n)) { bool milik = false; try { milik = p.MainModule.FileName.StartsWith(Folder + "\\", StringComparison.OrdinalIgnoreCase); } catch (System.ComponentModel.Win32Exception) { } catch (InvalidOperationException) { } if (milik) h.Add(p); } return h; }
    static void Tutup() {
        var s = Stopwatch.StartNew(); while (s.Elapsed.TotalSeconds < 15) {
            var ada = Berjalan(); if (ada.Count == 0) return; EventWaitHandle e; if (ada.Any(p => p.ProcessName == "CoretanHidup") && EventWaitHandle.TryOpenExisting(Acara, out e)) { e.Set(); e.Dispose(); }
            foreach (var p in ada.Where(p => p.ProcessName != "CoretanHidup")) try { p.CloseMainWindow(); } catch (InvalidOperationException) { } Thread.Sleep(700);
        } throw new IOException(Bahasa.T("Coretan Hidup masih terbuka. Tutup dulu, lalu coba lagi.", "Coretan Hidup is still open. Close it, then try again."));
    }
    static void Buang(string f) { if (!File.Exists(f)) return; File.SetAttributes(f, FileAttributes.Normal); try { File.Delete(f); } catch (UnauthorizedAccessException) { File.Move(f, Path.Combine(Path.GetTempPath(), "CoretanHidup-bekas-" + Guid.NewGuid().ToString("N").Substring(0, 8))); } } // yang masih berjalan tidak bisa dihapus, tetapi bisa dipindah
    /// Ikon folder "Dunia Balok" dibuat oleh programnya sendiri. Kalau gagal, pemasangan tetap berhasil: gamenya masih bisa dibuka lewat portal.
    static void PasangFolder() { try { using (var p = Process.Start(new ProcessStartInfo(Path.Combine(Folder, program[0]), "--folder-desktop") { UseShellExecute = false, WorkingDirectory = Folder })) p.WaitForExit(15000); } catch (System.ComponentModel.Win32Exception) { } }
    public static void Memasang(bool diDesktop, bool folderBalok, Action<double> maju) {
        Directory.CreateDirectory(Folder); Tutup(); Bahasa.Simpan(); maju(.2); // tokohnya memakai bahasa yang dipilih di sini
        int n = 0; var semua = program.Concat(bacaan).ToArray();
        foreach (var f in semua) { var ke = Path.Combine(Folder, f); var baru = ke + ".baru"; Buang(baru); using (var s = Isi(f)) { if (s == null) throw new IOException(Bahasa.T("Pemasang ini tidak lengkap. Unduh lagi.", "This installer is incomplete. Please download it again.")); using (var o = File.Create(baru)) s.CopyTo(o); } Buang(ke); File.Move(baru, ke); if (program.Contains(f)) File.SetAttributes(ke, FileAttributes.Hidden); maju(.2 + .6 * ++n / semua.Length); }
        Jalan(IkonMenu); if (diDesktop) Jalan(IkonDesktop); if (folderBalok) PasangFolder(); maju(.9); var copot = "\"" + Path.Combine(Folder, "Copot.exe") + "\"";
        using (var k = Registry.CurrentUser.CreateSubKey(Kunci)) { k.SetValue("DisplayName", Nama); k.SetValue("DisplayVersion", Versi); k.SetValue("Publisher", Nama); k.SetValue("DisplayIcon", Path.Combine(Folder, program[0])); k.SetValue("InstallLocation", Folder); k.SetValue("UninstallString", copot); k.SetValue("QuietUninstallString", copot + " --diam"); k.SetValue("NoModify", 1); k.SetValue("NoRepair", 1); k.SetValue("EstimatedSize", (int)(semua.Sum(f => new FileInfo(Path.Combine(Folder, f)).Length) / 1024)); } maju(1);
    }
    /// Ikon folder "Dunia Balok" di desktop, hanya kalau memang menuju program di folder ini.
    static void BuangFolder() { Buang(Path.Combine(Folder, @"dunia-balok\ikon-folder.ico")); var lnk = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "Dunia Balok.lnk"); if (!File.Exists(lnk)) return; try { var jenis = Type.GetTypeFromProgID("WScript.Shell"); var l = jenis.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, Activator.CreateInstance(jenis), new object[] { lnk }); var tujuan = (string)l.GetType().InvokeMember("TargetPath", BindingFlags.GetProperty, null, l, null); if (string.Equals(tujuan, Path.Combine(Folder, program[0]), StringComparison.OrdinalIgnoreCase)) Buang(lnk); } catch (System.Runtime.InteropServices.COMException) { } catch (TargetInvocationException) { } }
    static void Jalan(string lnk) {
        var jenis = Type.GetTypeFromProgID("WScript.Shell"); var sh = Activator.CreateInstance(jenis); var l = jenis.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, sh, new object[] { lnk }); Action<string, object> atur = (a, b) => l.GetType().InvokeMember(a, BindingFlags.SetProperty, null, l, new[] { b });
        atur("TargetPath", Path.Combine(Folder, program[0])); atur("WorkingDirectory", Folder); atur("IconLocation", Path.Combine(Folder, program[0]) + ",0"); atur("Description", Bahasa.T("Orang garis yang hidup di layarmu. Klik lagi untuk menutup.", "Stick figures that live on your screen. Click again to close.")); l.GetType().InvokeMember("Save", BindingFlags.InvokeMethod, null, l, null);
    }
    /// Hanya menghapus berkas yang namanya dikenal. Foldernya dihapus kalau sudah kosong.
    public static void Mencopot(bool hapusBuatan, Action<double> maju) {
        Tutup(); maju(.4); foreach (var f in program.Concat(bacaan)) Buang(Path.Combine(Folder, f)); if (hapusBuatan) foreach (var f in buatan) Buang(Path.Combine(Folder, f)); maju(.7); Buang(IkonDesktop); Buang(IkonMenu); BuangFolder(); Registry.CurrentUser.DeleteSubKeyTree(Kunci, false); using (var k = Registry.CurrentUser.OpenSubKey(KunciBahasa, true)) if (k != null) k.DeleteValue("Bahasa", false);
        var db = Path.Combine(Folder, "dunia-balok"); if (Directory.Exists(db) && !Directory.EnumerateFileSystemEntries(db).Any()) Directory.Delete(db);
        if (Directory.Exists(Folder) && !Directory.EnumerateFileSystemEntries(Folder).Any()) Directory.Delete(Folder); maju(1);
    }
    public static void Buka() { Process.Start(new ProcessStartInfo(Path.Combine(Folder, program[0])) { WorkingDirectory = Folder, UseShellExecute = false }); }
}

static class Bahasa {
    public static bool Inggris; public static string T(string id, string en) { return Inggris ? en : id; }
    public static void Mulai() { var n = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName; Inggris = n != "id" && n != "ms" && CultureInfo.CurrentCulture.TwoLetterISOLanguageName != "id"; try { using (var k = Registry.CurrentUser.OpenSubKey(Pasang.KunciBahasa)) { var v = k == null ? null : k.GetValue("Bahasa") as string; if (v != null) Inggris = v == "en"; } } catch (System.Security.SecurityException) { } }
    public static void Simpan() { try { using (var k = Registry.CurrentUser.CreateSubKey(Pasang.KunciBahasa)) k.SetValue("Bahasa", Inggris ? "en" : "id"); } catch (UnauthorizedAccessException) { } }
}

class Layar : Window {
    static Brush W(string s) { return new SolidColorBrush((Color)ColorConverter.ConvertFromString(s)); } static readonly Brush tinta = W("#20242b"), krem = W("#fbf6ea"), hijau = W("#155e63"), oren = W("#ff8a2b"), putih = W("#ffffff"), pudar = W("#4d545e");
    readonly bool copot; readonly TextBlock judul = new TextBlock(), isi = new TextBlock(), kabar = new TextBlock(); readonly CheckBox pilihan = new CheckBox(), pilihanBalok = new CheckBox(); readonly Button id, en, utama, batal; readonly ProgressBar maju = new ProgressBar(); int tahap; string galat;
    public Layar(bool c) {
        copot = c; Width = 560; SizeToContent = SizeToContent.Height; ResizeMode = ResizeMode.CanMinimize; WindowStartupLocation = WindowStartupLocation.CenterScreen; Background = krem; Foreground = tinta; FontFamily = new FontFamily("Segoe UI"); FontSize = 15; UseLayoutRounding = true;
        var akar = new DockPanel(); var sisi = new Border { Background = hijau, Width = 150, Child = new Image { Source = Gambar(), Width = 112, Height = 112, VerticalAlignment = VerticalAlignment.Center } }; DockPanel.SetDock(sisi, Dock.Left); akar.Children.Add(sisi); var k = new StackPanel { Margin = new Thickness(24, 18, 24, 20) }; akar.Children.Add(k); Content = akar;
        id = Tombol(putih, () => Ganti(false)); id.Content = "Bahasa Indonesia"; en = Tombol(putih, () => Ganti(true)); en.Content = "English"; foreach (var b in new[] { id, en }) { b.FontSize = 13; b.Padding = new Thickness(10, 4, 10, 4); b.Margin = new Thickness(0, 0, 8, 0); } var bahasa = new StackPanel { Orientation = Orientation.Horizontal }; bahasa.Children.Add(id); bahasa.Children.Add(en); k.Children.Add(bahasa);
        judul.FontSize = 25; judul.FontWeight = FontWeights.Bold; judul.TextWrapping = TextWrapping.Wrap; judul.Margin = new Thickness(0, 18, 0, 6); k.Children.Add(judul); isi.TextWrapping = TextWrapping.Wrap; isi.LineHeight = 22; k.Children.Add(isi);
        pilihan.Margin = new Thickness(0, 16, 0, 0); pilihan.IsChecked = !copot; pilihan.VerticalContentAlignment = VerticalAlignment.Center; k.Children.Add(pilihan); pilihanBalok.Margin = new Thickness(0, 8, 0, 0); pilihanBalok.IsChecked = true; pilihanBalok.VerticalContentAlignment = VerticalAlignment.Center; k.Children.Add(pilihanBalok); maju.Height = 10; maju.Maximum = 1; maju.Margin = new Thickness(0, 18, 0, 0); maju.Foreground = oren; maju.Visibility = Visibility.Collapsed; k.Children.Add(maju);
        kabar.TextWrapping = TextWrapping.Wrap; kabar.Foreground = pudar; kabar.FontSize = 13; kabar.Margin = new Thickness(0, 14, 0, 0); k.Children.Add(kabar);
        batal = Tombol(putih, Close); utama = Tombol(oren, Utama); utama.FontWeight = FontWeights.Bold; utama.IsDefault = true; batal.IsCancel = true; batal.Margin = new Thickness(0, 0, 10, 0); var bawah = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 18, 0, 0) }; bawah.Children.Add(batal); bawah.Children.Add(utama); k.Children.Add(bawah);
        Closing += (o, e) => { if (tahap == 1) e.Cancel = true; }; Tulis();
    }
    static ImageSource Gambar() { try { using (var i = System.Drawing.Icon.ExtractAssociatedIcon(Assembly.GetExecutingAssembly().Location)) { } using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("ikon.ico")) { var d = BitmapDecoder.Create(s, BitmapCreateOptions.None, BitmapCacheOption.OnLoad); return d.Frames.OrderBy(f => f.PixelWidth).Last(); } } catch (Exception) { return null; } }
    static Button Tombol(Brush b, Action klik) {
        var t = new ControlTemplate(typeof(Button)); var f = new FrameworkElementFactory(typeof(Border), "b"); f.SetValue(Border.CornerRadiusProperty, new CornerRadius(9)); f.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty)); f.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty)); f.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty)); f.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty)); var i = new FrameworkElementFactory(typeof(ContentPresenter)); i.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center); f.AppendChild(i); t.VisualTree = f; var g = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true }; g.Setters.Add(new Setter(UIElement.OpacityProperty, .82, "b")); t.Triggers.Add(g); var m = new Trigger { Property = UIElement.IsEnabledProperty, Value = false }; m.Setters.Add(new Setter(UIElement.OpacityProperty, .45, "b")); t.Triggers.Add(m);
        var q = new Button { Template = t, Background = b, Foreground = tinta, BorderBrush = tinta, BorderThickness = new Thickness(1.5), Padding = new Thickness(20, 8, 20, 9), Cursor = Cursors.Hand }; q.Click += delegate { klik(); }; return q;
    }
    void Ganti(bool inggris) { Bahasa.Inggris = inggris; Bahasa.Simpan(); Tulis(); }
    void Tulis() {
        Func<string, string, string> T = Bahasa.T; Title = copot ? T("Copot Coretan Hidup", "Uninstall Coretan Hidup") : T("Pasang Coretan Hidup", "Install Coretan Hidup"); id.BorderThickness = new Thickness(Bahasa.Inggris ? 1.5 : 3); en.BorderThickness = new Thickness(Bahasa.Inggris ? 3 : 1.5); AutomationProperties.SetItemStatus(id, Bahasa.Inggris ? "" : "dipilih"); AutomationProperties.SetItemStatus(en, Bahasa.Inggris ? "selected" : "");
        pilihan.Visibility = tahap == 0 ? Visibility.Visible : Visibility.Collapsed; pilihanBalok.Visibility = tahap == 0 && !copot ? Visibility.Visible : Visibility.Collapsed; maju.Visibility = tahap == 1 ? Visibility.Visible : Visibility.Collapsed; utama.IsEnabled = tahap != 1; batal.Visibility = tahap == 0 || (tahap == 2 && !copot) ? Visibility.Visible : Visibility.Collapsed; batal.Content = tahap == 0 ? T("Batal", "Cancel") : T("Nanti saja", "Later");
        if (copot) {
            judul.Text = tahap == 2 ? T("Sudah dicopot", "Uninstalled") : T("Copot Coretan Hidup?", "Uninstall Coretan Hidup?"); isi.Text = tahap == 2 ? T("Terima kasih sudah bermain dengan mereka.", "Thanks for playing with them.") : T("Program dan ikonnya akan dihapus. Tokoh, gambar, dan dunia buatanmu tetap disimpan, kecuali kamu mencentang pilihan di bawah.", "The program and its icons will be removed. Characters, drawings and worlds you made are kept unless you tick the box below."); pilihan.Content = T("Hapus juga tokoh, gambar, dan duniaku", "Also delete my characters, drawings and worlds"); utama.Content = tahap == 2 ? T("Selesai", "Done") : T("Copot", "Uninstall"); kabar.Text = galat ?? "";
        } else {
            judul.Text = tahap == 2 ? T("Siap dimainkan!", "Ready to play!") : "Coretan Hidup"; pilihan.Content = T("Taruh ikon Coretan Hidup di desktop", "Put the Coretan Hidup icon on the desktop"); pilihanBalok.Content = T("Taruh folder game Dunia Balok di desktop", "Put the Block World game folder on the desktop");
            isi.Text = tahap == 2 ? T("Klik ikon Coretan Hidup untuk memanggil mereka, dan klik sekali lagi untuk menutupnya. Klik kanan salah satu tokoh untuk melihat semua pilihan.", "Click the Coretan Hidup icon to call them, and click it again to close them. Right-click any character to see all options.") : T("Lima orang garis yang hidup di layarmu: membangun rumah, makan, tidur, mengobrol, dan menyusup ke desktop sebelah lewat pintu. Game balok 3D Dunia Balok ikut terpasang.", "Five stick figures that live on your screen: they build houses, eat, sleep, chat, and sneak to the next desktop through a door. The 3D block game Block World is included.");
            kabar.Text = galat ?? (tahap == 0 ? T("Hanya untuk akunmu, tanpa izin administrator. Tidak memakai internet dan tidak menyala sendiri.", "For your account only, no administrator rights. It does not use the internet and never starts by itself.") : tahap == 2 ? T("Tokohnya memakai bahasa yang kamu pilih. Untuk mengganti: klik kanan tokoh, lalu Bahasa / Language.", "The characters use the language you picked. To change it, right-click a character and choose Bahasa / Language.") : ""); utama.Content = tahap == 2 ? T("Mainkan sekarang", "Play now") : tahap == 1 ? T("Memasang...", "Installing...") : T("Pasang", "Install");
        } kabar.Visibility = kabar.Text.Length > 0 ? Visibility.Visible : Visibility.Collapsed; kabar.Foreground = galat != null ? W("#a3241c") : pudar;
    }
    void Utama() {
        if (tahap == 2) { if (!copot) try { Pasang.Buka(); } catch (System.ComponentModel.Win32Exception e) { galat = e.Message; Tulis(); return; } Close(); return; }
        bool centang = pilihan.IsChecked == true, balok = pilihanBalok.IsChecked == true; tahap = 1; galat = null; Tulis(); Action<double> m = x => Dispatcher.BeginInvoke(new Action(() => maju.Value = x));
        var t = new Thread(() => { string salah = null; try { if (copot) Pasang.Mencopot(centang, m); else Pasang.Memasang(centang, balok, m); } catch (Exception e) { salah = Bahasa.T("Belum berhasil: ", "It did not work: ") + e.Message; } Dispatcher.BeginInvoke(new Action(() => { galat = salah; tahap = salah == null ? 2 : 0; Tulis(); })); }) { IsBackground = true }; t.SetApartmentState(ApartmentState.STA); t.Start();
    }
}
