#!/bin/sh
# Membangun CoretanHidup.exe dan KertasCoretan.exe dengan penyusun C# bawaan Windows; tidak ada yang perlu dipasang.
# Pakai: sh buat.sh            membangun keduanya
#        sh buat.sh <folder>   membangun keduanya ke folder lain, plus versi ujinya
cd "$(dirname "$0")" || exit 1
N=/c/Windows/Microsoft.NET/Framework64/v4.0.30319; W="$(cygpath -m $N/WPF)"; ke="${1:-.}"
opsi="-nologo -nowarn:618,436 -optimize+ -platform:x64 -r:$W/PresentationFramework.dll -r:$W/PresentationCore.dll -r:$W/WindowsBase.dll -r:$W/UIAutomationTypes.dll -r:System.Xaml.dll -r:System.Web.Extensions.dll -r:System.Windows.Forms.dll -r:System.Drawing.dll -res:pintu/pintu.png,pintu.png -res:pasang/folder.ico,folder.ico -win32icon:pasang/ikon.ico"
semua="pemilik.cs bahasa.cs dunia.cs gerak.cs balok.cs folder.cs pulang.cs rasa.cs desktop.cs pintu.cs portal.cs halaman.cs senjata.cs otak.cs naluri.cs jahil.cs rusuh.cs tangan.cs penjara.cs rekam.cs mata.cs panel.cs layar.cs tinta.cs kertas.cs uji-kertas.cs uji-pintu.cs uji-oren.cs uji-bahasa.cs uji-balok.cs uji-halaman.cs uji-naluri.cs uji-penjara.cs uji-rekam.cs uji-jahil.cs uji-tangan.cs"
bangun() { "$N/csc.exe" $opsi "-target:$1" "-main:$2" "-out:$ke/$3" $semua & }
bangun winexe Program CoretanHidup.exe; bangun winexe KertasProgram KertasCoretan.exe
[ -n "$1" ] && { bangun exe Program uji-layar.exe; bangun exe KertasProgram uji-kertas.exe; }
# Rumah 3D dan Dunia Balok ditulis dengan Rust. Tanpa Rust, bagian ini dilewati dan EXE yang lama tetap dipakai.
C="$HOME/.cargo/bin/cargo.exe"; [ -x "$C" ] && { T="$(cygpath -m "$LOCALAPPDATA/CoretanHidup-bangun")"; for r in rumah3d:rumah3d:Rumah3D balok3d:dunia-balok:DuniaBalok; do d=${r%%:*}; e=${r##*:}; a=${r#*:}; a=${a%:*}; (cd $d && PATH="$HOME/.cargo/bin:$PATH" CARGO_TARGET_DIR="$T" RUSTFLAGS="--remap-path-prefix=$(cygpath -w "$HOME")=~" "$C" build --release --quiet) && cp "$T/release/$a.exe" "$ke/$e.exe"; done; } &
wait
