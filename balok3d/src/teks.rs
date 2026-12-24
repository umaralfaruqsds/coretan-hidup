//! Tulisan di layar, digambar oleh Windows ke gambar kecil lalu dijadikan tekstur.
use windows_sys::Win32::Graphics::Gdi::*;
pub struct Teks { pub l: i32, pub t: i32, pub isi: Vec<u8> }
fn lebar16(s: &str) -> Vec<u16> { s.encode_utf16().chain([0]).collect() }
pub fn buat(s: &str, tinggi: i32, tebal: i32) -> Teks { unsafe {
    let dc = CreateCompatibleDC(std::ptr::null_mut()); let font = CreateFontW(-tinggi, 0, 0, 0, tebal, 0, 0, 0, DEFAULT_CHARSET as u32, 0, 0, ANTIALIASED_QUALITY as u32, 0, lebar16("Bahnschrift").as_ptr()); let f0 = SelectObject(dc, font as _); let h = lebar16(s); let n = h.len() as i32 - 1; let mut u = std::mem::zeroed(); GetTextExtentPoint32W(dc, h.as_ptr(), n, &mut u); let (l, t) = (u.cx.max(1) + 2, u.cy.max(1));
    let mut b: BITMAPINFO = std::mem::zeroed(); b.bmiHeader.biSize = std::mem::size_of::<BITMAPINFOHEADER>() as u32; b.bmiHeader.biWidth = l; b.bmiHeader.biHeight = -t; b.bmiHeader.biPlanes = 1; b.bmiHeader.biBitCount = 32; let mut p = std::ptr::null_mut(); let g = CreateDIBSection(dc, &b, DIB_RGB_COLORS, &mut p, std::ptr::null_mut(), 0); let mut isi = vec![0u8; (l * t) as usize];
    if !g.is_null() && !p.is_null() { let g0 = SelectObject(dc, g as _); SetBkMode(dc, TRANSPARENT as _); SetTextColor(dc, 0xffffff); TextOutW(dc, 1, 0, h.as_ptr(), n); GdiFlush(); let s = std::slice::from_raw_parts(p as *const u8, (l * t * 4) as usize); for i in 0..isi.len() { isi[i] = s[i * 4 + 1]; } SelectObject(dc, g0); DeleteObject(g as _); }
    SelectObject(dc, f0); DeleteObject(font as _); DeleteDC(dc); Teks { l, t, isi }
} }
