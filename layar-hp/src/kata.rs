//! Semua ucapan tokoh, dalam bahasa Indonesia dan Inggris.
use std::sync::atomic::{AtomicBool, Ordering::Relaxed};
pub static INGGRIS: AtomicBool = AtomicBool::new(false);
pub type Kata = (&'static str, &'static str);
pub fn t(k: Kata) -> &'static str { if INGGRIS.load(Relaxed) { k.1 } else { k.0 } }
/// Obrolan: yang satu berkata, temannya menjawab.
pub const OBROL: &[(Kata, Kata)] = &[
    (("Awannya mirip ikan, ya.", "That cloud looks like a fish."), ("Menurutku mirip roti.", "I think it's a loaf of bread.")),
    (("Rumahmu rapi sekali.", "Your house is so tidy."), ("Baru kusapu tadi.", "I just swept it.")),
    (("Kamu sudah makan?", "Have you eaten?"), ("Sudah, sayur bening.", "Yes, vegetable soup.")),
    (("Nanti main bola, yuk.", "Let's play ball later."), ("Boleh. Kamu yang tendang.", "Sure. You kick first.")),
    (("Aku lagi belajar menggambar.", "I'm learning to draw."), ("Coba lihat gambarmu.", "Show me your drawing.")),
    (("Semalam aku mimpi terbang.", "I dreamed I could fly."), ("Terbangnya sampai mana?", "How far did you go?")),
    (("Ikon di atas itu banyak, ya.", "So many icons up there."), ("Iya, seperti jemuran.", "Yes, like laundry on a line.")),
    (("Kakiku pegal habis jalan.", "My legs are tired from walking."), ("Duduk dulu saja.", "Sit down for a while.")),
    (("Hari ini enaknya ngapain?", "What should we do today?"), ("Pelan-pelan saja dulu.", "Let's take it slow.")),
    (("Aku tanam bibit kemarin.", "I planted a seed yesterday."), ("Jangan lupa disiram.", "Don't forget to water it.")),
];
pub const PULANG: [Kata; 5] = [("Lapar. Makan dulu, ah.", "Hungry. Time to eat."), ("Haus. Minum sebentar.", "Thirsty. Quick drink."), ("Capek. Rebahan dulu.", "Tired. A little rest."), ("Gerah. Mau mandi.", "Sweaty. Bath time."), ("Mau santai di rumah.", "Going home to relax.")];
pub const KERJA: [Kata; 6] = [("Lagi makan. Mau?", "I'm eating. Want some?"), ("Lagi minum, sebentar.", "Having a drink, one sec."), ("Sst, lagi tidur sebentar.", "Shh, short nap."), ("Aku lagi mandi!", "I'm in the bath!"), ("Lagi baca buku.", "I'm reading a book."), ("Sst, sedang tidur.", "Shh, sleeping.")];
pub const KOSONG: Kata = ("Tidak ada orang di rumah.", "Nobody is home.");
pub const BELUM: Kata = ("Rumahnya belum jadi.", "This house isn't finished yet.");
pub const TIDUR: &[Kata] = &[("Sudah malam. Tidur dulu, ya.", "It's late. Good night."), ("Ngantuk. Sampai besok.", "Sleepy. See you tomorrow."), ("Kamu juga jangan begadang.", "Don't stay up too late.")];
pub const BANGUN: &[Kata] = &[("Pagi!", "Morning!"), ("Hoaam. Sudah terang.", "Yawn. It's bright already."), ("Selamat pagi, semua.", "Good morning, everyone.")];
pub const JADI: Kata = ("Rumahku jadi!", "My house is done!");
pub const RASA: [Kata; 5] = [("Perutku bunyi.", "My tummy is rumbling."), ("Aku agak haus.", "I'm a bit thirsty."), ("Aku agak capek.", "I'm a bit tired."), ("Badanku lengket.", "I feel sticky."), ("Aku agak bosan.", "I'm a little bored.")];
pub const SAPA: &[Kata] = &[("Halo!", "Hello!"), ("Hai, kamu datang lagi.", "Hi, you're back."), ("Geli, tahu.", "That tickles."), ("Aku baik-baik saja.", "I'm doing fine."), ("Mau lihat rumahku?", "Want to see my house?"), ("Aku dengar kok.", "I can hear you.")];
pub const DATANG: &[Kata] = &[("Ada apa di sini?", "What's over here?"), ("Kamu panggil aku?", "Did you call me?"), ("Aku ke sana.", "Coming over.")];
pub const LANGIT: &[Kata] = &[("Langitnya bagus.", "The sky looks nice."), ("Anginnya enak.", "Nice breeze.")];
pub const GAMBAR: &[Kata] = &[("Garisnya miring sedikit.", "This line is a bit crooked."), ("Hampir jadi.", "Almost done.")];
