//! Suara: semua bunyi dan lagunya dihitung di sini, lalu dicampur dan dikirim ke pengeras suara.
use crate::{barang::*, permainan::Bunyi}; use std::sync::{Arc, Mutex}; 
const S: f32 = 32000.0; const N: usize = 960;
struct Main_ { bunyi: Vec<(Arc<Vec<f32>>, usize, f32)>, hidup: bool, lagu: bool }
#[derive(Clone)] pub struct Suara { m: Arc<Mutex<Main_>>, pustaka: Arc<Vec<Arc<Vec<f32>>>> }
fn desis(n: &mut u32) -> f32 { *n = n.wrapping_mul(1664525).wrapping_add(1013904223); (*n >> 16) as f32 / 32768.0 - 1.0 }
/// lama, nada awal, nada akhir, bagian desis, kehalusan desis, keras
fn ramu(lama: f32, f0: f32, f1: f32, kasar: f32, halus: f32, keras: f32) -> Vec<f32> { let n = (lama * S) as usize; let mut b = 77u32 + (f0 * 13.0) as u32; let (mut fase, mut lulus) = (0.0f32, 0.0f32); (0..n).map(|i| { let q = i as f32 / n as f32; fase += (f0 + (f1 - f0) * q) / S * std::f32::consts::TAU; lulus += (desis(&mut b) - lulus) * halus; let s = fase.sin() * (1.0 - kasar) + lulus * kasar * (1.0 / halus.sqrt()).min(3.0); s * keras * (1.0 - q).powi(2) * (i as f32 / 60.0).min(1.0) }).collect() }
fn sambung(b: Vec<(f32, Vec<f32>)>) -> Vec<f32> { let mut o: Vec<f32> = vec![]; for (t, v) in b { let a = (t * S) as usize; if o.len() < a + v.len() { o.resize(a + v.len(), 0.0); } for (i, x) in v.iter().enumerate() { o[a + i] += x; } } o }
fn lonceng(f: f32, lama: f32, keras: f32) -> Vec<f32> { let n = (lama * S) as usize; (0..n).map(|i| { let t = i as f32 / S; let a = |k: f32, d: f32| (t * f * k * std::f32::consts::TAU).sin() * (-t * d).exp(); (a(1.0, 2.2) + a(2.01, 3.5) * 0.45 + a(3.02, 5.0) * 0.22) * keras * (i as f32 / 90.0).min(1.0) * (1.0 - i as f32 / n as f32) }).collect() }
/// Desir yang mengembang lalu surut pelan.
fn desir(lama: f32) -> Vec<f32> { let n = (lama * S) as usize; let mut b = 91u32; let (mut x, mut y) = (0.0f32, 0.0f32); (0..n).map(|i| { let q = i as f32 / n as f32; let kuat = (q * std::f32::consts::PI).sin().powi(2); let buka = 0.02 + 0.16 * kuat; x += (desis(&mut b) - x) * buka; y += (x - y) * buka; y * kuat * 1.5 }).collect() }
fn pustaka() -> Vec<Vec<f32>> { vec![
    ramu(0.07, 180.0, 120.0, 0.7, 0.35, 0.3), ramu(0.07, 420.0, 260.0, 0.8, 0.7, 0.26), ramu(0.08, 130.0, 90.0, 0.85, 0.14, 0.34), ramu(0.06, 700.0, 500.0, 0.95, 0.9, 0.16), // ketuk: kayu, batu, tanah, daun
    ramu(0.16, 210.0, 90.0, 0.75, 0.3, 0.5), ramu(0.17, 320.0, 110.0, 0.85, 0.6, 0.44), ramu(0.16, 140.0, 60.0, 0.88, 0.13, 0.5), ramu(0.13, 900.0, 500.0, 0.97, 0.9, 0.26), // pecah
    ramu(0.09, 240.0, 150.0, 0.4, 0.3, 0.42), sambung(vec![(0.0, ramu(0.07, 620.0, 880.0, 0.0, 0.5, 0.2)), (0.05, ramu(0.08, 930.0, 1240.0, 0.0, 0.5, 0.16))]), ramu(0.1, 260.0, 180.0, 0.8, 0.4, 0.34), ramu(0.2, 330.0, 130.0, 0.25, 0.3, 0.46), ramu(0.12, 160.0, 80.0, 0.6, 0.35, 0.5), ramu(0.14, 900.0, 300.0, 0.5, 0.6, 0.24), // pasang, ambil, makan, sakit, pukul, lepas
    sambung(vec![(0.0, ramu(1.1, 90.0, 28.0, 0.75, 0.08, 1.0)), (0.0, ramu(0.25, 200.0, 50.0, 0.9, 0.5, 0.7))]), sambung(vec![(0.0, lonceng(196.0, 3.2, 0.4)), (0.0, lonceng(294.0, 2.6, 0.2))]), sambung(vec![(0.0, lonceng(523.0, 0.7, 0.2)), (0.12, lonceng(659.0, 0.7, 0.2)), (0.24, lonceng(784.0, 1.0, 0.24))]), sambung(vec![(0.0, ramu(0.08, 300.0, 220.0, 0.5, 0.3, 0.3)), (0.07, ramu(0.09, 170.0, 110.0, 0.5, 0.3, 0.36))]), ramu(0.35, 500.0, 200.0, 0.96, 0.3, 0.34), sambung(vec![(0.0, ramu(0.06, 500.0, 420.0, 0.5, 0.5, 0.24)), (0.08, ramu(0.08, 640.0, 560.0, 0.4, 0.5, 0.24))]), ramu(0.22, 700.0, 160.0, 0.6, 0.8, 0.4), ramu(1.3, 110.0, 46.0, 0.35, 0.1, 0.85), sambung(vec![(0.0, ramu(0.25, 330.0, 260.0, 0.1, 0.3, 0.3)), (0.2, ramu(0.5, 247.0, 120.0, 0.1, 0.3, 0.3))]), // ledak, genta, misi, pintu, percik, rakit, patah, raung, mati,
    sambung(vec![(0.0, desir(3.0)), (0.0, lonceng(294.0, 2.4, 0.1)), (0.9, lonceng(440.0, 2.2, 0.1)), (1.5, lonceng(587.0, 2.0, 0.1))]) // melewati gerbang
] }
fn bahan(id: u8) -> usize { if pohon(id) || matches!(id, PAPAN | MEJA | PETI | PINTU | PINTU_ATAS | PINTU_BUKA | PINTU_BUKA_ATAS | TANGGA | PELANTAR | OBOR) { 0 } else if matches!(id, TANAH | RUMPUT | SALJU | LADANG | PASIR | WOL | KASUR | KASUR2 | MERCON) { 2 } else if daun(id) || tanaman(id) || id == KAKTUS { 3 } else { 1 } }
/// Mencampur bunyi yang sedang berjalan dan petikan lagunya, satu potong demi satu potong.
struct Pencampur { m: Arc<Mutex<Main_>>, r: u32, lagu: f32, ke: i32, sisa: i32, petik: Vec<(Arc<Vec<f32>>, usize, f32)>, dawai: Vec<Option<Arc<Vec<f32>>>> }
impl Pencampur {
    fn baru(m: Arc<Mutex<Main_>>) -> Self { Pencampur { m, r: 991, lagu: 3.0, ke: 3, sisa: 9, petik: vec![], dawai: vec![None; 8] } }
    fn isi(&mut self, keluar: &mut [i16]) {
        let nada = [220.0f32, 261.6, 293.7, 329.6, 392.0, 440.0, 523.3, 587.3]; let mut c = [0.0f32; N]; let Pencampur { m, r, lagu, ke, sisa, petik, dawai } = self;
        { let mut q = m.lock().unwrap(); let hidup = q.hidup; if q.lagu { *lagu -= N as f32 / S; if *lagu <= 0.0 { if *sisa == 0 { *sisa = 7 + (desis(r).abs() * 9.0) as i32; *lagu = 12.0 + desis(r).abs() * 16.0; } else { *sisa -= 1; *lagu = [0.45, 0.9, 0.9, 1.35][(desis(r).abs() * 3.99) as usize]; *ke = (*ke + (desis(r) * 2.9) as i32).clamp(0, 7); let n = *ke as usize; let v = dawai[n].get_or_insert_with(|| Arc::new(lonceng(nada[n], 2.4, 0.075))).clone(); petik.push((v, 0, 1.0)); } } } else { petik.clear(); }
          for daftar in [&mut q.bunyi, petik] { daftar.retain_mut(|b| { if hidup { for (k, x) in c.iter_mut().enumerate() { if let Some(v) = b.0.get(b.1 + k) { *x += v * b.2; } } } b.1 += N; b.1 < b.0.len() }); } }
        for (k, x) in c.iter().enumerate() { keluar[k] = ((x / (1.0 + x.abs() * 0.35)) * 26000.0).clamp(-32000.0, 32000.0) as i16; }
    }
}
/// Pengeras suara Windows: empat potong yang diisi bergantian.
#[cfg(windows)] mod keluaran { use super::*; use windows_sys::Win32::Media::Audio::*;
    pub fn putar(mut p: Pencampur) { unsafe {
        let f = WAVEFORMATEX { wFormatTag: 1, nChannels: 1, nSamplesPerSec: S as u32, nAvgBytesPerSec: S as u32 * 2, nBlockAlign: 2, wBitsPerSample: 16, cbSize: 0 }; let mut h: HWAVEOUT = std::mem::zeroed(); if waveOutOpen(&mut h, WAVE_MAPPER, &f, 0, 0, 0) != 0 { return; } // tanpa pengeras suara: permainannya tetap jalan
        let mut isi = vec![vec![0i16; N]; 4]; let mut kepala: Vec<WAVEHDR> = isi.iter_mut().map(|b| { let mut k: WAVEHDR = std::mem::zeroed(); k.lpData = b.as_mut_ptr() as _; k.dwBufferLength = (N * 2) as u32; k }).collect(); for k in &mut kepala { waveOutPrepareHeader(h, k, std::mem::size_of::<WAVEHDR>() as u32); k.dwFlags |= WHDR_DONE; }
        loop { let mut ada = false; for i in 0..4 { if kepala[i].dwFlags & WHDR_DONE == 0 { continue; } ada = true; p.isi(&mut isi[i]); kepala[i].dwFlags &= !WHDR_DONE; waveOutWrite(h, &mut kepala[i], std::mem::size_of::<WAVEHDR>() as u32); } if !ada { std::thread::sleep(std::time::Duration::from_millis(6)); } }
    } }
}
/// Pengeras suara Android: AAudio. Kalau penyuara telinga dicabut, alirannya dibuka lagi. Saat permainan di latar belakang, alirannya ditutup.
#[cfg(target_os = "android")] mod keluaran { use super::*; use std::ffi::c_void; use std::sync::atomic::Ordering::Relaxed; use std::time::Duration;
    #[link(name = "aaudio")] extern "C" { fn AAudio_createStreamBuilder(b: *mut *mut c_void) -> i32; fn AAudioStreamBuilder_setSampleRate(b: *mut c_void, n: i32); fn AAudioStreamBuilder_setChannelCount(b: *mut c_void, n: i32); fn AAudioStreamBuilder_setFormat(b: *mut c_void, n: i32); fn AAudioStreamBuilder_setUsage(b: *mut c_void, n: i32); fn AAudioStreamBuilder_openStream(b: *mut c_void, s: *mut *mut c_void) -> i32; fn AAudioStreamBuilder_delete(b: *mut c_void) -> i32; fn AAudioStream_requestStart(s: *mut c_void) -> i32; fn AAudioStream_write(s: *mut c_void, d: *const c_void, n: i32, tunggu: i64) -> i32; fn AAudioStream_close(s: *mut c_void) -> i32; }
    unsafe fn buka() -> Option<*mut c_void> { let mut b = std::ptr::null_mut(); if AAudio_createStreamBuilder(&mut b) != 0 { return None; } AAudioStreamBuilder_setSampleRate(b, S as i32); AAudioStreamBuilder_setChannelCount(b, 1); AAudioStreamBuilder_setFormat(b, 1); AAudioStreamBuilder_setUsage(b, 14); let mut s = std::ptr::null_mut(); let r = AAudioStreamBuilder_openStream(b, &mut s); AAudioStreamBuilder_delete(b); if r != 0 { return None; } if AAudioStream_requestStart(s) != 0 { AAudioStream_close(s); return None; } Some(s) }
    pub fn putar(mut p: Pencampur) { let mut isi = [0i16; N]; loop { if TIDUR.load(Relaxed) { std::thread::sleep(Duration::from_millis(80)); continue; } unsafe { let Some(s) = buka() else { std::thread::sleep(Duration::from_secs(2)); continue }; 'main: while !TIDUR.load(Relaxed) { p.isi(&mut isi); let mut n = 0; while n < N { let r = AAudioStream_write(s, isi[n..].as_ptr() as _, (N - n) as i32, 1_000_000_000); if r < 0 { break 'main; } n += r as usize; } } AAudioStream_close(s); } } }
}
/// Permainan sedang di latar belakang.
#[cfg(target_os = "android")] pub static TIDUR: std::sync::atomic::AtomicBool = std::sync::atomic::AtomicBool::new(false);
impl Suara {
    pub fn baru(hidup: bool) -> Self {
        let s = Suara { m: Arc::new(Mutex::new(Main_ { bunyi: vec![], hidup, lagu: false })), pustaka: Arc::new(pustaka().into_iter().map(Arc::new).collect()) }; let m = s.m.clone();
        std::thread::spawn(move || keluaran::putar(Pencampur::baru(m)));
        s
    }
    pub fn atur(&self, hidup: bool, lagu: bool) { let mut m = self.m.lock().unwrap(); m.hidup = hidup; m.lagu = lagu; }
    pub fn mainkan(&self, b: Bunyi) { let n = match b { Bunyi::Ketuk(i) => bahan(i), Bunyi::Pecah(i) => 4 + bahan(i), Bunyi::Pasang(_) => 8, Bunyi::Ambil => 9, Bunyi::Makan => 10, Bunyi::Sakit => 11, Bunyi::Pukul => 12, Bunyi::Lepas => 13, Bunyi::Ledak => 14, Bunyi::Genta => 15, Bunyi::Misi => 16, Bunyi::Pintu => 17, Bunyi::Percik => 18, Bunyi::Rakit => 19, Bunyi::Patah => 20, Bunyi::Raung => 21, Bunyi::Mati => 22, Bunyi::Gerbang => 23 }; let mut m = self.m.lock().unwrap(); if m.hidup && m.bunyi.len() < 14 { m.bunyi.push((self.pustaka[n].clone(), 0, 0.8)); } }
}
#[cfg(test)] mod tes { use super::*; #[test] fn suara_wajar() { let p = pustaka(); assert!(p.len() == 24); for (i, s) in p.iter().enumerate() { let puncak = s.iter().fold(0.0f32, |a, b| a.max(b.abs())); assert!(puncak > 0.03 && puncak < 2.2 && s.iter().all(|x| x.is_finite()), "bunyi {i}: {puncak}"); } } }
