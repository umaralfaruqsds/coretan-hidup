#!/bin/sh
# Membuat pemasangnya: sh rilis.sh  ->  rilis/CoretanHidup-Setup.exe. Butuh Git Bash, Rust, dan penyusun C# bawaan Windows.
cd "$(dirname "$0")" || exit 1; mkdir -p rilis/isi; I=rilis/isi; rm -f $I/*.exe rilis/*.exe; sh buat.sh "$(cygpath -m "$PWD/$I")" || exit 1; rm -f $I/uji-*.exe
for f in CoretanHidup KertasCoretan Rumah3D DuniaBalok; do [ -f $I/$f.exe ] || { echo "$f.exe tidak jadi"; exit 1; }; done
N=/c/Windows/Microsoft.NET/Framework64/v4.0.30319; W="$(cygpath -m $N/WPF)"
opsi="-nologo -optimize+ -target:winexe -platform:x64 -main:Pasang -win32icon:pasang/ikon.ico -win32manifest:pasang/pasang.manifest -res:pasang/ikon.ico,ikon.ico -r:$W/PresentationFramework.dll -r:$W/PresentationCore.dll -r:$W/WindowsBase.dll -r:$W/UIAutomationTypes.dll -r:System.Xaml.dll -r:System.Drawing.dll"
"$N/csc.exe" $opsi -out:$I/Copot.exe 'pasang\Pasang.cs' || exit 1
isi=""; for f in CoretanHidup.exe KertasCoretan.exe Rumah3D.exe DuniaBalok.exe Copot.exe; do isi="$isi -res:$I/$f,$f"; done; for f in BACA-DULU.txt READ-ME-FIRST.txt LISENSI-PIHAK-KETIGA.txt; do isi="$isi -res:panduan/$f,$f"; done
"$N/csc.exe" $opsi $isi -out:rilis/CoretanHidup-Setup.exe 'pasang\Pasang.cs' && (cd rilis && sha256sum CoretanHidup-Setup.exe | tee CoretanHidup-Setup.exe.sha256)
