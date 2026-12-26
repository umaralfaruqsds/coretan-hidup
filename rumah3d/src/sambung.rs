//! Sambungan dengan Coretan Hidup lewat pipa: dari sana datang siapa yang sungguh ada di dalam, ke sana dikabarkan siapa yang keluar.
use crate::orang::*; use std::{io::{BufRead, Write}, sync::{Mutex, mpsc::*}};
use windows_sys::Win32::UI::WindowsAndMessaging::*;

#[derive(Clone, Copy)] pub struct Datang { pub id: u32, pub c: Ciri, pub rumah: usize, pub cara: u8, pub emosi: u8 } // cara: 0 bangun, 1 tidur, 2 mau keluar, 3 makan, 4 minum, 5 mandi, 6 tidur sebentar, 7 main HP, 8 main laptop, 9 baca buku
/// Penghuni halaman desktop: `x` 0 sampai 1 dari kiri layar, `dari` rumah yang baru ditinggalkannya, `tuju` rumah yang ingin didatanginya.
#[derive(Clone, Copy)] pub struct Luar { pub id: u32, pub c: Ciri, pub x: f32, pub emosi: u8, pub dari: Option<usize>, pub tuju: Option<usize> }
/// Tata letak desktop yang sebenarnya, dalam titik layar. Jendela hanya kotaknya; judul dan isinya tidak pernah dikirim.
#[derive(Clone, Default, PartialEq, Debug)] pub struct Tata { pub l: f32, pub lantai: f32, pub rumah: Vec<RumahLuar>, pub jendela: Vec<Jendela>, pub folder: Vec<(f32, f32)> }
#[derive(Clone, PartialEq, Debug)] pub struct RumahLuar { pub ke: usize, pub tengah: f32, pub terang: bool, pub boleh: bool, pub isi: String }
#[derive(Clone, Copy, PartialEq, Debug)] pub struct Jendela { pub x0: f32, pub x1: f32, pub atas: f32, pub bawah: f32, pub tab: bool }
pub enum Kabar { Isi { gelap: bool, orang: Vec<Datang> }, Buka(usize), Bahasa(bool), Halaman(Vec<Luar>), Tata(Tata), Daftar(Vec<(u32, Ciri)>), Jadi(u32) }
fn baca_tata(isi: &str) -> Option<Tata> {
    let mut p = isi.split(';'); let a: Vec<f32> = p.next()?.split(',').map(|x| x.parse().unwrap_or(0.0)).collect(); if a.len() != 2 || !(300.0..20000.0).contains(&a[0]) || !(200.0..20000.0).contains(&a[1]) { return None; } let mut t = Tata { l: a[0], lantai: a[1], ..Default::default() };
    for x in p.take(60) { let f: Vec<&str> = x.split(',').collect(); let n = |i: usize| f.get(i)?.parse::<f32>().ok().filter(|v| v.is_finite()).map(|v| v.clamp(-20000.0, 20000.0));
        match f[0] { "r" => { let ke = n(1)? as usize; if ke > 4 { return None; } t.rumah.push(RumahLuar { ke, tengah: n(2)?, terang: n(3)? > 0.0, boleh: n(4)? > 0.0, isi: f.get(5)?.chars().take(120).collect() }); } "j" => t.jendela.push(Jendela { x0: n(1)?, x1: n(2)?, atas: n(3)?, bawah: n(4)?, tab: n(5)? > 0.0 }), "f" => t.folder.push((n(1)?, n(2)?)), _ => return None } } Some(t)
}
fn ciri(n: &str, w: &str, h: &str) -> Option<Ciri> { Some(Ciri { nama: nama(n), warna: u32::from_str_radix(w, 16).ok()? & 0xffffff, hias: hias(h) }) }
static NAMA: Mutex<Vec<&'static str>> = Mutex::new(vec![]);
/// Nama yang sama memakai tempat yang sama, jadi memorinya tidak bertambah terus.
pub fn nama(s: &str) -> &'static str { let s: String = s.chars().filter(|c| !c.is_control()).take(24).collect(); let mut n = NAMA.lock().unwrap(); if let Some(x) = n.iter().find(|x| **x == s) { return x; } let x: &'static str = Box::leak(s.into_boxed_str()); n.push(x); x }
pub fn hias(n: &str) -> Hias { match n { "1" => Hias::Syal, "2" => Hias::Ikat, "4" => Hias::Percik, "5" => Hias::Topi, "6" => Hias::Tas, _ => Hias::Polos } }
pub fn baca(b: &str) -> Option<Kabar> {
    let (k, isi) = b.trim().split_once(' ')?; if k == "B" { return isi.parse::<usize>().ok().filter(|n| *n < 6).map(Kabar::Buka); } if k == "M" { return isi.parse().ok().map(Kabar::Jadi); } if k == "T" { return baca_tata(isi).map(Kabar::Tata); }
    if k == "G" { return isi.split(';').filter(|x| !x.is_empty()).take(60).map(|x| { let f: Vec<&str> = x.split(',').collect(); if f.len() != 4 { return None; } Some((f[0].parse().ok()?, ciri(f[1], f[2], f[3])?)) }).collect::<Option<_>>().map(Kabar::Daftar); }
    if k == "H" { return isi.split(';').filter(|x| !x.is_empty() && *x != "-").take(60).map(|x| { let f: Vec<&str> = x.split(',').collect(); if f.len() != 8 { return None; } let r = |s: &str| s.parse::<usize>().ok().filter(|n| *n < 5); Some(Luar { id: f[0].parse().ok()?, c: ciri(f[1], f[2], f[3])?, x: (f[4].parse::<f32>().ok()? / 1000.0).clamp(0.0, 1.0), emosi: f[5].parse::<u8>().ok()?.min(15), dari: r(f[6]), tuju: r(f[7]) }) }).collect::<Option<_>>().map(Kabar::Halaman); }
    if k == "L" { return Some(Kabar::Bahasa(isi == "1")); } if k != "S" { return None; }
    let mut p = isi.split(';'); let gelap = p.next()? == "1"; let mut orang = vec![]; for x in p.take(40) { let f: Vec<&str> = x.split(',').collect(); if f.len() != 7 { return None; } let rumah: usize = f[4].parse().ok()?; if rumah > 4 { return None; } orang.push(Datang { id: f[0].parse().ok()?, c: Ciri { nama: nama(f[1]), warna: u32::from_str_radix(f[2], 16).ok()? & 0xffffff, hias: hias(f[3]) }, rumah, cara: Some(f[5].parse::<u8>().ok()?).filter(|c| *c < 10).unwrap_or(0), emosi: f[6].parse::<u8>().ok()?.min(15) }); } Some(Kabar::Isi { gelap, orang })
}
pub fn mulai(h: isize) -> Receiver<Kabar> { let (a, b) = channel(); std::thread::spawn(move || { for s in std::io::stdin().lock().lines() { let Ok(s) = s else { break }; if let Some(k) = baca(&s) { let bangun = matches!(k, Kabar::Buka(_) | Kabar::Jadi(_)); if a.send(k).is_err() { return; } if bangun { unsafe { if IsIconic(h as _) != 0 { ShowWindowAsync(h as _, SW_RESTORE); } } } } } unsafe { PostMessageW(h as _, WM_CLOSE, 0, 0); } /* Coretan Hidup ditutup: rumahnya ikut tutup */ }); b }
pub fn lapor(s: String) { let mut o = std::io::stdout().lock(); let _ = writeln!(o, "{s}"); let _ = o.flush(); }

#[cfg(test)] mod tes { use super::*;
    #[test] fn kabar_terbaca() { let Some(Kabar::Isi { gelap, orang }) = baca("S 1;12,Claude,f07a2e,4,0,1,9;7,Nila,7d56d0,1,3,5,14") else { panic!() }; assert!(gelap && orang.len() == 2 && orang[0].c.nama == "Claude" && orang[0].cara == 1 && orang[0].emosi == 9 && orang[1].cara == 5 && orang[1].emosi == 14 && orang[1].rumah == 3 && orang[1].c.hias == Hias::Syal); assert!(matches!(baca("S 0"), Some(Kabar::Isi { gelap: false, orang }) if orang.is_empty())); let Some(Kabar::Halaman(h)) = baca("H 3,Saga,e0443e,6,250,1,-1,2;4,Daun,3fa653,2,900,0,2,-1") else { panic!() }; assert!(h.len() == 2 && h[0].x == 0.25 && h[0].dari.is_none() && h[0].tuju == Some(2) && h[1].dari == Some(2)); assert!(matches!(baca("H -"), Some(Kabar::Halaman(h)) if h.is_empty()) && baca("H 1,a").is_none()); let Some(Kabar::Tata(t)) = baca("T 1536,816;r,0,132,1,1,1011;j,100,900,50,700,1;f,1481,150") else { panic!() }; assert!(t.rumah[0].isi == "1011" && t.rumah[0].boleh && t.jendela[0].tab && t.jendela[0].x1 == 900.0 && t.folder == [(1481.0, 150.0)]); assert!(baca("T 0,0").is_none() && baca("T 1536,816;r,9,1,1,1,1").is_none() && baca("T 1536,816;j,NaN,2,3,4,0").is_none()); assert!(matches!(baca("G 1,Claude,f07a2e,4;2,Saga,e0443e,6"), Some(Kabar::Daftar(d)) if d.len() == 2) && matches!(baca("M 7"), Some(Kabar::Jadi(7))) && matches!(baca("B 5"), Some(Kabar::Buka(5))));
        assert!(baca("S 1;x,y").is_none() && baca("S 1;1,a,ff,0,9,0,0").is_none() && baca("S 1;1,a,ff,0,1,0").is_none() && baca("B 7").is_none() && matches!(baca("B 3"), Some(Kabar::Buka(3))) && matches!(baca("L 1"), Some(Kabar::Bahasa(true))) && baca("").is_none()); }
}
