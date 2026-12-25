//! Lima rumah balok, satu untuk tiap tokoh. Denahnya sama dengan yang di desktop Windows, semuanya rancangan sendiri.
//! B tiang, K papan, A anyaman bambu, W papan cat, M bata, D daun, J jendela, P pintu, S batu, G genting, T tenda, L lampion.
pub struct Bentuk { pub atap: u32, pub bendera: u32, pub d: &'static [&'static str] }
pub const BENTUK: [Bentuk; 5] = [
    Bentuk { atap: 0xb8573a, bendera: 0xf07a2e, d: &["...GG...", ".GGGGGG.", "GGGGGGGG", "LABPPBAL", ".JBPPBJ.", ".ABPPBA.", "KKKKKKKK", "B..SS..B"] },
    Bentuk { atap: 0x6d3b57, bendera: 0xe0443e, d: &["...GG...", "..GGGG..", ".GGGGGG.", "..MJJM..", "..MMMM..", ".KKKKKK.", "..MPPM..", "..MPPM..", "..MPPM..", ".SSSSSS."] },
    Bentuk { atap: 0x3f8f54, bendera: 0x3fa653, d: &["..DDDD..", ".DDDDDD.", "DDDDDDDD", "DAJPPAAD", ".AAPPJA.", ".AAPPAA.", "KKKKKKKK", "L..BB..L", "...BB...", "..SBBS.."] },
    Bentuk { atap: 0x4a63b8, bendera: 0x7d56d0, d: &["..GGGG..", ".GGGGGG.", "GGGGGGGG", ".WWWWWW.", ".JWPPWJ.", ".JWPPWJ.", ".WWPPWW.", "SSSSSSSS"] },
    Bentuk { atap: 0xf2b91d, bendera: 0xf2b91d, d: &[".GGGGGG.", "TTTTTTTT", "BJJJBPPB", "BJJJBPPB", "BKKKBPPB", "SSSSSSSS"] },
];
#[derive(Clone, Copy)] pub struct Sel { pub k: i32, pub b: i32, pub jenis: u8, pub ada: bool, pub dipesan: bool, /** umur sejak terpasang, untuk gerak membal */ pub baru: f32 }
pub struct Rumah { pub sel: Vec<Sel>, /** daun pintu: 0 tertutup, 1 terbuka */ pub buka: f32, pub ketuk: f32 }
impl Rumah {
    pub fn baru(ke: usize) -> Self { let d = BENTUK[ke].d; let mut sel = vec![]; for b in 0..d.len() { let s = d[d.len() - 1 - b].as_bytes(); for i in 0..s.len() { let k = if b % 2 == 0 { i } else { s.len() - 1 - i }; if s[k] != b'.' { sel.push(Sel { k: k as i32, b: b as i32, jenis: s[k], ada: false, dipesan: false, baru: 9.0 }); } } } Rumah { sel, buka: 0.0, ketuk: 0.0 } }
    pub fn jadi(&self) -> bool { self.sel.iter().all(|s| s.ada) }
    pub fn jumlah(&self) -> usize { self.sel.iter().filter(|s| s.ada).count() }
    /// Balok berikutnya, dari bawah ke atas.
    pub fn pesan(&mut self) -> Option<usize> { let i = self.sel.iter().position(|s| !s.ada && !s.dipesan)?; self.sel[i].dipesan = true; Some(i) }
    pub fn pasang(&mut self, i: usize) { self.sel[i].ada = true; self.sel[i].dipesan = false; self.sel[i].baru = 0.0; }
    pub fn tulis(&self) -> String { self.sel.iter().map(|s| if s.ada { '1' } else { '0' }).collect() }
    pub fn baca(&mut self, t: &str) { if t.len() == self.sel.len() { for (s, c) in self.sel.iter_mut().zip(t.chars()) { s.ada = c == '1'; s.dipesan = false; } } }
}
/// Pintunya: kolom kiri, kolom kanan, baris bawah, dan baris atas.
pub fn pintu(ke: usize) -> (i32, i32, i32, i32) { let d = BENTUK[ke].d; let mut o = (99, 0, 99, 0); for (n, s) in d.iter().enumerate() { let b = (d.len() - 1 - n) as i32; for (k, c) in s.bytes().enumerate() { if c == b'P' { let k = k as i32; o = (o.0.min(k), o.1.max(k + 1), o.2.min(b), o.3.max(b + 1)); } } } o }
pub fn tinggi(ke: usize) -> i32 { BENTUK[ke].d.len() as i32 }
