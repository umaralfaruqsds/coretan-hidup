//! Sambungan dengan Coretan Hidup lewat pipa: dari sana datang siapa yang sungguh ada di dalam, ke sana dikabarkan siapa yang keluar.
use crate::orang::*; use std::{io::{BufRead, Write}, sync::{Mutex, mpsc::*}};
use windows_sys::Win32::UI::WindowsAndMessaging::*;

#[derive(Clone, Copy)] pub struct Datang { pub id: u32, pub c: Ciri, pub rumah: usize, pub cara: u8, pub emosi: u8 } // cara: 0 bangun, 1 tidur, 2 mau keluar, 3 makan, 4 minum, 5 mandi, 6 tidur sebentar, 7 main HP, 8 main laptop, 9 baca buku
pub enum Kabar { Isi { gelap: bool, orang: Vec<Datang> }, Buka(usize), Bahasa(bool) }
static NAMA: Mutex<Vec<&'static str>> = Mutex::new(vec![]);
/// Nama yang sama memakai tempat yang sama, jadi memorinya tidak bertambah terus.
pub fn nama(s: &str) -> &'static str { let s: String = s.chars().filter(|c| !c.is_control()).take(24).collect(); let mut n = NAMA.lock().unwrap(); if let Some(x) = n.iter().find(|x| **x == s) { return x; } let x: &'static str = Box::leak(s.into_boxed_str()); n.push(x); x }
pub fn hias(n: &str) -> Hias { match n { "1" => Hias::Syal, "2" => Hias::Ikat, "4" => Hias::Percik, "5" => Hias::Topi, "6" => Hias::Tas, _ => Hias::Polos } }
pub fn baca(b: &str) -> Option<Kabar> {
    let (k, isi) = b.trim().split_once(' ')?; if k == "B" { return isi.parse::<usize>().ok().filter(|n| *n < 5).map(Kabar::Buka); } if k == "L" { return Some(Kabar::Bahasa(isi == "1")); } if k != "S" { return None; }
    let mut p = isi.split(';'); let gelap = p.next()? == "1"; let mut orang = vec![]; for x in p.take(40) { let f: Vec<&str> = x.split(',').collect(); if f.len() != 7 { return None; } let rumah: usize = f[4].parse().ok()?; if rumah > 4 { return None; } orang.push(Datang { id: f[0].parse().ok()?, c: Ciri { nama: nama(f[1]), warna: u32::from_str_radix(f[2], 16).ok()? & 0xffffff, hias: hias(f[3]) }, rumah, cara: Some(f[5].parse::<u8>().ok()?).filter(|c| *c < 10).unwrap_or(0), emosi: f[6].parse::<u8>().ok()?.min(15) }); } Some(Kabar::Isi { gelap, orang })
}
pub fn mulai(h: isize) -> Receiver<Kabar> { let (a, b) = channel(); std::thread::spawn(move || { for s in std::io::stdin().lock().lines() { let Ok(s) = s else { break }; if let Some(k) = baca(&s) { if a.send(k).is_err() { return; } } } unsafe { PostMessageW(h as _, WM_CLOSE, 0, 0); } /* Coretan Hidup ditutup: rumahnya ikut tutup */ }); b }
pub fn lapor(s: String) { let mut o = std::io::stdout().lock(); let _ = writeln!(o, "{s}"); let _ = o.flush(); }

#[cfg(test)] mod tes { use super::*;
    #[test] fn kabar_terbaca() { let Some(Kabar::Isi { gelap, orang }) = baca("S 1;12,Claude,f07a2e,4,0,1,9;7,Nila,7d56d0,1,3,5,14") else { panic!() }; assert!(gelap && orang.len() == 2 && orang[0].c.nama == "Claude" && orang[0].cara == 1 && orang[0].emosi == 9 && orang[1].cara == 5 && orang[1].emosi == 14 && orang[1].rumah == 3 && orang[1].c.hias == Hias::Syal); assert!(matches!(baca("S 0"), Some(Kabar::Isi { gelap: false, orang }) if orang.is_empty())); assert!(baca("S 1;x,y").is_none() && baca("S 1;1,a,ff,0,9,0,0").is_none() && baca("S 1;1,a,ff,0,1,0").is_none() && baca("B 7").is_none() && matches!(baca("B 3"), Some(Kabar::Buka(3))) && matches!(baca("L 1"), Some(Kabar::Bahasa(true))) && baca("").is_none()); }
}
