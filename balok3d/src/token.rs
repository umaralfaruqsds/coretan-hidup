//! Dibuat dari tokens.json oleh ke-rust.py. Jangan diubah langsung.
use crate::gambar::{w, Warna};
pub const KERTAS: Warna = w(0xfbf3e0);
pub const LEKUK: Warna = w(0xebdfc4);
pub const LEKUK_SENTUH: Warna = w(0xffe3b0);
pub const TINTA: Warna = w(0x211c2b);
pub const SAMAR: Warna = w(0x5c5266);
pub const GARIS: Warna = w(0x85786a);
pub const AKSEN: Warna = w(0xf0913a);
pub const AKSEN_SENTUH: Warna = w(0xffae5e);
pub const DI_AKSEN: Warna = w(0x2a1608);
pub const FOKUS: Warna = w(0x2457c5);
pub const BAHAYA: Warna = w(0xa82820);
pub const SUKSES: Warna = w(0x1f6b3a);
pub const NYAWA: Warna = w(0xe8604c);
pub const LAPAR: Warna = w(0xf0b440);
pub const NAPAS: Warna = w(0x7cc4e8);
pub const RAJA: Warna = w(0xa45cd8);
pub const WADAH_PITA: Warna = w(0x5b5168);
pub const OREN: Warna = w(0xf07a2e);
pub const MERAH: Warna = w(0xec5f59);
pub const HIJAU: Warna = w(0x4db561);
pub const UNGU: Warna = w(0x9a78e6);
pub const KUNING: Warna = w(0xf2b91d);
pub const H_KECIL: f32 = 8.0;
pub const H_ISI: f32 = 9.0;
pub const H_TOMBOL: f32 = 10.0;
pub const H_JUDUL: f32 = 13.0;
pub const H_BESAR: f32 = 20.0;
pub const R_SLOT: f32 = 3.0;
pub const R_TOMBOL: f32 = 4.0;
pub const R_LEMBAR: f32 = 7.0;
pub const G_TIPIS: f32 = 1.0;
pub const G_TINTA: f32 = 1.5;
pub const G_FOKUS: f32 = 2.0;
#[cfg(test)] pub const PASANGAN: &[(&str, Warna, Warna, f32)] = &[
    ("tinta di atas kertas", TINTA, KERTAS, 4.5),
    ("tinta di atas lekuk", TINTA, LEKUK, 4.5),
    ("tinta di atas lekuk-sentuh", TINTA, LEKUK_SENTUH, 4.5),
    ("samar di atas kertas", SAMAR, KERTAS, 4.5),
    ("samar di atas lekuk", SAMAR, LEKUK, 4.5),
    ("di-aksen di atas aksen", DI_AKSEN, AKSEN, 4.5),
    ("di-aksen di atas aksen-sentuh", DI_AKSEN, AKSEN_SENTUH, 4.5),
    ("bahaya di atas kertas", BAHAYA, KERTAS, 4.5),
    ("sukses di atas kertas", SUKSES, KERTAS, 4.5),
    ("kertas di atas bahaya", KERTAS, BAHAYA, 4.5),
    ("kertas di atas tinta", KERTAS, TINTA, 4.5),
    ("garis di atas kertas", GARIS, KERTAS, 3.0),
    ("fokus di atas kertas", FOKUS, KERTAS, 3.0),
    ("fokus di atas lekuk", FOKUS, LEKUK, 3.0),
    ("tinta di atas aksen", TINTA, AKSEN, 3.0),
    ("tinta di atas oren", TINTA, OREN, 3.0),
    ("tinta di atas merah", TINTA, MERAH, 3.0),
    ("tinta di atas hijau", TINTA, HIJAU, 3.0),
    ("tinta di atas ungu", TINTA, UNGU, 3.0),
    ("tinta di atas kuning", TINTA, KUNING, 3.0),
    ("nyawa di atas tinta", NYAWA, TINTA, 3.0),
    ("lapar di atas tinta", LAPAR, TINTA, 3.0),
    ("napas di atas tinta", NAPAS, TINTA, 3.0),
    ("raja di atas tinta", RAJA, TINTA, 3.0),
];
