// Pintu untuk Claude Code di laptop pembuatnya: melihat dunia para tokoh sebagai PNG dan menggerakkan mereka.
// Hanya menyala kalau Milik.Claude. Jalurnya named pipe: hanya akun Windows ini, hanya di laptop ini, tidak lewat jaringan.
// Gambarnya digambar ulang dari dunianya, bukan foto layar. Foto layar asli tetap butuh izin "Boleh lihat layar". Sakelar pengguna selalu menang.
using System; using System.Collections.Generic; using System.IO; using System.IO.Pipes; using System.Linq; using System.Security.AccessControl; using System.Security.Principal; using System.Text; using System.Threading; using System.Web.Script.Serialization; using System.Windows; using System.Windows.Media; using System.Windows.Media.Imaging;

public class Tangan {
    public const string Nama = "CoretanHidup-tangan"; const int Paling = 20000;
    static readonly string[] suruhan = { "tos", "peluk", "lompat", "tidur", "duduk", "lari", "bola", "tangga", "halo", "berhenti", "tarung", "pedang", "palu", "panah", "bom" }; // mencuri kursor sengaja tidak ada
    public Func<Dunia> Dunia; public Func<bool> BolehGerak = () => true; public Func<byte[]> Layar; public Action<string> Ingat, Kabari; public Action Panggil, Tahan; public Func<Tokoh, bool> Rekam;

    static string Isi(IDictionary<string, object> m, string k) { object v; return m.TryGetValue(k, out v) && v != null ? v.ToString() : ""; }
    static Dictionary<string, object> Gagal(string s) { return new Dictionary<string, object> { { "ok", false }, { "galat", s } }; }
    static Dictionary<string, object> Beres(string s) { return new Dictionary<string, object> { { "ok", true }, { "kabar", s } }; }
    static Tokoh Cari(Dunia d, string n) { return d.Tokohs.FirstOrDefault(t => !t.Dihapus && t.Nama.Equals(n, StringComparison.OrdinalIgnoreCase)); }

    public Dictionary<string, object> Jawab(IDictionary<string, object> m) {
        var d = Dunia(); var c = d.Claude; string apa = Isi(m, "apa"), siapa = Isi(m, "siapa");
        if (apa == "keadaan") return Keadaan(d);
        if (apa == "gambar") { var t = siapa.Length > 0 ? Cari(d, siapa) : null; if (siapa.Length > 0 && (t == null || t.DiRumah >= 0)) return Gagal(siapa + " tidak sedang di desktop ini."); return new Dictionary<string, object> { { "ok", true }, { "png", Convert.ToBase64String(Gambar(d, t)) } }; }
        if (apa == "layar") { var f = Layar == null ? null : Layar(); return f == null ? Gagal("Pengguna belum mengizinkan. Nyalakan lewat klik kanan tokoh Claude, \"Boleh lihat layar\".") : new Dictionary<string, object> { { "ok", true }, { "jpg", Convert.ToBase64String(f) } }; }
        if (apa == "ingat") { var s = Isi(m, "kata"); if (s.Length == 0 || Ingat == null) return Gagal("Catatannya kosong."); Ingat(Otak.Bersih(s, 160)); return Beres("Tercatat di buku hariannya."); }
        if (apa == "berhenti") { if (c != null) c.BatalRencana(); return Beres("Berhenti."); }
        if (!BolehGerak()) return Gagal("Pengguna mematikan \"Gerak sendiri\", jadi tidak ada yang digerakkan.");
        if (apa == "panggil") { if (Panggil != null) Panggil(); return Beres("Semua dipanggil ke desktop yang sedang dilihat."); }
        if (apa == "suruh") {
            var a = Isi(m, "aksi"); if (!suruhan.Contains(a)) return Gagal("Aksi yang ada: " + string.Join(", ", suruhan) + "."); var nama = siapa.Split(',').Select(s => s.Trim()).Where(s => s.Length > 0).ToList(); var ada = nama.Select(n => Cari(d, n)).ToList(); if (ada.Contains(null)) return Gagal("Tidak ada tokoh bernama itu di sini. Yang ada: " + string.Join(", ", d.Tokohs.Select(t => t.Nama)) + ".");
            var oleh = ada.FirstOrDefault() ?? c ?? d.Tokohs.FirstOrDefault(); if (oleh == null) return Gagal("Tidak ada tokoh di sini."); d.Laksanakan(oleh, a + " " + string.Join(" ", ada.Select(t => t.Nama))); return Beres("Disuruh: " + a + ".");
        }
        if (apa == "penjara") { var t = Cari(d, siapa); if (t == null) return Gagal("Tidak ada tokoh bernama itu di sini."); bool masuk = Isi(m, "masuk") == "True"; if (masuk) return t.Penjarakan() ? Beres(t.Nama + " dipenjara.") : Gagal(t.Nama + " sedang tidak bisa dipenjara."); if (!t.Terpenjara) return Gagal(t.Nama + " tidak sedang dipenjara."); t.Lepaskan(); return Beres(t.Nama + " dilepas."); }
        if (apa == "rekam") { var t = Cari(d, siapa); if (t == null) return Gagal("Tidak ada tokoh bernama itu di sini."); return Rekam != null && Rekam(t) ? Beres("Merekam 15 detik. Videonya masuk ke folder Video.") : Gagal("Sedang merekam yang lain, atau tokohnya tidak di desktop ini."); }
        if (apa == "gerak") {
            if (c == null) return Gagal("Claude sedang tidak ada."); if (c.IkutBalok) return Gagal("Claude sedang di dalam Dunia Balok, mungkin sedang dimainkan pengguna."); if (c.IkutHalaman) return Gagal("Claude sedang di desktop 3D, mungkin sedang dimainkan pengguna."); if (c.DiRumah >= 0) return Gagal("Claude sedang di rumah. Pakai panggil dulu."); if (c.Dipegang) return Gagal("Claude sedang dipegang pengguna."); if (c.Tertidur) return Gagal("Claude sedang tidur."); object l; m.TryGetValue("langkah", out l); // disaring persis seperti pilihan AI-nya sendiri
            var j = Otak.Urai(new JavaScriptSerializer().Serialize(new { type = "result", is_error = false, structured_output = new { pikiran = Isi(m, "pikiran"), langkah = l } })); if (j.Galat != null || j.Langkah.Count == 0) return Gagal("Tidak ada langkah yang dikenali."); int semula = j.Langkah.Count;
            if (global::Dunia.JahilMati) j.Langkah.RemoveAll(q => Otak.Jahil(q.Apa)); if (j.Langkah.Count == 0) return Gagal("Pengguna mematikan kejahilan."); if (Tahan != null) Tahan(); if (Isi(m, "pikiran").Length > 0) c.Renungkan(j.Ucapan); if (c.Terpenjara) c.RencanaKabur(j.Langkah); else c.Rencanakan(j.Langkah);
            var r = string.Join(", ", j.Langkah.Select(q => (q.Apa + " " + q.Siapa).Trim())); if (Kabari != null) Kabari("Claude (lewat Claude Code): " + r); var h = Beres("Dijalankan: " + r + "." + (j.Langkah.Count < semula ? " Yang jahil dibuang karena pengguna mematikannya." : "")); return h;
        }
        return Gagal("Perintah tidak dikenal.");
    }
    Dictionary<string, object> Keadaan(Dunia d) {
        var c = d.Claude; return new Dictionary<string, object> { { "ok", true }, { "lebar", (int)d.L }, { "lantai", (int)d.Lantai }, { "desktop", d.Ke + 1 }, { "sakelar", new { gerak_sendiri = BolehGerak(), jahil = !global::Dunia.JahilMati, lihat_layar = Mata.Nyala } },
            { "claude_bergerak", c != null && c.AdaRencana }, { "ringkasan", d.Keadaan() + (c == null || c.AdaRencana ? "" : " " + c.BisaJahil()) }, // selama ia bergerak tidak ditanyakan: jawabannya memilih ulang jendela yang sedang diincar
            { "tokoh", d.Tokohs.Where(t => !t.Dihapus).Select(t => new { nama = t.Nama, x = (int)t.X, y = (int)t.Y, sedang = t.IkutBalok ? "main Dunia Balok" : t.IkutHalaman ? "di desktop 3D" : t.DiRumah >= 0 ? "di rumah " + d.Rumahs[t.DiRumah].Pemilik + ": " + t.Lakon : t.Terpenjara ? "dipenjara" : t.Tertidur ? "tidur" : !t.Bebas ? "sibuk" : "santai", rasa = Tokoh.NamaEmosi[t.Emosi] }).ToArray() },
            { "pijakan", d.Plats.Take(30).Select(p => new { x0 = (int)p.X0, x1 = (int)p.X1, y = (int)p.Y, jenis = p.Folder && p.Id.ToInt64() <= -9000 ? "ikon folder" : p.Tab ? "tab" : p.Id.ToInt64() > 0 ? "jendela" : "lain" }).ToArray() },
            { "benda", d.Bendas.Where(b => !b.Mati).GroupBy(b => b.GetType().Name).ToDictionary(g => g.Key, g => g.Count()) }, { "hitung", d.Hitung.ToDictionary(q => q.Key, q => q.Value) } };
    }
    /// Seluruh dunia, atau dekat satu tokoh. Jendela pengguna hanya kotak kosong; huruf berhamburan tidak ikut karena memuat potongan layar.
    public static byte[] Gambar(Dunia d, Tokoh dekat) {
        double lw = dekat == null ? d.L : 560, skala = dekat == null ? 1280 / d.L : 2, tw = dekat == null ? d.Lantai + 30 : 400; double x0 = dekat == null ? 0 : Math.Max(0, Math.Min(d.L - lw, dekat.X - lw / 2)), y0 = dekat == null ? 0 : Math.Min(d.Lantai + 30 - tw, dekat.Y - tw * .7); int l = (int)(lw * skala), t = (int)(tw * skala);
        var v = new DrawingVisual(); using (var g = v.RenderOpen()) {
            g.PushTransform(new MatrixTransform(skala, 0, 0, skala, -x0 * skala, -y0 * skala)); g.DrawRectangle(Benda.Warna("#a9cdd6"), null, new Rect(x0, y0, lw, tw));
            foreach (var p in d.Plats) { long id = p.Id.ToInt64(); if (id > 0) { g.DrawRectangle(Benda.Warna("#fbfaf6"), Benda.Pena("#33454f", 2), new Rect(p.X0, p.Y, Math.Max(1, p.X1 - p.X0), Math.Max(10, Math.Min(d.Lantai - p.Y, 260)))); g.DrawRectangle(Benda.Warna("#c9d6da"), null, new Rect(p.X0 + 1, p.Y + 1, Math.Max(1, p.X1 - p.X0 - 2), 20)); } else if (id <= -9000) g.DrawRoundedRectangle(Benda.Warna("#f2bf4b"), null, new Rect(p.X0 + 6, p.Y, Math.Max(1, p.X1 - p.X0 - 12), 38), 4, 4); }
            g.DrawRectangle(Benda.Warna("#1d2430"), null, new Rect(0, d.Lantai, d.L, 60)); bool kurung = d.Bendas.Any(b => b is Kurungan); foreach (var b in d.Bendas.Where(b => b is Rumah || b is IMenetap)) b.Gambar(g); foreach (var b in d.Bendas.Where(b => !(b is Rumah || b is IMenetap || b is Acakan)).Concat(d.Tokohs.Where(q => q.DiRumah < 0 && !q.Dihapus)).OrderBy(b => UrutanGambar.Ke(b, kurung))) b.Gambar(g); g.Pop();
        }
        var r = new RenderTargetBitmap(l, t, 96, 96, PixelFormats.Pbgra32); r.Render(v); var e = new PngBitmapEncoder(); e.Frames.Add(BitmapFrame.Create(r)); using (var m = new MemoryStream()) { e.Save(m); return m.ToArray(); }
    }

    /// Satu sambungan = satu baris permintaan, satu baris jawaban. Sambungan yang diam ditutup setelah delapan detik.
    public void Buka(System.Windows.Threading.Dispatcher layar, string nama = Nama) {
        var k = new Thread(() => {
            var hak = new PipeSecurity(); hak.AddAccessRule(new PipeAccessRule(new SecurityIdentifier(WellKnownSidType.NetworkSid, null), PipeAccessRights.FullControl, AccessControlType.Deny)); hak.AddAccessRule(new PipeAccessRule(WindowsIdentity.GetCurrent().User, PipeAccessRights.FullControl, AccessControlType.Allow));
            while (true) try {
                using (var p = new NamedPipeServerStream(nama, PipeDirection.InOut, 1, PipeTransmissionMode.Byte, PipeOptions.Asynchronous, 0, 0, hak)) {
                    p.WaitForConnection(); using (new Timer(delegate { try { p.Dispose(); } catch (IOException) { } }, null, 8000, Timeout.Infinite)) {
                        var b = new List<byte>(); int x; while ((x = p.ReadByte()) >= 0 && x != '\n' && b.Count < Paling) b.Add((byte)x); var js = new JavaScriptSerializer { MaxJsonLength = 30000000 }; Dictionary<string, object> jawab = null;
                        try { var m = js.DeserializeObject(Encoding.UTF8.GetString(b.ToArray())) as IDictionary<string, object>; if (m == null) jawab = Gagal("Permintaannya tidak terbaca."); else { var o = layar.BeginInvoke(new Action(() => { try { jawab = Jawab(m); } catch (Exception e) { jawab = Gagal(e.GetType().Name + ": " + e.Message); } })); o.Wait(TimeSpan.FromSeconds(5)); } } catch (ArgumentException) { jawab = Gagal("Permintaannya tidak terbaca."); } catch (InvalidOperationException) { jawab = Gagal("Permintaannya tidak terbaca."); }
                        var isi = Encoding.UTF8.GetBytes(js.Serialize(jawab ?? Gagal("Programnya sedang sibuk.")) + "\n"); p.Write(isi, 0, isi.Length); p.WaitForPipeDrain();
                    }
                }
            } catch (IOException) { Thread.Sleep(500); } catch (ObjectDisposedException) { } catch (UnauthorizedAccessException) { Thread.Sleep(3000); }
        }) { IsBackground = true, Name = "tangan" }; k.Start();
    }
}

public partial class Program {
    static Tangan tangan;
    static void SiapkanTangan() {
        if (!Milik.Claude || tangan != null) return;
        tangan = new Tangan { Dunia = () => DC, BolehGerak = () => bolehNaluri, Layar = () => Mata.Nyala ? Potret() : null, Ingat = s => { if (kehendak != null) kehendak.Buku.Ingat(s); }, Kabari = s => otak.Ingat(s), Tahan = () => { if (kehendak != null) kehendak.Berhenti(); }, Rekam = t => { bool luang = rekam == null && !membuat; if (luang) MulaiRekam(t); return luang && rekam != null; },
            Panggil = () => { var c = SiClaude; if (c != null && c.DiRumah >= 0) { c.Bangunkan(90); c.SudahKeluar(); } PanggilKeSini(); } }; tangan.Buka(System.Windows.Threading.Dispatcher.CurrentDispatcher);
    }
}
