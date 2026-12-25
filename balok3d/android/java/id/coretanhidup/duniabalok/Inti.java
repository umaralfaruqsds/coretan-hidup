package id.coretanhidup.duniabalok;

/** Pintu ke permainan yang ditulis dengan Rust. */
final class Inti {
    static { System.loadLibrary("duniabalok"); }
    private Inti() { }
    static native int siap(boolean inggris);
    static native void ukuran(int lebar, int tinggi);
    static native int gambar();
    static native void sentuh(int aksi, int id, float x, float y);
    static native void jeda();
    static native void lanjut();
}
