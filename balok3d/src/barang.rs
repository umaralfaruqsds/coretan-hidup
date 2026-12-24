//! Semua balok dan barang, cara mendapatkannya, dan resepnya. Balok bernomor di bawah 100, barang lain di atasnya.
use std::sync::OnceLock;

macro_rules! nomor { ($($n:ident = $v:expr),* $(,)?) => { $(pub const $n: u8 = $v;)* } }
nomor! {
    KOSONG = 0, TANAH = 1, RUMPUT = 2, BATU = 3, KERAKAL = 4, PASIR = 5, KAYU = 6, DAUN = 7, PAPAN = 8, KACA = 9,
    B_ARANG = 10, B_BESI = 11, B_EMAS = 12, B_KRISTAL = 13, DASAR = 14, MEJA = 15, TUNGKU = 16, PETI = 17, KASUR = 18, KASUR2 = 19,
    PINTU = 20, PINTU_ATAS = 21, PINTU_BUKA = 22, PINTU_BUKA_ATAS = 23, TANGGA = 24, OBOR = 25, LAMPU = 26, PELANTAR = 27, BIBIT = 28, LADANG = 29,
    GANDUM0 = 30, GANDUM3 = 33, SALJU = 34, KAYU_PINUS = 35, DAUN_PINUS = 36, KAYU_KELAPA = 37, DAUN_KELAPA = 38, ES = 39, BATA = 40, GENTENG = 41,
    MERCON = 42, MAGMA = 43, ILALANG = 44, BUNGA_MERAH = 45, BUNGA_KUNING = 46, JAMUR = 47, WOL = 48, BALOK_BESI = 49, BALOK_EMAS = 50, BALOK_KRISTAL = 51,
    GENTA = 52, KAKTUS = 53, BATU_TUA = 54, TUNGKU_NYALA = 55, BATU_PASIR = 56,
    JALUR = 57, JALUR_NYALA = 58, BOTOL = 59, BOTOL_BUKA = 60, PIJAKAN = 61, PIJAKAN_TURUN = 62, LAMPION = 63, LAMPION_NYALA = 64, KELOPAK = 65, KELOPAK_MEKAR = 66,
    TONGKAT = 100, ARANG = 101, BESI_MENTAH = 102, EMAS_MENTAH = 103, BESI = 104, EMAS = 105, KRISTAL = 106,
    ALAT = 110, // lima alat kali empat bahan: 110 sampai 129
    BUSUR = 130, PANAH = 131, EMBER = 132, EMBER_AIR = 133, APEL = 134, GANDUM = 135, ROTI = 136, DAGING_MENTAH = 137, DAGING = 138, AYAM_MENTAH = 139, AYAM = 140,
    TELUR = 141, BIJI = 142, ZIRAH_BESI = 143, ZIRAH_KRISTAL = 144, SERAT = 145, BULU = 146, MAHKOTA = 147, SUP = 148, KELAPA = 149,
    KAYU_APA = 250, // di resep: kayu jenis apa saja
}
pub const BELIUNG: u8 = 0; pub const KAPAK: u8 = 1; pub const SEKOP: u8 = 2; pub const PEDANG: u8 = 3; pub const CANGKUL: u8 = 4; const TANGAN: u8 = 9;
pub const fn alat(jenis: u8, bahan: u8) -> u8 { ALAT + bahan * 5 + jenis }
/// (jenis alat, tingkat 1 sampai 4) kalau barang ini alat.
pub fn sebagai_alat(id: u8) -> Option<(u8, u8)> { (ALAT..ALAT + 20).contains(&id).then(|| ((id - ALAT) % 5, (id - ALAT) / 5 + 1)) }

#[derive(Clone, Copy)] pub struct Sifat { pub nama: &'static str, pub padat: bool, pub bening: bool, pub keras: f32, pub alat: u8, pub tingkat: u8, pub hasil: u8, pub terang: u8, pub tumpuk: u8 }
const KOSONGAN: Sifat = Sifat { nama: "", padat: false, bening: true, keras: 0.0, alat: TANGAN, tingkat: 0, hasil: 0, terang: 0, tumpuk: 64 };
static TABEL: OnceLock<[Sifat; 256]> = OnceLock::new();
pub fn sifat(id: u8) -> &'static Sifat { &TABEL.get_or_init(tabel)[id as usize] }
fn tabel() -> [Sifat; 256] {
    let mut t = [KOSONGAN; 256];
    // nama, keras (detik dengan tangan), alat yang cocok, tingkat alat paling rendah supaya ada hasilnya, hasil
    let mut padat = |id: u8, nama, keras, alat, tingkat, hasil| t[id as usize] = Sifat { nama, padat: true, bening: false, keras, alat, tingkat, hasil, terang: 0, tumpuk: 64 };
    padat(TANAH, "Tanah", 0.6, SEKOP, 0, TANAH); padat(RUMPUT, "Tanah berumput", 0.7, SEKOP, 0, TANAH); padat(SALJU, "Tanah bersalju", 0.7, SEKOP, 0, TANAH); padat(LADANG, "Ladang", 0.6, SEKOP, 0, TANAH);
    padat(BATU, "Batu", 2.6, BELIUNG, 1, KERAKAL); padat(BATU_TUA, "Batu tua", 4.4, BELIUNG, 2, KERAKAL); padat(KERAKAL, "Kerakal", 3.0, BELIUNG, 1, KERAKAL); padat(BATU_PASIR, "Batu pasir", 1.8, BELIUNG, 1, BATU_PASIR); padat(PASIR, "Pasir", 0.6, SEKOP, 0, PASIR);
    padat(KAYU, "Kayu jati", 2.2, KAPAK, 0, KAYU); padat(KAYU_PINUS, "Kayu pinus", 2.2, KAPAK, 0, KAYU_PINUS); padat(KAYU_KELAPA, "Kayu kelapa", 2.0, KAPAK, 0, KAYU_KELAPA); padat(PAPAN, "Papan", 1.8, KAPAK, 0, PAPAN);
    padat(DAUN, "Daun jati", 0.3, TANGAN, 0, 0); padat(DAUN_PINUS, "Daun pinus", 0.3, TANGAN, 0, 0); padat(DAUN_KELAPA, "Daun kelapa", 0.3, TANGAN, 0, 0); padat(KACA, "Kaca", 0.4, TANGAN, 0, KACA); padat(ES, "Es", 0.7, BELIUNG, 0, 0);
    padat(B_ARANG, "Bijih arang", 3.6, BELIUNG, 1, ARANG); padat(B_BESI, "Bijih besi", 4.4, BELIUNG, 2, BESI_MENTAH); padat(B_EMAS, "Bijih emas", 4.6, BELIUNG, 3, EMAS_MENTAH); padat(B_KRISTAL, "Bijih kristal", 5.4, BELIUNG, 3, KRISTAL); padat(DASAR, "Batu dasar", -1.0, TANGAN, 9, 0);
    padat(MEJA, "Meja rakit", 1.8, KAPAK, 0, MEJA); padat(TUNGKU, "Tungku", 3.0, BELIUNG, 1, TUNGKU); padat(TUNGKU_NYALA, "Tungku", 3.0, BELIUNG, 1, TUNGKU); padat(PETI, "Peti", 1.8, KAPAK, 0, PETI);
    padat(PINTU, "Pintu", 1.6, KAPAK, 0, PINTU); padat(PINTU_ATAS, "Pintu", 1.6, KAPAK, 0, PINTU); padat(LAMPU, "Lampu", 0.5, TANGAN, 0, LAMPU); padat(BATA, "Bata batu", 3.0, BELIUNG, 1, BATA); padat(GENTENG, "Genteng", 2.2, BELIUNG, 1, GENTENG);
    padat(MERCON, "Mercon", 0.2, TANGAN, 0, MERCON); padat(WOL, "Wol", 0.8, TANGAN, 0, WOL); padat(BALOK_BESI, "Balok besi", 4.0, BELIUNG, 2, BALOK_BESI); padat(BALOK_EMAS, "Balok emas", 4.0, BELIUNG, 3, BALOK_EMAS); padat(BALOK_KRISTAL, "Balok kristal", 4.4, BELIUNG, 3, BALOK_KRISTAL); padat(KAKTUS, "Kaktus", 0.7, TANGAN, 0, KAKTUS); padat(LAMPION, "Lampion", 0.5, TANGAN, 0, LAMPION); padat(LAMPION_NYALA, "Lampion", 0.5, TANGAN, 0, LAMPION);
    for id in [DAUN, DAUN_PINUS, DAUN_KELAPA, KACA, ES, PINTU, PINTU_ATAS, LAMPU, KAKTUS, PETI, PELANTAR, GENTA, LAMPION, LAMPION_NYALA] { t[id as usize].bening = true; } // yang bentuknya tidak penuh harus tembus cahaya, kalau tidak warnanya hitam
    let mut lunak = |id: u8, nama, keras, alat, hasil| t[id as usize] = Sifat { nama, keras, alat, hasil, ..KOSONGAN };
    lunak(KASUR, "Kasur", 0.6, TANGAN, KASUR); lunak(KASUR2, "Kasur", 0.6, TANGAN, KASUR); lunak(PINTU_BUKA, "Pintu", 1.6, KAPAK, PINTU); lunak(PINTU_BUKA_ATAS, "Pintu", 1.6, KAPAK, PINTU); lunak(TANGGA, "Tangga", 0.6, KAPAK, TANGGA); lunak(OBOR, "Obor", 0.05, TANGAN, OBOR);
    lunak(PELANTAR, "Pelantar", 0.8, KAPAK, PELANTAR); lunak(BIBIT, "Bibit pohon", 0.05, TANGAN, BIBIT); lunak(MAGMA, "Magma", -1.0, TANGAN, 0); lunak(ILALANG, "Ilalang", 0.05, TANGAN, 0); lunak(BUNGA_MERAH, "Kembang sepatu", 0.05, TANGAN, BUNGA_MERAH); lunak(BUNGA_KUNING, "Bunga matahari", 0.05, TANGAN, BUNGA_KUNING); lunak(JAMUR, "Jamur", 0.05, TANGAN, JAMUR); lunak(GENTA, "Genta kuno", 1.5, BELIUNG, GENTA);
    for (a, nama) in [(JALUR, "Jalur tinta"), (BOTOL, "Botol tinta"), (PIJAKAN, "Pijakan"), (KELOPAK, "Kelopak malam")] { lunak(a, nama, 0.1, TANGAN, a); lunak(a + 1, nama, 0.1, TANGAN, a); }
    for i in GANDUM0..=GANDUM3 { lunak(i, "Tanaman gandum", 0.05, TANGAN, BIJI); }
    for (id, x) in [(OBOR, 14), (LAMPU, 15), (TUNGKU_NYALA, 13), (MAGMA, 13), (B_KRISTAL, 4), (JAMUR, 3), (BALOK_KRISTAL, 7), (JALUR_NYALA, 3), (BOTOL_BUKA, 4), (LAMPION_NYALA, 15), (KELOPAK_MEKAR, 5)] { t[id as usize].terang = x; }
    for (id, nama) in [(TONGKAT, "Tongkat"), (ARANG, "Arang"), (BESI_MENTAH, "Besi mentah"), (EMAS_MENTAH, "Emas mentah"), (BESI, "Batang besi"), (EMAS, "Batang emas"), (KRISTAL, "Kristal senja"), (PANAH, "Anak panah"), (APEL, "Apel"), (GANDUM, "Gandum"), (ROTI, "Roti"), (DAGING_MENTAH, "Daging mentah"), (DAGING, "Daging bakar"), (AYAM_MENTAH, "Ayam mentah"), (AYAM, "Ayam bakar"), (TELUR, "Telur"), (BIJI, "Biji gandum"), (SERAT, "Serat bayang"), (BULU, "Bulu ayam"), (SUP, "Sup jamur"), (KELAPA, "Kelapa")] { t[id as usize].nama = nama; }
    for (id, nama) in [(BUSUR, "Busur"), (EMBER, "Ember"), (EMBER_AIR, "Ember berisi air"), (ZIRAH_BESI, "Zirah besi"), (ZIRAH_KRISTAL, "Zirah kristal"), (MAHKOTA, "Mahkota fajar")] { t[id as usize].nama = nama; t[id as usize].tumpuk = 1; }
    let nama_alat = ["Beliung kayu", "Kapak kayu", "Sekop kayu", "Pedang kayu", "Cangkul kayu", "Beliung batu", "Kapak batu", "Sekop batu", "Pedang batu", "Cangkul batu", "Beliung besi", "Kapak besi", "Sekop besi", "Pedang besi", "Cangkul besi", "Beliung kristal", "Kapak kristal", "Sekop kristal", "Pedang kristal", "Cangkul kristal"];
    for (i, n) in nama_alat.iter().enumerate() { t[ALAT as usize + i].nama = n; t[ALAT as usize + i].tumpuk = 1; }
    t
}
pub fn balok(id: u8) -> bool { id > 0 && id < 100 }
pub fn padat(id: u8) -> bool { sifat(id).padat }
pub fn pohon(id: u8) -> bool { matches!(id, KAYU | KAYU_PINUS | KAYU_KELAPA) }
/// Balok yang punya arah hadap.
pub fn berarah(id: u8) -> bool { matches!(id, PINTU | PINTU_ATAS | PINTU_BUKA | PINTU_BUKA_ATAS | TANGGA | OBOR | KASUR | KASUR2 | PETI | TUNGKU | TUNGKU_NYALA) }
pub fn daun(id: u8) -> bool { matches!(id, DAUN | DAUN_PINUS | DAUN_KELAPA) }
pub fn tanaman(id: u8) -> bool { matches!(id, BIBIT | ILALANG | BUNGA_MERAH | BUNGA_KUNING | JAMUR) || (GANDUM0..=GANDUM3).contains(&id) }
/// Bagian mesin tinta: bisa dialiri atau mengalirkan tinta menyala.
pub fn mesin(id: u8) -> bool { (JALUR..=KELOPAK_MEKAR).contains(&id) }
/// Yang mengirim tinta menyala.
pub fn sumber(id: u8) -> bool { matches!(id, BOTOL_BUKA | PIJAKAN_TURUN | KELOPAK_MEKAR) }
/// Yang harus terletak di atas balok padat.
pub fn beralas(id: u8) -> bool { mesin(id) && !matches!(id, LAMPION | LAMPION_NYALA) }
pub fn pintu(id: u8) -> bool { (PINTU..=PINTU_BUKA_ATAS).contains(&id) }
/// Bisa ditimpa begitu saja saat memasang balok.
pub fn tertimpa(id: u8) -> bool { id == KOSONG || id == ILALANG || id == MAGMA }
/// Berapa kali alat bisa dipakai sebelum patah.
pub fn awet(id: u8) -> u16 { match sebagai_alat(id) { Some((_, t)) => [60, 135, 260, 900][t as usize - 1], None => match id { BUSUR => 220, ZIRAH_BESI => 240, ZIRAH_KRISTAL => 560, _ => 0 } } }
/// Kenyang yang didapat, dalam setengah mangkuk.
pub fn makanan(id: u8) -> u8 { match id { APEL => 4, KELAPA => 4, ROTI => 6, DAGING_MENTAH | AYAM_MENTAH => 2, DAGING => 8, AYAM => 7, SUP => 8, _ => 0 } }
pub fn pukulan(id: u8) -> f32 { match sebagai_alat(id) { Some((PEDANG, t)) => 3.0 + t as f32 * 1.6, Some((KAPAK, t)) => 2.0 + t as f32, Some(_) => 2.0, _ => 1.0 } }
/// Detik untuk menggali balok ini dengan barang di tangan, dan apakah hasilnya didapat. None: tidak bisa digali.
pub fn lama_gali(b: u8, tangan: u8) -> Option<(f32, bool)> {
    let s = sifat(b); if s.keras < 0.0 { return None; } let (jenis, tingkat) = sebagai_alat(tangan).unwrap_or((99, 0)); let cocok = s.alat == jenis; let dapat = s.tingkat == 0 || (cocok && tingkat >= s.tingkat);
    let cepat = if cocok { [2.0, 4.0, 6.5, 10.0][tingkat as usize - 1] } else { 1.0 }; Some((s.keras / cepat * if dapat { 1.0 } else { 2.6 }, dapat))
}
/// Hasil lebur di tungku.
pub fn lebur(id: u8) -> Option<u8> { Some(match id { KERAKAL => BATU, PASIR => KACA, BESI_MENTAH => BESI, EMAS_MENTAH => EMAS, DAGING_MENTAH => DAGING, AYAM_MENTAH => AYAM, KAYU | KAYU_PINUS | KAYU_KELAPA => ARANG, _ => return None }) }
/// Detik menyala sebagai bahan bakar. Sekali lebur butuh 6 detik.
pub fn bakar(id: u8) -> f32 { match id { ARANG => 48.0, KAYU | KAYU_PINUS | KAYU_KELAPA | PAPAN | MEJA | PETI => 9.0, TONGKAT | BIBIT | PELANTAR | TANGGA => 3.0, _ => 0.0 } }
pub const LAMA_LEBUR: f32 = 6.0;

pub struct Resep { pub hasil: u8, pub n: u8, pub bahan: &'static [(u8, u8)], pub meja: bool }
const fn r(hasil: u8, n: u8, bahan: &'static [(u8, u8)]) -> Resep { Resep { hasil, n, bahan, meja: false } }
const fn m(hasil: u8, n: u8, bahan: &'static [(u8, u8)]) -> Resep { Resep { hasil, n, bahan, meja: true } }
pub static RESEP: &[Resep] = &[
    r(PAPAN, 4, &[(KAYU_APA, 1)]), r(TONGKAT, 4, &[(PAPAN, 2)]), r(MEJA, 1, &[(PAPAN, 4)]), r(OBOR, 4, &[(ARANG, 1), (TONGKAT, 1)]), r(PELANTAR, 4, &[(PAPAN, 2)]),
    m(alat(BELIUNG, 0), 1, &[(PAPAN, 3), (TONGKAT, 2)]), m(alat(KAPAK, 0), 1, &[(PAPAN, 3), (TONGKAT, 2)]), m(alat(SEKOP, 0), 1, &[(PAPAN, 1), (TONGKAT, 2)]), m(alat(PEDANG, 0), 1, &[(PAPAN, 2), (TONGKAT, 1)]), m(alat(CANGKUL, 0), 1, &[(PAPAN, 2), (TONGKAT, 2)]),
    m(alat(BELIUNG, 1), 1, &[(KERAKAL, 3), (TONGKAT, 2)]), m(alat(KAPAK, 1), 1, &[(KERAKAL, 3), (TONGKAT, 2)]), m(alat(SEKOP, 1), 1, &[(KERAKAL, 1), (TONGKAT, 2)]), m(alat(PEDANG, 1), 1, &[(KERAKAL, 2), (TONGKAT, 1)]), m(alat(CANGKUL, 1), 1, &[(KERAKAL, 2), (TONGKAT, 2)]),
    m(TUNGKU, 1, &[(KERAKAL, 8)]), m(PETI, 1, &[(PAPAN, 8)]), m(KASUR, 1, &[(WOL, 3), (PAPAN, 3)]), m(PINTU, 2, &[(PAPAN, 6)]), m(TANGGA, 6, &[(TONGKAT, 7)]),
    m(alat(BELIUNG, 2), 1, &[(BESI, 3), (TONGKAT, 2)]), m(alat(KAPAK, 2), 1, &[(BESI, 3), (TONGKAT, 2)]), m(alat(SEKOP, 2), 1, &[(BESI, 1), (TONGKAT, 2)]), m(alat(PEDANG, 2), 1, &[(BESI, 2), (TONGKAT, 1)]), m(alat(CANGKUL, 2), 1, &[(BESI, 2), (TONGKAT, 2)]),
    m(alat(BELIUNG, 3), 1, &[(KRISTAL, 3), (TONGKAT, 2)]), m(alat(KAPAK, 3), 1, &[(KRISTAL, 3), (TONGKAT, 2)]), m(alat(SEKOP, 3), 1, &[(KRISTAL, 1), (TONGKAT, 2)]), m(alat(PEDANG, 3), 1, &[(KRISTAL, 2), (TONGKAT, 1)]), m(alat(CANGKUL, 3), 1, &[(KRISTAL, 2), (TONGKAT, 2)]),
    m(BUSUR, 1, &[(TONGKAT, 3), (SERAT, 3)]), m(PANAH, 6, &[(KERAKAL, 1), (TONGKAT, 1), (BULU, 1)]), m(ZIRAH_BESI, 1, &[(BESI, 8)]), m(ZIRAH_KRISTAL, 1, &[(KRISTAL, 8)]), m(EMBER, 1, &[(BESI, 3)]), m(ROTI, 1, &[(GANDUM, 3)]), r(SUP, 1, &[(JAMUR, 2)]),
    m(LAMPU, 2, &[(KACA, 2), (ARANG, 1), (EMAS, 1)]), m(BATA, 4, &[(BATU, 4)]), m(GENTENG, 4, &[(TANAH, 2), (KERAKAL, 2)]), r(BATU_PASIR, 1, &[(PASIR, 4)]), r(WOL, 1, &[(SERAT, 4)]), m(MERCON, 2, &[(PASIR, 4), (ARANG, 2)]),
    m(BALOK_BESI, 1, &[(BESI, 9)]), m(BALOK_EMAS, 1, &[(EMAS, 9)]), m(BALOK_KRISTAL, 1, &[(KRISTAL, 9)]), r(BESI, 9, &[(BALOK_BESI, 1)]), r(EMAS, 9, &[(BALOK_EMAS, 1)]), r(KRISTAL, 9, &[(BALOK_KRISTAL, 1)]), m(GENTA, 1, &[(EMAS, 5), (KRISTAL, 2), (SERAT, 3)]),
    m(JALUR, 8, &[(ARANG, 1), (BESI, 1)]), m(BOTOL, 1, &[(KACA, 1), (JALUR, 1)]), m(PIJAKAN, 1, &[(KERAKAL, 2), (JALUR, 1)]), m(LAMPION, 1, &[(WOL, 1), (OBOR, 1), (JALUR, 1)]), m(KELOPAK, 1, &[(JAMUR, 1), (SERAT, 1), (JALUR, 1)]),
];
pub fn cocok(bahan: u8, id: u8) -> bool { bahan == id || (bahan == KAYU_APA && pohon(id)) }

#[derive(Clone, Copy, Default, PartialEq, Debug)] pub struct Slot { pub id: u8, pub n: u8, pub aus: u16 }
impl Slot { pub fn baru(id: u8, n: u8) -> Self { Slot { id, n, aus: 0 } } pub fn kosong(&self) -> bool { self.n == 0 || self.id == 0 } pub fn ambil(&mut self, n: u8) { self.n = self.n.saturating_sub(n); if self.n == 0 { *self = Slot::default(); } } }
/// Memasukkan barang ke deretan slot. Mengembalikan sisanya yang tidak muat.
pub fn masukkan(s: &mut [Slot], mut x: Slot) -> Slot {
    let penuh = sifat(x.id).tumpuk; if penuh > 1 { for a in s.iter_mut() { if x.n > 0 && a.id == x.id && a.n > 0 && a.n < penuh { let k = x.n.min(penuh - a.n); a.n += k; x.n -= k; } } }
    for a in s.iter_mut() { if x.n > 0 && a.kosong() { let k = x.n.min(penuh); *a = Slot { n: k, ..x }; x.n -= k; } } if x.n == 0 { Slot::default() } else { x }
}
pub fn hitung(s: &[Slot], bahan: u8) -> u32 { s.iter().filter(|a| a.n > 0 && cocok(bahan, a.id)).map(|a| a.n as u32).sum() }
pub fn bisa(s: &[Slot], r: &Resep) -> bool { r.bahan.iter().all(|b| hitung(s, b.0) >= b.1 as u32) }
/// Merakit satu kali. Salah kalau bahannya kurang atau hasilnya tidak muat; tasnya tidak berubah.
pub fn rakit(s: &mut [Slot], r: &Resep) -> bool {
    if !bisa(s, r) { return false; } let mut coba = s.to_vec(); for b in r.bahan { let mut sisa = b.1; for a in coba.iter_mut().rev() { if sisa > 0 && a.n > 0 && cocok(b.0, a.id) { let k = a.n.min(sisa); a.ambil(k); sisa -= k; } } }
    if !masukkan(&mut coba, Slot::baru(r.hasil, r.n)).kosong() { return false; } s.copy_from_slice(&coba); true
}

#[cfg(test)] mod tes { use super::*;
    #[test] fn semua_barang_resep_bernama() { for r in RESEP { assert!(!sifat(r.hasil).nama.is_empty() && r.n <= sifat(r.hasil).tumpuk); for b in r.bahan { assert!(b.0 == KAYU_APA || !sifat(b.0).nama.is_empty()); } } }
    #[test] fn merakit_dan_menumpuk() { let mut s = vec![Slot::default(); 4]; s[0] = Slot::baru(KAYU_PINUS, 2); assert!(rakit(&mut s, &RESEP[0]) && hitung(&s, PAPAN) == 4 && hitung(&s, KAYU_APA) == 1); assert!(rakit(&mut s, &RESEP[2]) && hitung(&s, MEJA) == 1 && !rakit(&mut s, &RESEP[2])); let mut p = vec![Slot::baru(TANAH, 60), Slot::baru(BATU, 64)]; let sisa = masukkan(&mut p, Slot::baru(TANAH, 10)); assert!(p[0].n == 64 && sisa.n == 6); let mut q = vec![Slot::baru(KAYU, 5), Slot::baru(BATU, 64)]; let dulu = q.clone(); assert!(!rakit(&mut q, &RESEP[0]) && q == dulu); }
    #[test] fn tingkat_alat() { assert!(!lama_gali(BATU, 0).unwrap().1 && lama_gali(BATU, alat(BELIUNG, 0)).unwrap().1); assert!(!lama_gali(B_BESI, alat(BELIUNG, 0)).unwrap().1 && lama_gali(B_BESI, alat(BELIUNG, 1)).unwrap().1); assert!(!lama_gali(B_KRISTAL, alat(BELIUNG, 1)).unwrap().1 && lama_gali(B_KRISTAL, alat(BELIUNG, 2)).unwrap().1); assert!(lama_gali(DASAR, alat(BELIUNG, 3)).is_none() && lama_gali(BATU, alat(BELIUNG, 3)).unwrap().0 < lama_gali(BATU, alat(BELIUNG, 0)).unwrap().0); }
    /// Dari tangan kosong sampai genta: tiap bahan harus bisa didapat lewat gali, lebur, rakit, atau makhluk.
    #[test] fn balok_tidak_penuh_kena_cahaya() { for id in 1..100u8 { if !sifat(id).nama.is_empty() && padat(id) && !crate::tiga::tutup(id) { assert!(sifat(id).bening, "{} akan tampak hitam", sifat(id).nama); } } }
    #[test] fn semua_bisa_didapat() { let mut punya: Vec<u8> = vec![KAYU, BIJI, GANDUM, APEL, KELAPA, DAGING_MENTAH, AYAM_MENTAH, TELUR, WOL, BULU, SERAT, JAMUR, BIBIT]; let mut meja = false; let mut tungku = false; for _ in 0..12 { for b in 1..100u8 { if let Some((_, true)) = punya.iter().map(|t| lama_gali(b, *t)).find(|x| matches!(x, Some((_, true)))).flatten() { let h = sifat(b).hasil; if matches!(b, TANAH | BATU | PASIR | BATU_TUA | B_ARANG | B_BESI | B_EMAS | B_KRISTAL) && !punya.contains(&h) { punya.push(h); } } } if tungku { for x in punya.clone() { if let Some(h) = lebur(x) { if !punya.contains(&h) { punya.push(h); } } } } for r in RESEP { if (!r.meja || meja) && !punya.contains(&r.hasil) && r.bahan.iter().all(|b| punya.iter().any(|p| cocok(b.0, *p))) { punya.push(r.hasil); } } meja |= punya.contains(&MEJA); tungku |= punya.contains(&TUNGKU); } for r in RESEP { assert!(punya.contains(&r.hasil), "{}", sifat(r.hasil).nama); } }
}
