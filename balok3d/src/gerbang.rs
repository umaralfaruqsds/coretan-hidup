//! Gerbang Pensil: dua pensil raksasa yang bersandar, dengan lubang bundar berisi tinta di tengahnya. Rancangan sendiri.
//! Sekali klik, kamera meluncur masuk, lewat lorong tinta, lalu keluar di dunia tujuan. Dunianya dimuat di belakang selama itu.
use crate::{barang::*, dunia::*, gambar::Kuas, hidup::arah, layar::Kenal, lukis::{self, orang, Kamera, Pose}, permainan::*, tiga::*}; use glam::{Mat4, Vec3}; use glow::HasContext; use std::sync::mpsc::{Receiver, TryRecvError};

/// Jari-jari lubangnya, dan tinggi pusatnya dari tanah.
const JARI: f32 = 1.75; const TINGGI: f32 = 2.55;
const MASUK: f32 = 1.25; const LORONG: f32 = 1.0; const KELUAR: f32 = 1.05;
fn halus(q: f32) -> f32 { let q = q.clamp(0.0, 1.0); q * q * (3.0 - 2.0 * q) }

/// Meratakan tempatnya di dunia contoh dan menghias tanahnya. Mengembalikan pusat lubang gerbang.
pub fn bangun(g: &mut Permainan) -> Vec3 {
    let (x, z) = (g.p.b.x as i32, g.p.b.z as i32); let y = g.w.permukaan(x, z).max(LAUT + 2); let w = &mut g.w;
    for c in -11..=6 { for a in -9..=9i32 { if a * a / 2 + c * c / 3 > 44 { continue; } for b in 1..T - y { let i = ix(x + a, y + b, z + c); w.b[i] = 0; w.air[i] = 0; } for b in 0..4 { let i = ix(x + a, y - b, z + c); w.b[i] = if b == 0 { RUMPUT } else { TANAH }; w.air[i] = 0; } } }
    for (a, c, id) in [(-4, -1, LAMPION_NYALA), (4, -1, LAMPION_NYALA), (-5, 1, BUNGA_KUNING), (5, 1, BUNGA_MERAH), (-3, -3, BUNGA_MERAH), (4, -3, BUNGA_KUNING), (-6, -1, ILALANG), (6, 0, ILALANG), (-5, -4, ILALANG), (3, 2, ILALANG)] { w.b[ix(x + a, y + 1, z + c)] = id; }
    for c in -8..=-1 { for a in -1..=1i32 { if (a + c * 3).rem_euclid(5) != 0 { w.b[ix(x + a, y, z + c)] = PAPAN; } } }
    w.sinari_semua(); g.mahluk.retain(|m| (m.b.x - x as f32).abs() > 10.0 || (m.b.z - z as f32).abs() > 12.0); jaga_waktu(g); Vec3::new(x as f32 + 0.5, y as f32 + 1.0 + TINGGI, z as f32 + 0.5)
}
/// Di depan gerbang selalu menjelang senja, supaya tintanya tampak menyala.
pub fn jaga_waktu(g: &mut Permainan) { g.w.waktu = HARI * 0.475; }

/// Kamera di depan gerbang. `q` 0 = menunggu, 1 = tepat di permukaan tinta.
pub fn kamera(pusat: Vec3, waktu: f32, q: f32) -> Kamera {
    let q = q.clamp(0.0, 1.0); let maju = q * q * (0.35 + 0.65 * q); let diam = (1.0 - halus(q * 1.4)) * 1.0; let ayun = Vec3::new((waktu * 0.42).sin() * 0.55, (waktu * 0.61).cos() * 0.16, 0.0) * diam;
    let dari = pusat + Vec3::new(0.0, -0.45, -8.2); let p = dari.lerp(pusat + Vec3::Z * 0.02, maju) + ayun; let d = pusat + Vec3::new(0.0, -0.25 * (1.0 - maju), 9.0 * maju) - p;
    Kamera { p, yaw: d.x.atan2(d.z), pitch: d.y.atan2((d.x * d.x + d.z * d.z).sqrt()), fov: 62.0 + 26.0 * maju * maju }
}

fn campur(a: C3, b: C3, q: f32) -> C3 { let q = q.clamp(0.0, 1.0); [0, 1, 2].map(|i| a[i] + (b[i] - a[i]) * q) }
/// Menaruh gerbangnya, beserta tokoh yang sungguh sedang menunggu di depannya. `dekat` 0-1: ditunjuk mouse atau sedang dimasuki.
pub fn lukis(b: &mut Benda, pusat: Vec3, waktu: f32, dekat: f32, tunggu: &[Kenal]) {
    let c = |u: u32| rgb(u); let bumi = pusat.y - TINGGI;
    // tinta di dalam lubang: lingkaran-lingkaran kecil yang warnanya mengalir
    const S: usize = 84; const R: usize = 22; let titik = |i: usize, j: usize| { let a = i as f32 / S as f32 * std::f32::consts::TAU; let r = j as f32 / R as f32; let riak = (r * 13.0 - waktu * 3.2).sin() * 0.035 * (1.0 + dekat * 1.6) * (1.0 - r * r); (pusat + Vec3::new(a.cos() * r * JARI, a.sin() * r * JARI, riak), a, r) };
    let warna = |a: f32, r: f32| { let n = (a * 3.0 + r * 6.5 - waktu * 1.5).sin() * 0.5 + (a * 2.0 - r * 9.0 + waktu * 1.1).sin() * 0.32; let k = campur(c(0x14405a), c(0x35c9c0), n * 0.7 + 0.5); let k = campur(k, c(0xfff1cf), ((n - 0.42) * 1.9).max(0.0) + (1.0 - r).powi(3) * (0.75 + dekat * 0.6)); k.map(|v| (v.clamp(0.0, 1.0) * 255.0) as u8) };
    for j in 0..R { for i in 0..S { let q = [titik(i, j), titik(i, j + 1), titik(i + 1, j + 1), titik(i + 1, j)]; let (_, a, r) = titik(i, j); let w = warna(a + 0.037, r + 0.5 / R as f32); let w = [w[0], w[1], w[2], 255]; let p = q.map(|q| q.0); b.empat([p[3], p[2], p[1], p[0]], [[0.0; 2]; 4], w, -1.0, 0.0); } } // hanya dilihat dari depan
    // tepinya seperti digambar tangan: dua goresan melingkar yang tidak persis sama
    for (jari, tebal, warna, geser) in [(JARI + 0.06, 0.13, c(0x2b2540), 0.0f32), (JARI - 0.1, 0.055, c(0xeafff8), 1.9)] { let t = |i: usize| { let a = i as f32 / 36.0 * std::f32::consts::TAU; let r = jari + (a * 3.0 + geser).sin() * 0.035 + (a * 5.0 - geser).cos() * 0.02; pusat + Vec3::new(a.cos() * r, a.sin() * r, -0.04 * geser) }; for i in 0..36 { b.kapsul(t(i), t((i + 1) % 36), tebal, warna, 0.0); } }
    // dua pensil raksasa yang bersandar, ujungnya bersilang di atas
    for (sisi, badan, pita) in [(-1.0f32, 0xee9440, 0xffc58a), (1.0, 0x4f9e57, 0x8fd08a)] { let z = 1.0 + 0.3 * sisi; /* di belakang lubangnya, seperti kaki kuda-kuda lukis */ let bawah = Vec3::new(pusat.x + 2.95 * sisi, bumi + 0.1, pusat.z + z); let atas = Vec3::new(pusat.x - 0.75 * sisi, pusat.y + 3.05, pusat.z + z); let d = |q: f32| bawah.lerp(atas, q); let ti = 0.03;
        b.kapsul(d(0.0), d(0.05), 0.31, c(0xe58a9a), ti); b.kapsul(d(0.075), d(0.115), 0.325, c(0xd9dee6), ti); b.kapsul(d(0.15), d(0.8), 0.29, c(badan), ti); b.kapsul(d(0.17) - Vec3::Z * 0.17, d(0.78) - Vec3::Z * 0.17, 0.15, c(pita), 0.0);
        for (n, r) in [0.27, 0.235, 0.2, 0.165, 0.13].iter().enumerate() { b.kapsul(d(0.825 + n as f32 * 0.026), d(0.84 + n as f32 * 0.026), *r, c(0xf2d3a0), if n == 0 { ti } else { 0.012 }); } b.kapsul(d(0.95), d(0.985), 0.075, c(0x2b2540), 0.0); }
    // tetes tinta melayang keluar pelan
    for i in 0..14 { let u = (waktu * (0.13 + (i % 4) as f32 * 0.03) + i as f32 * 0.173).fract(); let a = i as f32 * 2.4 + waktu * 0.25; let r = JARI * (0.45 + 0.75 * u); let p = pusat + Vec3::new(a.cos() * r, a.sin() * r, -0.2 - u * 1.5 * (1.0 - dekat * 0.8)); b.bola(Mat4::from_translation(p), Vec3::ZERO, Vec3::splat(0.075 * (u * 3.1416).sin()), c(if i % 3 == 0 { 0xfff1cf } else { 0x35c9c0 }), 0.012); }
    for (i, t) in tunggu.iter().take(8).enumerate() { let s = if i % 2 == 0 { -1.0 } else { 1.0 }; let p = Vec3::new(pusat.x + s * (2.7 + (i / 2) as f32 * 0.95), bumi, pusat.z - 2.1 - (i / 2) as f32 * 0.35); let d = pusat - Vec3::Z * 6.0 - p; orang(b, p, d.x.atan2(d.z), t.warna, t.hias, &Pose { angguk: (waktu * 1.3 + i as f32).sin() * 0.07, ..Default::default() }, [0.95, 0.9, 0.86], waktu + i as f32); }
}

// ---------- perjalanannya ----------
#[derive(Clone, Copy, PartialEq, Debug)] pub enum Tahap { Masuk, Lorong, Keluar, Sampai, Gagal }
/// `T` adalah dunia yang sedang dimuat.
pub struct Jalan<T> { pub tahap: Tahap, pub t: f32, masuk: f32, terima: Receiver<Option<T>>, pub isi: Option<T>, /** semua bagian di sekitar pemain sudah tersusun */ pub rapi: bool, siap_sejak: f32, pub fase: f32, laju: f32 }
impl<T: Send + 'static> Jalan<T> {
    /// `gerbang`: berangkat dari depan gerbang. Kalau tidak, langsung ke lorong dengan peralihan singkat.
    pub fn mulai(gerbang: bool, muat: impl FnOnce() -> Option<T> + Send + 'static) -> Self { let (a, b) = std::sync::mpsc::channel(); std::thread::spawn(move || { let _ = a.send(muat()); }); Jalan { tahap: Tahap::Masuk, t: 0.0, masuk: if gerbang { MASUK } else { 0.4 }, terima: b, isi: None, rapi: false, siap_sejak: 0.0, fase: 0.0, laju: 0.6 } }
    pub fn langkah(&mut self, dt: f32) {
        self.t += dt; let mau = match self.tahap { Tahap::Masuk => 0.6 + 2.2 * halus(self.t / self.masuk), Tahap::Lorong => 3.4, _ => 1.4 }; self.laju += (mau - self.laju) * (1.0 - (-5.0 * dt).exp()); self.fase += self.laju * dt;
        match self.tahap {
            Tahap::Masuk if self.t >= self.masuk => self.ganti(Tahap::Lorong),
            Tahap::Lorong => { if self.isi.is_none() { match self.terima.try_recv() { Ok(Some(w)) => { self.isi = Some(w); self.siap_sejak = self.t; } Ok(None) | Err(TryRecvError::Disconnected) => self.ganti(Tahap::Gagal), Err(TryRecvError::Empty) => {} } } else if self.t >= LORONG && (self.rapi || self.t - self.siap_sejak > 6.0) { self.ganti(Tahap::Keluar); } }
            Tahap::Keluar if self.t >= KELUAR => self.ganti(Tahap::Sampai), _ => {} }
    }
    fn ganti(&mut self, t: Tahap) { self.tahap = t; self.t = 0.0; }
    /// Seberapa jauh kamera sudah masuk, 0 sampai 1.
    pub fn maju(&self) -> f32 { if self.tahap == Tahap::Masuk { self.t / self.masuk } else { 1.0 } }
    /// Tebalnya lorong di layar, dan besarnya lubang di tengahnya yang memperlihatkan dunia baru.
    pub fn tutup(&self) -> (f32, f32) { match self.tahap { Tahap::Masuk => (halus((self.maju() - 0.62) / 0.36), 0.0), Tahap::Lorong => (1.0, 0.0), Tahap::Keluar => { let q = halus(self.t / KELUAR); (1.0, q * q * 2.7) } _ => (0.0, 0.0) } }
    /// Sudut pandang yang masih melebar sesaat setelah keluar.
    pub fn lebar(&self) -> f32 { if self.tahap == Tahap::Keluar { 30.0 * (1.0 - halus(self.t / KELUAR)) } else { 0.0 } }
}

// ---------- lorong tinta, dihitung kartu grafis untuk seluruh layar ----------
pub struct Lorong { prog: glow::Program, vao: glow::VertexArray }
const VL: &str = "void main(){ vec2 p=vec2((gl_VertexID<<1)&2, gl_VertexID&2); gl_Position=vec4(p*2.0-1.0,0.0,1.0); }";
const FL: &str = "uniform vec2 ukuran; uniform float fase; uniform float alfa; uniform float lubang; out vec4 o;
float acak(vec3 p){ p=fract(p*vec3(0.1031,0.1030,0.0973)); p+=dot(p,p.yxz+33.33); return fract((p.x+p.y)*p.z); }
float awan(vec3 p){ vec3 i=floor(p), f=fract(p); f=f*f*(3.0-2.0*f); return mix(mix(mix(acak(i),acak(i+vec3(1,0,0)),f.x),mix(acak(i+vec3(0,1,0)),acak(i+vec3(1,1,0)),f.x),f.y),mix(mix(acak(i+vec3(0,0,1)),acak(i+vec3(1,0,1)),f.x),mix(acak(i+vec3(0,1,1)),acak(i+vec3(1,1,1)),f.x),f.y),f.z); }
void main(){
  vec2 p=(gl_FragCoord.xy*2.0-ukuran)/ukuran.y; float r=length(p); float a=atan(p.y,p.x);
  float z=0.62/(r+0.09); float s=a+z*0.32; vec3 n=vec3(cos(s)*1.9+7.0,sin(s)*1.9+7.0,z*1.15+fase);
  float f=awan(n)*0.66+awan(n*vec3(2.3,2.3,1.7)+11.0)*0.34;
  vec3 c=mix(vec3(0.06,0.16,0.25),vec3(0.21,0.79,0.75),smoothstep(0.3,0.68,f));
  c=mix(c,vec3(0.93,0.58,0.25),smoothstep(0.7,0.74,f)*0.85);
  float g=abs(fract(f*5.0)-0.5); c=mix(c,vec3(0.13,0.11,0.17),(1.0-smoothstep(0.03,0.09,g))*0.7*smoothstep(0.12,0.5,r));
  c=mix(c,vec3(1.0,0.96,0.85),exp(-r*r*7.0)*0.92); c*=1.0-0.28*smoothstep(0.7,1.9,r);
  float t=alfa; if(lubang>0.0){ float d=lubang*(1.0+0.05*sin(a*5.0+fase)+0.03*sin(a*9.0-fase*1.3))-r; t*=1.0-smoothstep(-0.012,0.012,d); c=mix(vec3(0.13,0.11,0.17),c,smoothstep(0.03,0.06,-d)); }
  o=vec4(c,t); }";
impl Lorong {
    pub fn baru(gl: &glow::Context) -> Result<Self, String> { unsafe { let v = format!("#version 330 core\n{VL}"); let f = format!("#version 330 core\n{FL}"); Ok(Lorong { prog: rangkai(gl, &v, &f)?, vao: gl.create_vertex_array()? }) } }
    pub fn gambar(&self, k: &Kuas, fase: f32, (alfa, lubang): (f32, f32)) { if alfa <= 0.0 { return; } unsafe { let g = &k.gl; g.disable(glow::DEPTH_TEST); g.disable(glow::CULL_FACE); g.enable(glow::BLEND); g.blend_func_separate(glow::SRC_ALPHA, glow::ONE_MINUS_SRC_ALPHA, glow::ONE, glow::ONE_MINUS_SRC_ALPHA); g.use_program(Some(self.prog)); let l = |n: &str| g.get_uniform_location(self.prog, n); g.uniform_2_f32(l("ukuran").as_ref(), k.l, k.t); g.uniform_1_f32(l("fase").as_ref(), fase); g.uniform_1_f32(l("alfa").as_ref(), alfa); g.uniform_1_f32(l("lubang").as_ref(), lubang); g.bind_vertex_array(Some(self.vao)); g.draw_arrays(glow::TRIANGLES, 0, 3); g.bind_vertex_array(None); } }
}

/// Menggambar satu saat perjalanan. `latar` pemandangan asalnya; pusat kosong berarti berangkat dari menu.
pub fn adegan(k: &mut Kuas, s: &mut Tiga, lorong: &Lorong, j: &mut Jalan<Permainan>, latar: &mut Permainan, pusat: Option<Vec3>, asal: Kamera, tunggu: &[Kenal]) {
    match j.tahap {
        Tahap::Masuk => { let cam = match pusat { Some(p) => { let q = j.maju(); lukis(&mut s.b, p, latar.waktu, halus(q * 2.0), tunggu); kamera(p, latar.waktu, q) } None => asal }; lukis::dunia(k, s, latar, &cam, false, 4); }
        // dunia barunya disusun sedikit demi sedikit di balik lorong, supaya gerakannya tidak tersendat
        Tahap::Lorong => if let Some(g) = &mut j.isi { if !j.rapi { s.siapkan(&k.gl, &mut g.w); let mata = g.p.mata(); if s.susun(&k.gl, &mut g.w, mata, 11) == 0 { let cam = Kamera::dari(g); lukis::dunia(k, s, g, &cam, true, 3); j.rapi = true; } } },
        Tahap::Keluar | Tahap::Sampai => { let lebar = j.lebar(); if let Some(g) = &mut j.isi { let mut cam = Kamera::dari(g); cam.fov += lebar; cam.p -= arah(cam.yaw) * lebar * 0.004; lukis::dunia(k, s, g, &cam, true, 3); } }
        Tahap::Gagal => {}
    }
    k.kirim(); lorong.gambar(k, j.fase, j.tutup());
}

/// Lama tiap gambar sepanjang perjalanan, dalam milidetik, untuk memastikan tidak ada yang tersendat.
pub fn ukur(k: &mut Kuas, s: &mut Tiga, (l, t): (i32, i32)) -> String {
    let lorong = Lorong::baru(&k.gl).unwrap(); let mut g = crate::pamer(); let p = bangun(&mut g); let tuntas = |k: &Kuas| unsafe { k.gl.finish() }; for _ in 0..3 { k.mulai(l, t); lukis::dunia(k, s, &mut g, &kamera(p, 0.0, 0.0), false, 9999); k.kirim(); } let mut j = Jalan::mulai(true, || Some(Permainan::baru(77, Mode::Santai))); let mut o = vec![]; let mut catat: Vec<(Tahap, f32)> = vec![]; let mut lalu = 1.0 / 60.0;
    while j.tahap != Tahap::Sampai && catat.len() < 3000 { let jam = std::time::Instant::now(); let dulu = j.tahap; j.langkah(lalu); k.mulai(l, t); let asal = crate::keliling(&g); adegan(k, s, &lorong, &mut j, &mut g, Some(p), asal, &[]); tuntas(k); let ms = jam.elapsed().as_secs_f32() * 1e3; catat.push((dulu, ms)); lalu = (ms / 1e3).clamp(1.0 / 60.0, 0.05); if ms < 16.6 { std::thread::sleep(std::time::Duration::from_secs_f32((16.6 - ms) / 1e3)); } }
    for t in [Tahap::Masuk, Tahap::Lorong, Tahap::Keluar] { let mut v: Vec<f32> = catat.iter().filter(|q| q.0 == t).map(|q| q.1).collect(); v.sort_by(f32::total_cmp); if !v.is_empty() { o.push(format!("{t:?}: {} gambar, tengah {:.1} ms, 95% {:.1}, terburuk {:.1}", v.len(), v[v.len() / 2], v[v.len() * 95 / 100], v[v.len() - 1])); } } o.join("\n")
}

#[cfg(test)] mod tes { use super::*;
    fn sampai(j: &mut Jalan<u8>, t: Tahap, detik: f32) -> f32 { let mut a = 0.0; while j.tahap != t && a < detik { j.langkah(1.0 / 60.0); a += 1.0 / 60.0; std::thread::sleep(std::time::Duration::from_micros(200)); } a }
    #[test] fn lorong_menunggu_dunianya() { let (a, b) = std::sync::mpsc::channel::<()>(); let mut j = Jalan::mulai(true, move || { let _ = b.recv(); Some(7u8) }); assert!(sampai(&mut j, Tahap::Lorong, 5.0) < 1.4); for _ in 0..600 { j.langkah(1.0 / 60.0); assert!(j.tahap == Tahap::Lorong && j.tutup() == (1.0, 0.0)); } a.send(()).unwrap(); std::thread::sleep(std::time::Duration::from_millis(60)); j.langkah(0.01); assert!(j.isi == Some(7)); for _ in 0..60 { j.langkah(1.0 / 60.0); } assert!(j.tahap == Tahap::Lorong, "belum rapi, belum keluar"); j.rapi = true; j.langkah(0.01); assert!(j.tahap == Tahap::Keluar); assert!(sampai(&mut j, Tahap::Sampai, 5.0) < 1.2); }
    #[test] fn dunia_rusak_kembali_ke_menu() { let mut j: Jalan<u8> = Jalan::mulai(false, || None); sampai(&mut j, Tahap::Gagal, 5.0); assert!(j.tahap == Tahap::Gagal); let mut j: Jalan<u8> = Jalan::mulai(false, || panic!("sengaja")); sampai(&mut j, Tahap::Gagal, 5.0); assert!(j.tahap == Tahap::Gagal); }
    /// Tidak ada lompatan: kamera, tutup layar, dan lubangnya berubah sedikit demi sedikit.
    #[test] fn gerakannya_halus() { let p = Vec3::new(10.0, 40.0, 10.0); let diam = kamera(p, 3.0, 0.0); let mut lalu = kamera(p, 3.0, 0.0); let mut v_lalu = 0.0f32; assert!(diam.p.distance(p) > 7.0); for i in 1..=75 { let k = kamera(p, 3.0 + i as f32 / 60.0, i as f32 / 75.0); let v = k.p.distance(lalu.p); assert!(v < 0.45 && (v - v_lalu).abs() < 0.03 && (k.yaw - lalu.yaw).abs() < 0.03 && (k.pitch - lalu.pitch).abs() < 0.03 && (k.fov - lalu.fov).abs() < 2.0, "{i}: {v}"); v_lalu = v; lalu = k; } assert!(lalu.p.distance(p) < 0.1);
        let mut j = Jalan::mulai(true, || Some(1u8)); let (mut a, mut b) = j.tutup(); assert!((a, b) == (0.0, 0.0)); while j.tahap != Tahap::Sampai { j.rapi = true; let t = j.tahap; j.langkah(1.0 / 60.0); std::thread::sleep(std::time::Duration::from_micros(200)); if j.tahap == Tahap::Sampai { break; } let (c, d) = j.tutup(); assert!((c - a).abs() < 0.08 && (d - b).abs() < 0.14 && c >= a && d >= b, "{t:?} {a} {b} {c} {d}"); (a, b) = (c, d); } assert!(b > 2.3, "lubangnya harus lebih besar dari layar: {b}"); }
    #[test] fn tempat_gerbang_lapang() { for benih in [2026, 5, 9] { let mut g = Permainan::baru(benih, Mode::Santai); let p = bangun(&mut g); for z in -8..=0 { for y in -1..=1 { assert!(!g.w.padat(p.x as i32, p.y as i32 + y, p.z as i32 + z), "{benih}: terhalang di {z}"); } } assert!(g.w.padat(p.x as i32, (p.y - TINGGI) as i32 - 1, p.z as i32 - 3)); } }
}
