//! Lembar kosong: wallpaper ini tidak memakai gambar balok dari Dunia Balok, semuanya digambar dari garis dan bidang.
pub const P: usize = 4;
pub fn lembar() -> Vec<u8> { vec![255; P * P * 4] }
