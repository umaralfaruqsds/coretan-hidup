//! Sambungan ke Java. Tiap layar (wallpaper dan pratinjaunya) punya dunianya sendiri; semua panggilan untuk satu layar datang dari benang gambarnya.
use crate::{gambar::Kuas, hidup::Hidup, kata, lukis::{self, Pandang, Simpanan}}; use std::{ffi::{c_char, c_void, CString}, path::PathBuf, sync::atomic::Ordering::Relaxed, time::Instant};
#[link(name = "EGL")] extern "C" { fn eglGetProcAddress(n: *const c_char) -> *const c_void; }
#[link(name = "log")] extern "C" { fn __android_log_write(p: i32, tag: *const c_char, s: *const c_char) -> i32; }
fn catat(s: &str) { if let Ok(s) = CString::new(s.replace('\0', " ")) { unsafe { __android_log_write(4, c"CoretanHidup".as_ptr(), s.as_ptr()); } } }
struct Layar { k: Option<Kuas>, sm: Simpanan, h: Hidup, l: i32, t: i32, u: f32, /** letak halaman layar utama 0..1, kalau peluncurnya memberi tahu */ geser: Option<f32>, kam: f32, lalu: Instant, terlihat: bool, sentuh_lalu: Instant, simpan_lalu: Instant, hitung: (i32, f32, Instant) }
fn berkas() -> PathBuf { PathBuf::from(std::env::var("CORETAN_FOLDER").unwrap_or_else(|_| "/data/local/tmp".into())).join("coretan.txt") }
impl Layar {
    fn simpan(&self) { let b = berkas(); let s = b.with_extension("baru"); if std::fs::write(&s, self.h.tulis()).is_ok() { let _ = std::fs::rename(s, b); } }
    fn pandang(&self) -> Pandang { Pandang::baru(self.l as f32, self.t as f32, self.u, self.kam) }
    /// Satu gambar. Mengembalikan jeda sampai gambar berikutnya, dalam milidetik.
    fn gambar(&mut self, jam: f32) -> i32 {
        if self.k.is_none() || !self.terlihat { return 200; } let mulai = Instant::now(); let dt = self.lalu.elapsed().as_secs_f32(); self.lalu = mulai; if dt > 1.0 { self.h.susul(dt, jam); } else { self.h.langkah(dt.min(0.06), jam); }
        #[cfg(feature = "uji")] self.suruh();
        let p = self.pandang(); let lebar = self.l as f32 / p.z; let paling = (crate::hidup::LEBAR - lebar).max(0.0); let ke = match self.geser { Some(g) => g * paling, None => { let c: Vec<f32> = self.h.tokoh.iter().filter(|t| t.di.is_none()).map(|t| t.x).collect(); if c.is_empty() { self.kam } else { c.iter().sum::<f32>() / c.len() as f32 - lebar / 2.0 } } }.clamp(0.0, paling); self.kam += (ke - self.kam) * (1.0 - (-dt.min(0.1) * if self.geser.is_some() { 14.0 } else { 0.35 }).exp()); let p = self.pandang();
        let k = self.k.as_mut().unwrap(); k.mulai(self.l, self.t); lukis::semua(k, &p, &self.h, &mut self.sm); k.kirim(); #[cfg(feature = "uji")] self.potret(); if self.simpan_lalu.elapsed().as_secs() > 120 { self.simpan_lalu = Instant::now(); self.simpan(); }
        self.hitung.0 += 1; self.hitung.1 += mulai.elapsed().as_secs_f32(); if self.hitung.2.elapsed().as_secs() >= 10 { catat(&format!("{:.0} gambar/detik, {:.2} ms tiap gambar", self.hitung.0 as f32 / self.hitung.2.elapsed().as_secs_f32(), self.hitung.1 * 1000.0 / self.hitung.0 as f32)); self.hitung = (0, 0.0, Instant::now()); }
        if self.h.semua_tidur() { 100 } else if self.sentuh_lalu.elapsed().as_secs() < 15 { 16 } else { 33 }
    }
    #[cfg(feature = "uji")] fn suruh(&mut self) { if self.hitung.0 % 8 == 0 { let q = berkas().with_file_name("suruh"); if let Ok(s) = std::fs::read_to_string(&q) { let _ = std::fs::remove_file(q); if s.trim() == "jadi" { for r in &mut self.h.rumah { let s = "1".repeat(r.sel.len()); r.baca(&s); } } } } }
    #[cfg(feature = "uji")] fn potret(&mut self) { use glow::HasContext; let f = berkas(); let q = f.with_file_name("minta-foto"); if self.hitung.0 % 4 != 0 || !q.exists() { return; } let mut p = vec![0u8; (self.l * self.t * 4) as usize]; unsafe { self.k.as_ref().unwrap().gl.read_pixels(0, 0, self.l, self.t, glow::RGBA, glow::UNSIGNED_BYTE, glow::PixelPackData::Slice(Some(&mut p))); } let mut o = vec![]; o.extend(self.l.to_le_bytes()); o.extend(self.t.to_le_bytes()); o.extend(p); let _ = std::fs::write(f.with_file_name("foto.baru"), o); let _ = std::fs::rename(f.with_file_name("foto.baru"), f.with_file_name("foto.raw")); let _ = std::fs::remove_file(q); }
}
type P = *mut c_void; unsafe fn punya<'a>(h: i64) -> &'a mut Layar { &mut *(h as *mut Layar) }
#[no_mangle] pub extern "C" fn Java_id_coretanhidup_layar_Inti_buat(_: P, _: P, inggris: u8, jam: f32, u: f32) -> i64 { std::panic::set_hook(Box::new(|i| catat(&format!("panik: {i}")))); kata::INGGRIS.store(inggris != 0, Relaxed); let kini = Instant::now(); let benih = std::time::SystemTime::now().duration_since(std::time::UNIX_EPOCH).map_or(7, |d| d.as_nanos() as u64); let h = Hidup::baru(benih, jam, std::fs::read_to_string(berkas()).ok().as_deref()); Box::into_raw(Box::new(Layar { k: None, sm: Simpanan::default(), h, l: 1, t: 1, u, geser: None, kam: crate::hidup::LEBAR * 0.2, lalu: kini, terlihat: true, sentuh_lalu: kini, simpan_lalu: kini, hitung: (0, 0.0, kini) })) as i64 }
/// Kartu grafisnya siap, atau harus disiapkan ulang. 1 = perangkatnya belum mendukung.
#[no_mangle] pub unsafe extern "C" fn Java_id_coretanhidup_layar_Inti_siap(_: P, _: P, h: i64) -> i32 { let gl = glow::Context::from_loader_function(|s| eglGetProcAddress(CString::new(s).unwrap().as_ptr())); match Kuas::baru(gl) { Ok(k) => { let s = punya(h); s.k = Some(k); s.sm = Simpanan::default(); 0 } Err(e) => { catat(&e); punya(h).k = None; 1 } } }
#[no_mangle] pub unsafe extern "C" fn Java_id_coretanhidup_layar_Inti_ukuran(_: P, _: P, h: i64, l: i32, t: i32) { let y = punya(h); y.l = l.max(1); y.t = t.max(1); }
#[no_mangle] pub unsafe extern "C" fn Java_id_coretanhidup_layar_Inti_gambar(_: P, _: P, h: i64, jam: f32) -> i32 { punya(h).gambar(jam) }
#[no_mangle] pub unsafe extern "C" fn Java_id_coretanhidup_layar_Inti_sentuh(_: P, _: P, h: i64, x: f32, y: f32) { let s = punya(h); s.sentuh_lalu = Instant::now(); let (a, b) = s.pandang().dunia(x, y); s.h.sentuh(a, b); }
#[no_mangle] pub unsafe extern "C" fn Java_id_coretanhidup_layar_Inti_geser(_: P, _: P, h: i64, g: f32) { punya(h).geser = Some(g.clamp(0.0, 1.0)); }
#[no_mangle] pub unsafe extern "C" fn Java_id_coretanhidup_layar_Inti_terlihat(_: P, _: P, h: i64, ada: u8) { let s = punya(h); if ada != 0 && !s.terlihat { s.sentuh_lalu = Instant::now(); s.hitung = (0, 0.0, Instant::now()); } if ada == 0 && s.terlihat { s.simpan(); } s.terlihat = ada != 0; }
#[no_mangle] pub unsafe extern "C" fn Java_id_coretanhidup_layar_Inti_hapus(_: P, _: P, h: i64) { let s = Box::from_raw(h as *mut Layar); s.simpan(); let Layar { k, .. } = *s; std::mem::forget(k); }
