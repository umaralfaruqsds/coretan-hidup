// Kebutuhan badan dan perasaan. Angkanya sungguh dihitung; yang tampak di desktop dan di rumah 3D berasal dari sini.
using System; using System.Collections; using System.Collections.Generic; using System.Linq; using System.Windows; using System.Windows.Media;

public partial class Dunia {
    /// Hidup tenang seperti orang biasa: tidak ada yang berkelahi, mencuri, atau berlarian tanpa alasan. Yang diminta pengguna tetap dikerjakan.
    public bool Tenang;
}

public partial class Tokoh {
    // lapar, haus, capek, kotor, bosan: 0 = tidak sama sekali, 1 = sangat
    public readonly double[] Rasa = new double[5]; static readonly double[] naik = { 1 / 660.0, 1 / 420.0, 1 / 900.0, 1 / 1000.0, 1 / 300.0 };
    static readonly int[] kodeRawat = { 3, 4, 6, 5 }; static readonly double[] lamaRawat = { 24, 13, 70, 22 };
    /// 0 bebas, 3 makan, 4 minum, 5 mandi, 6 tidur sebentar, 7 main HP, 8 main laptop, 9 membaca buku. Nomornya sama dengan di rumah3d/src/sambung.rs.
    public int Kegiatan; int paksa = -1; double jedaUrus, sendiri, emosiSampai = -1; int emosi;
    public static readonly string[] NamaKegiatan = { "", "", "", "makan", "minum", "mandi", "tidur sebentar", "main HP", "main laptop", "baca buku" };
    /// Urutannya sama dengan di rumah3d/src/sambung.rs.
    public static readonly string[] NamaEmosi = { "tenang", "senang", "sedih", "kesal", "kaget", "cemas", "malu", "bangga", "bosan", "mengantuk", "kesepian", "sayang", "lapar", "haus", "segar", "gerah" };
    public string Lakon { get { return Kegiatan == 6 && DateTime.Now.Hour >= 10 && DateTime.Now.Hour < 17 ? "tidur siang" : Kegiatan > 0 ? NamaKegiatan[Kegiatan] : TidurDalam ? "tidur" : NamaEmosi[Emosi]; } }
    /// Semua kebutuhan terpenuhi (dipakai tes).
    public void Segarkan() { Array.Clear(Rasa, 0, 5); }
    void AwaliRasa() { for (int i = 0; i < 5; i++) Rasa[i] = w.Acak(.05, .45); }
    void Tubuh() {
        if (!w.Asal.AdaRumah || IkutBalok) return; bool lelap = tidur > 0 || TidurDalam; for (int i = 0; i < 5; i++) { double n = naik[i] * (lelap ? i == 2 ? -14 : i > 2 ? 0 : .35 : i == 2 && Math.Abs(Vx) > 60 ? 2 : 1); Rasa[i] = Math.Max(0, Math.Min(1, Rasa[i] + n * dt)); }
        bool berteman = lelap || w.Tokohs.Any(t => t != this && !t.Dihapus && (DiRumah >= 0 ? t.DiRumah == DiRumah : t.DiRumah < 0 && Math.Abs(t.X - X) < 260 && Math.Abs(t.Y - Y) < 120)); sendiri = berteman ? 0 : sendiri + dt;
    }
    /// Perasaan sesaat karena sebuah kejadian; sesudahnya kembali mengikuti keadaan badan.
    public void Rasakan(int e, double lama) { emosi = e; emosiSampai = w.Waktu + lama; }
    public int Emosi { get {
        if (w.Waktu < emosiSampai) return emosi; if (!w.Asal.AdaRumah) return 0; if (Rasa[0] > .7) return 12; if (Rasa[1] > .7) return 13; if (Rasa[2] > .7) return 9; if (Rasa[3] > .75) return 15; if (sendiri > 100) return 10; if (Rasa[4] > .75) return 8; return Rasa.Max() < .3 ? 1 : 0;
    } }
    void Tersentuh(string s) {
        if (s == "tos" || s == "sepak bola" || s == "sambut" || s == "lambai" || s == "ngobrol" || s == "tos pengguna" || s == "gambar bola") Rasakan(1, 9); else if (s == "peluk") Rasakan(11, 10); else if (s == "dipegang" || s == "bom") Rasakan(4, 4); else if (s == "khawatir" || s == "menghindar") Rasakan(5, 7); else if (s == "terpental") Rasakan(3, 9); else if (s == "rumah jadi" || s == "gambar tangga" || s == "menolong") Rasakan(7, 9); else if (s == "mengintip dari folder" || s == "keluar dari folder") Rasakan(6, 7);
        if (s == "sepak bola" || s == "ngobrol" || s == "tos" || s == "duduk berdua") Rasa[4] = Math.Max(0, Rasa[4] - .2);
    }

    int Perlu(double batas) { if (paksa >= 0) return paksa; int k = -1; for (int i = 0; i < 4; i++) if (Rasa[i] > batas && (i != 2 || w.Waktu > terjaga) && (k < 0 || Rasa[i] > Rasa[k])) k = i; return k; }
    Rumah RumahSinggah() { if (!w.AdaRumah) return null; return RumahKu() ?? w.Rumahs.FirstOrDefault(r => r.BisaDimasuki && w.Penghuni(r.Ke).Count() < 3); }
    /// Lapar, haus, gerah, atau capek: pulang dan mengurus diri. Yang belum punya rumah menumpang di rumah teman.
    IEnumerator Mengurus(Rumah r) {
        if (Y < w.Lantai - 5 && cobaTurun++ < 6) { yield return Jalankan(new Langkah { Apa = "turun" }); if (Di != null && Y < w.Lantai - 5) { Y += 4; Di = null; } yield break; } cobaTurun = 0; jedaUrus = w.Waktu + 30; if (Y < w.Lantai - 5) yield break;
        int k = Perlu(.75); if (k >= 0 && w.Tokohs.All(t => t == this || !w.Bendas.OfType<Balon>().Any(b => b.Siapa == t && !b.Mati))) Ucap(new[] { new[] { "Lapar. Aku pulang makan dulu.", "Perutku bunyi. Makan dulu, ya." }, new[] { "Haus. Mau minum dulu.", "Minum dulu, ah." }, new[] { "Capek. Mau rebahan sebentar.", "Mataku berat. Tidur sebentar, ya." }, new[] { "Gerah. Aku mandi dulu.", "Sudah waktunya mandi." } }[k][w.R.Next(2)]);
        yield return MasukKe(r, false, 6);
    }
    /// Disuruh pengguna: 0 makan, 1 minum, 2 tidur sebentar, 3 mandi.
    public void Rawat(int k) { if (w.Ke > 0 && w.Asal.Rumahs.Any(x => x.BisaDimasuki)) { paksa = k; Ucap("Aku pulang dulu lewat pintu."); return; } var r = RumahSinggah(); if (r == null) { Ucap("Rumahnya belum jadi."); return; } paksa = k; if (DiRumah < 0) Pulang(r.Ke); }
    /// Pengguna melakukannya sendiri di rumah 3D sebagai tokoh ini.
    public void Dirawat(int k) { if (DiRumah >= 0) { Rasa[k] = Math.Max(0, Rasa[k] - .11); Rasakan(k == 3 ? 14 : 1, 12); } }
    public void SebutKabar() {
        var s = new[] { "lapar", "haus", "capek", "gerah", "bosan" }.Where((x, i) => Rasa[i] > .5).Select(Kata.T).ToList(); int e = Emosi; Ucap(s.Count == 0 ? "Aku baik-baik saja. Lagi " + Kata.T(NamaEmosi[e]) + "." : "Aku agak " + (s.Count == 1 ? s[0] : string.Join(", ", s.Take(s.Count - 1)) + Kata.T(" dan ") + s.Last()) + ".");
    }

    int kegKe = -1; double kegSampai, jedaKeg;
    /// Satu detak kegiatan di dalam rumah. Benar selama masih ada yang dikerjakan.
    bool Berkegiatan(bool pemilik) {
        if (Kegiatan == 0) {
            if (w.Waktu < jedaKeg) return true; int k = Perlu(.55); if (k == 2 && !pemilik && paksa < 0 && Rasa[2] > .75 && RumahKu() != null) return false; /* capek di rumah teman: pulang ke rumah sendiri */ if (k == 2 && !pemilik && paksa != 2 || k == 3 && w.Tokohs.Any(t => t != this && t.DiRumah == DiRumah && t.Kegiatan == 5)) k = -1; /* baknya cuma satu */ kegKe = k;
            if (k >= 0) { Kegiatan = kodeRawat[k]; kegSampai = w.Waktu + lamaRawat[k]; if (k == 2) TidurDalam = true; Catat(NamaKegiatan[Kegiatan]); } else { if (w.R.Next(4) == 0 && Rasa[4] < .5) { jedaKeg = w.Waktu + w.Acak(8, 16); return false; } Kegiatan = 7 + w.R.Next(3); kegKe = 4; kegSampai = w.Waktu + w.Acak(22, 40); Catat(NamaKegiatan[Kegiatan]); }
        }
        double lama = kegKe == 4 ? 26 : lamaRawat[kegKe]; Rasa[kegKe] = Math.Max(0, Rasa[kegKe] - (1.15 / lama + naik[kegKe]) * dt);
        if (w.Waktu > kegSampai || (kegKe == 2 && paksa != 2 && w.Waktu < terjaga)) { int k = kegKe; if (k < 4) Rasa[k] = Math.Min(Rasa[k], .05); if (paksa == k) paksa = -1; Berhenti(); jedaKeg = w.Waktu + 1.5; Rasakan(k == 3 || k == 2 ? 14 : 1, 25); }
        return Kegiatan != 0 && kegKe < 4;
    }
    void Berhenti() { if (Kegiatan == 6) TidurDalam = false; Kegiatan = 0; kegKe = -1; }

    /// Dua teman mengobrol: bergantian bicara, yang satu mengangguk.
    public IEnumerator Ngobrol(Tokoh b) {
        Ajak(b); yield return Dekati(b, 46); if (!Bisa(b)) yield break; Catat("ngobrol"); b.Rasakan(1, 9); laju = b.laju = 10; double t = w.Acak(6, 11); bool aku = true; double ganti = 0;
        while (t > 0 && Bisa(b)) { t -= dt; ganti -= dt; if (ganti <= 0) { ganti = w.Acak(1.4, 2.6); aku = !aku; } double s = Math.Sin(w.Waktu * 5.2), c = Math.Sin(w.Waktu * 3.1); var bicara = P(-.02 + .02 * c, .03 + .04 * s, .13, .06, -.13, .1, .75 + .3 * s, 1.2 + .25 * c, -.15, .4); var dengar = P(.02, .1 + .07 * Math.Max(0, c), .1, .05, -.14, .1, .1, .2, -.12, .3); mau = aku ? bicara : dengar; b.mau = aku ? dengar : bicara; yield return null; }
        laju = 16; if (b.Di != null) b.laju = 16; mau = Diri;
    }
    /// Alis dan mulut kecil di wajah; `m` titik di antara kedua mata.
    void Wajah(DrawingContext d, Point m, Vector atas, Vector samping, bool pejam) {
        int e = Emosi; if (!C.Mata || tidur > 0 || e == 0 && !pejam) { if (e == 0 && C.Mata && tidur <= 0) d.DrawLine(new Pen(mataKuas, 1.3), m - atas * 5.4 - samping * 1.8, m - atas * 5.4 + samping * 1.8); return; }
        var p = new Pen(mataKuas, 1.5) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round }; var u = m - atas * 5.2;
        if (e == 4 || e == 9) d.DrawEllipse(mataKuas, null, u - atas * .4, e == 4 ? 1.7 : 1.4, e == 4 ? 2.2 : 1.5); else { double k = e == 1 || e == 7 || e == 11 || e == 14 ? -2 : e == 6 ? -1 : e == 8 ? 0 : 1.7; var a = u - samping * 3; var b = u + samping * 3; var g = new StreamGeometry(); using (var c = g.Open()) { c.BeginFigure(a + atas * (-k * .5), false, false); c.QuadraticBezierTo(u + atas * k, b + atas * (-k * .5), true, true); } d.DrawGeometry(null, p, g); }
        double miring = e == 3 ? -1.3 : e == 2 || e == 5 || e == 10 || e == 12 || e == 13 ? 1.2 : 0; if (miring != 0 || e == 4) foreach (var s in new[] { -1, 1 }) d.DrawLine(p, m + samping * s * 1.6 + atas * (4.4 + miring), m + samping * s * 5 + atas * (4.4 - miring + (e == 4 ? 1 : 0)));
        if (e == 6 || e == 11) foreach (var s in new[] { -1, 1 }) d.DrawEllipse(Warna("#99ff7d9c"), null, m + samping * s * 6 - atas * 3.2, 2, 1.3); if (e == 2 || e == 10) d.DrawEllipse(Warna("#7fc4f2"), null, m + samping * 4.4 - atas * (2.6 + w.Waktu * 1.6 % 3), 1.2, 1.8); if (e == 5 || e == 15) d.DrawEllipse(Warna("#7fc4f2"), null, m + samping * 8 + atas * 5, 1.4, 2.2);
    }
}
