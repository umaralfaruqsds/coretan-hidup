//! Coretan Hidup sebagai wallpaper hidup di Android 10 ke atas. Hidupnya di Rust; Java hanya meneruskan layar, sentuhan, dan jam.
#![allow(dead_code)]
#[path = "../../balok3d/src/gambar.rs"] mod gambar; #[path = "../../balok3d/android/src/teks.rs"] mod teks;
mod hidup; mod kata; mod lukis; mod rumah; mod seni; mod tubuh;
#[cfg(target_os = "android")] mod android;
