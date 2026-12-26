**Bahasa Indonesia** · [English](README.en.md)

# Coretan Hidup

Lima orang garis yang hidup di layar Windows-mu. Mereka berjalan di atas taskbar dan jendela, membangun rumah balok, mengobrol, makan, mandi, tidur, dan menyusup ke desktop sebelah lewat pintu.

![Oren dipenjara, lalu menerbangkan penjaranya dengan balon](docs/kabur.gif)

Penjarakan salah satunya. Dia akan mencari cara kabur sendiri, lalu meninggalkan surat.

[![Saga berlari di antara rumah, memanjat jendela, lalu masuk rumah pohon](docs/desktop-3d.gif)](docs/trailer.mp4)

**Baru: desktop 3D.** Pilih satu tokoh, lalu jalan-jalan di desktopmu sendiri. [Tonton trailernya](docs/trailer.mp4). Fitur ini sudah ada di kode, tetapi belum ada di unduhan 1.5.0.

![Lima rumah balok, lima tokoh garis, dan pintu ke Desktop 2](docs/desktop.png)

## Memasang

1. Unduh `CoretanHidup-Setup.exe` dari halaman [Releases](../../releases/latest).
2. Buka berkasnya, pilih **Bahasa Indonesia** atau **English**, lalu tekan **Pasang**.
3. Klik ikon **Coretan Hidup** di desktop. Klik sekali lagi untuk menutupnya.

Butuh Windows 10 atau 11 64-bit. Tidak perlu izin administrator.

Windows mungkin menampilkan "Windows protected your PC", karena program ini belum punya tanda tangan digital berbayar. Pastikan kamu mengunduhnya dari halaman ini. Kalau ragu, cocokkan SHA-256 berkasnya dengan yang tertulis di halaman rilis, atau jangan dipasang.

Untuk mencopot: **Setelan > Aplikasi > Coretan Hidup > Copot**. Tokoh dan gambar buatanmu tetap disimpan, kecuali kamu memilih menghapusnya.

![Jendela pemasang dalam bahasa Indonesia](docs/pasang-id.png)

## Tokohnya

| Tokoh | Warna | Sifat |
|---|---|---|
| Oren | oren | penolong, membawa pensil |
| Saga | merah | jenaka |
| Daun | hijau | suka melompat |
| Nila | ungu | penyayang |
| Kunyit | kuning | jago bola |

Kamu juga bisa membuat tokoh sendiri, paling banyak 40 sekaligus.

## Yang bisa dilakukan

- **Seret dan lempar** tokohnya, atau klik kanan untuk melihat semua pilihan.
- **Penjarakan mereka.** Klik kanan tokoh, lalu **Penjarakan / lepaskan**. Ada lima cara kabur: menggambar pintu, menggergaji, menggali, dibantu teman, dan menerbangkan penjaranya dengan balon. Tidak selalu berhasil pada percobaan pertama.
- **Simpan videonya.** Setelah ada yang kabur, klik kanan tokoh, lalu **Simpan video kaburnya**. Ada juga **Rekam video 15 detik**. Hasilnya MP4 tegak tanpa suara di folder Video, siap dibagikan.
- **Main di desktop 3D** (belum ada di 1.5.0). Klik kanan tokoh, lalu **Mainkan di desktop 3D**. Jendela yang sedang terbuka menjadi bangunan yang bisa dipanjat, rumahnya bisa dimasuki, dan tokoh lain ikut hidup di sana. Tekan `G` untuk ganti tokoh.
- **Klik rumahnya** untuk masuk ke ruangan 3D. Yang tampak di dalam hanya tokoh yang sungguh sedang ada di sana.
- **Ganti wallpaper.** Wallpaper gelap membuat mereka tidur, wallpaper terang membangunkan mereka.
- **Klik pintu di tepi layar** untuk mengirim satu tokoh ke desktop virtual berikutnya. Tambah desktop dengan `Ctrl + Windows + D`.
- **Main Dunia Balok**, game balok 3D rancangan sendiri. Buka folder **Dunia Balok** di desktop, klik Gerbang Pensilnya sekali, lalu ajak tokohmu ikut menggali, membangun, merakit mesin tinta, dan bertahan malam. Di kode terbaru kamu juga bisa bermain sebagai salah satu tokohnya.
- **Buka Kertas Coretan**, aplikasi gambar tempat mereka bisa menginjak garis yang kamu buat dan membaca tulisanmu.

![Dua ruangan di dalam rumah 3D](docs/rumah-3d.png)

![Mesin tinta menyalakan lampion di Dunia Balok](docs/dunia-balok.png)

## Keamanan dan privasi

- Program yang terpasang **tidak memakai internet**.
- Program **tidak menyala sendiri** saat komputer dihidupkan.
- Yang dibaca hanya letak jendela, ikon folder, dan kursor, terang wallpaper, serta daftar desktop virtual. Nama dan isi berkas tidak dibaca, dan layarmu tidak dipotret. Videonya juga bukan rekaman layar: hanya tokoh dan bendanya yang digambar ulang di atas latar polos, dan jendelamu tampil sebagai kotak kosong. Di desktop 3D juga begitu: hanya letak dan ukuran jendela yang dipakai, sedangkan tulisan di permukaannya karangan.
- Jendela, folder, dan desktopmu tidak dibuka, digeser, atau diubah.
- Yang disimpan hanya tokoh, rumah, gambar, dan dunia balokmu, di folder program ini. Video yang kamu minta disimpan di folder Video.

Kode sumbernya juga memuat bagian yang hanya dipakai di laptop pembuatnya: sambungan AI ke Claude Code, pilihan untuk melihat foto layar, dan kejahilan yang menggeser ikon folder atau jendela lalu mengembalikannya. Di komputer lain semua bagian itu mati, dan tokoh orennya bernama Oren.

## Yang perlu diketahui

- Tokoh, menu, rumah 3D, pemasang, dan panduannya tersedia dalam bahasa Indonesia dan Inggris. Untuk mengganti, klik kanan tokoh, lalu pilih **Bahasa / Language**.
- Beban prosesor sekitar 10–17% di laptop pembuatnya. Kalau terasa berat, hapus beberapa tokoh.
- Kalau kamu memakai lebih dari satu monitor, mereka hanya ada di monitor utama.

## Membangun sendiri

Butuh Windows, Git Bash, dan [Rust](https://www.rust-lang.org) dengan toolchain GNU. Penyusun C# sudah ada di Windows.

```sh
sh rilis.sh        # membuat rilis/CoretanHidup-Setup.exe
sh buat.sh hasil   # membangun program dan alat ujinya ke folder hasil (folder itu harus sudah ada)
hasil/uji-layar.exe --uji hasil gambar   # juga: dunia, badan, oren, inggris, penjara, rekam, halaman, sambungan3d, pintu1, pintu2, pintu3
```

| Bagian | Isi |
|---|---|
| `*.cs` | tokoh, gerakan, rumah, pintu, dan Kertas Coretan (C#, WPF) |
| `rumah3d/` | ruangan dan desktop 3D (Rust, OpenGL) |
| `balok3d/` | game Dunia Balok (Rust, OpenGL) |
| `pintu/` | pembuat gambar pintu 3D (Rust) |
| `pasang/` | pemasang dan pencopot dua bahasa |
| `panduan/` | panduan yang ikut terpasang |

## Hak cipta

Tokoh, rumah, ruangan, dan pintunya rancangan sendiri. Proyek ini tidak terkait dengan pembuat animasi atau game mana pun. Belum ada lisensi sumber terbuka, jadi mintalah izin sebelum memakai kode atau gambarnya. Pustaka pihak ketiga tercantum di [LISENSI-PIHAK-KETIGA.txt](panduan/LISENSI-PIHAK-KETIGA.txt).
