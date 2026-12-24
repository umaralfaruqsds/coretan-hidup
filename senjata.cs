// Senjata gambar, bacaan, dan perintah. Semuanya kartun: yang kena hanya terpental, lalu ditolong berdiri.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Media;

/// Panah (0) atau bom cat (1) yang sedang terbang.
public class Peluru : Benda {
    public double X, Y, Vx, Vy, Umur; public readonly int Jenis; readonly Tokoh pemilik; bool nempel; double sudut;
    public Peluru(Tokoh p, int jenis, double x, double y, double vx, double vy) { pemilik = p; Jenis = jenis; X = x; Y = y; Vx = vx; Vy = vy; sudut = Math.Atan2(vy, vx); }
    public void Langkah(Dunia w, double dt) {
        Umur += dt;
        if (nempel) { if (Umur > 2.5) Mati = true; return; }
        double y0 = Y; Vy += (Jenis == 0 ? 500 : 1100) * dt; X += Vx * dt; Y += Vy * dt;
        if (Jenis == 0) {
            sudut = Math.Atan2(Vy, Vx);
            foreach (var t in w.Tokohs) if (t != pemilik && t.BisaKena && Math.Abs(t.X - X) < 17 && Y < t.Y && Y > t.Y - 80) { t.KenaTembak(Math.Sign(Vx) * 260, -330); Mati = true; return; }
            if (X < 4 || X > w.L - 4 || (Vy > 0 && w.Injak(X, y0, Y) != null)) { nempel = true; Umur = 0; }
        } else {
            sudut += Vx * dt / 10; if (X < 12) { X = 12; Vx = Math.Abs(Vx) * .6; } if (X > w.L - 12) { X = w.L - 12; Vx = -Math.Abs(Vx) * .6; }
            var p = Vy > 0 ? w.Injak(X, y0, Y) : null; if (p != null) { Y = p.Y; Vy = Vy > 120 ? -Vy * .45 : 0; Vx *= .7; }
            if (Umur > 1.5) { Mati = true; w.Catat("bom meletus"); w.Bendas.Add(new Cipratan(w, X, Y)); foreach (var t in w.Tokohs.ToList()) if (t != pemilik && t.BisaKena && Math.Abs(t.X - X) < 120 && Math.Abs(t.Y - Y) < 110) t.KenaTembak((t.X < X ? -1 : 1) * w.Acak(200, 340), -w.Acak(330, 480)); }
        }
        if (Y > w.T + 200) Mati = true;
    }
    public override Rect Kotak() { return new Rect(X - 40, Y - 40, 80, 80); }
    public override void Gambar(DrawingContext d) {
        d.PushTransform(new TranslateTransform(X, Y)); if (Jenis == 0) { d.PushOpacity(nempel ? Math.Max(0, Math.Min(1, 2.5 - Umur)) : 1); d.PushTransform(new RotateTransform(sudut * 57.3)); Anak(d, 0); d.Pop(); d.Pop(); }
        else { d.PushTransform(new TranslateTransform(0, -9)); Bom(d, Umur > 1.1 && (int)(Umur * 20) % 2 == 0); d.Pop(); } d.Pop();
    }
    public static void Anak(DrawingContext d, double x) { // panah berujung karet, menunjuk ke +x
        d.DrawLine(Pena("#20242b", 6), new Point(x - 30, 0), new Point(x, 0)); d.DrawLine(Pena("#f5b82e", 2.8), new Point(x - 30, 0), new Point(x - 3, 0)); d.DrawEllipse(Warna("#e23b34"), Pena("#20242b", 2), new Point(x, 0), 4, 5.5);
    }
    public static void Bom(DrawingContext d, bool kedip) { d.DrawEllipse(Warna(kedip ? "#f06fae" : "#8d6fe0"), Pena("#20242b", 2.8), new Point(0, 0), 9.5, 9.5); d.DrawLine(Pena("#20242b", 3), new Point(5, -8), new Point(10, -14)); d.DrawEllipse(Warna("#ffcf3f"), Pena("#20242b", 1.6), new Point(11, -15), 3.5, 3.5); }
}

/// Bekas bom cat: menutupi sebentar lalu pudar, tidak pernah mengubah gambar pengguna.
public class Cipratan : Benda {
    readonly double x, y; double umur; readonly List<double[]> bulat = new List<double[]>(); readonly string[] warna = new string[16];
    public Cipratan(Dunia w, double cx, double cy) { x = cx; y = cy - 20; for (int i = 0; i < 16; i++) { double s = w.Acak(0, 6.28), n = i < 4 ? w.Acak(0, 16) : w.Acak(20, 92); bulat.Add(new[] { Math.Cos(s) * n, Math.Sin(s) * n * .8, i < 4 ? w.Acak(16, 28) : w.Acak(4, 13) }); warna[i] = Ciri.Warnas[w.R.Next(8)]; } }
    public void Langkah(double dt) { umur += dt; if (umur > 5) Mati = true; }
    public override Rect Kotak() { return new Rect(x - 125, y - 110, 250, 220); }
    public override void Gambar(DrawingContext d) { double q = Math.Min(1, umur * 9); d.PushOpacity(Math.Max(0, Math.Min(1, (5 - umur) / 2)) * .95); for (int i = 0; i < 16; i++) { var b = bulat[i]; d.DrawEllipse(Warna(warna[i]), Pena("#20242b", 2), new Point(x + b[0] * q, y + b[1] * q), b[2] * q, b[2] * q); } d.Pop(); }
}

/// Gambar buatan pengguna yang dipotong dari kertas dan bisa dipakai jadi senjata. Gagangnya di bawah (gambar tinggi) atau di kiri (gambar lebar).
public class Barang : Benda {
    public double X, Y, Vy; public Tokoh Pemegang; public bool Diseret; readonly ImageSource gambar; public readonly double L, T; readonly bool tegak;
    public Barang(ImageSource g, double l, double t, double x, double y) { gambar = g; double s = Math.Min(1.25, 62 / Math.Max(l, t)); L = l * s; T = t * s; tegak = t >= l; X = x; Y = y; }
    public void Langkah(Dunia w, double dt) {
        if (Pemegang != null) { if (Pemegang.Mati || Pemegang.Dihapus || Pemegang.Bawaan != this) { X = Pemegang.X; Y = Pemegang.Y - 20; Vy = 0; Pemegang = null; } return; } if (Diseret) { Vy = 0; return; }
        double y0 = Y; Vy += 1300 * dt; Y += Vy * dt; X = Math.Max(20, Math.Min(w.L - 20, X)); var p = w.Injak(X, y0, Y); if (p != null) { Y = p.Y; Vy = 0; } if (Y > w.T + 200) { Y = 0; Vy = 0; }
    }
    public override Rect Kotak() { return new Rect(X - L / 2 - 4, Y - T - 4, L + 8, T + 8); }
    public override void Gambar(DrawingContext d) { if (Pemegang == null) d.DrawImage(gambar, new Rect(X - L / 2, Y - T, L, T)); }
    public void DiTangan(DrawingContext d, bool kiri) { // ujung menunjuk ke +x
        if (tegak) { d.PushTransform(new RotateTransform(90)); if (kiri) d.PushTransform(new ScaleTransform(-1, 1)); d.DrawImage(gambar, new Rect(-L / 2, -T * .9, L, T)); if (kiri) d.Pop(); d.Pop(); }
        else { if (kiri) d.PushTransform(new ScaleTransform(1, -1)); d.DrawImage(gambar, new Rect(-L * .1, -T / 2, L, T)); if (kiri) d.Pop(); }
    }
}

public class Bacaan { public string Teks; public string[] Kata; public Rect[] Kotaks; public Rect Kotak; public int Ke = -1; public Tokoh Pembaca; public bool Selesai; public double Denyut; }

public partial class Dunia {
    public Bacaan Bacaan; public bool KursorAda = true, BolehCuri; public Tokoh Pencuri, Disuruh; public double SisaCuri, BatasSuruh, JedaCuri = 40; public const double LamaCuri = 30;

    /// Tulisan baru di kertas: semua yang sedang senggang datang membacanya.
    public void Tulis(string teks, Rect kotak, Rect[] kotaks) {
        var kata = teks.Split(new[] { ' ', '\n', '\r', '\t' }, StringSplitOptions.RemoveEmptyEntries); if (kata.Length == 0) return;
        Bacaan = new Bacaan { Teks = string.Join(" ", kata), Kata = kata, Kotaks = kotaks, Kotak = kotak, Denyut = Waktu }; foreach (var p in Bendas.OfType<Peluru>()) p.Mati = true; foreach (var t in Tokohs) t.Panggil();
    }
    public void Curi(Tokoh t) { Pencuri = t; Disuruh = null; SisaCuri = LamaCuri; Catat("curi kursor"); }
    public void Kembalikan(string kata) { var p = Pencuri; if (p == null) return; Pencuri = null; JedaCuri = Waktu + 120; Catat("kembalikan kursor"); p.Ucap(kata); }
    void UrusCuri(double dt) { if (Pencuri == null) return; SisaCuri -= dt; if (SisaCuri <= 0 || Pencuri.Mati || Pencuri.Dihapus) Kembalikan("Nih, kukembalikan. Makasih, ya!"); }

    static readonly string[][] kamus = {
        new[] { "kembalikan", "balikin", "kembalikan", "kembaliin", "balikkan", "return" }, new[] { "berhenti", "jangan", "stop", "berhenti", "udahan", "cancel" }, new[] { "curi", "curi", "maling", "kursor", "jahil", "jahili", "nyolong", "umpetin", "sembunyikan", "steal", "cursor", "prank" },
        new[] { "balok", "balok", "house", "houses", "block", "blocks", "build" }, new[] { "bom", "bom", "ledakkan", "granat", "bomb", "explode" }, new[] { "panah", "panah", "busur", "tembak", "nembak", "memanah", "bow", "arrow", "shoot" }, new[] { "palu", "palu", "gada", "hammer" }, new[] { "pedang", "pedang", "senjata", "perang", "duel", "sword", "weapon" }, new[] { "tarung", "tarung", "bertarung", "berantem", "berkelahi", "lawan", "fight", "tinju", "battle" },
        new[] { "tos", "tos", "toss", "highfive", "high" }, new[] { "peluk", "peluk", "pelukan", "berpelukan", "hug", "sahabat", "damai", "baikan", "maaf", "maafan", "friends", "sorry" }, new[] { "lompat", "lompat", "loncat", "melompat", "salto", "jump", "flip" },
        new[] { "tidur", "tidur", "bobo", "ngantuk", "sleep", "nap" }, new[] { "bola", "bola", "sepakbola", "tendang", "ball", "football", "soccer", "kick" }, new[] { "tangga", "tangga", "panjat", "naik", "ladder", "climb" }, new[] { "duduk", "duduk", "istirahat", "santai", "sit", "rest" }, new[] { "lari", "lari", "kabur", "balapan", "kejar", "run", "race", "chase" }, new[] { "halo", "halo", "hai", "hi", "hello", "hallo", "assalamualaikum", "pagi", "siang", "sore", "malam", "hey", "morning", "night" } };
    /// Arti sebuah tulisan, atau null kalau tidak ada kata yang dikenal. Hanya pencocokan kata, bukan AI.
    public static string Arti(string teks) {
        var kata = System.Text.RegularExpressions.Regex.Split((teks ?? "").ToLowerInvariant(), "[^a-z0-9]+"); foreach (var k in kamus) if (k.Skip(1).Any(s => kata.Contains(s))) return k[0]; return null;
    }
    string tundaTeks; Tokoh tundaOleh; double tundaBatas, tundaNanti;
    /// Perintah berdua yang belum bisa jalan (ada yang melompat atau sibuk) dicoba lagi sebentar, tidak langsung hilang.
    void UlangiPerintah() { if (tundaTeks == null || Waktu < tundaNanti) return; if (tundaOleh.Mati || tundaOleh.Dihapus) { tundaTeks = null; return; } Laksanakan(tundaOleh, tundaTeks); }
    public void Laksanakan(Tokoh oleh, string teks) {
        bool mengulang = teks == tundaTeks && oleh == tundaOleh; if (!mengulang) tundaBatas = Waktu + 8; tundaTeks = null;
        string arti = Arti(teks); var kata = System.Text.RegularExpressions.Regex.Split(teks.ToLowerInvariant(), "[^\\p{L}0-9]+"); var disebut = Tokohs.Where(t => !t.Dihapus && t.Nama.ToLowerInvariant().Split(' ').All(n => kata.Contains(n))).ToList();
        var ikut = (disebut.Count > 0 ? disebut : Tokohs).Where(t => t.Bebas || t == oleh).ToList(); Catat("perintah " + (arti ?? "asing"));
        if (arti == null) {
            if (disebut.Count > 0) { foreach (var t in ikut) t.Suruh(t.Lambai()); disebut[0].Ucap("Ya? Ada apa?"); return; }
            var k = teks.Contains("?") ? new[] { "Pertanyaan bagus. Aku belum tahu jawabannya.", "Hmm... aku pikirkan sambil duduk, ya." } : new[] { "Aku bisa bacanya, tapi belum ngerti maksudnya.", "Coba tulis tos, lompat, pedang, atau bom.", "Tulisanmu bagus!" }; oleh.Ucap(k[R.Next(k.Length)]); return;
        }
        if (arti == "kembalikan") { if (Pencuri != null) Kembalikan("Iya, iya. Ini kursormu."); else oleh.Ucap("Kursornya masih ada di kamu, kok."); return; }
        if (arti == "berhenti") { foreach (var t in ikut) t.Suruh(t.Santai()); oleh.Ucap("Oke, nggak jadi."); return; }
        if (arti == "curi") {
            if (!BolehCuri) { oleh.Ucap("Jahilnya sedang dimatikan."); return; } if (Pencuri != null) { oleh.Ucap("Kan sudah dibawa " + Pencuri.Nama + "!"); return; }
            var m = (disebut.Count > 0 ? ikut : ikut.Where(t => t.C.Sifat == 2)).FirstOrDefault() ?? ikut.OrderBy(t => R.Next()).FirstOrDefault(); if (m == null) return; Disuruh = m; BatasSuruh = Waktu + 20; m.Suruh(m.Curi()); return;
        }
        if (arti == "balok") { var m = ikut.FirstOrDefault(t => t.Nama == Milik.Oren) ?? ikut.FirstOrDefault(); if (m == null) return; if (AdaRumah) m.Suruh(m.Bangun()); else m.Ucap("Rumah baloknya kubangun di layar desktop."); return; }
        if (arti == "bola") { if (Bola == null && ikut.Count > 0) { var t = ikut[0]; t.Suruh(t.GambarBola()); } else oleh.Ucap("Ayo, bolanya di sana!"); return; }
        if (arti == "tangga") { if (Tangga == null) { foreach (var t in ikut) if (t.AdaAtas) { t.Suruh(t.GambarTangga()); return; } oleh.Ucap("Gambar garis dulu di atas, nanti kubuatkan tangganya."); } return; }
        Func<Tokoh, IEnumerator> sendiri = null; Func<Tokoh, Tokoh, IEnumerator> berdua = null;
        switch (arti) {
            case "lompat": sendiri = t => t.Lompat(); break; case "tidur": sendiri = t => t.TidurSebentar(); break; case "duduk": sendiri = t => t.DudukSebentar(); break; case "lari": sendiri = t => t.Lari(); break; case "halo": sendiri = t => t.Lambai(); break;
            case "tos": berdua = (a, b) => a.Berdua(b, 0); break; case "peluk": berdua = (a, b) => a.Berdua(b, 1); break; case "tarung": berdua = (a, b) => a.Tarung(b, 0); break; case "pedang": berdua = (a, b) => a.Tarung(b, 1); break; case "palu": berdua = (a, b) => a.Tarung(b, 2); break; case "panah": berdua = (a, b) => a.Memanah(b); break; case "bom": berdua = (a, b) => a.LemparBom(b); break;
        }
        if (sendiri != null) { foreach (var t in ikut) t.Suruh(sendiri(t)); return; }
        if (disebut.Count == 1) { var a = ikut.FirstOrDefault(); if (a == null) return; var b = a.Terdekat(); if (b != null) a.Suruh(berdua(a, b)); else a.Ucap("Temannya jauh. Bawa ke sini, dong."); return; }
        bool ada = false; foreach (var g in ikut.Where(t => t.Di != null && t.Bebas).GroupBy(t => t.Di.Id)) { var u = g.OrderBy(t => t.X).ToList(); for (int i = 0; i + 1 < u.Count; i += 2) if (u[i].SatuPijakan(u[i + 1])) { ada = true; u[i].Suruh(berdua(u[i], u[i + 1])); } if (ada && u.Count % 2 == 1) u[u.Count - 1].Suruh(u[u.Count - 1].Lambai()); }
        if (!ada && Waktu < tundaBatas) { tundaTeks = teks; tundaOleh = oleh; tundaNanti = Waktu + .4; return; }
        if (!ada) oleh.Ucap("Temanku jauh. Bawa mereka ke sini, dong.");
    }
}

public partial class Tokoh {
    public int Senjata; public Barang Bawaan; double senjataSisa, senjataMuncul = 1, bawaanLama; Bacaan sudahBaca; Point? pandang;
    int Genggam { get { return Bawaan != null ? 5 : Senjata; } }
    public bool Bebas { get { return !Sibuk; } }
    public bool BisaKena { get { return Muncul >= 1 && !Dihapus && !Mati && !Dipegang && !Gelantung && !panjat && !rebah && Di != null; } }
    public bool AdaAtas { get { return Di != null && Atasan().Any(); } }
    public bool SatuPijakan(Tokoh t) { return Di != null && t.Di != null && t.Di.Id == Di.Id && t.X >= Di.X0 - 3 && t.X <= Di.X1 + 3; }
    public Tokoh Terdekat() { return w.Tokohs.Where(t => t != this && t.Bebas && SatuPijakan(t)).OrderBy(t => Math.Abs(t.X - X)).FirstOrDefault(); }
    public bool Suruh(IEnumerator s) { if (Sibuk) return false; Mulai(s); return true; }
    /// Dipanggil membaca: kegiatan berdua pun dihentikan dulu, kecuali yang sedang di udara, terkapar, atau dipegang.
    public void Panggil() { if (BisaKena && w.Pencuri != this) { senjataSisa = Math.Min(senjataSisa, .3); Mulai(Hidup()); } }
    bool Menuju(Bacaan b) { return BisaKena && w.Pencuri != this && (sudahBaca != b || !siapBaca); } bool siapBaca;
    public void KenaTembak(double vx, double vy) { if (!BisaKena) return; Mulai(Terpental()); Di = null; Y -= 1; Vx = vx; Vy = vy; efek.Add(new double[] { 0, 0, -46, 0 }); Catat("terpental"); }
    void UrusSenjata() { UrusKata(); senjataSisa -= dt; if (senjataSisa <= 0) Senjata = 0; senjataMuncul = Math.Min(1, senjataMuncul + dt / .9); if (Bawaan != null) { bawaanLama += dt; if (Bawaan.Pemegang != this || Bawaan.Mati) Bawaan = null; else if (bawaanLama > 60 && !Sibuk) Bawaan = null; } }
    void Beri(int s) { if (Bawaan != null && s < 3) return; Senjata = s; senjataSisa = 14; senjataMuncul = 0; }
    IEnumerable<Plat> Atasan() { return w.Plats.Where(p => p.Id != Di.Id && Y - p.Y > 90 && Y - p.Y < 700 && Math.Min(p.X1, Di.X1) - Math.Max(p.X0, Di.X0) > 60); }

    // ---------- membaca ----------
    IEnumerator Membaca(Bacaan b) {
        sudahBaca = b; siapBaca = false; Catat("datang membaca"); int n = w.Tokohs.IndexOf(this) - w.Tokohs.Count / 2; yield return Pergi(b.Kotak.X + b.Kotak.Width / 2 + n * Math.Min(38, 700.0 / w.Tokohs.Count) + 12, true); if (Di == null) yield break;
        siapBaca = true; Hadap = b.Kotak.X + b.Kotak.Width / 2 >= X ? 1 : -1; double batas = 14, sabar = 3.5; laju = 16;
        while (!b.Selesai && batas > 0) {
            sabar -= dt; if ((b.Pembaca == null && (sabar < 0 || !w.Tokohs.Any(t => t != this && t.Menuju(b)))) || (b.Pembaca != null && w.Waktu - b.Denyut > 1.6)) { // tunggu yang lain sampai dulu
                b.Pembaca = this; b.Denyut = w.Waktu; Catat("baca"); diamKata = 6; Ucap("\"" + b.Teks + "\"");
                for (int i = 0; i < b.Kata.Length; i++) { b.Ke = i; b.Denyut = w.Waktu; pandang = i < b.Kotaks.Length ? new Point(b.Kotaks[i].X + b.Kotaks[i].Width / 2, b.Kotaks[i].Y + b.Kotaks[i].Height / 2) : (Point?)null; mau = P(-.08, -.3, .13, .06, -.13, .06, 2.35, .1, -.14, .3); yield return Tunggu(Math.Min(.7, .24 + .045 * b.Kata[i].Length)); }
                b.Ke = -1; b.Selesai = true; pandang = null; if (w.TanyaAI == null || !w.TanyaAI(b.Teks)) w.Laksanakan(this, b.Teks); yield break;
            }
            batas -= dt; pandang = b.Kotak.TopLeft + new Vector(b.Kotak.Width * .5, b.Kotak.Height * .5); mau = P(-.06, -.3, .13, .06, -.13, .06, .16, .25, -.14, .25); yield return null;
        }
        pandang = null;
    }

    // ---------- pencuri kursor ----------
    public IEnumerator Curi() {
        memimpin = true; for (int coba = 0; coba < 4 && w.KursorAda && w.Pencuri == null; coba++) {
            yield return Pergi(w.Kursor.X, true); if (Di == null) yield break; laju = 28; mau = Jongkok; yield return Tunggu(.16); if (Di == null || !w.KursorAda || w.Pencuri != null) yield break;
            if (w.Kursor.Y > Y - 100 && w.Kursor.Y < Y + 30 && Math.Abs(w.Kursor.X - X) < 45) { yield return Tunggu(.15); if (!w.KursorAda || w.Pencuri != null) yield break; w.Curi(this); Ucap("Hihi! Kursormu kupungut 30 detik."); yield break; } // kursornya di lantai
            double naik = Math.Max(20, Y - (w.Kursor.Y + 80)); urusUdara = true; Vy = -Math.Sqrt(2 * G * naik) - 40; Di = null; Y -= 1; bool dapat = false; mau = P(0, .2, .2, .4, -.3, .5, 3.05, 0, 3.2, 0);
            while (Di == null) {
                if (!dapat) { Vx = Math.Max(-720, Math.Min(720, (w.Kursor.X - X) * 7)); if (w.KursorAda && w.Pencuri == null && Math.Abs(w.Kursor.X - X) < 36 && Math.Abs(Y - 80 - w.Kursor.Y) < 45) { dapat = true; Vx *= .3; w.Curi(this); Ucap("Hihi! Kursormu kupinjam 30 detik."); } }
                yield return null;
            }
            yield return Daratkan(); if (dapat) yield break;
        }
        memimpin = false; if (w.Pencuri == null && w.Disuruh != this) Ucap("Kursormu gesit banget!");
    }
    IEnumerator Kabur() {
        Catat("kabur"); double kata = 7;
        while (w.Pencuri == this && Di != null) {
            double awal = w.Waktu; int pilih = w.R.Next(5);
            if (pilih < 3) { double jauh = X > (Di.X0 + Di.X1) / 2 ? Di.X0 : Di.X1; yield return Pergi(jauh + w.Acak(-90, 90), true); } else if (pilih == 3) yield return Lompat(); else { laju = 22; for (int i = 0; i < 4 && Di != null; i++) { mau = P(.12, 0, .4, .7, -.3, .5, 2.7, .2, -.6, 1.2); yield return Tunggu(.13); mau = P(-.12, 0, .2, .3, -.3, .3, 2.3, .2, -.6, 1.2); yield return Tunggu(.13); } }
            kata -= w.Waktu - awal; if (kata < 0 && w.Pencuri == this) { kata = 8; var k = new[] { "Ringan banget!", "Kejar aku!", "Cocok jadi topi.", "Sebentar lagi, ya!" }; Ucap(k[w.R.Next(k.Length)]); } yield return Tunggu(.05);
        }
    }
    IEnumerator KejarMaling() {
        Catat("kejar maling"); var m = w.Pencuri; double sampai = w.Waktu + 4;
        while (w.Pencuri == m && m != null && Di != null && w.Waktu < sampai) { if (SatuPijakan(m)) { yield return Pergi(m.X - Math.Sign(m.X - X) * 24, true); mau = P(.35, 0, .4, .5, -.4, .3, 1.7, 0, 1.4, 0); laju = 26; } else yield return Lompat(); yield return Tunggu(.12); }
    }
    static void PanahKursor(DrawingContext d, Point p) {
        var g = new StreamGeometry(); using (var c = g.Open()) { c.BeginFigure(p, true, true); c.PolyLineTo(new[] { new Point(p.X, p.Y + 21), new Point(p.X + 5, p.Y + 16.5), new Point(p.X + 8.5, p.Y + 24), new Point(p.X + 12, p.Y + 22.5), new Point(p.X + 8.8, p.Y + 15), new Point(p.X + 15, p.Y + 14.5) }, true, true); }
        d.DrawGeometry(Warna("#ffffff"), Pena("#20242b", 2.2), g);
    }

    // ---------- senjata ----------
    IEnumerator Siapkan() { yield return Menggambar(.95); mau = Siaga; }
    public IEnumerator Memanah(Tokoh b) {
        memimpin = true; if (Math.Abs(b.X - X) < 150 && Di != null) { double kiri = b.X - 230, kanan = b.X + 230; yield return Pergi((X < b.X && kiri > Di.X0 + 10) || kanan > Di.X1 - 10 ? kiri : kanan, true); } if (Di == null) yield break;
        Hadap = b.X >= X ? 1 : -1; Beri(3); Catat("panah"); yield return Siapkan(); int kali = w.R.Next(2, 5);
        for (int i = 0; i < kali && Di != null && !b.Mati && !b.rebah; i++) {
            Hadap = b.X >= X ? 1 : -1; laju = 22; mau = P(-.08, 0, .35, .15, -.35, .1, 1.57, 0, 1.2, 1.9); yield return Tunggu(.5); if (Di == null || b.Mati) yield break;
            double dx = b.X - X - Hadap * 26, lama = Math.Max(.08, Math.Abs(dx) / 760), dy = b.Y - 40 - (Y - 50); w.Bendas.Add(new Peluru(this, 0, X + Hadap * 26, Y - 50, Hadap * 760, Math.Max(-900, Math.Min(900, dy / lama - 250 * lama)))); mau = P(-.12, 0, .35, .15, -.35, .1, 1.5, 0, -.5, .6);
            if (w.R.Next(5) < 3) b.Suruh(b.Hindar()); yield return Tunggu(.55);
        }
        senjataSisa = .6; memimpin = false; if (b.rebah && !b.ditolong && SatuPijakan(b)) yield return Tolong(b);
    }
    IEnumerator Hindar() { Catat("menghindar"); yield return Melompat(Math.Max(Di.X0 + 10, Math.Min(Di.X1 - 10, X + 30 * Hadap)), Y, true); }
    public IEnumerator LemparBom(Tokoh b) {
        memimpin = true; if (Math.Abs(b.X - X) < 170 && Di != null) { double kiri = b.X - 240, kanan = b.X + 240; yield return Pergi((X < b.X && kiri > Di.X0 + 10) || kanan > Di.X1 - 10 ? kiri : kanan, true); } if (Di == null) yield break;
        Hadap = b.X >= X ? 1 : -1; Beri(4); Catat("bom"); yield return Siapkan(); if (Di == null) yield break; laju = 24; mau = P(-.25, 0, .4, .3, -.3, .3, -2.4, .3, 1.2, .3); yield return Tunggu(.3); if (Di == null) yield break;
        Hadap = b.X >= X ? 1 : -1; laju = 50; mau = P(.3, 0, .5, .3, -.5, .1, 1.7, 0, -.7, .4); Senjata = 0; w.Bendas.Add(new Peluru(this, 1, X + Hadap * 20, Y - 62, Math.Max(-560, Math.Min(560, (b.X - X) / .95)), -430)); yield return Tunggu(.4);
        laju = 18; mau = P(.4, .3, .9, 1.4, .7, 1.4, 2.6, 2.2, 2.5, 2.2); yield return Tunggu(1.2); memimpin = false; if (b.rebah && !b.ditolong && SatuPijakan(b)) yield return Tolong(b);
    }
    public IEnumerator Ambil(Barang b) {
        yield return Pergi(b.X, true); if (Di == null || b.Mati || b.Pemegang != null || b.Diseret || Math.Abs(b.X - X) > 30 || Math.Abs(b.Y - Y) > 6) yield break;
        laju = 24; mau = Jongkok; yield return Tunggu(.25); if (Di == null || b.Pemegang != null || b.Mati) yield break; Bawaan = b; b.Pemegang = this; bawaanLama = 0; Catat("ambil senjata"); Ucap(new[] { "Wah, senjata baru!", "Ini buatanmu? Keren!", "Pas di tanganku." }[w.R.Next(3)]);
        for (int i = 0; i < 3 && Di != null; i++) { mau = P(-.1, -.2, .2, .1, -.2, .1, 2.9, .1, .3, 1.2); yield return Tunggu(.22); mau = P(.1, 0, .3, .3, -.3, .3, 1.7, .1, .3, 1.2); yield return Tunggu(.18); }
        var l = Terdekat(); if (l != null && Di != null) yield return Tarung(l, 1);
    }
    void GambarSenjata(DrawingContext d, Rangka r) {
        int s = Genggam; if (s == 0) return; var t = r.Tangan[0][2]; var v = t - r.Tangan[0][1]; double sudut = (Math.Atan2(v.Y, v.X) - (s == 3 ? 0 : Hadap * .55)) * 57.3; double q = s == 5 ? 1 : Math.Max(.05, senjataMuncul);
        d.PushTransform(new TranslateTransform(t.X, t.Y)); d.PushTransform(new RotateTransform(sudut)); d.PushTransform(new ScaleTransform(q, q));
        if (s == 1) { d.DrawLine(Pena("#20242b", 9), new Point(-5, 0), new Point(38, 0)); d.DrawLine(Pena("#20242b", 8), new Point(5, -8), new Point(5, 8)); d.DrawLine(Pena("#eef1f4", 5), new Point(6, 0), new Point(37, 0)); d.DrawLine(Pena("#7a4a2a", 4.5), new Point(-5, 0), new Point(3, 0)); d.DrawLine(Pena("#f5b82e", 4), new Point(5, -7), new Point(5, 7)); }
        else if (s == 2) { d.DrawLine(Pena("#20242b", 8), new Point(-6, 0), new Point(30, 0)); d.DrawLine(Pena("#7a4a2a", 4), new Point(-6, 0), new Point(28, 0)); d.DrawRoundedRectangle(Warna("#9aa3ad"), Pena("#20242b", 2.8), new Rect(23, -15, 16, 30), 4, 4); }
        else if (s == 3) {
            var g = new StreamGeometry(); using (var c = g.Open()) { c.BeginFigure(new Point(-8, -26), false, false); c.QuadraticBezierTo(new Point(14, 0), new Point(-8, 26), true, true); } d.DrawGeometry(null, Pena("#20242b", 7.5), g); d.DrawGeometry(null, Pena("#7a4a2a", 3.8), g);
            bool tarik = kini[7] < .3 && kini[9] > 1.2 && kini[8] > .8; var tali = new[] { new Point(-8, -26), new Point(tarik ? -20 : -8, 0), new Point(-8, 26) }; Garis(d, Pena("#20242b", 1.6), tali); if (tarik) Peluru.Anak(d, 12);
        }
        else if (s == 4) { d.PushTransform(new TranslateTransform(8, 0)); Peluru.Bom(d, false); d.Pop(); }
        else Bawaan.DiTangan(d, Hadap < 0);
        d.Pop(); d.Pop(); d.Pop(); if (q < 1) Pensil(d, t + new Vector(Math.Cos(sudut / 57.3), Math.Sin(sudut / 57.3)) * 36 * q, 28);
    }

    // ---------- pengguna ----------
    /// Tos dengan kursor pengguna.
    public IEnumerator TosPengguna() {
        Catat("tos pengguna"); Hadap = w.Kursor.X >= X ? 1 : -1; laju = 26; mau = P(-.1, 0, .25, .3, -.3, .2, .3, 1.5, -.2, .4); yield return Tunggu(.16); mau = P(.05, -.15, .2, .1, -.25, .05, 2.6, .05, -.5, .4); laju = 45; yield return Tunggu(.09); efek.Add(new double[] { 0, Hadap * 14, -80, 0 }); Hati(-Hadap * 12, -76);
        if (C.Sifat != 5) Ucap(new[] { "Tos!", "Mantap!", "Lagi, lagi!" }[w.R.Next(3)]); yield return Tunggu(.5); laju = 16; if (Di != null) yield return Melompat(X, Y, C.Sifat == 1);
    }
    public IEnumerator TidurSebentar() { Catat("tidur"); mau = Duduk; yield return Tunggu(.8); tidur = 1; mau = P(.25, .7, 1.62, .15, 1.45, .3, .5, .3, .35, .3); double t = 7; while (t > 0 && Di != null) { t -= dt; yield return null; } tidur = 0; mau = Jongkok; yield return Tunggu(.3); }
    public IEnumerator DudukSebentar() { Catat("duduk"); laju = 12; double t = 5; while (t > 0 && Di != null) { t -= dt; double s = Math.Sin(w.Waktu * 2.4 + X) * .08; mau = P(-.12 + s, .1, 1.62, .15 + s, 1.45, .3, -.5, .1, -.35, .1); yield return null; } laju = 16; }
    public IEnumerator Lari() { Catat("lari"); for (int i = 0; i < 3 && Di != null; i++) yield return Pergi(i % 2 == 0 ? Di.X1 - w.Acak(12, 120) : Di.X0 + w.Acak(12, 120), true); }
}
