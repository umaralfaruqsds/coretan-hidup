//! Tiga dunia yang tersimpan, ditulis ke berkas sementara dulu supaya yang lama tidak rusak kalau perangkatnya mati.
use crate::permainan::{Mode, Permainan}; use std::path::PathBuf;
pub fn berkas(f: &std::path::Path, i: usize) -> PathBuf { f.join(format!("dunia-{}.dat", i + 1)) }
pub fn simpan(f: &std::path::Path, i: usize, g: &Permainan) -> bool { let _ = std::fs::create_dir_all(f); let b = berkas(f, i); let s = b.with_extension("baru"); if std::fs::write(&s, g.tulis()).is_err() { return false; } if b.exists() { let _ = std::fs::copy(&b, b.with_extension("lama")); } std::fs::rename(&s, &b).is_ok() }
pub fn muat(f: &std::path::Path, i: usize) -> Option<Permainan> { let b = berkas(f, i); std::fs::read(&b).ok().and_then(|d| Permainan::baca(&d)).or_else(|| std::fs::read(b.with_extension("lama")).ok().filter(|_| b.exists()).and_then(|d| Permainan::baca(&d))) }
/// Dunia yang paling akhir dimainkan.
pub fn terakhir(f: &std::path::Path) -> Option<usize> { let r = ringkas(f); (0..3).filter(|i| r[*i].is_some()).max_by_key(|i| std::fs::metadata(berkas(f, *i)).and_then(|m| m.modified()).ok()) }
pub fn ringkas(f: &std::path::Path) -> [Option<(i32, Mode)>; 3] { [0, 1, 2].map(|i| { let b = berkas(f, i); if !b.exists() { return None; } [b.clone(), b.with_extension("lama")].iter().find_map(|b| std::fs::read(b).ok().and_then(|d| Permainan::ringkas(&d))) }) }
