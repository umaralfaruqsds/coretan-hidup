//! Menggambar pintu kayu 3D untuk Coretan Hidup dengan melacak cahaya (path tracing). Hanya dipakai saat membangun; hasilnya pintu.rgba.
//! Pakai: pintu <berkas keluar> <jumlah gambar> <sinar per titik> <lebar> <tinggi>
//! Sumbu pintu: u = ke kanan sepanjang ambang, y = ke atas, n = ke luar, ke arah penonton. Satuannya meter.
use std::f32::consts::PI;
use std::ops::*;
#[derive(Clone, Copy, PartialEq)] struct V(f32, f32, f32);
impl Add for V { type Output = V; fn add(self, o: V) -> V { V(self.0 + o.0, self.1 + o.1, self.2 + o.2) } }
impl Sub for V { type Output = V; fn sub(self, o: V) -> V { V(self.0 - o.0, self.1 - o.1, self.2 - o.2) } }
impl Mul for V { type Output = V; fn mul(self, o: V) -> V { V(self.0 * o.0, self.1 * o.1, self.2 * o.2) } }
impl Mul<f32> for V { type Output = V; fn mul(self, o: f32) -> V { V(self.0 * o, self.1 * o, self.2 * o) } }
impl V { fn d(self, o: V) -> f32 { self.0 * o.0 + self.1 * o.1 + self.2 * o.2 } fn n(self) -> V { self * (1.0 / self.d(self).sqrt()) } fn x(self, o: V) -> V { V(self.1 * o.2 - self.2 * o.1, self.2 * o.0 - self.0 * o.2, self.0 * o.1 - self.1 * o.0) } }
struct R(u32); impl R { fn f(&mut self) -> f32 { self.0 ^= self.0 << 13; self.0 ^= self.0 >> 17; self.0 ^= self.0 << 5; (self.0 >> 8) as f32 / 16777216.0 } }
fn hash(x: i32, y: i32, z: i32) -> f32 { let mut h = (x.wrapping_mul(374761393) ^ y.wrapping_mul(668265263) ^ z.wrapping_mul(1274126177)) as u32; h = (h ^ (h >> 13)).wrapping_mul(1274126177); ((h ^ (h >> 16)) & 0xffffff) as f32 / 16777216.0 }
fn bising(p: V) -> f32 { let (i, j, k) = (p.0.floor(), p.1.floor(), p.2.floor()); let s = |t: f32| t * t * (3.0 - 2.0 * t); let (a, b, c) = (s(p.0 - i), s(p.1 - j), s(p.2 - k)); let h = |x, y, z| hash(i as i32 + x, j as i32 + y, k as i32 + z); let l = |a: f32, b: f32, t: f32| a + (b - a) * t; l(l(l(h(0, 0, 0), h(1, 0, 0), a), l(h(0, 1, 0), h(1, 1, 0), a), b), l(l(h(0, 0, 1), h(1, 0, 1), a), l(h(0, 1, 1), h(1, 1, 1), a), b), c) }
fn awan(p: V) -> f32 { bising(p) * 0.55 + bising(p * 2.1 + V(7.3, 1.1, 4.2)) * 0.3 + bising(p * 4.3 + V(2.3, 9.1, 3.2)) * 0.15 }
const W: f32 = 0.55; const B: f32 = 0.10; const T: f32 = 2.15; const MIRING: f32 = 0.68;
#[derive(Clone, Copy)] enum Bahan { Kayu(bool), Kusen(bool), Kuningan, Batu, Papan, Tembok, Karpet, Cahaya, Bingkai, Lukisan }
#[derive(Clone, Copy)] struct Kotak { a: V, b: V, m: Bahan }
struct Kena { t: f32, n: V, p: V, m: Bahan }
fn kotak(o: V, d: V, k: &Kotak, dekat: f32) -> Option<(f32, V)> {
    let i = V(1.0 / d.0, 1.0 / d.1, 1.0 / d.2); let p = (k.a - o) * i; let q = (k.b - o) * i; let mn = V(p.0.min(q.0), p.1.min(q.1), p.2.min(q.2)); let mx = V(p.0.max(q.0), p.1.max(q.1), p.2.max(q.2)); let a = mn.0.max(mn.1).max(mn.2); let b = mx.0.min(mx.1).min(mx.2); if a > b || a < 1e-4 || a > dekat { return None; }
    Some((a, if a == mn.0 { V(-d.0.signum(), 0.0, 0.0) } else if a == mn.1 { V(0.0, -d.1.signum(), 0.0) } else { V(0.0, 0.0, -d.2.signum()) }))
}
/// Tepi yang sedikit membulat, supaya menangkap cahaya seperti kayu sungguhan.
fn tumpul(p: V, n: V, k: &Kotak, r: f32) -> V { let mut m = n; let e = |x: f32, a: f32, b: f32, s: f32| -> f32 { if s != 0.0 { return 0.0; } let r = r.min((b - a) * 0.3); if x - a < r { -(1.0 - (x - a) / r) } else if b - x < r { 1.0 - (b - x) / r } else { 0.0 } }; m = m + V(e(p.0, k.a.0, k.b.0, n.0), e(p.1, k.a.1, k.b.1, n.1), e(p.2, k.a.2, k.b.2, n.2)) * 0.8; m.n() }
fn bola(o: V, d: V, c: V, r: f32, gepeng: f32) -> Option<(f32, V)> { let s = V(1.0, 1.0, 1.0 / gepeng); let (o2, d2) = ((o - c) * s, d * s); let (a, b, e) = (d2.d(d2), o2.d(d2), o2.d(o2) - r * r); let q = b * b - a * e; if q < 0.0 { return None; } let t = (-b - q.sqrt()) / a; if t < 1e-4 { return None; } Some((t, ((o2 + d2 * t) * s).n())) }
fn k(a: V, b: V, m: Bahan) -> Kotak { Kotak { a, b, m } }
struct Adegan { luar: Vec<Kotak>, daun: Vec<Kotak>, dalam: Vec<Kotak>, c: f32, s: f32 }
fn adegan(sudut: f32) -> Adegan {
    use Bahan::*; let (o, i) = (W + 0.18, W);
    let mut luar = vec![k(V(-o - 0.07, 0.0, -0.2), V(o + 0.07, B, 0.34), Batu), k(V(-o, B, -0.16), V(-i, T, 0.06), Kusen(true)), k(V(i, B, -0.16), V(o, T, 0.06), Kusen(true)), k(V(-o, T, -0.16), V(o, T + 0.25, 0.06), Kusen(false)), k(V(-o - 0.07, T + 0.25, -0.18), V(o + 0.07, T + 0.33, 0.13), Kusen(false)), k(V(-o - 0.03, T + 0.215, -0.17), V(o + 0.03, T + 0.25, 0.095), Kusen(false)), k(V(-0.2, T + 0.015, 0.06), V(0.2, T + 0.2, 0.078), Kuningan)];
    for s in [-1.0f32, 1.0] { let (a, b) = (s * (W + 0.045), s * (W + 0.135)); luar.push(k(V(a.min(b), B + 0.24, 0.06), V(a.max(b), T - 0.03, 0.082), Kusen(true))); let (a, b) = (s * (W + 0.0), s * (W + 0.195)); luar.push(k(V(a.min(b) + 0.004, B, 0.06), V(a.max(b) - 0.004, B + 0.2, 0.098), Kusen(true))); }
    // daun pintu, dalam sumbunya sendiri: engsel di u = 0
    let (l, t0, t1, tb) = (2.0 * W - 0.012, B + 0.008, T - 0.006, 0.05); let mut daun = vec![k(V(0.0, t0, 0.0), V(0.13, t1, tb), Kayu(true)), k(V(l - 0.13, t0, 0.0), V(l, t1, tb), Kayu(true)), k(V(0.13, t0, 0.013), V(l - 0.13, t1, tb - 0.013), Kayu(true))];
    let baris = [t0, t0 + 0.24, 0.98, 1.12, t1 - 0.14, t1]; for r in 0..3 { daun.push(k(V(0.13, baris[r * 2], 0.0), V(l - 0.13, baris[r * 2 + 1], tb), Kayu(false))); } daun.push(k(V(l / 2.0 - 0.05, t0, 0.001), V(l / 2.0 + 0.05, t1, tb - 0.001), Kayu(true)));
    for (y0, y1) in [(baris[1], baris[2]), (baris[3], baris[4])] { for (x0, x1) in [(0.13, l / 2.0 - 0.05), (l / 2.0 + 0.05, l - 0.13)] { daun.push(k(V(x0 + 0.045, y0 + 0.045, 0.004), V(x1 - 0.045, y1 - 0.045, tb - 0.004), Kayu(true))); } }
    daun.push(k(V(l - 0.098, 0.95, -0.006), V(l - 0.038, 1.2, tb + 0.006), Kuningan)); for y in [0.4, 1.1, 1.85] { daun.push(k(V(-0.012, y, -0.004), V(0.014, y + 0.11, tb + 0.012), Kuningan)); }
    // lorong terang di baliknya
    let dalam = vec![k(V(-2.6, B - 0.05, -4.6), V(1.5, B, 0.0), Papan), k(V(-2.65, 0.0, -4.6), V(-2.6, 2.8, 0.0), Tembok), k(V(1.5, 0.0, -4.6), V(1.55, 2.8, 0.0), Tembok), k(V(-2.6, 2.75, -4.6), V(1.5, 2.8, 0.0), Tembok), k(V(-2.6, 0.0, -4.65), V(1.5, 2.8, -4.6), Tembok), k(V(-2.2, 0.75, -4.6), V(-0.5, 2.35, -4.57), Cahaya), k(V(-2.6, 0.9, -2.9), V(-2.57, 2.2, -1.7), Cahaya), k(V(-0.62, B, -4.2), V(0.35, B + 0.012, -0.35), Karpet), k(V(-2.6, 1.15, -1.35), V(-2.56, 1.85, -0.75), Bingkai), k(V(-2.57, 1.21, -1.29), V(-2.55, 1.79, -0.81), Lukisan), k(V(-2.6, B, -4.6), V(-2.57, B + 0.13, 0.0), Bingkai), k(V(-2.6, B, -4.6), V(1.5, B + 0.13, -4.57), Bingkai), k(V(-1.35, 0.75, -4.57), V(-1.31, 2.35, -4.54), Bingkai), k(V(-2.2, 1.53, -4.57), V(-0.5, 1.57, -4.54), Bingkai)];
    Adegan { luar, daun, dalam, c: sudut.cos(), s: sudut.sin() }
}
impl Adegan {
    fn ke_daun(&self, p: V, titik: bool) -> V { let p = if titik { p - V(-W + 0.006, 0.0, 0.058) } else { p }; let (x, z) = (p.0 * self.c + p.2 * self.s, -p.0 * self.s + p.2 * self.c); V(x, p.1, if titik { z + 0.05 } else { z }) }
    fn dari_daun(&self, n: V) -> V { V(n.0 * self.c - n.2 * self.s, n.1, n.0 * self.s + n.2 * self.c) }
    fn kena(&self, o: V, d: V, didalam: &mut bool) -> Option<Kena> {
        let mut o = o; let mut lewat = 0.0;
        for _ in 0..3 {
            let mut h: Option<Kena> = None; let mut t = 1e9f32; let gerbang = { let g = -o.2 / d.2; if g > 1e-4 && (d.2 < 0.0) != *didalam { let p = o + d * g; if p.0.abs() < W && p.1 > B && p.1 < T { Some(g) } else { None } } else { None } };
            if *didalam {
                // tebal kusen di ambang
                for (g, n) in [((-W - o.0) / d.0, V(1.0, 0.0, 0.0)), ((W - o.0) / d.0, V(-1.0, 0.0, 0.0)), ((T - o.1) / d.1, V(0.0, -1.0, 0.0))] { if g > 1e-4 && g < t && n.d(d) < 0.0 { let p = o + d * g; if p.2 > -0.16 && p.2 < 0.0 && p.0.abs() < W + 0.001 && p.1 < T + 0.001 { t = g; h = Some(Kena { t: g + lewat, n, p, m: Bahan::Kusen(n.0 != 0.0) }); } } }
                let g = (-0.16 - o.2) / d.2; if g > 1e-4 && g < t && d.2 > 0.0 { let p = o + d * g; if p.0.abs() > W || p.1 > T { t = g; h = Some(Kena { t: g + lewat, n: V(0.0, 0.0, -1.0), p, m: Bahan::Tembok }); } }
                for q in &self.dalam { if let Some((a, n)) = kotak(o, d, q, t) { t = a; let p = o + d * a; h = Some(Kena { t: a + lewat, n, p, m: q.m }); } }
            } else {
                for q in &self.luar { if let Some((a, n)) = kotak(o, d, q, t) { t = a; let p = o + d * a; h = Some(Kena { t: a + lewat, n: tumpul(p, n, q, 0.014), p, m: q.m }); } }
                let (o2, d2) = (self.ke_daun(o, true), self.ke_daun(d, false)); let l = 2.0 * W - 0.012;
                if kotak(o2, d2, &k(V(-0.02, 0.0, -0.09), V(l + 0.01, 2.2, 0.14), Bahan::Batu), t).is_some() || (o2.0 > -0.02 && o2.0 < l + 0.01 && o2.2 > -0.09 && o2.2 < 0.14) {
                    for q in &self.daun { if let Some((a, n)) = kotak(o2, d2, q, t) { t = a; let p = o2 + d2 * a; h = Some(Kena { t: a + lewat, n: self.dari_daun(tumpul(p, n, q, 0.012)), p, m: q.m }); } }
                    for z in [0.05 + 0.045, -0.045] { if let Some((a, n)) = bola(o2, d2, V(l - 0.068, 1.09, z), 0.034, 0.8) { if a < t { t = a; h = Some(Kena { t: a + lewat, n: self.dari_daun(n), p: o2 + d2 * a, m: Bahan::Kuningan }); } } }
                }
            }
            match gerbang { Some(g) if g < t => { o = o + d * (g + 2e-4); lewat += g + 2e-4; *didalam = !*didalam; } _ => return h }
        }
        None
    }
}
/// Warna, kilap (0 = pudar, 1 = logam), kasar, pancaran.
fn bahan(m: Bahan, p: V) -> (V, f32, f32, V) {
    let hitam = V(0.0, 0.0, 0.0);
    let kayu = |p: V, tegak: bool, a: V, b: V| { let q = if tegak { V(p.0 * 34.0, p.1 * 1.7, p.2 * 34.0) } else { V(p.0 * 1.7 + 31.0, p.1 * 34.0, p.2 * 34.0) }; let g = awan(q * 0.5); let halus = bising(q * 4.0); let urat = ((g * 9.0 + if tegak { p.0 } else { p.1 } * 14.0).sin() * 0.5 + 0.5).powf(2.0); let k = (g * 0.55 + urat * 0.3 + halus * 0.2).clamp(0.0, 1.0); a * (1.0 - k) + b * k };
    match m {
        Bahan::Kayu(t) => (kayu(p, t, V(0.15, 0.052, 0.021), V(0.44, 0.185, 0.070)), 0.05, 0.16, hitam),
        Bahan::Kusen(t) => (kayu(p + V(3.0, 5.0, 1.0), t, V(0.115, 0.045, 0.021), V(0.29, 0.130, 0.058)), 0.05, 0.2, hitam),
        Bahan::Kuningan => { let g = 0.9 + 0.1 * bising(p * 60.0); (V(0.90, 0.63, 0.27) * g, 1.0, 0.17, hitam) }
        Bahan::Batu => { let g = awan(p * 9.0) * 0.5 + bising(p * 90.0) * 0.25 + 0.35; (V(0.46, 0.44, 0.41) * g, 0.03, 0.5, hitam) }
        Bahan::Papan => { let b = (p.0 / 0.16).floor(); let g = kayu(p + V(b * 3.7, 0.0, b * 5.1), false, V(0.34, 0.19, 0.09), V(0.60, 0.38, 0.20)); let q = V(p.2 * 1.7 + b * 9.0, 0.0, p.0 * 30.0); let u = awan(q); let sela = if (p.0 / 0.16 - b) < 0.05 { 0.45 } else { 1.0 }; (g * (0.7 + 0.5 * u) * sela, 0.05, 0.12, hitam) }
        Bahan::Tembok => (V(0.80, 0.70, 0.55), 0.0, 1.0, V(0.62, 0.47, 0.29) * 0.36),
        Bahan::Karpet => { let pinggir = p.0 < -0.52 || p.0 > 0.25; let g = 0.8 + 0.35 * bising(p * 70.0); (if pinggir { V(0.72, 0.55, 0.28) } else { V(0.42, 0.075, 0.06) } * g, 0.0, 1.0, hitam) }
        Bahan::Cahaya => (hitam, 0.0, 1.0, V(1.0, 0.93, 0.78) * 2.6), Bahan::Bingkai => (V(0.62, 0.55, 0.45), 0.03, 0.3, hitam),
        Bahan::Lukisan => (if p.1 < 1.42 + 0.06 * (p.2 * 9.0).sin() { V(0.16, 0.34, 0.24) } else { V(0.42, 0.62, 0.74) }, 0.0, 1.0, hitam),
    }
}
fn langit(d: V) -> V { let a = (d.1 * 0.5 + 0.5).clamp(0.0, 1.0); V(0.40, 0.38, 0.37) * (1.0 - a) + V(0.92, 0.97, 1.06) * a + V(1.0, 0.95, 0.86) * (d.d(V(-0.55, 0.45, 0.70).n()).max(0.0).powi(24) * 1.6) }
fn arah(n: V, r: &mut R) -> V { let (a, b) = (r.f() * 2.0 * PI, r.f() * 2.0 - 1.0); let s = (1.0 - b * b).sqrt(); (n * 1.0001 + V(s * a.cos(), s * a.sin(), b)).n() }
fn warna(g: &Adegan, mut o: V, mut d: V, r: &mut R) -> (V, f32) {
    let mut kuat = V(1.0, 1.0, 1.0); let mut c = V(0.0, 0.0, 0.0); let mut di = false; let matahari = V(-0.62, 0.62, 0.60).n();
    for i in 0..5 {
        let Some(h) = g.kena(o, d, &mut di) else { return if i == 0 { (c, 0.0) } else { (c + kuat * langit(d), 1.0) }; };
        let (al, kilap, kasar, e) = bahan(h.m, h.p); c = c + kuat * e; if e.0 > 2.0 { break; } let p = o + d * h.t; let n = if h.n.d(d) > 0.0 { (h.n - d * (h.n.d(d) * 1.02)).n() } else { h.n }; let cos = (-n.d(d)).clamp(0.0, 1.0);
        let f = if kilap >= 1.0 { 1.0 } else if kilap > 0.0 { kilap + (1.0 - kilap) * (1.0 - cos).powi(5) * 0.7 } else { 0.0 };
        if r.f() < f { let q = d - n * (2.0 * d.d(n)); let m = (q + arah(n, r) * (kasar * 0.55)).n(); d = if m.d(n) > 0.0 { m } else { arah(n, r) }; if kilap >= 1.0 { kuat = kuat * al; } }
        else { kuat = kuat * al; let s = (matahari + V(r.f() - 0.5, r.f() - 0.5, r.f() - 0.5) * 0.16).n(); let cs = n.d(s); if cs > 0.0 { let mut dd = di; if g.kena(p + n * 8e-4, s, &mut dd).is_none() { c = c + kuat * V(1.0, 0.94, 0.84) * (cs * 0.80); } } d = arah(n, r); }
        o = p + n * 8e-4; if i > 2 { let q = kuat.0.max(kuat.1).max(kuat.2).min(0.95); if r.f() > q { break; } kuat = kuat * (1.0 / q); }
    }
    (c, 1.0)
}
struct Kamera { o: V, x: V, y: V, z: V, f: f32, l: f32, t: f32 }
impl Kamera {
    // kamera jauh dengan lensa panjang; dinyatakan dalam sumbu pintu
    fn baru(l: usize, t: usize) -> Kamera { let (s, c) = (MIRING.sin(), MIRING.cos()); let z = V(s, 0.0, c); let pusat = V(0.0, 1.265, 0.0) + V(c, 0.0, -s) * -0.265; Kamera { o: pusat + z * 7.5 + V(0.0, 0.16, 0.0), x: V(c, 0.0, -s), y: V(0.0, 1.0, 0.0), z, f: 7.5 / 1.345, l: l as f32, t: t as f32 } }
    fn sinar(&self, x: f32, y: f32) -> V { let (a, b) = ((x - self.l / 2.0) / (self.t / 2.0), (self.t / 2.0 - y) / (self.t / 2.0)); (self.x * a + self.y * (b - 0.16 * self.f / 7.5) + self.z * -self.f).n() }
    fn titik(&self, p: V) -> (f32, f32) { let q = p - self.o; let d = -q.d(self.z); (self.l / 2.0 + q.d(self.x) * self.f / d * self.t / 2.0, self.t / 2.0 - (q.d(self.y) * self.f / d + 0.16 * self.f / 7.5) * self.t / 2.0) }
}
fn nada(x: f32) -> u8 { let x = x * 0.86; let y = (x * (2.51 * x + 0.03)) / (x * (2.43 * x + 0.59) + 0.14); (y.clamp(0.0, 1.0).powf(1.0 / 2.2) * 255.0 + 0.5) as u8 }
fn main() {
    let a: Vec<String> = std::env::args().collect(); let (n, spp, l, t) = (a[2].parse::<usize>().unwrap(), a[3].parse::<usize>().unwrap(), a[4].parse::<usize>().unwrap(), a[5].parse::<usize>().unwrap()); let kam = Kamera::baru(l, t); let mut hasil = Vec::new();
    for (nama, q) in [("ambang", [(-W, B), (W, B), (W, T), (-W, T)]), ("papan", [(-0.2, T + 0.015), (0.2, T + 0.015), (0.2, T + 0.2), (-0.2, T + 0.2)])] { let z = if nama == "papan" { 0.078 } else { 0.0 }; println!("{nama} {}", q.iter().map(|(u, y)| { let p = kam.titik(V(*u, *y, z)); format!("{:.4},{:.4}", p.0 / l as f32, p.1 / t as f32) }).collect::<Vec<_>>().join(" ")); } let d = kam.titik(V(0.0, 0.0, 0.34)); println!("dasar {:.4}", d.1 / t as f32);
    for i in 0..n {
        let g = adegan(i as f32 / (n.max(2) - 1) as f32 * 1.83); let inti = std::thread::available_parallelism().map_or(2, |x| x.get()).saturating_sub(1).max(1); let baris = std::sync::atomic::AtomicUsize::new(0); let kotak: Vec<std::sync::Mutex<Vec<u8>>> = (0..t).map(|_| std::sync::Mutex::new(vec![])).collect();
        std::thread::scope(|s| { for _ in 0..inti { s.spawn(|| loop { let y = baris.fetch_add(1, std::sync::atomic::Ordering::Relaxed); if y >= t { break; } let mut b = Vec::with_capacity(l * 4); for x in 0..l { let mut r = R((x as u32 * 1973 + y as u32 * 9277 + 1) | 1); for _ in 0..4 { r.f(); } let (mut c, mut al) = (V(0.0, 0.0, 0.0), 0.0); for j in 0..spp { if j == 16 && al == 0.0 { break; } let (q, w) = warna(&g, kam.o, kam.sinar(x as f32 + r.f(), y as f32 + r.f()), &mut r); c = c + V(q.0.min(3.0), q.1.min(3.0), q.2.min(3.0)); al += w; } let m = if al > 0.0 { 1.0 / al } else { 0.0 }; b.extend([nada(c.0 * m), nada(c.1 * m), nada(c.2 * m), (al / spp as f32 * 255.0 + 0.5) as u8]); } *kotak[y].lock().unwrap() = b; }); } });
        for b in kotak { hasil.extend(b.into_inner().unwrap()); } eprintln!("gambar {} dari {n}", i + 1);
    }
    std::fs::write(&a[1], hasil).unwrap();
}
