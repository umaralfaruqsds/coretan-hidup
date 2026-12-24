// Lapisan tinta di kertas: titik-titik warna plus peta "bisa diinjak". Tidak tahu apa pun tentang jendela.
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

public class Tinta {
    public const int L = 1280, T = 720, Dasar = 712; const int Paling = 30;
    readonly int[] px = new int[L * T]; readonly byte[] pijak = new byte[L * T]; public readonly WriteableBitmap Gambar = new WriteableBitmap(L, T, 96, 96, PixelFormats.Pbgra32, null);
    readonly List<byte[]> mundur = new List<byte[]>(), maju = new List<byte[]>(); List<Plat> lama = new List<Plat>(); int nomor = 1; public bool Berubah = true;
    public bool BisaMundur { get { return mundur.Count > 0; } } public bool BisaMaju { get { return maju.Count > 0; } }
    public bool Kosong { get { return px.All(p => p == 0); } }
    public int Titik(int x, int y) { return px[y * L + x]; }

    static Int32Rect Batas(double x0, double y0, double x1, double y1) { int a = Math.Max(0, (int)Math.Floor(x0)), b = Math.Max(0, (int)Math.Floor(y0)), c = Math.Min(L, (int)Math.Ceiling(x1) + 1), d = Math.Min(T, (int)Math.Ceiling(y1) + 1); return new Int32Rect(a, b, Math.Max(0, c - a), Math.Max(0, d - b)); }
    void Tampil(Int32Rect r) { Berubah = true; if (r.Width > 0 && r.Height > 0) Gambar.WritePixels(r, px, L * 4, r.X, r.Y); }
    /// Warna c (premultiplied, buram) menimpa titik i setebal t (0..1).
    void Timpa(int i, Color c, double t) {
        int p = px[i]; double s = 1 - t; int a = (int)(((p >> 24) & 255) * s + 255 * t + .5), r = (int)(((p >> 16) & 255) * s + c.R * t + .5), g = (int)(((p >> 8) & 255) * s + c.G * t + .5), b = (int)((p & 255) * s + c.B * t + .5); px[i] = a << 24 | Math.Min(a, r) << 16 | Math.Min(a, g) << 8 | Math.Min(a, b);
    }
    /// Goresan bulat dari a ke b. Warna null berarti menghapus.
    public void Gores(Point a, Point b, double jari, Color? c) {
        var r = Batas(Math.Min(a.X, b.X) - jari - 1, Math.Min(a.Y, b.Y) - jari - 1, Math.Max(a.X, b.X) + jari + 1, Math.Max(a.Y, b.Y) + jari + 1); double dx = b.X - a.X, dy = b.Y - a.Y, n = dx * dx + dy * dy;
        for (int y = r.Y; y < r.Y + r.Height; y++) for (int x = r.X; x < r.X + r.Width; x++) {
            double t = n == 0 ? 0 : Math.Max(0, Math.Min(1, ((x - a.X) * dx + (y - a.Y) * dy) / n)), ex = x - a.X - dx * t, ey = y - a.Y - dy * t, tebal = jari + .5 - Math.Sqrt(ex * ex + ey * ey); if (tebal <= 0) continue; tebal = Math.Min(1, tebal); int i = y * L + x;
            if (c.HasValue) { Timpa(i, c.Value, tebal); if (tebal > .5) pijak[i] = 1; }
            else { int p = px[i]; double s = 1 - tebal; px[i] = tebal >= .99 ? 0 : (int)(((p >> 24) & 255) * s) << 24 | (int)(((p >> 16) & 255) * s) << 16 | (int)(((p >> 8) & 255) * s) << 8 | (int)((p & 255) * s); if (tebal > .5) pijak[i] = 0; }
        }
        Tampil(r);
    }
    /// Titik-titik garis tepi untuk 0 garis, 1 kotak, 2 lingkaran.
    public static Point[] Bentuk(int jenis, Point a, Point b) {
        if (jenis == 0) return new[] { a, b }; if (jenis == 1) return new[] { a, new Point(b.X, a.Y), b, new Point(a.X, b.Y), a };
        double x = (a.X + b.X) / 2, y = (a.Y + b.Y) / 2, l = Math.Abs(a.X - b.X) / 2, t = Math.Abs(a.Y - b.Y) / 2; return Enumerable.Range(0, 73).Select(i => new Point(x + Math.Cos(i * Math.PI / 36) * l, y + Math.Sin(i * Math.PI / 36) * t)).ToArray();
    }
    public void Lukis(Point[] t, double jari, Color c) { for (int i = 1; i < t.Length; i++) Gores(t[i - 1], t[i], jari, c); }
    /// Menuang warna ke daerah tertutup. Warna tuangan tidak bisa diinjak, hanya garisnya.
    public void Isi(int x, int y, Color c, double paling = 1) {
        if (x < 0 || y < 0 || x >= L || y >= T) return; int asal = px[y * L + x], baru = 255 << 24 | c.R << 16 | c.G << 8 | c.B; if (asal == baru) return;
        var sudah = new bool[L * T]; var antre = new Stack<int>(); Func<int, bool> cocok = i => { if (sudah[i]) return false; int p = px[i]; return Math.Abs(((p >> 24) & 255) - ((asal >> 24) & 255)) < 70 && Math.Abs(((p >> 16) & 255) - ((asal >> 16) & 255)) < 70 && Math.Abs(((p >> 8) & 255) - ((asal >> 8) & 255)) < 70 && Math.Abs((p & 255) - (asal & 255)) < 70; };
        antre.Push(y * L + x); var daerah = new List<int>();
        while (antre.Count > 0) {
            int i = antre.Pop(); if (!cocok(i)) continue; int baris = i / L * L, a = i, b = i; while (a > baris && cocok(a - 1)) a--; while (b < baris + L - 1 && cocok(b + 1)) b++;
            for (int k = a; k <= b; k++) { sudah[k] = true; daerah.Add(k); } for (int s = -L; s <= L; s += 2 * L) if (baris + s >= 0 && baris + s < L * T) { bool tadi = false; for (int k = a + s; k <= b + s; k++) { bool ya = cocok(k); if (ya && !tadi) antre.Push(k); tadi = ya; } }
        }
        if (daerah.Count > paling * L * T) return; // bocor: garisnya tidak tertutup
        foreach (int i in daerah) px[i] = baru;
        foreach (int i in daerah) { int cx = i % L; foreach (int j in new[] { cx > 0 ? i - 1 : -1, cx < L - 1 ? i + 1 : -1, i - L, i + L }) if (j >= 0 && j < L * T && !sudah[j]) { sudah[j] = true; int p = px[j], a = (p >> 24) & 255; if (a == 255) continue; double s = (255 - a) / 255.0; px[j] = 255 << 24 | Math.Min(255, (int)(((p >> 16) & 255) + c.R * s)) << 16 | Math.Min(255, (int)(((p >> 8) & 255) + c.G * s)) << 8 | Math.Min(255, (int)((p & 255) + c.B * s)); } }
        Tampil(new Int32Rect(0, 0, L, T));
    }
    /// Menempelkan gambar vektor (tulisan) atau foto. pijakGelap: hanya titik gelap yang bisa diinjak.
    public void Tempel(DrawingVisual v, bool pijakGelap) {
        var rtb = new RenderTargetBitmap(L, T, 96, 96, PixelFormats.Pbgra32); rtb.Render(v); var s = new int[L * T]; rtb.CopyPixels(s, L * 4, 0);
        for (int i = 0; i < s.Length; i++) {
            int q = s[i], a = (q >> 24) & 255; if (a == 0) continue; int p = px[i], k = 255 - a; px[i] = Math.Min(255, a + ((p >> 24) & 255) * k / 255) << 24 | Math.Min(255, ((q >> 16) & 255) + ((p >> 16) & 255) * k / 255) << 16 | Math.Min(255, ((q >> 8) & 255) + ((p >> 8) & 255) * k / 255) << 8 | Math.Min(255, (q & 255) + (p & 255) * k / 255);
            if (a > 128) pijak[i] = (byte)(!pijakGelap || ((q >> 16) & 255) * .3 + ((q >> 8) & 255) * .59 + (q & 255) * .11 < 105 ? 1 : 0);
        }
        Tampil(new Int32Rect(0, 0, L, T));
    }
    /// Memotong gambar di dalam kotak dari kertas. Null kalau tidak ada apa-apa di sana.
    public BitmapSource Potong(Rect k, out Rect isi) {
        var r = Batas(k.X, k.Y, k.Right, k.Bottom); int a = L, b = T, c = -1, d = -1; for (int y = r.Y; y < r.Y + r.Height; y++) for (int x = r.X; x < r.X + r.Width; x++) if (((px[y * L + x] >> 24) & 255) > 20) { a = Math.Min(a, x); c = Math.Max(c, x); b = Math.Min(b, y); d = Math.Max(d, y); }
        isi = Rect.Empty; if (c < 0 || c - a + d - b < 10) return null; int l = c - a + 1, t = d - b + 1; var s = new int[l * t]; for (int y = 0; y < t; y++) for (int x = 0; x < l; x++) { int i = (y + b) * L + x + a; s[y * l + x] = px[i]; px[i] = 0; pijak[i] = 0; }
        var g = BitmapSource.Create(l, t, 96, 96, PixelFormats.Pbgra32, null, s, l * 4); g.Freeze(); isi = new Rect(a, b, l, t); Tampil(new Int32Rect(a, b, l, t)); return g;
    }
    public void Bersih() { Array.Clear(px, 0, px.Length); Array.Clear(pijak, 0, pijak.Length); Tampil(new Int32Rect(0, 0, L, T)); }

    // ---------- mundur, maju, simpan ----------
    public byte[] Bungkus() { var m = new MemoryStream(); using (var z = new DeflateStream(m, CompressionLevel.Fastest, true)) { var b = new byte[px.Length * 4]; Buffer.BlockCopy(px, 0, b, 0, b.Length); z.Write(b, 0, b.Length); z.Write(pijak, 0, pijak.Length); } return m.ToArray(); }
    public bool Buka(byte[] data) {
        var b = new byte[px.Length * 4 + pijak.Length]; int n = 0; try { using (var z = new DeflateStream(new MemoryStream(data), CompressionMode.Decompress)) while (n < b.Length) { int k = z.Read(b, n, b.Length - n); if (k == 0) break; n += k; } } catch (InvalidDataException) { return false; }
        if (n != b.Length) return false; Buffer.BlockCopy(b, 0, px, 0, px.Length * 4); Buffer.BlockCopy(b, px.Length * 4, pijak, 0, pijak.Length); Tampil(new Int32Rect(0, 0, L, T)); return true;
    }
    public void Ingat() { mundur.Add(Bungkus()); if (mundur.Count > Paling) mundur.RemoveAt(0); maju.Clear(); }
    public void Lupakan() { if (mundur.Count > 0) mundur.RemoveAt(mundur.Count - 1); }
    static byte[] Cabut(List<byte[]> d) { var x = d[d.Count - 1]; d.RemoveAt(d.Count - 1); return x; }
    public void Mundur() { if (!BisaMundur) return; maju.Add(Bungkus()); Buka(Cabut(mundur)); }
    public void Maju() { if (!BisaMaju) return; mundur.Add(Bungkus()); Buka(Cabut(maju)); }

    // ---------- pijakan ----------
    class Jalur { public int X0, X1, Awal, Akhir; public double Jumlah; public int N; }
    /// Tepi atas garis yang cukup datar. Garis miring menjadi anak tangga.
    public List<Plat> Pijakan() {
        const int S = 4; var jadi = new List<Jalur>(); var hidup = new List<Jalur>();
        for (int x = 0; x < L; x += S) {
            var lanjut = new List<Jalur>();
            for (int y = 60; y < Dasar - 14; y++) {
                int i = y * L + x; if (pijak[i] == 0 || pijak[i - L] != 0 || pijak[i - 2 * L] != 0) continue;
                var j = hidup.Where(h => Math.Abs(h.Akhir - y) <= 5 && Math.Abs(h.Awal - y) <= 13).OrderBy(h => Math.Abs(h.Akhir - y)).FirstOrDefault(); if (j != null) hidup.Remove(j); else j = new Jalur { X0 = x, Awal = y };
                j.X1 = x + S; j.Akhir = y; j.Jumlah += y; j.N++; lanjut.Add(j); y += 3;
            }
            jadi.AddRange(hidup); hidup = lanjut;
        }
        jadi.AddRange(hidup); var baru = new List<Plat>(); var sisa = lama.ToList();
        foreach (var j in jadi.Where(h => h.X1 - h.X0 >= 28).OrderByDescending(h => h.X1 - h.X0).Take(70)) {
            double y = Math.Round(j.Jumlah / j.N); var p = sisa.Where(q => Math.Abs(q.Y - y) < 7 && q.X1 > j.X0 && q.X0 < j.X1).OrderByDescending(q => Math.Min(q.X1, j.X1) - Math.Max(q.X0, j.X0)).FirstOrDefault(); if (p != null) sisa.Remove(p); // pijakan yang sama tetap bernomor sama, jadi yang berdiri tidak kaget
            baru.Add(new Plat { Id = p != null ? p.Id : (IntPtr)(nomor++), X0 = j.X0, X1 = j.X1, Y = y });
        }
        lama = baru.ToList(); Berubah = false; return baru;
    }
}
