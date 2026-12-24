//! Dunia tiga arah: balok, air, dan cahaya. y ke atas. Bentuk pulaunya dihitung dari satu angka benih.
use crate::barang::*; use std::collections::{BTreeMap, HashMap, HashSet, VecDeque};
pub const L: i32 = 320; pub const T: i32 = 96; pub const LAUT: i32 = 38; pub const HARI: f64 = 900.0;
/// Ukuran satu bagian yang digambar sekaligus, dan banyaknya bagian.
pub const B: i32 = 16; pub const BT: i32 = 32; pub const NB: i32 = L / B; pub const NT: i32 = T / BT;
pub const ARAH: [(i32, i32); 4] = [(1, 0), (0, 1), (-1, 0), (0, -1)];
pub const ENAM: [(i32, i32, i32); 6] = [(1, 0, 0), (0, 0, 1), (-1, 0, 0), (0, 0, -1), (0, 1, 0), (0, -1, 0)];

#[derive(Clone)] pub struct Acak(pub u64);
impl Acak { pub fn u(&mut self) -> u64 { let mut x = self.0 | 1; x ^= x << 13; x ^= x >> 7; x ^= x << 17; self.0 = x; x.wrapping_mul(0x2545F4914F6CDD1D) } pub fn f(&mut self) -> f32 { (self.u() >> 40) as f32 / (1u64 << 24) as f32 } pub fn antara(&mut self, a: f32, b: f32) -> f32 { a + (b - a) * self.f() } pub fn n(&mut self, n: i32) -> i32 { ((self.u() >> 33) % n.max(1) as u64) as i32 } pub fn kena(&mut self, p: f32) -> bool { self.f() < p } }
pub fn campur3(x: i32, y: i32, z: i32, b: u64) -> f32 { let mut h = b ^ (x as i64 as u64).wrapping_mul(0x9E3779B97F4A7C15) ^ (y as i64 as u64).wrapping_mul(0xC2B2AE3D27D4EB4F) ^ (z as i64 as u64).wrapping_mul(0x165667B19E3779F9); h ^= h >> 31; h = h.wrapping_mul(0xD6E8FEB86659FD93); h ^= h >> 32; h = h.wrapping_mul(0xD6E8FEB86659FD93); ((h >> 40) & 0xffffff) as f32 / 16777216.0 }
pub fn campur(x: i32, y: i32, b: u64) -> f32 { campur3(x, y, 0, b) }
pub fn halus(t: f32) -> f32 { t * t * (3.0 - 2.0 * t) }
pub fn derau(x: f32, y: f32, b: u64) -> f32 { let (i, j) = (x.floor(), y.floor()); let (u, v) = (halus(x - i), halus(y - j)); let (i, j) = (i as i32, j as i32); let a = campur(i, j, b) * (1.0 - u) + campur(i + 1, j, b) * u; let c = campur(i, j + 1, b) * (1.0 - u) + campur(i + 1, j + 1, b) * u; (a * (1.0 - v) + c * v) * 2.0 - 1.0 }
fn derau3(x: f32, y: f32, z: f32, b: u64) -> f32 { let (i, j, k) = (x.floor(), y.floor(), z.floor()); let (u, v, w) = (halus(x - i), halus(y - j), halus(z - k)); let (i, j, k) = (i as i32, j as i32, k as i32); let r = |j: i32, k: i32| campur3(i, j, k, b) * (1.0 - u) + campur3(i + 1, j, k, b) * u; ((r(j, k) * (1.0 - v) + r(j + 1, k) * v) * (1.0 - w) + (r(j, k + 1) * (1.0 - v) + r(j + 1, k + 1) * v) * w) * 2.0 - 1.0 }
fn lapis(x: f32, y: f32, b: u64) -> f32 { derau(x, y, b) * 0.6 + derau(x * 2.1, y * 2.1, b ^ 77) * 0.28 + derau(x * 4.3, y * 4.3, b ^ 991) * 0.12 }

#[derive(Clone, Default, PartialEq, Debug)] pub struct Wadah { pub s: Vec<Slot>, pub api: f32, pub api_penuh: f32, pub maju: f32 }
#[derive(Clone, Copy, PartialEq, Debug)] pub enum Wilayah { Laut, Padang, Hutan, Gurun, Salju }

pub struct Dunia { pub b: Vec<u8>, pub air: Vec<u8>, /** 4 bit atas cahaya langit, 4 bit bawah cahaya lampu */ pub c: Vec<u8>, pub arah: HashMap<i32, u8>, pub wadah: BTreeMap<i32, Wadah>, pub waktu: f64, pub benih: u64, pub r: Acak, alir: VecDeque<i32>, antre: HashSet<i32>, pub runtuh: Vec<(i32, i32, i32, u8)>, pub kotor: Vec<bool>, tumbuh: HashSet<i32>, rontok: Vec<i32>, /** letak semua bagian mesin tinta, apakah alirannya perlu dihitung lagi, dan pintu serta mercon yang sedang dialiri */ pub mesin: HashSet<i32>, pub arus: bool, pub dialiri: HashSet<i32>, pub nomor: u64 }
static NOMOR: std::sync::atomic::AtomicU64 = std::sync::atomic::AtomicU64::new(1);
pub fn di(x: i32, y: i32, z: i32) -> bool { x >= 0 && y >= 0 && z >= 0 && x < L && y < T && z < L }
pub fn ix(x: i32, y: i32, z: i32) -> usize { ((z * L + x) * T + y) as usize }
pub fn dari_ix(i: i32) -> (i32, i32, i32) { let k = i / T; (k % L, i % T, k / L) }
/// Berapa cahaya berkurang saat masuk ke petak ini; 0 = tidak tembus.
fn tembus(id: u8, air: u8) -> u8 { if !sifat(id).bening { 0 } else if air > 0 || daun(id) { 2 } else { 1 } }

impl Dunia {
    pub fn kosong(benih: u64) -> Self { let n = (L * T * L) as usize; Dunia { b: vec![0; n], air: vec![0; n], c: vec![0; n], arah: HashMap::new(), wadah: BTreeMap::new(), waktu: HARI * 0.06, benih, r: Acak(benih ^ 0x5DEECE66D), alir: VecDeque::new(), antre: HashSet::new(), runtuh: vec![], kotor: vec![true; (NB * NB * NT) as usize], tumbuh: HashSet::new(), rontok: vec![], mesin: HashSet::new(), arus: false, dialiri: HashSet::new(), nomor: NOMOR.fetch_add(1, std::sync::atomic::Ordering::Relaxed) } }
    #[inline] pub fn at(&self, x: i32, y: i32, z: i32) -> u8 { if di(x, y, z) { self.b[ix(x, y, z)] } else if y >= T { 0 } else { DASAR } }
    #[inline] pub fn air_di(&self, x: i32, y: i32, z: i32) -> u8 { if di(x, y, z) { self.air[ix(x, y, z)] } else { 0 } }
    pub fn padat(&self, x: i32, y: i32, z: i32) -> bool { padat(self.at(x, y, z)) }
    /// Batang pohon yang masih berdiri: di atasnya ada batang lagi atau daun.
    pub fn batang(&self, x: i32, y: i32, z: i32) -> bool { pohon(self.at(x, y, z)) && (1..12).any(|q| daun(self.at(x, y + q, z)) || ARAH.iter().any(|(a, c)| daun(self.at(x + a, y + q, z + c)))) }
    pub fn arah_di(&self, x: i32, y: i32, z: i32) -> u8 { self.arah.get(&(ix(x, y, z) as i32)).copied().unwrap_or(0) }
    /// (langit, lampu), 0 sampai 15.
    pub fn sinar(&self, x: i32, y: i32, z: i32) -> (u8, u8) { if di(x, y, z) { let c = self.c[ix(x, y, z)]; (c >> 4, c & 15) } else if y < 0 { (0, 0) } else { (15, 0) } }
    pub fn terang(&self, x: i32, y: i32, z: i32) -> f32 { let (a, b) = self.sinar(x, y, z); (a as f32 * (0.2 + 0.8 * self.siang())).max(b as f32) }
    /// Tinggi permukaan air di petak ini, dihitung dari dasarnya.
    pub fn muka_air(&self, x: i32, y: i32, z: i32) -> f32 { let a = self.air_di(x, y, z); if a == 0 { 0.0 } else if self.air_di(x, y + 1, z) > 0 { 1.0 } else { (a as f32 / 8.0 * 0.88).max(0.1) } }
    pub fn di_air(&self, x: f32, y: f32, z: f32) -> bool { let (a, b, c) = (x.floor() as i32, y.floor() as i32, z.floor() as i32); y - b as f32 <= self.muka_air(a, b, c) && self.air_di(a, b, c) > 0 }
    /// Bagian yang harus digambar ulang karena petak ini berubah. Cahaya halus ikut menyentuh tetangganya.
    fn tandai(&mut self, x: i32, y: i32, z: i32) { for c in [(z - 1).max(0) / B, (z + 1).min(L - 1) / B] { for a in [(x - 1).max(0) / B, (x + 1).min(L - 1) / B] { for b in [(y - 1).max(0) / BT, (y + 1).min(T - 1) / BT] { self.kotor[((c * NB + a) * NT + b) as usize] = true; } } } }
    pub fn pasang(&mut self, x: i32, y: i32, z: i32, id: u8) {
        if !di(x, y, z) { return; } let i = ix(x, y, z); let k = i as i32; if self.b[i] == id { self.bangunkan(x, y, z); return; } let dulu = self.b[i]; self.b[i] = id; if mesin(id) { self.mesin.insert(k); } else if mesin(dulu) { self.mesin.remove(&k); } if [dulu, id].iter().any(|q| mesin(*q) || pintu(*q) || *q == MERCON) || !self.mesin.is_empty() && padat(dulu) != padat(id) { self.arus = true; } if !berarah(id) { self.arah.remove(&k); } if padat(id) { self.air[i] = 0; }
        if matches!(id, BIBIT) || (GANDUM0..GANDUM3).contains(&id) { self.tumbuh.insert(k); } else { self.tumbuh.remove(&k); } self.sinari(x, y, z); self.tandai(x, y, z); self.bangunkan(x, y, z);
    }
    pub fn pasang_arah(&mut self, x: i32, y: i32, z: i32, id: u8, d: u8) { if di(x, y, z) { self.arah.insert(ix(x, y, z) as i32, d); self.pasang(x, y, z, id); } }
    pub fn pasang_air(&mut self, x: i32, y: i32, z: i32, a: u8) { if !di(x, y, z) || self.air[ix(x, y, z)] == a { return; } self.air[ix(x, y, z)] = a; self.sinari(x, y, z); self.tandai(x, y, z); self.bangunkan(x, y, z); }
    pub fn bangunkan(&mut self, x: i32, y: i32, z: i32) { for (a, b, c) in [(0, 0, 0), (1, 0, 0), (-1, 0, 0), (0, 0, 1), (0, 0, -1), (0, 1, 0), (0, -1, 0), (1, 1, 0), (-1, 1, 0), (0, 1, 1), (0, 1, -1)] { let (p, q, r) = (x + a, y + b, z + c); if di(p, q, r) { let i = ix(p, q, r) as i32; if self.antre.insert(i) { self.alir.push_back(i); } } } }
    /// Balok terbuka paling atas di kolom ini, tidak menghitung pohon dan tanaman.
    pub fn permukaan(&self, x: i32, z: i32) -> i32 { let (x, z) = (x.clamp(0, L - 1), z.clamp(0, L - 1)); (0..T).rev().find(|y| { let b = self.b[ix(x, *y, z)]; padat(b) && !pohon(b) && !daun(b) && b != KAKTUS }).unwrap_or(0) }
    pub fn wilayah(&self, x: i32, z: i32) -> Wilayah { tanah(x, z, self.benih).1 }
    /// 0 = tengah malam, 0,5 = tengah hari.
    pub fn jam(&self) -> f64 { ((self.waktu / HARI) + 0.25).fract() }
    pub fn hari(&self) -> i32 { (self.waktu / HARI + 0.25).floor() as i32 + 1 }
    pub fn siang(&self) -> f32 { let j = self.jam() as f32; halus(((j - 0.21) / 0.07).clamp(0.0, 1.0) * ((0.79 - j) / 0.07).clamp(0.0, 1.0)) }
    pub fn malam(&self) -> bool { self.siang() < 0.12 }

    // ---------- cahaya: menyebar dari petak ke petak, berkurang satu tiap langkah ----------
    fn nilai(&self, i: usize, lampu: bool) -> u8 { if lampu { self.c[i] & 15 } else { self.c[i] >> 4 } }
    fn isi_nilai(&mut self, i: usize, lampu: bool, v: u8) { self.c[i] = if lampu { self.c[i] & 0xf0 | v } else { self.c[i] & 15 | v << 4 }; }
    fn sebar(&mut self, q: &mut VecDeque<i32>, lampu: bool, catat: bool) {
        while let Some(i) = q.pop_front() { let (x, y, z) = dari_ix(i); let s = self.nilai(i as usize, lampu); if s < 2 { continue; } for (n, (a, b, c)) in ENAM.iter().enumerate() { let (p, r, t) = (x + a, y + b, z + c); if !di(p, r, t) { continue; } let j = ix(p, r, t); let k = tembus(self.b[j], self.air[j]); if k == 0 { continue; } let v = if !lampu && n == 5 && s == 15 && k == 1 { 15 } else { s.saturating_sub(k) }; if v > self.nilai(j, lampu) { self.isi_nilai(j, lampu, v); if catat { self.tandai(p, r, t); } q.push_back(j as i32); } } }
    }
    /// Satu petak berubah: cahaya lama ditarik dulu, lalu yang masih ada di sekitarnya mengisi kembali.
    fn sinari(&mut self, x: i32, y: i32, z: i32) {
        for lampu in [false, true] { let i = ix(x, y, z); let mut hapus = VecDeque::from([(i as i32, self.nilai(i, lampu))]); let mut isi = VecDeque::new(); self.isi_nilai(i, lampu, 0);
            while let Some((i, s)) = hapus.pop_front() { let (x, y, z) = dari_ix(i); if lampu { let t = sifat(self.b[i as usize]).terang; if t > 0 { self.isi_nilai(i as usize, true, t); isi.push_back(i); } }
                for (n, (a, b, c)) in ENAM.iter().enumerate() { let (p, r, t) = (x + a, y + b, z + c); if !di(p, r, t) { continue; } let j = ix(p, r, t); let v = self.nilai(j, lampu); if v == 0 { continue; } if v < s || (!lampu && n == 5 && s == 15 && v == 15) { self.isi_nilai(j, lampu, 0); self.tandai(p, r, t); hapus.push_back((j as i32, v)); } else { isi.push_back(j as i32); } } }
            if !lampu && y == T - 1 { let k = tembus(self.b[ix(x, y, z)], self.air[ix(x, y, z)]); if k > 0 { self.isi_nilai(ix(x, y, z), false, 16 - k); isi.push_back(ix(x, y, z) as i32); } } self.sebar(&mut isi, lampu, true); }
    }
    pub fn sinari_semua(&mut self) {
        self.c.fill(0); let mut q = VecDeque::new(); let mut dasar = vec![0i32; (L * L) as usize]; for z in 0..L { for x in 0..L { let mut y = T; while y > 0 && tembus(self.b[ix(x, y - 1, z)], self.air[ix(x, y - 1, z)]) == 1 { y -= 1; self.c[ix(x, y, z)] = 0xf0; } dasar[(z * L + x) as usize] = y; } }
        for z in 0..L { for x in 0..L { let y0 = dasar[(z * L + x) as usize]; if y0 >= T { continue; } let mut y1 = y0 + 1; for (a, c) in ARAH { let (p, r) = (x + a, z + c); if p >= 0 && r >= 0 && p < L && r < L { y1 = y1.max(dasar[(r * L + p) as usize]); } } for y in y0..y1.min(T) { q.push_back(ix(x, y, z) as i32); } } } self.sebar(&mut q, false, false);
        for i in 0..self.b.len() { let b = self.b[i]; if b == 0 { continue; } let t = sifat(b).terang; if t > 0 { self.c[i] |= t; q.push_back(i as i32); } } self.sebar(&mut q, true, false); self.kotor.fill(true);
    }

    // ---------- air dan benda yang kehilangan pijakan ----------
    fn mau_air(&self, x: i32, y: i32, z: i32) -> u8 {
        let a = self.air_di(x, y, z); if a == 8 { return 8; } if self.air_di(x, y + 1, z) > 0 { return 7; } let (mut m, mut mata) = (0, 0);
        for (p, r) in ARAH { let n = self.air_di(x + p, y, z + r); if n == 0 { continue; } let alas = self.padat(x + p, y - 1, z + r) || self.air_di(x + p, y - 1, z + r) == 8; if n == 8 && alas { mata += 1; } if alas { m = m.max(n); } }
        if mata >= 2 && (self.padat(x, y - 1, z) || self.air_di(x, y - 1, z) == 8) { 8 } else { u8::max(m, 1) - 1 }
    }
    /// Satu putaran: hanya petak yang sudah antre saat ini, supaya air terlihat merambat.
    pub fn alirkan(&mut self, paling: usize) {
        for _ in 0..self.alir.len().min(paling) {
            let Some(i) = self.alir.pop_front() else { break }; self.antre.remove(&i); let (x, y, z) = dari_ix(i); let id = self.b[i as usize]; let bawah = self.at(x, y - 1, z);
            if id == PASIR && y > 0 && !padat(bawah) && bawah != PELANTAR { self.pasang(x, y, z, KOSONG); self.runtuh.push((x, y, z, id)); continue; }
            if id > 0 && !padat(id) && !self.tertopang(id, x, y, z) { self.pasang(x, y, z, KOSONG); if id != KASUR2 { self.runtuh.push((x, y, z, id)); } continue; }
            if id == MAGMA { if ENAM.iter().any(|(a, b, c)| *b >= 0 && self.air_di(x + a, y + b, z + c) > 0) { self.pasang(x, y, z, BATU_TUA); } continue; } if padat(id) { continue; }
            let mau = self.mau_air(x, y, z); if mau != self.air[i as usize] { if mau > 0 && (tanaman(id) || id == OBOR || beralas(id)) { self.pasang(x, y, z, KOSONG); self.runtuh.push((x, y, z, id)); } self.pasang_air(x, y, z, mau); }
        }
    }
    pub fn bisa_tumbuh(&self, id: u8, x: i32, y: i32, z: i32) -> bool { let u = self.at(x, y - 1, z); if self.air_di(x, y, z) > 0 { return false; } match id { JAMUR => padat(u) && !daun(u), GANDUM0..=GANDUM3 => u == LADANG, BIBIT => matches!(u, RUMPUT | TANAH | SALJU | PASIR), _ => matches!(u, RUMPUT | TANAH | SALJU) } }
    pub fn tertopang(&self, id: u8, x: i32, y: i32, z: i32) -> bool {
        let bawah = self.padat(x, y - 1, z) || self.at(x, y - 1, z) == PELANTAR; let d = self.arah_di(x, y, z);
        match id { _ if tanaman(id) => self.bisa_tumbuh(id, x, y, z), OBOR if d > 0 => { let (a, c) = ARAH[(d as usize - 1) & 3]; self.padat(x + a, y, z + c) } OBOR | GENTA => bawah, _ if beralas(id) => bawah, TANGGA => { let (a, c) = ARAH[d as usize & 3]; self.padat(x + a, y, z + c) } KASUR => { let (a, c) = ARAH[d as usize & 3]; self.at(x + a, y, z + c) == KASUR2 } KASUR2 => { let (a, c) = ARAH[d as usize & 3]; self.at(x - a, y, z - c) == KASUR } PINTU_BUKA => self.at(x, y + 1, z) == PINTU_BUKA_ATAS, PINTU_BUKA_ATAS => self.at(x, y - 1, z) == PINTU_BUKA, _ => true }
    }
    /// Daun di sekitar batang yang ditebang akan gugur kalau tidak ada batang lain di dekatnya.
    pub fn batang_hilang(&mut self, x: i32, y: i32, z: i32) { for c in -4..=4 { for a in -4..=4 { for b in -3..=5 { if daun(self.at(x + a, y + b, z + c)) { let i = ix(x + a, y + b, z + c) as i32; if !self.rontok.contains(&i) { self.rontok.push(i); } } } } } }
    /// Dipanggil tiap detik: tanaman tumbuh, daun gugur, dan rumput menjalar di sekitar pemain.
    pub fn tumbuhkan(&mut self, px: i32, pz: i32, kali: i32) {
        for _ in 0..kali { let k: Vec<i32> = self.tumbuh.iter().copied().collect(); for i in k { let (x, y, z) = dari_ix(i); let id = self.b[i as usize]; if id == BIBIT { if self.r.kena(1.0 / 70.0) { self.tanam_pohon(x, y, z); } } else { let basah = (-4..=4).any(|a| (-4..=4).any(|c| self.air_di(x + a, y - 1, z + c) > 0)); if self.r.kena(if basah { 1.0 / 35.0 } else { 1.0 / 90.0 }) { self.pasang(x, y, z, id + 1); } } }
            for _ in 0..60 { let (x, z) = (px - 40 + self.r.n(81), pz - 40 + self.r.n(81)); if !di(x, 0, z) { continue; } let y = self.permukaan(x, z); let (id, atas) = (self.at(x, y, z), self.at(x, y + 1, z)); if id == TANAH && !padat(atas) && self.air_di(x, y + 1, z) == 0 { for (a, c) in ARAH { for b in -1..=1 { let t = self.at(x + a, y + b, z + c); if matches!(t, RUMPUT | SALJU) { self.pasang(x, y, z, t); } } } } else if id == RUMPUT && atas == 0 && self.r.kena(0.006) { self.pasang(x, y + 1, z, ILALANG); } } }
        for _ in 0..(self.rontok.len() / 5 + 2).min(self.rontok.len()) { let k = self.r.n(self.rontok.len() as i32) as usize; let i = self.rontok.swap_remove(k); let (x, y, z) = dari_ix(i); let id = self.b[i as usize]; if daun(id) && !(-4i32..=4).any(|a| (-4i32..=4).any(|c| (-5..=3).any(|b| pohon(self.at(x + a, y + b, z + c))))) { self.pasang(x, y, z, KOSONG); self.runtuh.push((x, y, z, id)); } }
    }
    /// Bibit menjadi pohon sesuai tanahnya. Kalau tempatnya sempit, ia menunggu.
    pub fn tanam_pohon(&mut self, x: i32, y: i32, z: i32) -> bool { let jenis = match self.at(x, y - 1, z) { SALJU => 1, PASIR => 2, _ => 0 }; let p = rancang_pohon(&mut self.r, jenis); if p.iter().any(|q| pohon(q.3) && (y + q.1 >= T || q.1 > 0 && self.padat(x + q.0, y + q.1, z + q.2) && !daun(self.at(x + q.0, y + q.1, z + q.2)))) { return false; } for (a, b, c, id) in p { let k = self.at(x + a, y + b, z + c); if !padat(k) || (pohon(id) && daun(k)) { self.pasang(x + a, y + b, z + c, id); } } true }

    pub fn buat(benih: u64) -> Self {
        let mut w = Dunia::kosong(benih); let s = benih; let mut r = Acak(s ^ 0xB1717); let peta: Vec<(i32, Wilayah)> = (0..L * L).map(|i| tanah(i % L, i / L, s)).collect();
        // gua dihitung di kisi yang jarang, lalu dihaluskan di antaranya
        const G: i32 = 4; let (gn, gt) = (L / G + 1, T / G + 1); let kisi: Vec<[f32; 3]> = { let baris = |k: i32| { let mut o = Vec::with_capacity((gn * gt) as usize); for i in 0..gn { for j in 0..gt { let (x, y, z) = ((i * G) as f32, (j * G) as f32, (k * G) as f32); o.push([derau3(x / 23.0, y / 15.0, z / 23.0, s ^ 11), derau3(x / 19.0, y / 17.0, z / 19.0, s ^ 12), derau3(x / 34.0, y / 13.0, z / 34.0, s ^ 13)]); } } o }; let bagi = (gn + 3) / 4; std::thread::scope(|t| { let h: Vec<_> = (0..4).map(|q| { let baris = &baris; t.spawn(move || (q * bagi..((q + 1) * bagi).min(gn)).flat_map(baris).collect::<Vec<_>>()) }).collect(); h.into_iter().flat_map(|h| h.join().unwrap()).collect() }) };
        for z in 0..L { for x in 0..L {
            let (h, wil) = peta[(z * L + x) as usize]; let kulit = 3 + (campur(x / 3, z / 3, s ^ 5) * 2.0) as i32; let pasir = wil == Wilayah::Gurun || h <= LAUT + 1; let tua = 14 + (derau(x as f32 / 14.0, z as f32 / 14.0, s ^ 6) * 4.0) as i32; let mulut = derau(x as f32 / 32.0, z as f32 / 32.0, s ^ 14) > 0.42 && h > LAUT + 2; let puncak = h > LAUT + 30 && wil != Wilayah::Salju; let k0 = ix(x, 0, z);
            let (gi, gk) = (x / G, z / G); let (fu, fw) = ((x % G) as f32 / G as f32, (z % G) as f32 / G as f32); let q = |i: i32, j: i32, k: i32, n: usize| kisi[((k * gn + i) * gt + j) as usize][n]; let tegak = |j: i32, n: usize| (q(gi, j, gk, n) * (1.0 - fu) + q(gi + 1, j, gk, n) * fu) * (1.0 - fw) + (q(gi, j, gk + 1, n) * (1.0 - fu) + q(gi + 1, j, gk + 1, n) * fu) * fw; let mut kolom = [[0.0f32; 3]; (T / G + 1) as usize]; for (j, k) in kolom.iter_mut().enumerate().take((h / G + 2) as usize) { *k = [tegak(j as i32, 0), tegak(j as i32, 1), tegak(j as i32, 2)]; }
            for y in 0..=h { let dalam = h - y; let mut id = if y == 0 || (y == 1 && campur(x, z, s) < 0.5) { DASAR } else if y < tua { BATU_TUA } else if puncak { BATU } else if dalam < kulit { if pasir { PASIR } else if dalam == 0 { if wil == Wilayah::Salju { SALJU } else { RUMPUT } } else { TANAH } } else if pasir && dalam < kulit + 4 { BATU_PASIR } else { BATU };
                if y > 2 { let (j, f) = ((y / G) as usize, (y % G) as f32 / G as f32); let v = |n: usize| kolom[j][n] * (1.0 - f) + kolom[j + 1][n] * f; let tebal = if dalam < 6 { if mulut { 0.12 } else { 0.0 } } else if h < LAUT + 2 && dalam < 9 { 0.0 } else { 0.13 + (1.0 - y as f32 / 60.0).max(0.0) * 0.05 }; if tebal > 0.0 && (v(0).abs() < tebal && v(1).abs() < tebal || (y < 30 && dalam > 14 && v(2) > 0.56)) { id = if y <= 6 { MAGMA } else { 0 }; } }
                w.b[k0 + y as usize] = id; }
            for y in h + 1..=LAUT { if y == LAUT && wil == Wilayah::Salju { w.b[k0 + y as usize] = ES; } else { w.air[k0 + y as usize] = 8; } }
        } }
        for (id, n, y0, y1, besar) in [(TANAH, 420, 18, 60, 16), (B_ARANG, 1700, 12, 74, 9), (B_BESI, 1300, 5, 48, 6), (B_EMAS, 420, 3, 26, 5), (B_KRISTAL, 240, 2, 15, 4)] { for _ in 0..n { let (mut x, mut y, mut z) = (r.n(L), y0 + r.n(y1 - y0), r.n(L)); for _ in 0..besar + r.n(besar) { if di(x, y, z) && matches!(w.b[ix(x, y, z)], BATU | BATU_TUA) { w.b[ix(x, y, z)] = id; } let q = ENAM[r.n(6) as usize]; x += q.0; y += q.1; z += q.2; } } }
        // pohon dan tanaman
        for z in 4..L - 4 { for x in 4..L - 4 { let (h, wil) = peta[(z * L + x) as usize]; let u = w.at(x, h, z); if h <= LAUT - 1 || w.at(x, h + 1, z) != 0 || u == 0 { continue; } let q = r.f(); let (jenis, jarang) = match (wil, u) { (Wilayah::Hutan, RUMPUT) => (0, 0.026), (Wilayah::Padang, RUMPUT) => (0, 0.0025), (Wilayah::Salju, SALJU) => (1, 0.014), (Wilayah::Hutan | Wilayah::Padang, PASIR) => (2, 0.02), (Wilayah::Gurun, PASIR) if h > LAUT + 1 => (9, 0.008), _ => (9, 0.0) };
            if q < jarang { if jenis == 9 { for k in 1..=2 + r.n(2) { w.b[ix(x, h + k, z)] = KAKTUS; } } else if !(-2..=2).any(|a| (-2..=2).any(|c| (0..4).any(|b| pohon(w.at(x + a, h + b, z + c))))) && h < T - 14 { for (a, b, c, id) in rancang_pohon(&mut r, jenis) { let (p, y, t) = (x + a, h + 1 + b, z + c); if di(p, y, t) { let i = ix(p, y, t); if w.b[i] == 0 || pohon(id) && !padat(w.b[i]) || pohon(id) && daun(w.b[i]) { w.b[i] = id; } } } } continue; }
            if u == RUMPUT { let q = r.f(); let ladang = derau(x as f32 / 12.0, z as f32 / 12.0, s ^ 31) > 0.35; w.b[ix(x, h + 1, z)] = if q < 0.1 { ILALANG } else if ladang && q < 0.14 { BUNGA_MERAH } else if ladang && q < 0.18 { BUNGA_KUNING } else { 0 }; } } }
        for _ in 0..9000 { let (x, y, z) = (r.n(L), 8 + r.n(34), r.n(L)); if w.at(x, y, z) == 0 && w.air_di(x, y, z) == 0 && matches!(w.at(x, y - 1, z), BATU | BATU_TUA) && y < peta[(z * L + x) as usize].0 { w.b[ix(x, y, z)] = JAMUR; } }
        // bilik harta peninggalan penghuni lama, di dekat gua supaya bisa ditemukan
        let mut jadi = 0; for _ in 0..4000 { if jadi >= 26 { break; } let (x, y, z) = (10 + r.n(L - 28), 9 + r.n(24), 10 + r.n(L - 28)); if w.at(x - 1, y + 1, z + 3) != 0 && w.at(x + 7, y + 1, z + 3) != 0 || (0..7).any(|a| (0..7).any(|c| peta[((z + c) * L + x + a) as usize].0 < y + 9 || (0..5).any(|b| matches!(w.at(x + a, y + b, z + c), PETI | BATA | MAGMA)))) { continue; }
            for a in 0..7 { for c in 0..7 { for b in 0..5 { let tepi = a == 0 || a == 6 || c == 0 || c == 6 || b == 0 || b == 4; let lubang = (a == 0 || a == 6) && c == 3 && (1..3).contains(&b); w.b[ix(x + a, y + b, z + c)] = if lubang || !tepi { 0 } else if r.kena(0.16) { KERAKAL } else { BATA }; } } } let p = ix(x + 3, y + 1, z + 5); w.b[p] = PETI; w.arah.insert(p as i32, 3); for a in [1, 5] { w.b[ix(x + a, y + 1, z + 5)] = OBOR; }
            let mut q = Wadah { s: vec![Slot::default(); 27], ..Default::default() }; for _ in 0..3 + r.n(3) { let (id, n) = match r.n(if y < 18 { 9 } else { 7 }) { 0 => (ARANG, 3 + r.n(6)), 1 => (ROTI, 1 + r.n(3)), 2 => (BESI, 1 + r.n(4)), 3 => (OBOR, 4 + r.n(8)), 4 => (PANAH, 4 + r.n(10)), 5 => (MERCON, 1 + r.n(3)), 6 => (BIBIT, 1 + r.n(3)), 7 => (KRISTAL, 1 + r.n(2)), _ => (EMAS, 1 + r.n(4)) }; q.s[r.n(27) as usize] = Slot::baru(id, n as u8); } w.wadah.insert(p as i32, q); jadi += 1; }
        // yang terpotong gua dibereskan, lalu air di tepi lubang dibangunkan
        for z in 0..L { for x in 0..L { for y in 1..T - 1 { let i = ix(x, y, z); let id = w.b[i]; if id == PASIR && w.b[i - 1] == 0 && w.air[i - 1] == 0 { w.b[i] = BATU_PASIR; } if (tanaman(id) && !w.bisa_tumbuh(id, x, y, z)) || (id == KAKTUS && !matches!(w.b[i - 1], PASIR | KAKTUS)) { w.b[i] = 0; } if w.air[i] > 0 && ENAM[..4].iter().chain([&ENAM[5]]).any(|(a, b, c)| di(x + a, y + b, z + c) && w.at(x + a, y + b, z + c) == 0 && w.air_di(x + a, y + b, z + c) == 0) { w.bangunkan(x, y, z); } } } }
        w.runtuh.clear(); w.sinari_semua(); for _ in 0..30 { w.alirkan(60000); } w.runtuh.clear(); w
    }
    /// Tempat mulai: padang rumput di dekat tengah pulau, di tanah kering, dekat pohon.
    pub fn awal(&self) -> (f32, f32, f32) { for a in 0..L / 2 - 20 { for k in 0..(a * 8).max(1) { let u = k as f32 / (a * 8).max(1) as f32 * std::f32::consts::TAU; let (x, z) = (L / 2 + (u.cos() * a as f32) as i32, L / 2 + (u.sin() * a as f32) as i32); let h = self.permukaan(x, z); if h > LAUT && h < LAUT + 16 && self.at(x, h, z) == RUMPUT && (1..4).all(|b| !padat(self.at(x, h + b, z))) && self.sinar(x, h + 1, z).0 == 15 && ARAH.iter().all(|(p, q)| (self.permukaan(x + p * 2, z + q * 2) - h).abs() < 2) && (-9..=9).any(|p| (-9..=9).any(|q| pohon(self.at(x + p, self.permukaan(x + p, z + q) + 1, z + q)))) { return (x as f32 + 0.5, h as f32 + 1.0, z as f32 + 0.5); } } } let c = L / 2; (c as f32 + 0.5, self.permukaan(c, c) as f32 + 1.0, c as f32 + 0.5) }

    // ---------- mesin tinta ----------
    /// Jalur tinta yang tersambung ke petak ini: di samping, atau naik dan turun satu undakan.
    pub fn sambungan(&self, x: i32, y: i32, z: i32) -> Vec<(i32, i32, i32)> { let mut o = vec![]; for (a, c) in ARAH { for b in [0, 1, -1] { let (p, q, r) = (x + a, y + b, z + c); if !matches!(self.at(p, q, r), JALUR | JALUR_NYALA) || b == 1 && self.padat(x, y + 1, z) || b == -1 && self.padat(p, y, r) { continue; } o.push((p, q, r)); } } o }
    /// Menghitung ulang aliran: jalur dan lampion menyala atau padam. Mengembalikan pintu dan mercon yang baru dialiri, lalu yang baru berhenti.
    pub fn alirkan_tinta(&mut self) -> (Vec<i32>, Vec<i32>) {
        let mut hidup: HashSet<i32> = self.mesin.iter().copied().filter(|i| sumber(self.b[*i as usize])).collect(); let mut q: VecDeque<i32> = hidup.iter().copied().collect(); while let Some(i) = q.pop_front() { let (x, y, z) = dari_ix(i); for (a, b, c) in self.sambungan(x, y, z) { let j = ix(a, b, c) as i32; if hidup.insert(j) { q.push_back(j); } } }
        let mut kini = HashSet::new(); for i in &hidup { let (x, y, z) = dari_ix(*i); for (a, b, c) in ENAM { let (p, q, r) = (x + a, y + b, z + c); match self.at(p, q, r) { MERCON | PINTU | PINTU_BUKA => { kini.insert(ix(p, q, r) as i32); } PINTU_ATAS | PINTU_BUKA_ATAS => { kini.insert(ix(p, q - 1, r) as i32); } _ => {} } } }
        for i in self.mesin.iter().copied().collect::<Vec<_>>() { let (x, y, z) = dari_ix(i); let id = self.b[i as usize]; let mau = match id { JALUR | JALUR_NYALA => if hidup.contains(&i) { JALUR_NYALA } else { JALUR }, LAMPION | LAMPION_NYALA => if ENAM.iter().any(|(a, b, c)| di(x + a, y + b, z + c) && hidup.contains(&(ix(x + a, y + b, z + c) as i32))) { LAMPION_NYALA } else { LAMPION }, _ => id }; if mau != id { self.pasang(x, y, z, mau); } }
        let mut baru: Vec<i32> = kini.difference(&self.dialiri).copied().collect(); let mut henti: Vec<i32> = self.dialiri.difference(&kini).copied().collect(); baru.sort(); henti.sort(); self.dialiri = kini; self.arus = false; (baru, henti)
    }

    // ---------- simpanan ----------
    pub fn tulis(&self, o: &mut Vec<u8>) {
        o.extend(self.benih.to_le_bytes()); o.extend(self.waktu.to_le_bytes()); for v in [&self.b, &self.air] { let mut i = 0; while i < v.len() { let a = v[i]; let mut n = 1; while i + n < v.len() && v[i + n] == a && n < 65535 { n += 1; } o.extend((n as u16).to_le_bytes()); o.push(a); i += n; } }
        o.extend((self.arah.len() as u32).to_le_bytes()); for (k, d) in &self.arah { o.extend(k.to_le_bytes()); o.push(*d); } o.extend((self.wadah.len() as u32).to_le_bytes()); for (k, w) in &self.wadah { o.extend(k.to_le_bytes()); for f in [w.api, w.api_penuh, w.maju] { o.extend(f.to_le_bytes()); } tulis_slot(&w.s, o); }
    }
    pub fn baca(p: &mut Pembaca) -> Option<Self> {
        let mut w = Dunia::kosong(p.u64()?); w.waktu = p.f64()?; if !w.waktu.is_finite() || w.waktu < 0.0 { return None; } let n = w.b.len(); for k in 0..2 { let v = if k == 0 { &mut w.b } else { &mut w.air }; let mut i = 0; while i < n { let m = p.u16()? as usize; let x = p.u8()?; if m == 0 || i + m > n || (k == 0 && x >= 100) || (k == 1 && x > 8) { return None; } v[i..i + m].fill(x); i += m; } }
        for _ in 0..p.u32()? { let k = p.u32()? as i32; let d = p.u8()?; if k < 0 || k as usize >= n || d > 4 { return None; } w.arah.insert(k, d); } for _ in 0..p.u32()? { let k = p.u32()? as i32; if k < 0 || k as usize >= n { return None; } let (api, api_penuh, maju) = (p.f32()?, p.f32()?, p.f32()?); w.wadah.insert(k, Wadah { api, api_penuh, maju, s: baca_slot(p)? }); }
        for i in 0..n { let id = w.b[i]; if id == BIBIT || (GANDUM0..GANDUM3).contains(&id) { w.tumbuh.insert(i as i32); } if mesin(id) { w.mesin.insert(i as i32); w.arus = true; } if w.air[i] % 8 != 0 { let (x, y, z) = dari_ix(i as i32); w.bangunkan(x, y, z); } } w.sinari_semua(); Some(w)
    }
}
pub fn tulis_slot(s: &[Slot], o: &mut Vec<u8>) { o.push(s.len() as u8); for a in s { o.push(a.id); o.push(a.n); o.extend(a.aus.to_le_bytes()); } }
pub fn baca_slot(p: &mut Pembaca) -> Option<Vec<Slot>> { let n = p.u8()?; (0..n).map(|_| { let s = Slot { id: p.u8()?, n: p.u8()?, aus: p.u16()? }; Some(if s.n == 0 || sifat(s.id).nama.is_empty() { Slot::default() } else { s }) }).collect() }
pub struct Pembaca<'a> { pub d: &'a [u8] }
impl Pembaca<'_> { fn k<const N: usize>(&mut self) -> Option<[u8; N]> { let (a, b) = self.d.split_first_chunk::<N>()?; self.d = b; Some(*a) } pub fn u8(&mut self) -> Option<u8> { Some(self.k::<1>()?[0]) } pub fn u16(&mut self) -> Option<u16> { self.k().map(u16::from_le_bytes) } pub fn u32(&mut self) -> Option<u32> { self.k().map(u32::from_le_bytes) } pub fn u64(&mut self) -> Option<u64> { self.k().map(u64::from_le_bytes) } pub fn f32(&mut self) -> Option<f32> { self.k().map(f32::from_le_bytes).filter(|x| x.is_finite()) } pub fn f64(&mut self) -> Option<f64> { self.k().map(f64::from_le_bytes) } }

/// Batang dan daun sebuah pohon, dihitung dari petak paling bawahnya. 0 jati, 1 pinus, 2 kelapa.
fn rancang_pohon(r: &mut Acak, jenis: u8) -> Vec<(i32, i32, i32, u8)> {
    let mut o = vec![]; match jenis {
        0 => { let besar = r.kena(0.12); let t = if besar { 8 + r.n(3) } else { 4 + r.n(3) }; let lebar: &[i32] = if besar { &[2, 3, 3, 3, 2, 1] } else { &[2, 2, 1, 1] }; for (k, q) in lebar.iter().enumerate() { let y = t + 1 - lebar.len() as i32 + 1 + k as i32; for a in -q..=*q { for c in -q..=*q { if a.abs() == *q && c.abs() == *q && (*q == 1 && k + 1 == lebar.len() || *q > 1 && r.kena(0.65)) { continue; } o.push((a, y, c, DAUN)); } } } for y in 0..t { o.push((0, y, 0, KAYU)); } }
        1 => { let t = 7 + r.n(4); for y in 2..=t + 1 { let q = match t + 1 - y { 0 => 0, 1 => 1, k => 1 + (k % 2) + (k / 5) }; for a in -q..=q { for c in -q..=q { if a.abs() + c.abs() <= q + q / 2 { o.push((a, y, c, DAUN_PINUS)); } } } } for y in 0..t { o.push((0, y, 0, KAYU_PINUS)); } }
        _ => { let t = 6 + r.n(3); let (a, c) = ARAH[r.n(4) as usize]; let (px, pz) = (a, c); for (p, q) in ARAH.iter().copied().chain([(1, 1), (-1, 1), (1, -1), (-1, -1)]) { let n = if p * q == 0 { 4 } else { 2 }; for k in 1..=n { o.push((px + p * k, t - if k > 2 { 1 } else { 0 } - (k > 3) as i32, pz + q * k, DAUN_KELAPA)); } } o.push((px, t, pz, DAUN_KELAPA)); for y in 0..t { let g = (y > t / 2) as i32; o.push((a * g, y, c * g, KAYU_KELAPA)); if y == t / 2 { o.push((a, y, c, KAYU_KELAPA)); } } }
    } o
}
/// Tinggi tanah dan wilayahnya.
pub fn tanah(x: i32, z: i32, b: u64) -> (i32, Wilayah) {
    let (fx, fz) = (x as f32, z as f32); let (dx, dz) = ((fx / L as f32 - 0.5) * 2.0, (fz / L as f32 - 0.5) * 2.0); let d = (dx.powi(4) + dz.powi(4)).powf(0.25) + derau(fx / 38.0, fz / 38.0, b ^ 9) * 0.11; let darat = halus(((0.86 - d) / 0.2).clamp(0.0, 1.0)); let tengah = halus((((dx * dx + dz * dz).sqrt() - 0.12) / 0.22).clamp(0.0, 1.0));
    let bukit = lapis(fx / 80.0, fz / 80.0, b ^ 1); let kasar = lapis(fx / 24.0, fz / 24.0, b ^ 4); let gunung = halus(((derau(fx / 74.0, fz / 74.0, b ^ 2) - 0.08) / 0.5).clamp(0.0, 1.0)) * tengah; let mut h = LAUT as f32 + 5.5 + bukit * 5.5 + kasar * 2.6 + gunung * (13.0 + (1.0 - derau(fx / 27.0, fz / 27.0, b ^ 7).abs()) * 22.0 + kasar * 5.0);
    let sungai = derau(fx / 60.0, fz / 60.0, b ^ 8).abs(); h -= (h - (LAUT as f32 - 3.0)).max(0.0) * halus(((0.1 - sungai) / 0.07).clamp(0.0, 1.0)) * tengah * (1.0 - gunung); let h = ((LAUT as f32 - 13.0 + kasar * 3.0) * (1.0 - darat) + h * darat).round().clamp(8.0, T as f32 - 14.0) as i32;
    let suhu = derau(fx / 90.0, fz / 90.0, b ^ 3) * 0.55 + dz * if campur(1, 1, b) < 0.5 { 0.75 } else { -0.75 }; (h, if h < LAUT - 1 && suhu > -0.38 { Wilayah::Laut } else if suhu > 0.38 { Wilayah::Gurun } else if suhu < -0.38 || h > LAUT + 36 { Wilayah::Salju } else if derau(fx / 44.0, fz / 44.0, b ^ 21) > -0.05 { Wilayah::Hutan } else { Wilayah::Padang })
}

#[cfg(test)] mod tes { use super::*;
    fn sama(w: &Dunia) -> usize { let mut v = Dunia::kosong(1); v.b = w.b.clone(); v.air = w.air.clone(); v.sinari_semua(); v.c.iter().zip(&w.c).filter(|(a, b)| a != b).count() }
    /// Cahaya yang diperbarui sedikit demi sedikit harus sama dengan yang dihitung ulang dari awal.
    #[test] fn cahaya_bertahap_sama_dengan_ulang() { let mut w = Dunia::kosong(3); for z in 100..160 { for x in 100..160 { for y in 0..40 { w.b[ix(x, y, z)] = BATU; } } } w.sinari_semua(); let mut r = Acak(5); for n in 0..900 { let (x, y, z) = (120 + r.n(12), 30 + r.n(18), 120 + r.n(12)); let id = [0, 0, 0, BATU, OBOR, LAMPU, DAUN, KACA, TUNGKU_NYALA][r.n(9) as usize]; if n % 11 == 0 && !w.padat(x, y, z) { let a = r.n(9) as u8; w.pasang_air(x, y, z, a); } else { w.pasang(x, y, z, id); } } assert_eq!(sama(&w), 0); }
    #[test] fn obor_menerangi_gua_dan_padam_saat_dicabut() { let mut w = Dunia::kosong(3); w.b.fill(BATU); for x in 100..120 { w.b[ix(x, 20, 100)] = 0; } w.sinari_semua(); assert!(w.sinar(110, 20, 100) == (0, 0)); w.pasang(105, 20, 100, OBOR); assert!(w.sinar(105, 20, 100).1 == 14 && w.sinar(110, 20, 100).1 == 9 && w.sinar(119, 20, 100).1 == 0); w.pasang(105, 20, 100, 0); assert!(w.sinar(106, 20, 100).1 == 0); }
    #[test] fn air_merambat_lalu_surut() { let mut w = Dunia::kosong(3); for z in 90..130 { for x in 90..130 { w.b[ix(x, 20, z)] = BATU; } } w.sinari_semua(); w.pasang_air(110, 21, 110, 8); for _ in 0..40 { w.alirkan(9999); } assert!(w.air_di(111, 21, 110) == 7 && w.air_di(117, 21, 110) == 1 && w.air_di(118, 21, 110) == 0); w.pasang_air(110, 21, 110, 0); for _ in 0..60 { w.alirkan(9999); } assert!(w.air.iter().all(|a| *a == 0)); w.pasang_air(110, 24, 110, 8); for _ in 0..20 { w.alirkan(9999); } assert!(w.air_di(110, 22, 110) == 7 && w.air_di(112, 21, 110) > 0 && w.air_di(111, 23, 110) == 0); assert_eq!(sama(&w), 0); }
    #[test] fn dunia_lengkap() { for b in [1u64, 2026, 77, 5, 31337, 900] { let w = Dunia::buat(b); let ada = |id: u8| w.b.iter().filter(|x| **x == id).count(); for id in [RUMPUT, PASIR, SALJU, KAYU, KAYU_PINUS, KAYU_KELAPA, KAKTUS, B_ARANG, B_BESI, B_EMAS, B_KRISTAL, MAGMA, JAMUR, PETI] { assert!(ada(id) > 5, "benih {b}: {} hanya {}", sifat(id).nama, ada(id)); } let gua = (0..w.b.len()).filter(|i| w.b[*i] == 0 && w.air[*i] == 0 && w.c[*i] >> 4 == 0).count(); assert!(gua > 60000 && gua < 900000, "gua {gua}"); let (x, y, z) = w.awal(); assert!(y as i32 > LAUT && w.at(x as i32, y as i32 - 1, z as i32) == RUMPUT, "awal {x} {y} {z}"); assert_eq!(sama(&w), 0); for i in 0..L { assert!(w.permukaan(i, 1) <= LAUT && w.permukaan(1, i) <= LAUT); } let tinggi = (0..L * L).map(|i| w.permukaan(i % L, i / L)).max().unwrap(); assert!(tinggi > LAUT + 15, "gunung {tinggi}"); } }
    #[test] fn bibit_menjadi_pohon_dan_daun_gugur() { let mut w = Dunia::kosong(3); for z in 90..130 { for x in 90..130 { w.b[ix(x, 20, z)] = RUMPUT; } } w.sinari_semua(); w.pasang(110, 21, 110, BIBIT); w.tumbuhkan(110, 110, 900); assert!(pohon(w.at(110, 21, 110)) && pohon(w.at(110, 24, 110)) && w.b.iter().any(|b| daun(*b))); for y in 21..40 { if pohon(w.at(110, y, 110)) { w.pasang(110, y, 110, 0); w.batang_hilang(110, y, 110); } } for _ in 0..80 { w.tumbuhkan(110, 110, 1); } assert!(!w.b.iter().any(|b| daun(*b))); }
}
