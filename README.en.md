[Bahasa Indonesia](README.md) · **English**

# Coretan Hidup ("Living Doodles")

Five stick figures that live on your Windows screen. They walk on the taskbar and on your windows, build block houses, chat, eat, bathe, sleep, and sneak to the next desktop through a door.

![Oren is jailed, then floats the jail away with balloons](docs/kabur-en.gif)

Put one of them in jail. They will find their own way out, then leave you a note.

[![Saga runs between the houses, climbs a window and enters the treehouse](docs/desktop-3d-en.gif)](docs/trailer-en.mp4)

**New: the 3D desktop.** Pick a character and walk around your own desktop. [Watch the trailer](docs/trailer-en.mp4). It is in the source code already, but not in the 1.5.0 download yet.

![Five block houses, five stick figures and a door to Desktop 2](docs/desktop-en.png)

## Install

1. Download `CoretanHidup-Setup.exe` from the [Releases](../../releases/latest) page.
2. Open it, choose **Bahasa Indonesia** or **English**, then press **Install**.
3. Click the **Coretan Hidup** icon on your desktop. Click it again to close the program.

Requires 64-bit Windows 10 or 11. No administrator rights needed.

Windows may show "Windows protected your PC" because the program does not have a paid code-signing certificate yet. Make sure you downloaded it from this page. If in doubt, compare the file's SHA-256 with the one on the release page, or don't install it.

To uninstall: **Settings > Apps > Coretan Hidup > Uninstall**. Characters, drawings and worlds you made are kept unless you choose to delete them.

![The installer window in English](docs/pasang-en.png)

## The characters

| Name | Colour | Personality |
|---|---|---|
| Oren | orange | the helper, carries a pencil |
| Saga | red | playful |
| Daun | green | loves to jump |
| Nila | purple | caring |
| Kunyit | yellow | good at football |

You can also make your own, up to 40 at once.

## Things to try

- **Drag and throw** a character, or right-click one to see every option.
- **Put them in jail.** Right-click a character, then **Jail / release**. There are five ways out: drawing a door, sawing, digging, getting help from a friend, and floating the jail away with balloons. The first try does not always work.
- **Save the video.** After an escape, right-click a character, then **Save the escape video**. There is also **Record a 15 second video**. You get a silent vertical MP4 in your Videos folder, ready to share.
- **Play on the 3D desktop** (not in 1.5.0 yet). Right-click a character, then **Play on the 3D desktop**. Your open windows become buildings you can climb, the houses can be entered, and the other characters live there too. Press `G` to switch character.
- **Click a house** to enter its 3D room. You only see characters who are really in there.
- **Change your wallpaper.** A dark one sends them to bed, a bright one wakes them up.
- **Click the door at the edge of the screen** to send one of them to the next virtual desktop. Add a desktop with `Ctrl + Windows + D`.
- **Play Block World** (Dunia Balok), an original 3D block game. Open the **Dunia Balok** folder on the desktop, click the Pencil Gate once, and bring your characters along to dig, build, wire up ink machines and survive the night. In the latest code you can also play as one of them.
- **Open Doodle Paper** (Kertas Coretan), a drawing app where they can stand on the lines you draw and read what you write.

![Two rooms inside the 3D houses](docs/rumah-3d-en.png)

![The Block World title screen](docs/dunia-balok-en.png)

## Safety and privacy

- The installed program **does not use the internet**.
- It **never starts by itself** when the computer starts.
- It only reads the position of windows, folder icons and the cursor, the brightness of your wallpaper, and the list of virtual desktops. It does not read file names or contents, and it does not take pictures of your screen. The videos are not screen recordings either: only the characters and their things are redrawn on a plain background, and your windows appear as empty boxes. The 3D desktop works the same way: only the position and size of your windows are used, and the writing on them is made up.
- It does not open, move or change your windows, folders or desktops.
- It only saves your characters, houses, drawings and block worlds, in its own folder. Videos you ask for go to your Videos folder.

The source code also contains parts that are only used on the author's laptop: an AI link to Claude Code, an option to look at a picture of the screen, and pranks that move folder icons or windows and then put them back. On any other computer all of that is off, and the orange character is called Oren.

## Good to know

- The characters, menus, 3D rooms, installer and guide come in English and Indonesian. To switch, right-click a character and choose **Bahasa / Language**.
- It uses about 10–17% of the processor on the author's laptop. If it feels heavy, delete a few characters.
- With more than one monitor, they stay on the main one.

## Build it yourself

You need Windows, Git Bash and [Rust](https://www.rust-lang.org) with the GNU toolchain. The C# compiler already ships with Windows.

```sh
sh rilis.sh        # makes rilis/CoretanHidup-Setup.exe
sh buat.sh hasil   # builds the program and its test tools into the folder hasil (the folder must exist)
hasil/uji-layar.exe --uji hasil gambar   # also: dunia, badan, oren, inggris, penjara, rekam, halaman, sambungan3d, pintu1, pintu2, pintu3
```

| Part | Contents |
|---|---|
| `*.cs` | characters, movement, houses, doors and the drawing app (C#, WPF) |
| `rumah3d/` | the 3D rooms and 3D desktop (Rust, OpenGL) |
| `balok3d/` | the Block World game (Rust, OpenGL) |
| `pintu/` | the renderer for the 3D door picture (Rust) |
| `pasang/` | the two-language installer and uninstaller |
| `panduan/` | the guides that get installed |

## Copyright

The characters, houses, rooms and door are original designs. This project is not affiliated with any animator or game. There is no open-source licence yet, so please ask before reusing the code or pictures. Third-party libraries are listed in [LISENSI-PIHAK-KETIGA.txt](panduan/LISENSI-PIHAK-KETIGA.txt).
