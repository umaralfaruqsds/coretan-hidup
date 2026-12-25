//! Tulisan di layar, digambar dari huruf Barlow (lisensi SIL OFL) lalu dijadikan tekstur.
use fontdue::{Font, FontSettings}; use std::sync::OnceLock;
pub struct Teks { pub l: i32, pub t: i32, pub isi: Vec<u8> }
fn huruf(tebal: bool) -> &'static Font { static H: OnceLock<[Font; 2]> = OnceLock::new(); let buka = |b: &[u8]| Font::from_bytes(b, FontSettings { scale: 40.0, ..Default::default() }).expect("huruf rusak"); &H.get_or_init(|| [buka(include_bytes!("../huruf/Barlow-SemiBold.ttf")), buka(include_bytes!("../huruf/Barlow-Bold.ttf"))])[tebal as usize] }
pub fn buat(s: &str, tinggi: i32, tebal: i32) -> Teks {
    let f = huruf(tebal >= 700); let px = tinggi.max(4) as f32; let dasar = px.round() as i32; let t = (px * 1.2).ceil() as i32; let lebar: f32 = s.chars().map(|c| f.metrics(c, px).advance_width).sum(); let l = lebar.ceil() as i32 + 2; let mut isi = vec![0u8; (l * t) as usize]; let mut x = 1.0f32;
    for c in s.chars() { let (m, b) = f.rasterize(c, px); let (x0, y0) = (x.round() as i32 + m.xmin, dasar - m.ymin - m.height as i32); for j in 0..m.height as i32 { for i in 0..m.width as i32 { let (a, d) = (x0 + i, y0 + j); if a >= 0 && a < l && d >= 0 && d < t { let q = &mut isi[(d * l + a) as usize]; *q = (*q).max(b[(j * m.width as i32 + i) as usize]); } } } x += m.advance_width; }
    Teks { l, t, isi }
}
