//! Kendali layar sentuh: lingkaran jalan di kiri, melihat dengan menggeser, dan tombol gali, pakai, serta lompat di kanan.
use crate::{barang::*, desain::*, gambar::*, layar::*, permainan::*, token::*}; use std::{collections::VecDeque, time::Instant};
#[derive(Clone, Copy, PartialEq, Debug)] pub enum Guna { Stik, Lihat, Gali, Pakai, Lompat, Jongkok, Menu, Gulir, Seret, Diam }
struct Jari { id: i32, awal: (f32, f32), kini: (f32, f32), guna: Guna, sejak: Instant }
/// Semua jari di layar, dan yang mereka minta sejak gambar terakhir.
#[derive(Default)] pub struct Sentuh { jari: Vec<Jari>, pub lihat: (f32, f32), baru: Vec<Guna>, /** ketukan di menu yang menunggu dijalankan: letak, dan apakah ditahan lama */ ketuk: VecDeque<(f32, f32, bool)>, roda: f32, xy: Option<(f32, f32)>, pub jongkok: bool, pub fps: bool }
/// Letak tombol: titik tengah dan jari-jari.
struct Letak { stik: (f32, f32, f32), gali: (f32, f32, f32), pakai: (f32, f32, f32), lompat: (f32, f32, f32), jongkok: (f32, f32, f32), atas: [(f32, f32, f32); 4] }
fn letak(k: &Kuas) -> Letak { let u = satuan(k); let (l, h) = (k.l, k.t); Letak { stik: (62.0 * u, h - 58.0 * u, 32.0 * u), lompat: (l - 32.0 * u, h - 32.0 * u, 19.0 * u), gali: (l - 78.0 * u, h - 44.0 * u, 21.0 * u), pakai: (l - 40.0 * u, h - 86.0 * u, 21.0 * u), jongkok: (24.0 * u, h - 122.0 * u, 14.0 * u), atas: [0.0, 1.0, 2.0, 3.0].map(|i| (l - (113.0 + i * 29.0) * u, 15.0 * u, 12.0 * u)) } }
fn kena(p: (f32, f32), c: (f32, f32, f32), longgar: f32) -> bool { (p.0 - c.0).hypot(p.1 - c.1) <= c.2 * longgar }
fn tutup(k: &Kuas) -> (f32, f32, f32, f32) { let u = satuan(k); (k.l - 65.0 * u, 5.0 * u, 58.0 * u, 22.0 * u) }

impl Sentuh {
    /// Jari turun (0), bergeser (1), naik (2), atau semuanya dibatalkan sistem (3).
    pub fn terima(&mut self, k: &Kuas, ui: &mut Ui, g: Option<&mut Permainan>, (aksi, id, x, y): (i32, i32, f32, f32)) {
        let u = satuan(k); let p = (x, y);
        match aksi {
            0 => { self.jari.retain(|j| j.id != id); let mati = g.as_ref().is_some_and(|g| g.p.mati); let mut guna = Guna::Menu;
                if ui.layar == Layar::Main && !mati { if let Some(g) = g { let q = letak(k); let (x0, y0, s) = baris_tangan(k); guna = if let Some(i) = q.atas.iter().position(|c| kena(p, *c, 1.2)) { ui.layar = [Layar::Jeda, Layar::Peta, Layar::Teman, Layar::Tas(None)][i]; ui.gulir = 0.0; Guna::Diam } else if x > k.l - 98.0 * u && y < 26.0 * u { self.fps = !self.fps; Guna::Diam } else if y > y0 - 4.0 * u && x > x0 - 2.0 * u && x < x0 + 9.0 * s { g.p.pilih = (((x - x0) / s).max(0.0) as usize).min(8); Guna::Diam } else if kena(p, q.gali, 1.2) { Guna::Gali } else if kena(p, q.pakai, 1.2) { Guna::Pakai } else if kena(p, q.lompat, 1.25) { Guna::Lompat } else if kena(p, q.jongkok, 1.3) { self.jongkok = !self.jongkok; Guna::Jongkok } else if x < k.l * 0.4 && y > k.t * 0.3 && !self.jari.iter().any(|j| j.guna == Guna::Stik) { Guna::Stik } else { Guna::Lihat }; self.baru.push(guna); } }
                else if self.jari.iter().any(|j| matches!(j.guna, Guna::Menu | Guna::Gulir | Guna::Seret)) { guna = Guna::Diam; } else { self.xy = Some(p); }
                self.jari.push(Jari { id, awal: p, kini: p, guna, sejak: Instant::now() }); }
            1 => { let kreatif = g.is_some_and(|g| g.mode == Mode::Kreatif); let Some(j) = self.jari.iter_mut().find(|j| j.id == id) else { return }; let d = (x - j.kini.0, y - j.kini.1); j.kini = p; let jauh = (x - j.awal.0).hypot(y - j.awal.1) > 7.0 * u; match j.guna {
                Guna::Lihat | Guna::Gali | Guna::Pakai | Guna::Lompat => { self.lihat.0 += d.0; self.lihat.1 += d.1; }
                Guna::Menu => { self.xy = Some(p); if jauh { let tas = matches!(ui.layar, Layar::Tas(_)); let kanan = j.awal.0 > k.l / 2.0; j.guna = if tas && kanan && kreatif { Guna::Gulir } else if tas && !(kanan && ui.pegang.kosong()) { if ui.pegang.kosong() { self.ketuk.push_back((j.awal.0, j.awal.1, false)); } Guna::Seret } else { Guna::Diam }; if j.guna == Guna::Diam { self.xy = None; } } }
                Guna::Gulir => { self.xy = Some(j.awal); self.roda += d.1 / (19.0 * u * besar_tas(k)); } Guna::Seret => self.xy = Some(p), _ => {} } }
            2 => { let Some(i) = self.jari.iter().position(|j| j.id == id) else { return }; let j = self.jari.remove(i); match j.guna { Guna::Menu => self.ketuk.push_back((j.awal.0, j.awal.1, false)), Guna::Seret => self.ketuk.push_back((x, y, false)), _ => {} } }
            _ => self.jari.clear() }
    }
    /// Layar berganti: jari yang masih menempel tidak boleh ikut menekan layar yang baru.
    pub fn ganti_layar(&mut self) { for j in &mut self.jari { j.guna = Guna::Diam; } self.baru.clear(); self.ketuk.clear(); self.xy = None; self.lihat = (0.0, 0.0); }
    fn tahan(&self, g: Guna) -> bool { self.jari.iter().any(|j| j.guna == g) }
    /// Arah lingkaran jalan, panjangnya boleh lebih dari 1 kalau jarinya melewati tepi.
    fn stik(&self, k: &Kuas) -> Option<((f32, f32), (f32, f32))> { let u = satuan(k); let q = letak(k).stik; self.jari.iter().find(|j| j.guna == Guna::Stik).map(|j| { let c = if kena(j.awal, q, 0.75) { (q.0, q.1) } else { j.awal }; (c, ((j.kini.0 - c.0) / (28.0 * u), (j.kini.1 - c.1) / (28.0 * u))) }) }
    pub fn perintah(&mut self, k: &Kuas, g: &Permainan) -> Perintah {
        let baru = std::mem::take(&mut self.baru); let ada = |x: Guna| baru.contains(&x); let mut q = Perintah { naik: self.tahan(Guna::Lompat), naik_baru: ada(Guna::Lompat), gali: self.tahan(Guna::Gali), gali_baru: ada(Guna::Gali), pakai: self.tahan(Guna::Pakai), pakai_baru: ada(Guna::Pakai), ..Default::default() };
        if g.p.terbang { self.jongkok = false; } q.jongkok = if g.p.terbang { self.tahan(Guna::Jongkok) } else { self.jongkok };
        if let Some((_, (x, y))) = self.stik(k) { let p = x.hypot(y); if p > 0.16 { let s = p.min(1.0) / p; q.samping = x * s; q.maju = -y * s; q.lari = p > 1.3; } }
        // naik sendiri satu balok saat jalannya terhalang, supaya ibu jari kanan bebas melihat
        let b = &g.p.b; if b.tapak && b.mentok && !q.jongkok && q.maju.hypot(q.samping) > 0.45 { let (s, c) = g.p.yaw.sin_cos(); let d = (s * q.maju - c * q.samping, c * q.maju + s * q.samping); let n = d.0.hypot(d.1); let y = (b.y + 0.05).floor() as i32; let (x, z) = ((b.x + d.0 / n * 0.72).floor() as i32, (b.z + d.1 / n * 0.72).floor() as i32); let (hx, hz) = (b.x.floor() as i32, b.z.floor() as i32); if g.w.padat(x, y, z) && !g.w.padat(x, y + 1, z) && !g.w.padat(x, y + 2, z) && !g.w.padat(hx, y + 2, hz) { q.naik = true; } }
        q
    }
    /// Keadaan menu untuk gambar ini. Satu ketukan dijalankan per gambar.
    pub fn tikus(&mut self, k: &Kuas, ui: &mut Ui) -> Tikus {
        let tas = matches!(ui.layar, Layar::Tas(_)); if tas { for j in &mut self.jari { if j.guna == Guna::Menu && j.sejak.elapsed().as_secs_f32() > 0.42 { j.guna = Guna::Diam; self.ketuk.push_back((j.awal.0, j.awal.1, true)); } } }
        let mut m = Tikus { x: -500.0, y: -500.0, tahan: self.jari.iter().any(|j| j.guna == Guna::Menu), roda: std::mem::take(&mut self.roda), ..Default::default() }; if let Some(p) = self.xy { (m.x, m.y) = p; }
        if let Some((x, y, lama)) = self.ketuk.pop_front() { (m.x, m.y) = (x, y); let (a, b, c, d) = tutup(k); if tas && x >= a - 6.0 && x < a + c + 6.0 && y < b + d + 6.0 { ui.layar = Layar::Main; } else { m.klik = !lama; m.kanan = lama; } if tas { self.xy = Some((x, y)); } } else if !tas && !self.jari.iter().any(|j| j.guna == Guna::Menu) { self.xy = None; } m
    }
    /// Tombol-tombolnya, digambar setelah tampilan lain.
    pub fn gambar(&self, k: &mut Kuas, ui: &Ui, g: &Permainan) {
        let u = satuan(k); if matches!(ui.layar, Layar::Tas(_)) { let (x, y, l, h) = tutup(k); let m = Tikus { x: -500.0, y: -500.0, ..Default::default() }; tombol(k, &m, x, y, l, h, crate::bahasa::t("Tutup"), Rupa::Utama, u); return; } if ui.layar != Layar::Main || g.p.mati || g.tidur > 0.0 { return; }
        let q = letak(k); let cakram = |k: &mut Kuas, c: (f32, f32, f32), tekan: bool, a: f32| { k.bulat(c.0, c.1, c.2 + 1.5 * u, c.2 + 1.5 * u, tembus(TINTA, a)); k.bulat(c.0, c.1, c.2, c.2, tembus(if tekan { AKSEN_SENTUH } else { KERTAS }, (a + 0.12).min(1.0))); };
        // lingkaran jalan
        let (c, d) = self.stik(k).unwrap_or(((q.stik.0, q.stik.1), (0.0, 0.0))); let p = d.0.hypot(d.1); let s = if p > 1.0 { 1.0 / p } else { 1.0 }; k.bulat(c.0, c.1, q.stik.2 + 1.5 * u, q.stik.2 + 1.5 * u, tembus(TINTA, 0.4)); k.bulat(c.0, c.1, q.stik.2, q.stik.2, tembus(if p > 1.3 { AKSEN } else { KERTAS }, 0.34)); cakram(k, (c.0 + d.0 * s * 22.0 * u, c.1 + d.1 * s * 22.0 * u, 13.0 * u), p > 0.16, 0.7);
        let panah = |k: &mut Kuas, c: (f32, f32, f32), naik: f32| { let r = c.2 * 0.42; for (t, w) in [(4.5 * u, TINTA)] { k.garis((c.0, c.1 + r * naik), (c.0, c.1 - r * naik), t, w); k.garis((c.0 - r * 0.8, c.1 - r * 0.2 * naik), (c.0, c.1 - r * naik), t, w); k.garis((c.0 + r * 0.8, c.1 - r * 0.2 * naik), (c.0, c.1 - r * naik), t, w); } };
        cakram(k, q.lompat, self.tahan(Guna::Lompat), 0.62); panah(k, q.lompat, 1.0); cakram(k, q.jongkok, self.jongkok || self.tahan(Guna::Jongkok), 0.62); panah(k, q.jongkok, -1.0);
        cakram(k, q.gali, self.tahan(Guna::Gali), 0.62); let b = 27.0 * u; rupa(k, alat(BELIUNG, 2), q.gali.0 - b / 2.0, q.gali.1 - b / 2.0, b, PUTIH);
        cakram(k, q.pakai, self.tahan(Guna::Pakai), 0.62); let s = g.p.pegang(); if s.kosong() { k.bulat(q.pakai.0, q.pakai.1, 9.0 * u, 9.0 * u, TINTA); k.bulat(q.pakai.0, q.pakai.1, 6.0 * u, 6.0 * u, KERTAS); } else { let b = 25.0 * u; rupa(k, s.id, q.pakai.0 - b / 2.0, q.pakai.1 - b / 2.0, b, PUTIH); }
        for (i, c) in q.atas.iter().enumerate() { cakram(k, *c, false, 0.75); match i {
            0 => for d in [-3.2, 3.2] { k.kotak(c.0 + (d - 1.7) * u, c.1 - 5.0 * u, 3.4 * u, 10.0 * u, TINTA); }
            1 => { for (n, w) in [HIJAU, KUNING, NAPAS].iter().enumerate() { let x = c.0 + (n as f32 * 5.0 - 7.5) * u; let y = c.1 - (5.5 - (n % 2) as f32 * 1.6) * u; k.kotak(x - 0.8 * u, y - 0.8 * u, 6.6 * u, 11.6 * u, TINTA); k.kotak(x, y, 5.0 * u, 10.0 * u, *w); } }
            2 => for (d, w) in [(-3.6, UNGU), (3.6, MERAH)] { k.bulat(c.0 + d * u, c.1, 5.0 * u, 5.0 * u, TINTA); k.bulat(c.0 + d * u, c.1, 4.0 * u, 4.0 * u, w); for e in [-1.3, 1.3] { k.bulat(c.0 + (d + e) * u, c.1 - 0.5 * u, 0.8 * u, 1.2 * u, KERTAS); } }
            _ => { let b = 16.0 * u; rupa(k, PETI, c.0 - b / 2.0, c.1 - b / 2.0, b, PUTIH); } } }
    }
}
