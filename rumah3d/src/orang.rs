//! Tokoh garis dalam 3D. Kakinya benar-benar menapak: kaki yang di lantai tidak bergeser, badan yang mengikutinya.
use crate::bentuk::*; use glam::{Quat, Vec2, Vec3};

#[derive(Clone, Copy)] pub struct Ciri { pub nama: &'static str, pub warna: u32, pub hias: Hias }
#[derive(Clone, Copy, PartialEq)] pub enum Hias { Polos, Percik, Tas, Ikat, Syal, Topi }
pub const GENG: [Ciri; 5] = [
    Ciri { nama: "Oren", warna: 0xf07a2e, hias: Hias::Percik }, Ciri { nama: "Saga", warna: 0xe0443e, hias: Hias::Tas }, Ciri { nama: "Daun", warna: 0x3fa653, hias: Hias::Ikat },
    Ciri { nama: "Nila", warna: 0x7d56d0, hias: Hias::Syal }, Ciri { nama: "Kunyit", warna: 0xf2b91d, hias: Hias::Topi } ];

/// Pegas halus yang tidak pernah meledak berapa pun panjang langkah waktunya.
#[derive(Clone, Copy, Default)] pub struct Pegas { pub x: f32, pub v: f32 }
impl Pegas { pub fn ke(&mut self, tuju: f32, cepat: f32, dt: f32) -> f32 { let d = self.x - tuju; let e = (-cepat * dt).exp(); let t = (self.v + cepat * d) * dt; self.v = (self.v - cepat * t) * e; self.x = tuju + (d + t) * e; self.x } }
#[derive(Clone, Copy, Default)] pub struct Pegas3 { pub x: Vec3, pub v: Vec3 }
impl Pegas3 { pub fn ke(&mut self, tuju: Vec3, cepat: f32, dt: f32) -> Vec3 { let d = self.x - tuju; let e = (-cepat * dt).exp(); let t = (self.v + d * cepat) * dt; self.v = (self.v - t * cepat) * e; self.x = tuju + (d + t) * e; self.x } }
pub fn lembut(t: f32) -> f32 { let t = t.clamp(0.0, 1.0); t * t * (3.0 - 2.0 * t) }
pub fn putar_ke(a: f32, b: f32) -> f32 { let d = (b - a).rem_euclid(std::f32::consts::TAU); if d > std::f32::consts::PI { d - std::f32::consts::TAU } else { d } }

#[derive(Clone, Copy, PartialEq, Debug)] pub enum Pose { Berdiri, Duduk { p: Vec3, hadap: f32 }, Tidur { p: Vec3, hadap: f32 }, Ayun { p: Vec3, hadap: f32 } }
/// Yang sedang dipegang atau dikerjakan. Nomornya sama dengan `cara` di sambung.rs.
#[derive(Clone, Copy, PartialEq, Debug)] pub enum Laku { Diam, Makan, Minum, Mandi, Hp, Laptop, Buku }
pub const EMOSI: [&str; 16] = ["tenang", "senang", "sedih", "kesal", "kaget", "cemas", "malu", "bangga", "bosan", "mengantuk", "kesepian", "sayang", "lapar", "haus", "segar", "gerah"];
#[derive(Clone, Copy, Default)] struct Kaki { p: Vec3, dari: Vec3, ke: Vec3, t: f32, lama: f32, ayun: bool }

pub struct Orang {
    pub c: Ciri, pub p: Vec3, pub v: Vec2, pub hadap: f32, pub mau: Vec2, pub pose: Pose, pub lambai: f32, pub lihat: Option<Vec3>, pub vy: f32, /** tinggi pijakan di bawahnya; di dalam rumah selalu 0 */ pub tanah: f32, /** sedang memanjat: ayunan tangan dan kakinya */ pub panjat: Option<f32>, pub waktu: f32, pub laku: Laku, pub porsi: f32, pub emosi: u8, tunduk: Pegas, pegang: f32,
    kaki: [Kaki; 2], pinggul: Pegas3, condong: Pegas, miring: Pegas, badan: Pegas, tangan: [Pegas3; 2], kepala: Pegas, bobot: f32, giliran: usize, kedip: f32, syal: [Pegas3; 4], hadap_pose: f32, mendarat: Pegas,
}
const PAHA: f32 = 0.41; const PINGGUL: f32 = 0.848;

impl Orang {
    pub fn baru(c: Ciri, p: Vec3, hadap: f32) -> Self {
        let mut o = Orang { c, p, v: Vec2::ZERO, hadap, mau: Vec2::ZERO, pose: Pose::Berdiri, lambai: 0.0, lihat: None, vy: 0.0, tanah: p.y, panjat: None, laku: Laku::Diam, porsi: 1.0, emosi: 0, tunduk: Default::default(), pegang: 0.0, waktu: c.warna as f32 % 7.0, kaki: Default::default(), pinggul: Pegas3 { x: p + Vec3::Y * PINGGUL, v: Vec3::ZERO }, condong: Default::default(), miring: Default::default(), badan: Default::default(), tangan: [Pegas3 { x: p + Vec3::Y * 0.8, v: Vec3::ZERO }; 2], kepala: Default::default(), bobot: 0.0, giliran: 0, kedip: 2.0, syal: [Pegas3 { x: p + Vec3::Y * 1.2, v: Vec3::ZERO }; 4], hadap_pose: hadap, mendarat: Default::default() };
        for i in 0..2 { let r = o.rehat(i); o.kaki[i] = Kaki { p: r, dari: r, ke: r, t: 1.0, lama: 0.3, ayun: false }; } o
    }
    pub fn depan(&self) -> Vec3 { Vec3::new(self.hadap.sin(), 0.0, self.hadap.cos()) }
    fn kanan(&self) -> Vec3 { let d = self.depan(); Vec3::new(-d.z, 0.0, d.x) }
    fn sisi(i: usize) -> f32 { if i == 0 { -1.0 } else { 1.0 } }
    fn rehat(&self, i: usize) -> Vec3 { Vec3::new(self.p.x, self.tanah, self.p.z) + self.kanan() * 0.115 * Self::sisi(i) }
    pub fn di_tanah(&self) -> bool { self.p.y <= self.tanah && self.vy <= 0.0 && self.panjat.is_none() }
    pub fn lompat(&mut self) { self.lompat_kuat(3.9); }
    pub fn lompat_kuat(&mut self, v: f32) { if self.di_tanah() && self.pose == Pose::Berdiri { self.vy = v; self.p.y = self.tanah + 0.001; } }
    pub fn bobot(&self) -> f32 { self.bobot }
    pub fn bangun(&mut self) { self.pose = Pose::Berdiri; }
    #[cfg(test)] pub fn tapak(&self) -> [(Vec3, bool); 2] { [(self.kaki[0].p, self.kaki[0].ayun), (self.kaki[1].p, self.kaki[1].ayun)] }

    pub fn langkah(&mut self, dt: f32) {
        self.waktu += dt; self.kedip -= dt; if self.kedip < -0.12 { self.kedip = 1.6 + acak(self.waktu as i32, self.c.warna as i32) * 3.5; } self.lambai = (self.lambai - dt).max(0.0);
        let berdiri = self.pose == Pose::Berdiri; self.bobot = (self.bobot + if berdiri { -dt } else { dt } / 0.55).clamp(0.0, 1.0);
        let mau = if berdiri { self.mau } else { Vec2::ZERO }; let lama = self.v; let k = 1.0 - (-(if mau.length() > 0.1 { 9.0 } else { 12.0 }) * dt).exp(); self.v += (mau - self.v) * k; let laju = self.v.length();
        if laju > 0.15 && mau.length() > 0.1 { let t = mau.x.atan2(mau.y); let d = putar_ke(self.hadap, t); self.hadap += d * (1.0 - (-11.0 * dt).exp()); }
        if berdiri { self.p.x += self.v.x * dt; self.p.z += self.v.y * dt; }
        let udara = !self.di_tanah() && self.panjat.is_none(); if udara { self.vy -= 11.5 * dt; self.p.y += self.vy * dt; if self.p.y <= self.tanah { self.p.y = self.tanah; self.mendarat.v -= self.vy.abs().min(8.0) * 0.55; self.vy = 0.0; for i in 0..2 { let r = self.rehat(i) + Vec3::new(self.v.x, 0.0, self.v.y) * 0.06; self.kaki[i] = Kaki { p: r, dari: r, ke: r, t: 1.0, lama: 0.3, ayun: false }; } } }
        self.mendarat.ke(0.0, 13.0, dt);
        let depan = self.depan(); let kanan = self.kanan(); let maju = Vec3::new(self.v.x, 0.0, self.v.y);
        match self.pose { Pose::Duduk { p, hadap } | Pose::Tidur { p, hadap } | Pose::Ayun { p, hadap } => { let t = 1.0 - (-7.0 * dt).exp(); self.hadap += putar_ke(self.hadap, hadap) * t; self.hadap_pose = hadap; let g = (Vec2::new(p.x - self.p.x, p.z - self.p.z) * t).clamp_length_max(3.4 * dt); self.p.x += g.x; self.p.z += g.y; } _ => {} }

        // ---- kaki: melangkah hanya kalau tertinggal, dan satu kaki selalu menahan badan (kecuali berlari)
        let melayang = self.p.y > self.tanah || self.panjat.is_some(); if melayang { for i in 0..2 { let s = Self::sisi(i); let t = self.p + kanan * 0.12 * s + if let Some(f) = self.panjat { depan * 0.2 + Vec3::Y * (0.24 + 0.2 * (f + s * 1.57).sin()) } else { depan * (0.12 * s) + Vec3::Y * 0.06 }; let k = 1.0 - (-16.0 * dt).exp(); self.kaki[i].p += (t - self.kaki[i].p) * k; self.kaki[i].ayun = true; self.kaki[i].t = 1.0; self.kaki[i].ke = self.kaki[i].p; } }
        else if berdiri {
            // baru sampai di pijakan yang jauh dari sebelumnya: kakinya ikut ke sana, tidak tertinggal di pijakan lama
            for i in 0..2 { let r = self.rehat(i); let tanah = self.tanah; let k = &mut self.kaki[i]; k.ke.y = tanah; if (k.p.y - tanah).abs() > 0.45 || (k.p - r).length() > 1.3 { *k = Kaki { p: r, dari: r, ke: r, ayun: false, ..*k }; } }
            for i in 0..2 { if self.kaki[i].ayun { let lead = maju * 0.115; let tuju = self.rehat(i) + lead + maju * self.kaki[i].lama * (1.0 - self.kaki[i].t); let k = &mut self.kaki[i]; k.t = (k.t + dt / k.lama).min(1.0); if k.t < 0.85 { k.ke = tuju; } let e = lembut(k.t); k.p = k.dari.lerp(k.ke, e); k.p.y += (k.t * std::f32::consts::PI).sin() * (0.07 + 0.05 * (laju / 2.0).min(1.5)); if k.t >= 1.0 { k.p = k.ke; k.ayun = false; } } }
            let batas = 0.05 + 0.088 * laju; let mut urut = [self.giliran, 1 - self.giliran]; if laju < 0.1 { let j = |i: usize| (self.kaki[i].p - self.rehat(i)).length(); if j(1) > j(0) { urut = [1, 0]; } else { urut = [0, 1]; } }
            // berlari: kaki belakang lepas sebelum tungkainya tertarik
            for i in urut { let lain = &self.kaki[1 - i]; let boleh = !lain.ayun || (laju > 2.4 && lain.t > 0.62) || (laju > 2.0 && Vec2::new(self.kaki[i].p.x - self.pinggul.x.x, self.kaki[i].p.z - self.pinggul.x.z).length() > 0.42); let g = self.rehat(i) - self.kaki[i].p; let j = if laju > 0.25 { let n = maju / laju; let b = g.dot(n); b.max((g - n * b).length() - 0.10) } else { g.length() + 0.0 }; if !self.kaki[i].ayun && boleh && j > batas { let lama = (0.34 - 0.075 * laju).max(0.17); let ke = self.rehat(i) + maju * 0.2; let k = &mut self.kaki[i]; k.dari = k.p; k.ke = ke; k.t = 0.0; k.lama = lama; k.ayun = true; self.giliran = 1 - i; break; } }
        }
        else if self.bobot >= 1.0 { for i in 0..2 { let r = self.rehat(i); self.kaki[i] = Kaki { p: r, dari: r, ke: r, t: 1.0, lama: 0.3, ayun: false }; } }
        // ---- badan
        let percepat = (self.v - lama) / dt.max(1e-4); let ax = percepat.x * depan.x + percepat.y * depan.z; let ay = percepat.x * kanan.x + percepat.y * kanan.z;
        let lesu = if berdiri && matches!(self.emosi, 2 | 8 | 9 | 10 | 12) { 0.13 } else if self.emosi == 7 { -0.07 } else { 0.0 }; self.condong.ke((laju * 0.075 + ax * 0.012 + lesu).clamp(-0.25, 0.42), 9.0, dt);
        self.pegang = (self.pegang + if self.laku == Laku::Diam { -dt } else { dt } / 0.4).clamp(0.0, 1.0); if laju < 0.2 { self.porsi = (self.porsi - dt / match self.laku { Laku::Makan => 17.0, Laku::Minum => 8.0, _ => 1e9 }).max(0.0); }
        self.tunduk.ke(match self.laku { Laku::Hp | Laku::Buku => 0.42, Laku::Laptop => 0.5, Laku::Makan if self.suap() < 0.5 => 0.3, _ if matches!(self.emosi, 2 | 6 | 9 | 10) => 0.3, _ => 0.0 }, 7.0, dt); self.miring.ke((ay * 0.012).clamp(-0.2, 0.2), 8.0, dt);
        let tumpu: f32 = (0..2).map(|i| if self.kaki[i].ayun { 0.0 } else { Self::sisi(i) }).sum(); let geser = kanan * tumpu * 0.028; let renggang = (self.kaki[0].p - self.kaki[1].p).length();
        let napas = (self.waktu * 1.9).sin() * 0.006; let tinggi = PINGGUL - 0.03 - renggang * renggang * 0.13 + self.mendarat.x.max(-0.3) + napas; let mut tuju = Vec3::new(self.p.x, self.p.y + tinggi, self.p.z) + geser;
        let b = lembut(self.bobot);
        match self.pose { Pose::Duduk { p, .. } | Pose::Ayun { p, .. } => { tuju = tuju.lerp(p + Vec3::Y * 0.12, b); } Pose::Tidur { p, .. } => { tuju = tuju.lerp(p + Vec3::Y * 0.13, b); } _ => {} }
        let cepat = if matches!(self.pose, Pose::Ayun { .. }) { 40.0 } else { 22.0 }; if berdiri && melayang { self.pinggul.x = self.pinggul.x.lerp(tuju, 1.0 - (-40.0 * dt).exp()); self.pinggul.v = Vec3::ZERO; } else { // sumbu datar dikunci ke badan, tinggi yang memegas
            let y = { let mut g = Pegas { x: self.pinggul.x.y, v: self.pinggul.v.y }; g.ke(tuju.y, cepat, dt); g }; let h = 1.0 - (-34.0 * dt).exp(); self.pinggul.x += (tuju - self.pinggul.x) * h; self.pinggul.x.y = y.x; self.pinggul.v.y = y.v; }
        // kaki tidak boleh lebih panjang dari tungkainya
        if berdiri && !melayang { for i in 0..2 { if self.kaki[i].ayun { continue; } let s = self.pinggul.x + kanan * 0.07 * Self::sisi(i); let f = self.kaki[i].p + Vec3::Y * 0.05; let d = Vec2::new(s.x - f.x, s.z - f.z).length(); let paling = ((PAHA * 2.0 - 0.012).powi(2) - d * d).max(0.04).sqrt() + f.y; if s.y > paling { self.pinggul.x.y -= s.y - paling; } } }
        // ---- kepala dan tangan
        let mut toleh = 0.0; if matches!(self.laku, Laku::Hp | Laku::Laptop | Laku::Buku | Laku::Makan | Laku::Minum) { toleh = if (self.waktu * 0.31).sin() > 0.86 { 0.5 } else { 0.0 }; } else if let Some(t) = self.lihat { let d = t - self.p; if d.length() > 0.3 { toleh = putar_ke(self.hadap, d.x.atan2(d.z)).clamp(-1.1, 1.1); } } else if laju < 0.1 { toleh = (self.waktu * 0.43).sin() * 0.5 * (self.waktu * 0.17).cos(); } self.kepala.ke(toleh, 7.0, dt);
        let ayun = [(self.kaki[1].p - self.p).dot(depan), (self.kaki[0].p - self.p).dot(depan)]; self.badan.ke((ayun[0] - ayun[1]) * 0.35, 14.0, dt);
        let (_, atas, bd, bk) = self.rangka(); for i in 0..2 { let s = Self::sisi(i); let bahu = atas - Vec3::Y * 0.03 + bk * 0.105 * s; let lari = (laju / 3.2).min(1.0); let mut t = bahu + Vec3::Y * (-0.56 + 0.22 * lari) + bk * 0.065 * s + bd * (0.05 + ayun[i] * (1.15 + 0.3 * lari) + 0.12 * lari);
            if let Some(f) = self.panjat { t = bahu + bd * 0.3 + bk * 0.1 * s + Vec3::Y * (0.27 + 0.2 * (f - s * 1.57).sin()); } else if melayang { t = bahu + bk * 0.38 * s + Vec3::Y * (0.12 + self.vy.clamp(-7.0, 7.0) * 0.05); } if self.lambai > 0.0 && i == 1 { t = bahu + bk * (0.2 + 0.13 * (self.waktu * 12.0).sin()) + Vec3::Y * 0.46; }
            match self.pose { Pose::Duduk { .. } => t = t.lerp(self.pinggul.x + bd * 0.34 + bk * 0.1 * s + Vec3::Y * 0.1, b), Pose::Ayun { .. } => t = t.lerp(atas + bk * 0.27 * s + bd * 0.1 + Vec3::Y * 0.22, b), Pose::Tidur { .. } => t = t.lerp(self.pinggul.x + bk * 0.2 * s + Vec3::Y * 0.06, b), _ => {} } if let Some(h) = self.genggam(i) { t = t.lerp(h, lembut(self.pegang) * if berdiri { 1.0 } else { b }); }
            self.tangan[i].x += Vec3::new(self.v.x, 0.0, self.v.y) * dt; self.tangan[i].ke(t, if matches!(self.pose, Pose::Ayun { .. }) { 40.0 } else { 20.0 }, dt); }
        if self.c.hias == Hias::Syal || self.c.hias == Hias::Ikat { let (_, atas, bd, _) = self.rangka(); let mut lalu = if self.c.hias == Hias::Syal { atas - bd * 0.12 } else { self.titik_kepala().0 - self.arah_kepala() * 0.22 + Vec3::Y * 0.07 }; for (i, s) in self.syal.iter_mut().enumerate() { let t = lalu - bd * 0.045 - Vec3::Y * 0.085 + Vec3::Y * (self.waktu * 3.0 + i as f32).sin() * 0.006; s.ke(t, 15.0 - i as f32 * 1.5, dt); let d = s.x - lalu; if d.length() > 0.12 { s.x = lalu + d.normalize() * 0.12; } lalu = s.x; } }
    }
    /// Pinggul, pangkal leher, arah depan, dan arah kanan badan.
    fn rangka(&self) -> (Vec3, Vec3, Vec3, Vec3) {
        let g = self.hadap + self.badan.x; let mut bd = Vec3::new(g.sin(), 0.0, g.cos()); let bk = Vec3::new(-bd.z, 0.0, bd.x); let b = lembut(self.bobot); let mut naik = Quat::from_axis_angle(bk, -self.condong.x) * Quat::from_axis_angle(bd, self.miring.x) * Vec3::Y;
        if let Pose::Tidur { .. } = self.pose { naik = naik.lerp(-self.depan() + Vec3::Y * 0.05, b).normalize(); bd = bd.lerp(Vec3::Y, b).normalize(); } let atas = self.pinggul.x + naik * 0.50; (self.pinggul.x, atas, bd, bk)
    }
    /// 0 = sendok di mangkuk, 1 = di mulut.
    fn suap(&self) -> f32 { let t = self.waktu % 2.6; lembut((t - 0.7) / 0.5) * (1.0 - lembut((t - 1.7) / 0.5)) }
    fn teguk(&self) -> f32 { let t = self.waktu % 3.4; lembut((t - 0.5) / 0.5) * (1.0 - lembut((t - 2.2) / 0.5)) }
    /// Letak tangan ke-i menurut yang sedang dikerjakan.
    fn genggam(&self, i: usize) -> Option<Vec3> {
        let (pin, atas, bd, bk) = self.rangka(); let s = Self::sisi(i); let kep = self.titik_kepala().0; let muka = self.arah_kepala(); let mulut = kep + muka * 0.25 - Vec3::Y * 0.09; let g = self.waktu;
        Some(match self.laku { Laku::Diam => return None,
            Laku::Makan => { let mangkuk = atas + bd * 0.27 - Vec3::Y * 0.24 - bk * 0.03; if i == 0 { mangkuk - bk * 0.09 - Vec3::Y * 0.03 } else if self.pose == Pose::Berdiri && self.v.length() > 0.3 { return None } else { (mangkuk + bk * 0.07 + Vec3::Y * 0.09).lerp(mulut + bk * 0.13 + bd * 0.04 - Vec3::Y * 0.02, self.suap()) } }
            Laku::Minum => { if i == 0 { return None; } (atas + bd * 0.3 + bk * 0.08 - Vec3::Y * 0.2).lerp(mulut + bd * 0.05 + bk * 0.03 - Vec3::Y * 0.02, self.teguk()) }
            Laku::Mandi => { let k = g * 5.0 + s; let besar = (g * 0.45).sin(); if besar > 0.0 { kep + bk * s * (0.2 + 0.03 * k.sin()) + bd * 0.09 * k.cos() + Vec3::Y * (0.12 + 0.04 * k.sin()) } else { atas - bk * s * (0.1 + 0.06 * k.sin()) + bd * 0.15 - Vec3::Y * (0.06 + 0.07 * k.cos()) } }
            Laku::Hp => atas + bd * (0.3 + 0.008 * (g * 9.0 + s).sin()) + bk * s * 0.055 - Vec3::Y * (0.13 + if i == 1 { 0.012 * (g * 7.0).sin().max(0.0) } else { 0.0 }),
            Laku::Laptop => pin + bd * 0.33 + bk * s * (0.09 + 0.02 * (g * 2.3 + s).sin()) + Vec3::Y * (0.17 + 0.022 * (g * 11.0 + s * 1.6).sin().max(0.0)),
            Laku::Buku => { let balik = if i == 1 { let t = g % 6.0; (t.min(1.0) * std::f32::consts::PI).sin() * (t < 1.0) as i32 as f32 } else { 0.0 }; atas + bd * 0.3 + bk * (s * 0.15 - balik * 0.2) - Vec3::Y * (0.16 - balik * 0.07) } })
    }
    fn arah_kepala(&self) -> Vec3 { let g = self.hadap + self.kepala.x; let d = Vec3::new(g.sin(), 0.0, g.cos()); let d = (d - Vec3::Y * self.tunduk.x * (1.0 - if let Pose::Tidur { .. } = self.pose { lembut(self.bobot) } else { 0.0 })).normalize(); if let Pose::Tidur { .. } = self.pose { d.lerp(Vec3::Y, lembut(self.bobot)).normalize() } else { d } }
    pub fn titik_kepala(&self) -> (Vec3, Vec3) { let (p, a, _, _) = self.rangka(); let n = (a - p).normalize(); let t = if let Pose::Tidur { .. } = self.pose { 0.4 * (1.0 - lembut(self.bobot)) } else { 0.4 }; (a + (n * (1.0 - t) + Vec3::Y * t).normalize() * 0.27, n) }
    fn siku(a: Vec3, b: Vec3, r: f32, kutub: Vec3) -> (Vec3, Vec3) { let d = b - a; let j = d.length().clamp(0.02, r * 2.0 - 0.004); let n = d.normalize_or(Vec3::NEG_Y); let k = (kutub - n * kutub.dot(n)).normalize_or(Vec3::Z); (a + n * j * 0.5 + k * (r * r - j * j * 0.25).max(0.0).sqrt(), a + n * j) }

    pub fn gambar(&self, j: &mut Jala) {
        let c = w(self.c.warna); let sepatu = w(0xf4efe2); let gelap = w(0x20242b); let (pin, atas, bd, bk) = self.rangka(); let b = lembut(self.bobot); let depan = self.depan();
        for i in 0..2 { let s = Self::sisi(i); let pangkal = pin + bk * 0.07 * s; let mut t = self.kaki[i].p + Vec3::Y * 0.05; let mut lutut = depan + Vec3::Y * 0.25;
            match self.pose { Pose::Duduk { p, .. } => t = t.lerp(Vec3::new(p.x, self.tanah + 0.05, p.z) + depan * 0.42 + bk * 0.09 * s, b), Pose::Ayun { p, .. } => { t = t.lerp(p + depan * 0.42 + bk * 0.09 * s - Vec3::Y * 0.3, b) } Pose::Tidur { p, .. } => { t = t.lerp(p + depan * 0.76 + bk * 0.09 * s + Vec3::Y * 0.1, b); lutut = Vec3::Y; } _ => {} }
            let (l, t) = Self::siku(pangkal, t, PAHA, lutut); j.kapsul(pangkal, l, 0.062, 0.056, c); j.kapsul(l, t, 0.056, 0.05, c); let angkat = if self.kaki[i].ayun { (1.0 - self.kaki[i].t) * 0.09 } else { 0.0 }; let ujung = if let Pose::Tidur { .. } = self.pose { depan.lerp(Vec3::Y, b) } else { depan }; j.kapsul(t - ujung * 0.03 - Vec3::Y * 0.004, t + ujung * 0.115 - Vec3::Y * angkat * 0.4, 0.055, 0.05, sepatu); }
        j.kapsul(pin, pin + (atas - pin) * 0.96, 0.112, 0.098, c);
        for i in 0..2 { let s = Self::sisi(i); let bahu = atas - (atas - pin) * 0.06 + bk * 0.105 * s; let (l, t) = Self::siku(bahu, self.tangan[i].x, 0.29, -bd * 0.9 + bk * s * 0.22 - Vec3::Y * 0.4); j.kapsul(bahu, l, 0.052, 0.046, c); j.kapsul(l, t, 0.046, 0.044, c); j.bola(t, 0.056, c); }
        let (kep, naik) = self.titik_kepala(); let muka = self.arah_kepala(); let samping = muka.cross(naik).normalize_or(bk); let tegak = samping.cross(muka).normalize_or(Vec3::Y); j.kapsul(atas, kep, 0.05, 0.05, c); j.bola(kep, 0.225, c);
        let tidur = matches!(self.pose, Pose::Tidur { .. }) && self.bobot > 0.8; let buka = if tidur || self.kedip < 0.0 { 0.12 } else { 1.0 }; for s in [-1.0, 1.0] { let q = Quat::from_mat3(&glam::Mat3::from_cols(samping, tegak, -muka)); let d = (muka + samping * 0.33 * s + tegak * 0.05).normalize(); j.elips(kep + d * 0.212, Vec3::new(0.026, 0.044 * buka, 0.02), q, gelap); }
        self.wajah(j, kep, muka, samping, tegak, tidur); if self.pegang > 0.5 { self.benda(j, atas, bd, bk, pin); }
        match self.c.hias { Hias::Polos => {}
            Hias::Percik => { let p = kep + Vec3::Y * (0.38 + 0.015 * (self.waktu * 2.0).sin()); for i in 0..4 { let g = self.waktu * 0.9 + i as f32 * std::f32::consts::FRAC_PI_4; let a = (samping * g.cos() + tegak * g.sin()) * 0.085; j.kapsul(p - a, p + a, 0.02, 0.02, nyala(0xffd9a0, 150)); } let t = pin - bd * 0.13; j.kapsul(t - bk * 0.1 - Vec3::Y * 0.12, t + bk * 0.13 + Vec3::Y * 0.3, 0.026, 0.026, w(0xf5b82e)); j.kapsul(t + bk * 0.13 + Vec3::Y * 0.3, t + bk * 0.145 + Vec3::Y * 0.34, 0.028, 0.028, w(0xe2552a)); }
            Hias::Tas => { let t = pin + bk * 0.13 + Vec3::Y * 0.03; j.kapsul(atas - bk * 0.09 + bd * 0.06, t + bd * 0.08, 0.02, 0.02, w(0x2f5d8c)); j.kapsul(atas - bk * 0.09 - bd * 0.06, t - bd * 0.06, 0.02, 0.02, w(0x2f5d8c)); j.kotak_putar(t + bk * 0.03, Vec3::new(0.09, 0.17, 0.2), 0.03, Quat::from_rotation_y(self.hadap + self.badan.x), w(0x2f5d8c)); }
            Hias::Ikat => { for i in 0..14 { let g = i as f32 / 14.0 * std::f32::consts::TAU; let h = (i + 1) as f32 / 14.0 * std::f32::consts::TAU; let f = |a: f32| kep + tegak * 0.085 + (samping * a.cos() + muka * a.sin()) * 0.212; j.kapsul(f(g), f(h), 0.026, 0.026, w(0x2f7fd0)); } let mut l = kep - muka * 0.22 + tegak * 0.07; for s in &self.syal { j.kapsul(l, s.x, 0.024, 0.022, w(0x2f7fd0)); l = s.x; } }
            Hias::Syal => { for i in 0..10 { let g = i as f32 / 10.0 * std::f32::consts::TAU; let h = (i + 1) as f32 / 10.0 * std::f32::consts::TAU; let f = |a: f32| atas + naik * 0.015 + (bk * a.cos() + bd * a.sin()) * 0.095; j.kapsul(f(g), f(h), 0.05, 0.05, w(0xe2552a)); } let mut l = atas - bd * 0.12; for s in &self.syal { j.kapsul(l, s.x, 0.042, 0.04, w(0xe2552a)); l = s.x; } }
            Hias::Topi => { let q = Quat::from_mat3(&glam::Mat3::from_cols(samping, tegak, -muka)); j.elips(kep + tegak * 0.075, Vec3::new(0.232, 0.19, 0.232), q, w(0x2f6f8f)); j.elips(kep + tegak * 0.095 + muka * 0.25, Vec3::new(0.15, 0.022, 0.13), q, w(0x285f7c)); }
        }
    }
    /// Mulut, alis, pipi, dan air mata menurut perasaannya.
    fn wajah(&self, j: &mut Jala, kep: Vec3, muka: Vec3, samping: Vec3, tegak: Vec3, tidur: bool) {
        let gelap = w(0x20242b); let e = if tidur { 0 } else { self.emosi }; let f = |x: f32, y: f32, r: f32| kep + (muka + samping * x + tegak * y).normalize() * r; let q = Quat::from_mat3(&glam::Mat3::from_cols(samping, tegak, -muka));
        let kunyah = self.laku == Laku::Makan && self.pose != Pose::Berdiri; if kunyah || self.laku == Laku::Minum { let b = if kunyah { 0.4 + 0.6 * (self.waktu * 8.0).sin().abs() } else { 0.7 }; j.elips(f(0.0, -0.33, 0.214), Vec3::new(0.032, 0.022 * b, 0.014), q, w(0x7a2f35)); }
        else if e == 4 || e == 9 || e == 13 { let b = if e == 9 { 0.35 + 0.65 * (self.waktu * 0.8).sin().max(0.0) } else { 1.0 }; j.elips(f(0.0, -0.36, 0.213), Vec3::new(0.034, 0.046 * b, 0.014), q, w(0x7a2f35)); }
        else { let k: f32 = match e { 1 | 7 | 11 | 14 => 0.12, 6 => 0.06, 0 | 8 => 0.015, _ => -0.09 }; let l = if e == 1 || e == 14 { 0.24 } else { 0.18 }; let t = |n: i32| { let x = n as f32 / 3.0; f(x * l, -0.36 + k * (x * x - 0.4), 0.219) }; for n in -3..3 { j.kapsul(t(n), t(n + 1), 0.011, 0.011, gelap); } }
        let miring = match e { 3 => -0.09, 2 | 5 | 10 | 12 | 13 => 0.08, 4 => 0.0, 7 => 0.02, _ => 9.0 }; if miring < 1.0 { let y = if e == 4 { 0.48 } else { 0.36 }; for s in [-1.0, 1.0] { j.kapsul(f(s * 0.2, y + miring, 0.226), f(s * 0.46, y - miring, 0.226), 0.012, 0.01, gelap); } }
        if matches!(e, 1 | 6 | 11 | 14) { for s in [-1.0, 1.0] { j.elips(f(s * 0.62, -0.17, 0.214), Vec3::new(0.034, 0.02, 0.014), q, w(if e == 1 || e == 14 { 0xf79a8a } else { 0xff6f8f })); } }
        if e == 2 || e == 10 { let t = self.waktu * 0.45 % 1.0; j.elips(f(0.42, -0.08 - 0.4 * t, 0.228), Vec3::new(0.016, 0.026, 0.012), q, w(0x8fd0f2)); } if e == 5 || e == 15 { for (s, m) in [(-1.0, 0.0), (1.0, 0.5)] { let t = (self.waktu * 0.35 + m) % 1.0; j.elips(f(s * 0.85, 0.5 - 0.5 * t, 0.232), Vec3::new(0.018, 0.03, 0.014), q, w(0x8fd0f2)); } }
        if e == 11 { let t = self.waktu * 0.4 % 1.0; let p = kep + Vec3::Y * (0.36 + 0.25 * t); let r = 0.05 * (1.0 - t * 0.6); for s in [-1.0, 1.0] { j.bola(p + samping * r * 0.7 * s, r, w(0xf0506e)); } j.kapsul(p - tegak * r * 0.3, p - tegak * r * 1.5, r * 1.05, r * 0.2, w(0xf0506e)); }
    }
    /// Benda yang dipegang: mangkuk dan sendok, gelas, HP, laptop, atau buku.
    fn benda(&self, j: &mut Jala, atas: Vec3, bd: Vec3, bk: Vec3, pin: Vec3) {
        let (ki, ka) = (self.tangan[0].x, self.tangan[1].x); let g = (-bk).x; let _ = g; let arah = Quat::from_mat3(&glam::Mat3::from_cols(Vec3::Y.cross(bd).normalize_or(Vec3::X), Vec3::Y, bd));
        match self.laku { Laku::Makan => { let m = ki + bk * 0.09 + Vec3::Y * 0.02; j.tabung(m, 0.075, 0.055, 0.105, w(0x2f7fd0)); if self.porsi > 0.03 { let n = self.porsi.sqrt(); j.elips(m + Vec3::Y * (0.055 + 0.015 * n), Vec3::new(0.095, 0.06 * n, 0.095) * (0.5 + 0.5 * n), Quat::IDENTITY, w(0xffffff)); for i in 0..4 { let a = i as f32 * 1.6; if self.porsi > 0.2 * i as f32 { j.elips(m + Vec3::new(a.cos() * 0.045, 0.08 + 0.04 * n, a.sin() * 0.045), Vec3::new(0.024, 0.016, 0.02), Quat::IDENTITY, w([0x3fa653, 0xf07a2e, 0xe0443e, 0x57a95f][i])); } } } if self.pose != Pose::Berdiri || self.v.length() < 0.3 { let u = ka - bk * 0.12 + Vec3::Y * 0.01; j.kapsul(ka, u, 0.009, 0.009, w(0xd5dade)); j.elips(u, Vec3::new(0.026, 0.01, 0.026), Quat::IDENTITY, w(0xd5dade)); if self.suap() > 0.05 && self.suap() < 1.0 && self.porsi > 0.03 && self.waktu % 2.6 < 1.5 { j.bola(u + Vec3::Y * 0.014, 0.019, w(0xffffff)); } } }
            Laku::Minum => { let t = self.teguk(); let n = (Vec3::Y - bd * 0.9 * t).normalize(); let a = ka + bd * 0.03 - n * 0.05; j.kapsul(a, a + n * 0.12, 0.036, 0.042, w(0xcfe9f6)); j.kapsul(a + n * 0.01, a + n * (0.02 + 0.075 * self.porsi), 0.0375, 0.041, w(0x5fb4e6)); }
            Laku::Hp => { let p = (ki + ka) * 0.5 + Vec3::Y * 0.045 + bd * 0.02; let q = arah * Quat::from_rotation_x(0.55); j.kotak_putar(p, Vec3::new(0.1, 0.19, 0.016), 0.007, q, w(0x2b2f38)); let l = [nyala(0x8fd0ff, 170), nyala(0xffd27a, 170), nyala(0xa8f0b0, 170)][(self.waktu * 0.4) as usize % 3]; j.kotak_putar(p - q * Vec3::Z * 0.01, Vec3::new(0.085, 0.165, 0.004), 0.0, q, l); }
            Laku::Laptop => { let p = pin + bd * 0.36 + Vec3::Y * 0.12; j.kotak_putar(p, Vec3::new(0.4, 0.025, 0.27), 0.01, arah, w(0xc9ced6)); j.kotak_putar(p + Vec3::Y * 0.014 - bd * 0.02, Vec3::new(0.34, 0.004, 0.14), 0.0, arah, w(0x3a404a)); let q = arah * Quat::from_rotation_x(0.28); let l = p + bd * 0.17 + Vec3::Y * 0.135; j.kotak_putar(l, Vec3::new(0.4, 0.27, 0.016), 0.007, q, w(0xc9ced6)); j.kotak_putar(l - q * Vec3::Z * 0.01, Vec3::new(0.365, 0.235, 0.004), 0.0, q, nyala(0x9fd4ff, 150)); for i in 0..3 { let n = 0.12 + 0.18 * acak((self.waktu * 0.7) as i32 + i, 5); j.kotak_putar(l - q * Vec3::new(0.15 - n * 0.5, -0.06 + 0.055 * i as f32, 0.013), Vec3::new(n, 0.02, 0.003), 0.0, q, nyala([0xf07a2e, 0x3fa653, 0x7d56d0][i as usize], 120)); } }
            Laku::Buku => { let p = atas + bd * 0.31 - Vec3::Y * 0.12; for s in [-1.0, 1.0] { let q = arah * Quat::from_rotation_x(0.75) * Quat::from_rotation_y(-0.22 * s); let t = p + q * Vec3::new(s * 0.095, 0.0, 0.0); j.kotak_putar(t + q * Vec3::Z * 0.012, Vec3::new(0.2, 0.26, 0.012), 0.005, q, w(0xc2503f)); j.kotak_putar(t, Vec3::new(0.185, 0.24, 0.018), 0.004, q, w(0xfffdf5)); for i in 0..5 { j.kotak_putar(t - q * Vec3::new(0.0, -0.08 + 0.04 * i as f32, 0.01), Vec3::new(0.13, 0.008, 0.002), 0.0, q, w(0x9aa3ad)); } } }
            _ => {} }
    }
}

#[cfg(test)]
mod tes {
    use super::*;
    fn jalan(laju: f32) { // kaki yang menapak tidak boleh meluncur, dan langkahnya bergantian
        let mut o = Orang::baru(GENG[0], Vec3::ZERO, 0.0); let mut lama = o.tapak(); let mut geser = 0.0f32; let mut ganti = 0; let mut terbang = 0; for i in 0..120 * 8 { let g = i as f32 / 300.0; o.mau = Vec2::new(g.sin(), g.cos()) * laju; o.langkah(1.0 / 120.0); let t = o.tapak(); for k in 0..2 { if !t[k].1 && !lama[k].1 { geser = geser.max((t[k].0 - lama[k].0).length()); } if t[k].1 != lama[k].1 { ganti += 1; } } if t[0].1 && t[1].1 { terbang += 1; } assert!(o.pinggul.x.is_finite() && o.pinggul.x.y > 0.45, "pinggul {}", o.pinggul.x); lama = t; }
        assert!(geser < 1e-4, "kaki meluncur {geser}"); assert!(ganti > 24, "hanya {ganti} pergantian kaki"); if laju < 2.0 { assert_eq!(terbang, 0, "berjalan tidak boleh melayang"); }
    }
    #[test] fn berjalan() { jalan(1.4); } #[test] fn berlari() { jalan(3.2); }
    #[test] fn berhenti_lalu_tenang() { let mut o = Orang::baru(GENG[1], Vec3::ZERO, 0.0); for i in 0..600 { o.mau = if i < 200 { Vec2::new(0.0, 3.0) } else { Vec2::ZERO }; o.langkah(1.0 / 120.0); } assert!(o.v.length() < 0.02); let t = o.tapak(); assert!(!t[0].1 && !t[1].1); for i in 0..2 { assert!((t[i].0 - o.rehat(i)).length() < 0.13); } }
    #[test] fn duduk_dan_bangun() { let mut o = Orang::baru(GENG[2], Vec3::ZERO, 0.0); o.pose = Pose::Duduk { p: Vec3::new(1.0, 0.5, 0.0), hadap: 1.0 }; for _ in 0..240 { o.langkah(1.0 / 120.0); } assert!((o.pinggul.x - Vec3::new(1.0, 0.62, 0.0)).length() < 0.05, "{}", o.pinggul.x); o.bangun(); for _ in 0..240 { o.langkah(1.0 / 120.0); } assert!(o.pinggul.x.y > 0.7); }
    #[test] fn melompat() { let mut o = Orang::baru(GENG[3], Vec3::ZERO, 0.0); o.lompat(); let mut puncak = 0.0f32; for _ in 0..240 { o.langkah(1.0 / 120.0); puncak = puncak.max(o.p.y); } assert!(puncak > 0.5 && o.p.y == 0.0); }
}
