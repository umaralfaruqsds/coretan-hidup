//! Bahasa tulisan di rumah 3D. Kalimatnya ditulis dalam bahasa Indonesia dan diterjemahkan tepat sebelum tampil.
use std::sync::atomic::{AtomicBool, Ordering::Relaxed};
static INGGRIS: AtomicBool = AtomicBool::new(false);
pub fn pilih(inggris: bool) { INGGRIS.store(inggris, Relaxed); }
pub fn inggris() -> bool { INGGRIS.load(Relaxed) }
pub fn t(s: &'static str) -> &'static str { if inggris() { KAMUS.iter().find(|k| k.0 == s).map_or(s, |k| k.1) } else { s } }
pub const KAMUS: &[(&str, &str)] = &[
    ("tidur", "sleeping"), ("makan", "eating"), ("minum", "drinking"), ("mandi", "bathing"), ("main HP", "on the phone"), ("main laptop", "on the laptop"), ("baca buku", "reading"),
    ("tenang", "calm"), ("senang", "happy"), ("sedih", "sad"), ("kesal", "annoyed"), ("kaget", "surprised"), ("cemas", "worried"), ("malu", "shy"), ("bangga", "proud"), ("bosan", "bored"), ("mengantuk", "sleepy"), ("kesepian", "lonely"), ("sayang", "loving"), ("lapar", "hungry"), ("haus", "thirsty"), ("segar", "fresh"), ("gerah", "sweaty"),
    ("E  Selesai mandi", "E  Finish the bath"), ("E  Bangun     Q  HP, laptop, atau buku", "E  Get up     Q  Phone, laptop, or book"), ("E  Bangun", "E  Get up"), ("E  Keluar rumah", "E  Leave the house"), ("E  Duduk", "E  Sit"), ("E  Tidur", "E  Sleep"), ("E  Main ayunan", "E  Swing"), ("E  Ambil makan     Q  Minum", "E  Get food     Q  Drink"), ("E  Mandi", "E  Take a bath"),
    ("Sanggar Gambar", "Art Studio"), ("Menara Saga", "Saga's Tower"), ("Rumah Pohon Daun", "Daun's Tree House"), ("Pondok Nila", "Nila's Cottage"), ("Warung Kunyit", "Kunyit's Food Stall"),
    ("Kosong, semua sedang di luar", "Empty, everyone is outside"), ("Tab  Jadi salah satu dari mereka", "Tab  Become one of them"), ("Rumah Coretan", "Doodle House"), ("Kartu grafis di komputer ini belum mendukung rumah 3D.", "This computer's graphics card does not support the 3D house."),
    ("WASD jalan   Shift lari   Spasi lompat   E pakai   Q minum atau HP   Tab ganti tokoh   1-5 pindah rumah   L lampu   seret mouse untuk memutar   Esc keluar   H bantuan", "WASD walk   Shift run   Space jump   E use   Q drink or phone   Tab switch character   1-5 change house   L lights   drag the mouse to look around   Esc leave   H help"),
];
#[cfg(test)] mod tes { use super::*;
    #[test] fn kamus_lengkap() { for e in crate::orang::EMOSI { assert!(KAMUS.iter().any(|k| k.0 == e), "{e}"); } for r in 0..5 { let n = crate::dunia::Dunia::kosongan(r).r.nama; assert!(KAMUS.iter().any(|k| k.0 == n), "{n}"); } assert!(KAMUS.iter().any(|k| k.0 == crate::BANTUAN)); for (i, k) in KAMUS.iter().enumerate() { assert!(!KAMUS[..i].iter().any(|q| q.0 == k.0), "dobel {}", k.0); }
        let s = include_str!("dunia.rs").split("#[cfg(test)]").next().unwrap(); for x in s.split('"').skip(1).step_by(2).filter(|x| x.starts_with("E  ")) { assert!(KAMUS.iter().any(|k| k.0 == x), "{x}"); } }
}
