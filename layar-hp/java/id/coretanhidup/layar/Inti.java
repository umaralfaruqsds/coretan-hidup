package id.coretanhidup.layar;

/** Pintu ke dunia kecil yang ditulis dengan Rust. Tiap layar memegang nomor dunianya sendiri. */
final class Inti {
    static { System.loadLibrary("coretanlayar"); }
    private Inti() { }
    static native long buat(boolean inggris, float jam, float kepadatan);
    static native int siap(long h);
    static native void ukuran(long h, int lebar, int tinggi);
    static native int gambar(long h, float jam);
    static native void sentuh(long h, float x, float y);
    static native void geser(long h, float letak);
    static native void terlihat(long h, boolean ada);
    static native void hapus(long h);
}
