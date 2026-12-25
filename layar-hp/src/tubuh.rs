//! Badan orang garis: sendi berpegas, dan kaki yang menapak saat berjalan. Satuan panjangnya satu balok rumah.
use crate::gambar::*;
const PAHA: f32 = 0.63; const BETIS: f32 = 0.63; const BADAN: f32 = 0.74; const LENGAN: f32 = 0.42; pub const KEPALA: f32 = 0.37;
/// condong badan, tunduk kepala, bahu depan, siku depan, bahu belakang, siku belakang, tinggi pinggul, kaki depan x y, kaki belakang x y. Sudut 0 = lurus ke bawah, positif = ke depan.
pub type Pose = [f32; 11];
pub const DIRI: Pose = [0.02, 0.0, 0.12, 0.16, -0.14, 0.14, 1.275, 0.13, 0.0, -0.15, 0.0];
pub const DUDUK: Pose = [0.1, 0.05, 0.5, 0.55, -0.35, 0.1, 0.26, 0.95, 0.02, 0.8, 0.02];
pub fn ubah(mut p: Pose, q: &[(usize, f32)]) -> Pose { for (i, v) in q { p[*i] = *v; } p }
#[derive(Clone)] pub struct Badan { p: Pose, v: Pose, pub hadap: f32, fase: f32, jalan: f32, pub laju: f32, kain: f32, pub kedip: f32 }
impl Default for Badan { fn default() -> Self { Badan { p: DIRI, v: [0.0; 11], hadap: 1.0, fase: 0.0, jalan: 0.0, laju: 0.0, kain: 0.0, kedip: 0.0 } } }
/// Panjang satu langkah untuk laju ini, dan bagian waktu kaki menempel di tanah.
fn langkah_kaki(laju: f32) -> f32 { (0.42 + laju.abs() * 0.2).min(1.1) } const TAPAK: f32 = 0.6;
/// Letak kaki terhadap pinggul pada satu fase (0..1). Selama menapak, kakinya mundur persis secepat badan maju.
pub fn kaki(fase: f32, panjang: f32) -> (f32, f32) { let f = fase.rem_euclid(1.0); if f < TAPAK { (panjang * (0.5 - f / TAPAK), 0.0) } else { let q = (f - TAPAK) / (1.0 - TAPAK); let h = q * q * (3.0 - 2.0 * q); (panjang * (h - 0.5), (q * 3.1416).sin() * 0.2 * (0.5 + panjang * 0.5)) } }
impl Badan {
    /// `mau`: pose tujuan. `laju`: balok per detik ke arah hadapnya, `ke`: arah hadap yang dituju.
    pub fn langkah(&mut self, dt: f32, mau: &Pose, laju: f32, ke: f32, kaku: f32) {
        self.laju = laju; self.hadap += (ke - self.hadap) * (1.0 - (-dt * 11.0).exp()); let jalan = laju.abs() > 0.05; self.jalan += ((jalan as i32 as f32) - self.jalan) * (1.0 - (-dt * 9.0).exp());
        let pj = langkah_kaki(laju); if jalan { self.fase = (self.fase + laju.abs() * dt * TAPAK / pj).fract(); } let mut m = *mau;
        if jalan { let s = (self.fase * 6.2832).cos(); let a = 0.22 + pj * 0.34; m[0] += 0.05 + laju.abs() * 0.022; if mau[2] < 1.0 { m[2] = 0.08 - s * a; m[3] = 0.34 - s * 0.14; } m[4] = 0.08 + s * a; m[5] = 0.34 + s * 0.14; m[6] = 1.24 - (self.fase * 12.566).cos() * 0.035 - pj * 0.04; }
        for i in 0..11 { if i > 6 && self.jalan > 0.5 { continue; } let k = kaku * if i < 2 { 0.7 } else { 1.0 }; let n = 2; for _ in 0..n { let h = dt / n as f32; self.v[i] += ((m[i] - self.p[i]) * k - self.v[i] * 2.0 * k.sqrt() * 0.72) * h; self.p[i] += self.v[i] * h; } }
        if self.jalan > 0.5 { let (a, b) = (kaki(self.fase, pj), kaki(self.fase + 0.5, pj)); let w = ((self.jalan - 0.5) * 2.0).min(1.0); let w = if jalan { 1.0 } else { w }; for (i, x) in [a.0, a.1, b.0, b.1].into_iter().enumerate() { self.p[7 + i] += (x - self.p[7 + i]) * (1.0 - (-dt * 40.0 * w).exp()); self.v[7 + i] = 0.0; } }
        self.kain += ((laju * 0.16).min(0.5) - self.kain) * (1.0 - (-dt * 5.0).exp()); self.kedip -= dt; if self.kedip < -0.13 { self.kedip = 2.2 + (self.fase * 97.0).fract() * 3.0; }
    }
    #[cfg(test)] pub fn telapak(&self) -> [(f32, f32); 2] { [(self.p[7], self.p[8]), (self.p[9], self.p[10])] }
    pub fn tangan(&self) -> (f32, f32) { let p = &self.p; let bahu = (p[0].sin() * BADAN, p[6] + p[0].cos() * BADAN - 0.05); let s = (bahu.0 + p[2].sin() * LENGAN, bahu.1 - p[2].cos() * LENGAN); let a = p[2] + p[3]; (s.0 + a.sin() * LENGAN, s.1 - a.cos() * LENGAN) }
}
/// Dua ruas yang ujungnya dipaksa sampai ke tujuan; lututnya selalu menekuk ke depan.
fn lutut(a: (f32, f32), b: (f32, f32)) -> ((f32, f32), (f32, f32)) { let (dx, dy) = (b.0 - a.0, b.1 - a.1); let d = dx.hypot(dy).max(0.05); let g = d.min(PAHA + BETIS - 0.004); let (ux, uy) = (dx / d, dy / d); let q = (g * g + PAHA * PAHA - BETIS * BETIS) / (2.0 * g); let h = (PAHA * PAHA - q * q).max(0.0).sqrt(); ((a.0 + ux * q - uy * h, a.1 + uy * q + ux * h), (a.0 + ux * g, a.1 + uy * g)) }
pub struct Rupa { pub warna: u32, pub hias: u8, pub cahaya: [f32; 3], /** 0 biasa, 1 senang, 2 mata terpejam */ pub wajah: u8, pub pensil: bool, pub pudar: f32 }
fn ramu(a: u32, b: u32, q: f32) -> u32 { let f = |s: u32| { let (x, y) = ((a >> s & 255) as f32, (b >> s & 255) as f32); (x + (y - x) * q) as u32 }; f(16) << 16 | f(8) << 8 | f(0) }
/// (x, y) = tanah di bawah badannya, z = besar satu balok di layar.
pub fn gambar(k: &mut Kuas, b: &Badan, x: f32, y: f32, z: f32, r: &Rupa, waktu: f32) {
    let p = &b.p; let h = if b.hadap.abs() < 0.12 { 0.12f32.copysign(b.hadap) } else { b.hadap }; let napas = (waktu * 1.9 + r.warna as f32).sin() * 0.012; let t = |q: (f32, f32)| (x + q.0 * h * z, y - q.1 * z); let c = |w_: u32| redup(w(w_), r.cahaya); let (depan, belakang, tepi) = (c(r.warna), c(ramu(r.warna, 0x14121e, 0.3)), c(0x211c2b));
    let pinggul = (0.0, p[6]); let dada = (p[0].sin() * BADAN, p[6] + p[0].cos() * BADAN + napas); let bahu = (dada.0 * 0.96, dada.1 - 0.05); let kp = (dada.0 + (p[0] + p[1]).sin() * (KEPALA + 0.03), dada.1 + (p[0] + p[1]).cos() * (KEPALA + 0.03)); let (l1, t1) = lutut(pinggul, (p[7], p[8] + 0.05)); let (l2, t2) = lutut(pinggul, (p[9], p[10] + 0.05));
    let lengan = |a: f32, s: f32| { let q = (bahu.0 + a.sin() * LENGAN, bahu.1 - a.cos() * LENGAN); (q, (q.0 + (a + s).sin() * LENGAN, q.1 - (a + s).cos() * LENGAN)) }; let (s1, g1) = lengan(p[2], p[3]); let (s2, g2) = lengan(p[4], p[5]);
    let tb = z * 0.2; let tl = tb + (z * 0.085).max(2.0); let (kx, ky) = t(kp); let rk = KEPALA * z; let rl = rk + (tl - tb) / 2.0; for (a, d) in [(bahu, s2), (s2, g2), (pinggul, l2), (l2, t2), (pinggul, l1), (l1, t1), (pinggul, dada), (bahu, s1), (s1, g1)] { k.garis(t(a), t(d), tl, tepi); } k.bulat(kx, ky, rl, rl, tepi);
    for (a, d) in [(bahu, s2), (s2, g2), (pinggul, l2), (l2, t2)] { k.garis(t(a), t(d), tb, belakang); }
    let kain = |u: f32| (waktu * 5.0 + u * 3.0).sin() * 0.05 * (0.4 + b.kain * 2.0); if r.hias == 1 { let a = (dada.0 - 0.08, dada.1 - 0.04); let q = (a.0 - 0.22 - b.kain * 0.5, a.1 - 0.42 + b.kain * 0.7 + kain(1.0)); k.garis(t(a), t(q), z * 0.2, tepi); k.garis(t(a), t(q), z * 0.12, c(0xd23b3b)); } if r.hias == 2 { let a = (kp.0 - KEPALA * 0.9, kp.1 + 0.1); for (i, d) in [0.0f32, 0.12].into_iter().enumerate() { let q = (a.0 - 0.3 - b.kain * 0.3, a.1 - 0.2 + d + b.kain * 0.5 + kain(i as f32)); k.garis(t(a), t(q), z * 0.13, tepi); k.garis(t(a), t(q), z * 0.07, c(0xf2d24b)); } }
    for (a, d) in [(pinggul, l1), (l1, t1), (pinggul, dada)] { k.garis(t(a), t(d), tb, depan); } if r.hias == 6 { k.garis(t((dada.0 + 0.1, dada.1 - 0.02)), t((-0.16, p[6] + 0.16)), z * 0.07, c(0x5a3b22)); let q = t((-0.2, p[6] + 0.12)); let (m, n) = (z * 0.17, z * 0.14); k.kotak(q.0 - m - 1.5, q.1 - n - 1.5, m * 2.0 + 3.0, n * 2.0 + 3.0, tepi); k.kotak(q.0 - m, q.1 - n, m * 2.0, n * 2.0, c(0x9a6c3e)); k.kotak(q.0 - m, q.1 - n, m * 2.0, n * 0.8, c(0x7d5530)); }
    k.bulat(kx, ky, rk, rk, depan); let mata = redup(w(0xffffff), r.cahaya.map(|a| a.max(0.72))); let muka = h.clamp(-1.0, 1.0) * rk; for a in [0.12f32, 0.62] { let (ex, ey) = (kx + muka * a, ky - rk * (0.06 - p[1] * 0.5)); if r.wajah == 2 { k.garis((ex - rk * 0.12, ey), (ex + rk * 0.12, ey), z * 0.05, mata); } else if r.wajah == 1 { k.garis((ex - rk * 0.13, ey + rk * 0.08), (ex, ey - rk * 0.1), z * 0.05, mata); k.garis((ex, ey - rk * 0.1), (ex + rk * 0.13, ey + rk * 0.08), z * 0.05, mata); } else { k.bulat(ex, ey, z * 0.05, if b.kedip < 0.0 { z * 0.014 } else { z * 0.095 }, mata); } }
    match r.hias { 1 => { let (a, d) = ((dada.0 - 0.14, dada.1 - 0.02), (dada.0 + 0.14, dada.1 - 0.02)); k.garis(t(a), t(d), z * 0.24, tepi); k.garis(t(a), t(d), z * 0.16, c(0xd23b3b)); } 2 => { let q = |a: f32| (kx + a * rk * h.signum(), ky - rk * 0.42); k.garis(q(-0.86), q(0.86), z * 0.15, tepi); k.garis(q(-0.84), q(0.84), z * 0.09, c(0xf2d24b)); }
        4 => for i in 0..3 { let a = waktu * 1.1 + i as f32 * 2.094; k.bulat(kx + a.cos() * rk * 0.9, ky - rk * 1.55 + a.sin() * rk * 0.28, z * 0.05, z * 0.05, c(0xffd97a)); }
        5 => { let q = |a: f32, d: f32| (kx + a * rk * h.signum(), ky - d * rk); k.garis(q(-0.7, 0.62), q(0.7, 0.62), rk * 0.8, tepi); k.garis(q(0.3, 0.42), q(1.35, 0.42), rk * 0.3, tepi); k.garis(q(-0.68, 0.64), q(0.68, 0.64), rk * 0.6, c(0x3f6fb5)); k.garis(q(0.3, 0.42), q(1.3, 0.42), rk * 0.16, c(0x2c5288)); } _ => {} }
    if r.pensil { let a = p[2] + p[3] + 1.25; let q = |d: f32| t((g1.0 + a.sin() * d, g1.1 - a.cos() * d)); k.garis(q(-0.3), q(0.42), z * 0.17, tepi); k.garis(q(-0.28), q(0.26), z * 0.1, c(0xf2b544)); k.garis(q(0.28), q(0.38), z * 0.08, c(0xf2d3a0)); }
    for (a, d) in [(bahu, s1), (s1, g1)] { k.garis(t(a), t(d), tl, tepi); } for (a, d) in [(bahu, s1), (s1, g1)] { k.garis(t(a), t(d), tb, depan); }
}
