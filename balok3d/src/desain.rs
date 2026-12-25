//! Komponen tampilan Dunia Balok: lembar kertas bergaris tinta. Semua layar memakai ini, dan semua warnanya dari token.rs.
use crate::{gambar::*, token::*}; use std::cell::{Cell, RefCell};
/// Mouse dan papan ketik untuk satu gambar. `urut` menghitung tombol, supaya tombol bisa dipilih dengan panah.
#[derive(Clone, Default)] pub struct Tikus { pub x: f32, pub y: f32, pub klik: bool, pub kanan: bool, pub shift: bool, pub roda: f32, pub tahan: bool, pub enter: bool, pub spasi: bool, pub fokus: Option<usize>, pub urut: Cell<usize>, /** titik tengah semua petak barang di layar ini, untuk dipilih dengan panah */ pub titik: RefCell<Vec<(f32, f32)>> }
/// Petak barang: dicatat supaya panah bisa sampai ke sana. Benar kalau sedang ditunjuk.
pub fn petak(m: &Tikus, x: f32, y: f32, s: f32) -> bool { m.titik.borrow_mut().push((x + s * 0.47, y + s * 0.47)); di_dalam(m, x, y, s, s) }
/// Petak terdekat ke arah panah. Yang terlalu menyerong tidak dihitung.
pub fn tetangga(v: &[(f32, f32)], a: (f32, f32), d: (f32, f32)) -> Option<(f32, f32)> { v.iter().filter_map(|p| { let (x, y) = (p.0 - a.0, p.1 - a.1); let lurus = x * d.0 + y * d.1; let serong = (x * d.1).abs() + (y * d.0).abs(); (lurus > 2.0 && serong <= lurus * 1.3).then_some((lurus + serong * 2.5, *p)) }).min_by(|a, b| a.0.total_cmp(&b.0)).map(|q| q.1) }
#[derive(Clone, Copy, PartialEq, Debug)] pub enum Rupa { Utama, Biasa, Bahaya, Mati }
/// Di layar sentuh semuanya digambar lebih besar, dan daerah tombol sedikit lebih lebar daripada gambarnya.
pub const SENTUH: bool = cfg!(target_os = "android");
/// Satuan ukuran: sepertigaratus tinggi layar, dibulatkan ke setengah titik.
pub fn satuan(k: &Kuas) -> f32 { ((k.t / if SENTUH { 268.0 } else { 330.0 }).min(k.l / 420.0) * 2.0).floor().max(2.0) / 2.0 }
pub fn di_dalam(m: &Tikus, x: f32, y: f32, l: f32, h: f32) -> bool { m.x >= x && m.x < x + l && m.y >= y && m.y < y + h }
pub fn tembus(c: Warna, a: f32) -> Warna { [c[0], c[1], c[2], (c[3] as f32 * a.clamp(0.0, 1.0)) as u8] }
/// Kotak bersudut tumpul. Untuk warna yang tidak tembus pandang.
pub fn tumpul(k: &mut Kuas, x: f32, y: f32, l: f32, h: f32, r: f32, c: Warna) { let r = r.min(l / 2.0).min(h / 2.0); k.kotak(x + r, y, l - 2.0 * r, h, c); k.kotak(x, y + r, r, h - 2.0 * r, c); k.kotak(x + l - r, y + r, r, h - 2.0 * r, c); for (a, b) in [(x + r, y + r), (x + l - r, y + r), (x + r, y + h - r), (x + l - r, y + h - r)] { k.bulat(a, b, r, r, c); } }
/// Garis tinta yang sedikit goyah, seperti ditarik dengan tangan.
fn goyah(k: &mut Kuas, a: (f32, f32), b: (f32, f32), tebal: f32, u: f32, benih: u32) { let p = ((b.0 - a.0).powi(2) + (b.1 - a.1).powi(2)).sqrt(); let n = (p / (26.0 * u)).ceil().max(1.0) as u32; let (nx, ny) = if p > 0.0 { (-(b.1 - a.1) / p, (b.0 - a.0) / p) } else { (0.0, 0.0) }; let titik = |i: u32| { let q = i as f32 / n as f32; let g = if i == 0 || i == n { 0.0 } else { (((benih * 31 + i * 17) % 11) as f32 / 10.0 - 0.5) * 0.9 * u }; (a.0 + (b.0 - a.0) * q + nx * g, a.1 + (b.1 - a.1) * q + ny * g) }; for i in 0..n { k.garis(titik(i), titik(i + 1), tebal, TINTA); } }
/// Lembar kertas: bayangan, kertas, lalu garis tinta.
pub fn halaman(k: &mut Kuas, x: f32, y: f32, l: f32, h: f32, u: f32) { let r = R_LEMBAR * u; k.kotak(x + 4.0 * u, y + 5.0 * u, l, h, wa(0x0c0914, 90)); tumpul(k, x, y, l, h, r, KERTAS); let t = G_TINTA * u; for (n, (a, b)) in [((x + r, y), (x + l - r, y)), ((x + l, y + r), (x + l, y + h - r)), ((x + l - r, y + h), (x + r, y + h)), ((x, y + h - r), (x, y + r))].into_iter().enumerate() { goyah(k, a, b, t, u, n as u32 + (l / u) as u32); } for (cx, cy, s) in [(x + r, y + r, 2.0f32), (x + l - r, y + r, 3.0), (x + l - r, y + h - r, 0.0), (x + r, y + h - r, 1.0)] { let q = |i: f32| { let a = (s + i / 5.0) * std::f32::consts::FRAC_PI_2; (cx + a.cos() * r, cy + a.sin() * r) }; for i in 0..5 { k.garis(q(i as f32), q(i as f32 + 1.0), t, TINTA); } } }
/// Potongan selotip berwarna geng di tepi atas lembar.
pub fn selotip(k: &mut Kuas, x: f32, y: f32, u: f32, c: Warna) { let (l, h) = (26.0 * u, 8.0 * u); k.kotak(x, y - h / 2.0, l, h, tembus(c, 0.86)); for i in 0..4 { let q = y - h / 2.0 + i as f32 * 2.0 * u; k.kotak(x - u, q, u, u, tembus(c, 0.86)); k.kotak(x + l, q + u, u, u, tembus(c, 0.86)); } }
/// Kartu kecil di atas dunia, untuk misi, jam, kabar, dan nama. `a` keburamannya.
pub fn kartu(k: &mut Kuas, x: f32, y: f32, l: f32, h: f32, u: f32, a: f32) { if a > 0.97 { tumpul(k, x - u, y - u, l + 2.0 * u, h + 2.0 * u, 4.0 * u, TINTA); tumpul(k, x, y, l, h, 3.0 * u, KERTAS); } else { k.kotak(x - u, y - u, l + 2.0 * u, h + 2.0 * u, tembus(TINTA, a)); k.kotak(x, y, l, h, tembus(KERTAS, a)); } }
/// Tulisan di kartu kecil. Mengembalikan lebar kartunya.
pub fn label(k: &mut Kuas, s: &str, x: f32, y: f32, b: f32, rata: f32, tebal: bool, u: f32, a: f32) -> f32 { let l = k.lebar(s, b * u, tebal) + 8.0 * u; let q = x - l * rata; kartu(k, q, y, l, (b * 1.2 + 3.0) * u, u, a); k.tulis(s, q + 4.0 * u, y + 1.5 * u, b * u, 0.0, tebal, tembus(TINTA, a)); l }
pub fn cincin(k: &mut Kuas, x: f32, y: f32, l: f32, h: f32, u: f32) { let t = G_FOKUS * u; for (a, b) in [((x, y), (x + l, y)), ((x + l, y), (x + l, y + h)), ((x + l, y + h), (x, y + h)), ((x, y + h), (x, y))] { k.garis(a, b, t, FOKUS); } }
/// Daerah yang bisa dipencet dengan mouse atau panah dan Enter: (disentuh, dipencet, dipilih papan ketik).
fn sentuh(m: &Tikus, x: f32, y: f32, l: f32, h: f32) -> (bool, bool, bool) { let n = m.urut.get(); m.urut.set(n + 1); let e = if SENTUH { 2.0 } else { 0.0 }; let kena = di_dalam(m, x - e, y - e, l + 2.0 * e, h + 2.0 * e); let pilih = m.fokus == Some(n); (kena, kena && m.klik || pilih && m.enter, pilih) }
/// Tombol: punya pijakan tinta di bawahnya, dan amblas saat ditekan.
pub fn tombol(k: &mut Kuas, m: &Tikus, x: f32, y: f32, l: f32, h: f32, s: &str, r: Rupa, u: f32) -> bool {
    let (kena, pencet, pilih) = if r == Rupa::Mati { (false, false, false) } else { sentuh(m, x, y, l, h) }; let turun = if kena && m.tahan || pencet { 1.5 * u } else { 0.0 }; let q = R_TOMBOL * u;
    if r != Rupa::Mati { tumpul(k, x, y + 2.0 * u, l, h, q, TINTA); } tumpul(k, x, y + turun, l, h, q, if r == Rupa::Mati { GARIS } else { TINTA }); let (dasar, tulis) = match r { Rupa::Utama => (if kena { AKSEN_SENTUH } else { AKSEN }, DI_AKSEN), Rupa::Biasa => (if kena { LEKUK_SENTUH } else { KERTAS }, TINTA), Rupa::Bahaya => (if kena { LEKUK_SENTUH } else { KERTAS }, BAHAYA), Rupa::Mati => (LEKUK, SAMAR) };
    tumpul(k, x + u, y + turun + u, l - 2.0 * u, h - 2.0 * u, q - u, dasar); if r == Rupa::Utama { k.garis((x + q, y + turun + 2.7 * u), (x + (l * 0.3).max(q), y + turun + 2.7 * u), u, wa(0xffffff, 110)); } if pilih { cincin(k, x - 1.5 * u, y - 1.5 * u, l + 3.0 * u, h + 5.0 * u, u); }
    let mut b = H_TOMBOL * u; while b > 7.0 * u && k.lebar(s, b, true) > l - 6.0 * u { b -= u * 0.5; } k.tulis(s, x + l / 2.0, y + turun + (h - b * 1.2) / 2.0, b, 0.5, true, tulis); pencet
}
/// Kartu besar yang bisa dipilih, misalnya dunia atau mode. Isinya digambar pemanggil, digeser sejauh nilai kedua.
pub fn kartu_pilih(k: &mut Kuas, m: &Tikus, x: f32, y: f32, l: f32, h: f32, c: Warna, u: f32) -> (bool, f32) { let (kena, pencet, pilih) = sentuh(m, x, y, l, h); let turun = if kena && m.tahan || pencet { 1.5 * u } else { 0.0 }; tumpul(k, x, y + 2.0 * u, l, h, 5.0 * u, TINTA); tumpul(k, x, y + turun, l, h, 5.0 * u, TINTA); tumpul(k, x + u, y + turun + u, l - 2.0 * u, h - 2.0 * u, 4.0 * u, if kena || pilih { LEKUK_SENTUH } else { c }); if pilih { cincin(k, x - 1.5 * u, y - 1.5 * u, l + 3.0 * u, h + 5.0 * u, u); } (pencet, turun) }
/// Lekuk tempat barang. Yang sedang dipegang terangkat dan berbingkai oren.
pub fn lekuk(k: &mut Kuas, x: f32, y: f32, u: f32, kena: bool, dipilih: bool) { let b = 18.0 * u; let r = R_SLOT * u; if dipilih { tumpul(k, x - 2.0 * u, y - 2.0 * u, b + 4.0 * u, b + 4.0 * u, r + 2.0 * u, TINTA); tumpul(k, x - u, y - u, b + 2.0 * u, b + 2.0 * u, r + u, AKSEN); } tumpul(k, x, y, b, b, r, if dipilih { TINTA } else { GARIS }); let t = G_TIPIS * u; tumpul(k, x + t, y + t, b - 2.0 * t, b - 2.0 * t, r - t, if kena { LEKUK_SENTUH } else { LEKUK }); }
/// Goresan krayon sebagai ukuran nyawa, lapar, napas, atau raja. `isi` dari 0 sampai 1.
pub fn pita(k: &mut Kuas, x: f32, y: f32, l: f32, isi: f32, c: Warna, u: f32) { k.garis((x, y), (x + l, y), 8.0 * u, TINTA); k.garis((x, y), (x + l, y), 5.0 * u, WADAH_PITA); if isi > 0.01 { let e = x + l * isi.min(1.0); k.garis((x, y), (e, y), 5.0 * u, c); k.garis((x + u, y - 1.2 * u), ((e - u).max(x + u), y - 1.2 * u), u, wa(0xffffff, 90)); } }
/// Tulisan yang dipotong menjadi beberapa baris di tengah `x`. Mengembalikan tinggi seluruhnya.
pub fn baris(k: &mut Kuas, s: &str, x: f32, y: f32, l: f32, b: f32, rata: f32, c: Warna) -> f32 { let mut o: Vec<String> = vec![String::new()]; for q in s.split(' ') { let coba = if o.last().unwrap().is_empty() { q.to_string() } else { format!("{} {}", o.last().unwrap(), q) }; if k.lebar(&coba, b, false) > l && !o.last().unwrap().is_empty() { o.push(q.to_string()); } else { *o.last_mut().unwrap() = coba; } } for (i, q) in o.iter().enumerate() { k.tulis(q, x, y + i as f32 * b * 1.3, b, rata, false, c); } o.len() as f32 * b * 1.3 }
#[cfg(test)] mod tes { use super::*;
    fn terang(c: Warna) -> f32 { let f = |v: u8| { let v = v as f32 / 255.0; if v <= 0.04045 { v / 12.92 } else { ((v + 0.055) / 1.055).powf(2.4) } }; 0.2126 * f(c[0]) + 0.7152 * f(c[1]) + 0.0722 * f(c[2]) }
    /// Dengan panah saja, semua petak tas dan rakitan harus bisa dicapai dari petak pertama.
    #[test] fn panah_sampai_ke_semua_petak() { let s = 19.0; let mut v = vec![]; for i in 0..36 { v.push(((i % 9) as f32 * s, if i < 9 { 7.2 * s } else { 3.3 * s + (i / 9 - 1) as f32 * s })); } v.push((3.4 * s, s)); for i in 0..55 { v.push((10.5 * s + (i % 8) as f32 * s, (i / 8) as f32 * s)); } let mut sudah = vec![v[0]]; let mut i = 0; while i < sudah.len() { for d in [(1.0, 0.0), (-1.0, 0.0), (0.0, 1.0), (0.0, -1.0)] { if let Some(p) = tetangga(&v, sudah[i], d) { if !sudah.contains(&p) { sudah.push(p); } } } i += 1; } assert_eq!(sudah.len(), v.len()); }
    #[test] fn tulisan_selalu_terbaca() { for (n, a, b, perlu) in PASANGAN { let (a, b) = (terang(*a), terang(*b)); let q = (a.max(b) + 0.05) / (a.min(b) + 0.05); assert!(q >= *perlu, "{n}: {q:.2}, perlu {perlu}"); } }
    /// Warna hanya boleh datang dari token, kecuali tirai dan kilap yang tembus pandang.
    #[test] fn warna_hanya_dari_token() { for b in include_str!("layar.rs").split("#[cfg(test)]").next().unwrap().split("w(0x").skip(1) { panic!("warna langsung di layar.rs: 0x{}", &b[..6]); } }
}
