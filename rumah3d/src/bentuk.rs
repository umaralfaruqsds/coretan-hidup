//! Pembuat bentuk: semua benda disusun dari kotak bersudut halus, kapsul, dan bola. Tidak ada berkas gambar.
use glam::{Mat3, Quat, Vec3};

#[repr(C)]
#[derive(Clone, Copy)]
pub struct Titik { pub p: [f32; 3], pub n: [f32; 3], pub w: [u8; 4] } // w[3] = seberapa menyala

#[derive(Default, Clone)]
pub struct Jala { pub t: Vec<Titik>, pub i: Vec<u32> }

pub type Warna = [u8; 4];
pub const fn w(h: u32) -> Warna { [(h >> 16) as u8, (h >> 8) as u8, h as u8, 0] }
pub const fn nyala(h: u32, n: u8) -> Warna { [(h >> 16) as u8, (h >> 8) as u8, h as u8, n] }
pub fn campur(a: Warna, b: Warna, t: f32) -> Warna { let t = t.clamp(0.0, 1.0); std::array::from_fn(|i| (a[i] as f32 + (b[i] as f32 - a[i] as f32) * t) as u8) }
pub fn terang(a: Warna, k: f32) -> Warna { [(a[0] as f32 * k).min(255.0) as u8, (a[1] as f32 * k).min(255.0) as u8, (a[2] as f32 * k).min(255.0) as u8, a[3]] }
/// Angka acak yang selalu sama untuk masukan yang sama.
pub fn acak(a: i32, b: i32) -> f32 { let mut h = (a.wrapping_mul(374761393) ^ b.wrapping_mul(668265263)) as u32; h = (h ^ (h >> 13)).wrapping_mul(1274126177); ((h ^ (h >> 16)) & 0xffff) as f32 / 65535.0 }

impl Jala {
    pub fn kosongkan(&mut self) { self.t.clear(); self.i.clear(); }
    fn titik(&mut self, p: Vec3, n: Vec3, c: Warna) -> u32 { self.t.push(Titik { p: p.into(), n: n.into(), w: c }); self.t.len() as u32 - 1 }
    fn segi(&mut self, a: u32, b: u32, c: u32, d: u32) { self.i.extend_from_slice(&[a, b, c, a, c, d]); }

    /// Kotak dengan tepi serong tipis: menangkap cahaya di sudutnya, jadi tidak terlihat kaku.
    pub fn kotak(&mut self, tengah: Vec3, ukur: Vec3, serong: f32, c: Warna) { self.kotak_putar(tengah, ukur, serong, Quat::IDENTITY, c) }
    pub fn kotak_putar(&mut self, tengah: Vec3, ukur: Vec3, serong: f32, q: Quat, c: Warna) {
        let h = ukur * 0.5; let s = serong.min(h.min_element() * 0.98); let sumbu = [Vec3::X, Vec3::Y, Vec3::Z]; let m = Mat3::from_quat(q);
        // tiap sisi punya empat titik sendiri; celah antar sisi ditutup pita serong dengan arah campuran
        let mut sisi = [[[0u32; 2]; 2]; 6];
        for k in 0..6 { let a = k / 2; let t = if k % 2 == 0 { 1.0 } else { -1.0 }; let (u, v) = ((a + 1) % 3, (a + 2) % 3); let n = sumbu[a] * t;
            for (iu, su) in [-1.0f32, 1.0].iter().enumerate() { for (iv, sv) in [-1.0f32, 1.0].iter().enumerate() { let p = n * h[a] + sumbu[u] * (h[u] - s) * *su + sumbu[v] * (h[v] - s) * *sv; sisi[k][iu][iv] = self.titik(tengah + m * p, m * n, c); } }
            let f = sisi[k]; if t > 0.0 { self.segi(f[0][0], f[1][0], f[1][1], f[0][1]); } else { self.segi(f[0][0], f[0][1], f[1][1], f[1][0]); } }
        if s <= 0.0 { return; }
        for a in 0..3 { let b = (a + 1) % 3; let e = (a + 2) % 3; // rusuk antara sisi a dan b, memanjang di sumbu e
            for (ia, sa) in [1.0f32, -1.0].iter().enumerate() { for (ib, sb) in [1.0f32, -1.0].iter().enumerate() {
                let (ua, ub) = (if *sb > 0.0 { 1 } else { 0 }, if *sa > 0.0 { 1 } else { 0 }); let fa = sisi[a * 2 + ia]; let fb = sisi[b * 2 + ib];
                let (p0, p1, q0, q1) = (fa[ua][0], fa[ua][1], fb[0][ub], fb[1][ub]); let _ = e; if sa * sb > 0.0 { self.segi(p0, q0, q1, p1); } else { self.segi(p0, p1, q1, q0); } } } }
        for sx in 0..2usize { for sy in 0..2usize { for sz in 0..2usize { let x = sisi[1 - sx][sy][sz]; let y = sisi[3 - sy][sz][sx]; let z = sisi[5 - sz][sx][sy]; if (sx + sy + sz) % 2 == 1 { self.i.extend_from_slice(&[x, y, z]); } else { self.i.extend_from_slice(&[x, z, y]); } } } }
    }
    /// Kapsul dari a ke b dengan jari-jari yang boleh berbeda di tiap ujung.
    pub fn kapsul(&mut self, a: Vec3, b: Vec3, ra: f32, rb: f32, c: Warna) {
        const R: usize = 12; const K: usize = 4; let d = b - a; let arah = if d.length_squared() > 1e-8 { d.normalize() } else { Vec3::Y }; let (u, v) = arah.any_orthonormal_pair(); let awal = self.t.len() as u32;
        for k in 0..(K + 1) * 2 { let (p, r, s) = if k <= K { (a, ra, -std::f32::consts::FRAC_PI_2 * (1.0 - k as f32 / K as f32)) } else { (b, rb, std::f32::consts::FRAC_PI_2 * (k - K - 1) as f32 / K as f32) };
            for i in 0..R { let g = i as f32 / R as f32 * std::f32::consts::TAU; let n = (u * g.cos() + v * g.sin()) * s.cos() + arah * s.sin(); self.titik(p + n * r, n, c); } }
        for k in 0..(K as u32 + 1) * 2 - 1 { for i in 0..R as u32 { let j = (i + 1) % R as u32; let (x, y) = (awal + k * R as u32, awal + (k + 1) * R as u32); self.segi(x + i, x + j, y + j, y + i); } }
    }
    pub fn bola(&mut self, p: Vec3, r: f32, c: Warna) { self.elips(p, Vec3::splat(r), Quat::IDENTITY, c) }
    pub fn elips(&mut self, p: Vec3, r: Vec3, q: Quat, c: Warna) {
        const A: usize = 18; const B: usize = 11; let awal = self.t.len() as u32;
        for j in 0..=B { let f = (j as f32 / B as f32 - 0.5) * std::f32::consts::PI; for i in 0..A { let g = i as f32 / A as f32 * std::f32::consts::TAU; let n = Vec3::new(f.cos() * g.cos(), f.sin(), -f.cos() * g.sin()); self.titik(p + q * (n * r), (q * (n / r)).normalize(), c); } }
        for j in 0..B as u32 { for i in 0..A as u32 { let k = (i + 1) % A as u32; let (x, y) = (awal + j * A as u32, awal + (j + 1) * A as u32); self.segi(x + i, x + k, y + k, y + i); } }
    }
    /// Tabung tegak bertutup.
    pub fn tabung(&mut self, bawah: Vec3, tinggi: f32, ra: f32, rb: f32, c: Warna) {
        const R: usize = 20; let awal = self.t.len() as u32; let miring = (ra - rb) / tinggi.max(1e-3);
        for k in 0..2 { let (y, r) = if k == 0 { (0.0, ra) } else { (tinggi, rb) }; for i in 0..R { let g = i as f32 / R as f32 * std::f32::consts::TAU; let n = Vec3::new(g.cos(), miring, -g.sin()).normalize(); self.titik(bawah + Vec3::new(g.cos() * r, y, -g.sin() * r), n, c); } }
        for i in 0..R as u32 { let j = (i + 1) % R as u32; self.segi(awal + i, awal + j, awal + R as u32 + j, awal + R as u32 + i); }
        for k in 0..2 { let (y, r, n) = if k == 0 { (0.0, ra, Vec3::NEG_Y) } else { (tinggi, rb, Vec3::Y) }; let m = self.titik(bawah + Vec3::Y * y, n, c); let s = self.t.len() as u32; for i in 0..R { let g = i as f32 / R as f32 * std::f32::consts::TAU; self.titik(bawah + Vec3::new(g.cos() * r, y, -g.sin() * r), n, c); } for i in 0..R as u32 { let j = (i + 1) % R as u32; if k == 0 { self.i.extend_from_slice(&[m, s + j, s + i]); } else { self.i.extend_from_slice(&[m, s + i, s + j]); } } }
    }
    /// Menggelapkan pojok dan bagian bawah perabot sekali di awal, supaya bayangan lembutnya gratis saat dimainkan.
    pub fn redupkan(&mut self, halangan: &[(Vec3, Vec3)]) {
        for t in &mut self.t { if t.w[3] > 0 { continue; } let p = Vec3::from(t.p); let n = Vec3::from(t.n); let mut g = 0.0f32;
            for (a, b) in halangan { let q = p + n * 0.06; let d = (*a - q).max(q - *b).max(Vec3::ZERO).length(); if d < 0.55 { let dekat = q.clamp(*a, *b); let arah = dekat - q; let hadap = if arah.length_squared() < 1e-6 { 0.0 } else { arah.normalize().dot(n).max(0.0) }; g = g.max((1.0 - d / 0.55).powi(2) * (0.25 + 0.75 * hadap)); } }
            let k = 1.0 - g * 0.5; for i in 0..3 { t.w[i] = (t.w[i] as f32 * k) as u8; } }
    }
}

#[cfg(test)]
mod tes {
    use super::*;
    fn keluar(j: &Jala, tengah: Vec3) { // semua segitiga harus menghadap ke luar, supaya tidak ada sisi yang bolong
        for s in j.i.chunks(3) { let p: Vec<Vec3> = s.iter().map(|&i| Vec3::from(j.t[i as usize].p)).collect(); let n = (p[1] - p[0]).cross(p[2] - p[0]); if n.length() < 1e-7 { continue; } let m = (p[0] + p[1] + p[2]) / 3.0; assert!(n.normalize().dot((m - tengah).normalize()) > -0.02, "segitiga terbalik di {m}"); }
    }
    #[test] fn kotak_menghadap_keluar() { let mut j = Jala::default(); j.kotak(Vec3::ZERO, Vec3::ONE, 0.05, w(0xffffff)); assert_eq!(j.i.len() / 3, 12 + 24 + 8); keluar(&j, Vec3::ZERO); }
    #[test] fn bulat_menghadap_keluar() { let mut j = Jala::default(); j.bola(Vec3::ZERO, 1.0, w(0)); keluar(&j, Vec3::ZERO); let mut j = Jala::default(); j.kapsul(Vec3::NEG_Y, Vec3::Y, 0.3, 0.2, w(0)); keluar(&j, Vec3::ZERO); let mut j = Jala::default(); j.tabung(Vec3::NEG_Y, 2.0, 0.5, 0.4, w(0)); keluar(&j, Vec3::ZERO); }
}
