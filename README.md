<p align="center">
  <img src="docs/cover.png" alt="FileRing. Compress a video without uploading it anywhere" width="100%">
</p>

<p align="center">
  <a href="../../releases/latest"><b>Download</b></a> &nbsp;·&nbsp;
  <a href="#what-it-does">What it does</a> &nbsp;·&nbsp;
  <a href="#how-to-use-it">How to use it</a> &nbsp;·&nbsp;
  <a href="#installation">Installation</a> &nbsp;·&nbsp;
  <a href="#building">Building</a> &nbsp;·&nbsp;
  <a href="README.ru.md">Русский</a>
</p>

<br>

FileRing compresses files and converts them to other formats on Windows. Start dragging a file and hold
<kbd>Shift</kbd>: a ring of actions opens around the cursor. Drop the file on the one you need.

<p align="center">
  <img src="docs/demo.webp" alt="A video is dragged with the mouse, Shift is held, and the file is dropped on Small: 68.4 MB become 17.5 MB" width="100%">
</p>

The video in this example was 68.4 MB, and the compressed copy is 17.5 MB. The key shows an estimated
size before you let go of the file. The copy lands in the same folder, and the original never changes.
Everything happens on your computer, your files are not sent anywhere.

## What it does

| | Files | Actions |
|:---:|---|---|
| <img src="docs/icons/video.svg" width="40" alt=""> | Video | Compress, fit under a size limit, scale down to 1080p or 720p<br>MP4, MKV, MOV, WebM, GIF<br>Extract the sound to MP3 or remove it |
| <img src="docs/icons/picture.svg" width="40" alt=""> | Pictures | Compress, scale down, combine into one PDF<br>JPEG, PNG, WebP |
| <img src="docs/icons/sound.svg" width="40" alt=""> | Sound | Compress<br>MP3, M4A, WAV |
| <img src="docs/icons/pdf.svg" width="40" alt=""> | PDF | Compress, merge several into one<br>Split into pictures, extract the text<br>Extract, remove or rotate pages |
| <img src="docs/icons/office.svg" width="40" alt=""> | Word, Excel, PowerPoint | PDF, if Microsoft Office is installed |
| <img src="docs/icons/text.svg" width="40" alt=""> | Books and text<br>EPUB, FB2, TXT, MD, HTML | PDF, EPUB, TXT |

### How much to compress

| Level | What you get |
|---|---|
| Balanced | The difference is hard to see |
| Small | A screen recording gets about four times lighter. This is what you get by dropping a file on "Compress" |
| Smallest | The lightest file, but also the lowest quality |
| Limit | A file of at most 10, 20 or 50 MB, for a messenger for example. You can change the numbers in the settings |

In a PDF only the pictures are compressed. A scan gets much lighter, while a document with nothing but
text stays almost the same.

## How to use it

<p align="center">
  <img src="docs/windows.png" alt="Three views of the window: a file above the keys, the list of finished files, and selected files with keys below them" width="100%">
</p>

Instead of <kbd>Shift</kbd> you can pick <kbd>Ctrl</kbd>, <kbd>Alt</kbd> or the mouse wheel. The installer
asks about it, and you can change it later in the settings. The wheel is meant for Explorer and the
desktop, in other apps it may not work.

Changed your mind? Drop the file in the middle of the ring or press <kbd>Esc</kbd>. You can drag several
files at once.

The app window has the same keys, and you can drop a file right on them. Finished files stay in the list.
Select two pictures there, and keys for them appear below the list, including "One PDF".

Paste a screenshot into the window with <kbd>Ctrl</kbd>+<kbd>V</kbd>, and the result goes to your Pictures
folder. A button in the list copies a finished file, so you can paste it straight into a chat.

The right-click menu has a FileRing item too. On Windows 11 it is under "Show more options".

After you close the window, the app keeps running in the tray. To quit, right-click its icon and choose
"Exit".

<details>
<summary><b>What you can set up</b></summary>
<br>

- what opens the ring: a key or the mouse wheel
- what compresses video: the processor or the video card
- the numbers for the limit
- language: English or Russian
- starting with Windows
- the item in the right-click menu

</details>

## Installation

You need 64-bit Windows 10 or 11. Administrator rights are not required.

1. Download `FileRing-setup.exe` from the [releases](../../releases/latest) page.
2. Run it, choose a folder and click "Install".

Windows may warn you about an unknown publisher, because the app has no paid signature. Click "More info",
then "Run anyway".

Install a new version over the old one, your settings will stay. To remove the app, go to Settings → Apps.

<details>
<summary><b>Without installing, from the archive</b></summary>
<br>

Unpack `FileRing-portable.zip` into a folder where files can be saved, and run `FileRing.exe`. The settings
are kept next to it, in the `data` folder.

To remove it:

1. In the settings, turn off "Start with Windows" and "Show in the right-click menu".
2. Exit the app and delete the folder.

If Windows won't let you delete it, restart the computer: Explorer is still holding the menu.

</details>

## Building

You only need this to change the code. On the first run the script downloads the .NET SDK and ffmpeg into
the project folder, about 465 MB.

```powershell
.\build.ps1             # the app in dist\
.\build.ps1 portable    # the archive in release\
.\build.ps1 setup       # the archive and the installer in release\
.\build.ps1 test        # the tests
```

If Windows won't run the script, allow it for the current window:
`Set-ExecutionPolicy -Scope Process Bypass`.

[CLAUDE.md](CLAUDE.md) explains how the code is organized.

## Bugs and ideas

Open an [issue](../../issues). If something broke, add your Windows version, the file type and what you
pressed. The log, `data\log.txt` in the app folder, helps too, but check it for anything personal first.

## License

© 2026 Fl1yd. The code is open under [GPL-3.0](LICENSE): you can use the app, change it and share it.
If you share a changed version, publish its code under the same license.

ffmpeg, ImageMagick, PDFium, Markdig, .NET and the Unbounded font have their own licenses, see the
[licenses](licenses) folder.
