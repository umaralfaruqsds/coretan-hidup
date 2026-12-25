#!/bin/sh
# Membuat APK: sh bangun.sh <folder hasil> [abi...]. Butuh Android SDK 35, NDK 27, JDK 17, dan Rust dengan target Android.
# Kuncinya di luar repo: KUNCI_ANDROID (berkas) dan KUNCI_ANDROID_SANDI (berkas berisi kata sandinya).
cd "$(dirname "$0")" || exit 1; ke="$1"; shift; [ -n "$ke" ] || { echo "folder hasil belum disebut"; exit 1; }; abis="${*:-arm64-v8a armeabi-v7a x86_64}"
S="${ANDROID_HOME:-$LOCALAPPDATA/Android/Sdk}"; S="$(cygpath -m "$S")"; B="$S/build-tools/35.0.0"; N="$S/ndk/27.2.12479018/toolchains/llvm/prebuilt/windows-x86_64/bin"; J="$(cygpath -m "$(dirname "$(dirname "$(command -v javac)")")")"; versi="${VERSI:-$(sed -n 's/.*Versi = "\([0-9.]*\)".*/\1/p' ../../pemilik.cs | head -1)}"; IFS=. read -r a b c <<X
$versi
X
kode=$((a * 10000 + b * 100 + c)); T="$(cygpath -m "${CARGO_TARGET_DIR:-$LOCALAPPDATA/CoretanHidup-bangun}")"; W="$T/apk"; mkdir -p "$W" "$ke"; rm -rf "$W/lib" "$W/kelas" "$W/r"; mkdir -p "$W/kelas" "$W/r"
for abi in $abis; do case $abi in arm64-v8a) t=aarch64-linux-android; c=$t;; armeabi-v7a) t=armv7-linux-androideabi; c=armv7a-linux-androideabi;; x86_64) t=x86_64-linux-android; c=$t;; *) echo "abi tidak dikenal: $abi"; exit 1;; esac
    U=$(echo $t | tr a-z- A-Z_); env "CARGO_TARGET_${U}_LINKER=$N/${c}29-clang.cmd" CARGO_TARGET_DIR="$T" RUSTFLAGS="--remap-path-prefix=$(cygpath -w "$HOME")=~ -C link-arg=-Wl,-z,max-page-size=16384" "$HOME/.cargo/bin/cargo" build --release --quiet --target $t ${FITUR:+--features $FITUR} || exit 1; mkdir -p "$W/lib/$abi"; cp "$T/$t/release/libduniabalok.so" "$W/lib/$abi/" || exit 1; done
"$B/aapt2" compile --dir res -o "$W/res.zip" && "$B/aapt2" link -o "$W/mentah.apk" -I "$S/platforms/android-35/android.jar" --manifest AndroidManifest.xml --min-sdk-version 29 --target-sdk-version 34 --version-code $kode --version-name "$versi" --java "$W/r" "$W/res.zip" || exit 1
"$J/bin/javac" -nowarn -source 8 -target 8 -bootclasspath "$S/platforms/android-35/android.jar;$B/core-lambda-stubs.jar" -d "$W/kelas" "$W"/r/id/coretanhidup/duniabalok/R.java java/id/coretanhidup/duniabalok/*.java 2>&1 | grep -v "^warning\|^Note\|^[0-9]* warning"; [ -f "$W/kelas/id/coretanhidup/duniabalok/Utama.class" ] || exit 1
"$J/bin/java" -cp "$B/lib/d8.jar" com.android.tools.r8.D8 --release --min-api 29 --lib "$S/platforms/android-35/android.jar" --output "$W" "$W"/kelas/id/coretanhidup/duniabalok/*.class || exit 1
(cd "$W" && "$J/bin/jar" -uf0M mentah.apk classes.dex lib) || exit 1; rm -f "$W/rapi.apk"; "$B/zipalign" -P 16 4 "$W/mentah.apk" "$W/rapi.apk" || exit 1
"$J/bin/java" -jar "$B/lib/apksigner.jar" sign --ks "$KUNCI_ANDROID" --ks-pass "file:$KUNCI_ANDROID_SANDI" --v1-signing-enabled false --v2-signing-enabled true --v3-signing-enabled true --out "$ke/DuniaBalok-Android.apk" "$W/rapi.apk" && rm -f "$ke"/*.idsig && "$J/bin/java" -jar "$B/lib/apksigner.jar" verify --min-sdk-version 29 "$ke/DuniaBalok-Android.apk" && ls -la "$ke/DuniaBalok-Android.apk"
