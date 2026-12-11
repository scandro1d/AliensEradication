# Aliens: Eradication — one-click launcher

A small Windows builder that turns the GZDoom total conversion **Aliens: Eradication**
into a single `AliensEradication.exe` that launches straight into the game. There's no
need to open GZDoom and pick the IWAD and pk3 yourself.

![Title screen](docs/screenshots/title-screen.jpg)

| Settings menu | Gameplay |
| --- | --- |
| ![Settings menu](docs/screenshots/settings-menu.jpg) | ![Gameplay](docs/screenshots/gameplay.jpg) |

## How it works

- **`Builder.exe`** has the GZDoom engine and the launcher built in. Point it at your
  `doom2.wad` and the mod files, click **Build**, and it writes `AliensEradication.exe`.
- **`AliensEradication.exe`** is one self-contained file holding the engine, your
  `doom2.wad`, the mod pk3 and the mapset wad. On first launch it unpacks them to
  `%LOCALAPPDATA%\AliensEradication`, then starts GZDoom straight into the game with no
  IWAD picker. Settings and saves are kept there, separate from any other GZDoom install.
- Quitting from the in-game menu closes the game straight away (the ENDOOM
  "press any key" screen is turned off).
- Sound works out of the box: OpenAL Soft and libsndfile are bundled, so the mod's
  WAV, OGG and FLAC sounds and music all play.

## Play it

1. Download the release zip from the [Releases](../../releases) page and unzip it.
   It contains `Builder.exe` plus the mod's `ALIENS_ERADICATION_TC_2_0.pk3` and
   `ERADICATION_MAPSET_2_0.wad`.
2. Put your own **doom2.wad** anywhere inside that folder (subfolders are fine).
   It is not included: Doom II is a commercial game.
3. Run **Builder.exe**. It finds doom2.wad, the pk3 and the mapset wad on its own.
4. Click **Build AliensEradication.exe**. It is saved next to `Builder.exe` by default;
   use **Browse...** to save it somewhere else.
5. Double-click `AliensEradication.exe` to play.

The mod files are also available from the author's
[ModDB page](https://www.moddb.com/members/payload4367/downloads).

## Repository layout

| Path | What it is |
| --- | --- |
| `Launcher/src/Builder.cs` | Builder.exe: picks the files, packs engine + game data onto the launcher |
| `Launcher/src/Stub.cs` | The launcher that becomes `AliensEradication.exe`: unpacks and starts GZDoom |
| `Launcher/build.ps1` | Builds `Launcher/dist/Builder.exe` |
| `Launcher/assets` | Icons (`builder.png`, `aliens.png` and their `.ico` versions) |
| `Launcher/engine-extra` | `openal32.dll` (OpenAL Soft) and `libsndfile-1.dll`, loaded by GZDoom for sound |
| `Readme_2_0.txt` | The mod author's original readme |
| `docs/screenshots` | Screenshots used in this README |

The mod's pk3 and wad files are not in the repository (the pk3 is over GitHub's 100 MB
file limit). They ship in the release zip.

## Building from source

Requirements: Windows, Visual Studio 2022 Build Tools (C++ workload, includes CMake),
and the .NET Framework 4 that ships with Windows (for `csc.exe`).

1. Get the GZDoom source into a folder named `gzdoom-master` next to `Launcher`:
   ```powershell
   git clone https://github.com/ZDoom/gzdoom.git gzdoom-master
   ```
2. Build GZDoom:
   ```powershell
   cmake -S gzdoom-master -B gzdoom-master/build -G "Visual Studio 17 2022" -A x64 -DFORCE_INTERNAL_ZMUSIC=ON -DFORCE_INTERNAL_BZIP2=ON
   ```
   ```powershell
   cmake --build gzdoom-master/build --config Release --parallel
   ```
3. Build the builder:
   ```powershell
   powershell -ExecutionPolicy Bypass -File Launcher/build.ps1
   ```
   The result is `Launcher/dist/Builder.exe`. To use a GZDoom build somewhere else,
   pass `-EngineDir <folder containing gzdoom.exe>`.

## Credits

**Aliens: Eradication Total Conversion and Eradication Mapset** by
**Paul "Payload" Dechene**: maps, design and all music, composed, recorded and
performed by him. It is built on a modified version of **Kontra Kommando**'s
*Aliens Trilogy / Ultimate Doom* mod series. Additional contributions by **Zikshadow**
(combat knife, sprite fixes, DECORATE work, playtesting), **elend** (halogen lamps and
radio antennae), **Realm667** (sprites and effects) and **Afterglow** (AvP2 textures).
See [`Readme_2_0.txt`](Readme_2_0.txt) and the in-game credits for the full list.
Get the mod and the author's other work on
[ModDB](https://www.moddb.com/members/payload4367/downloads).

**GZDoom** by **Christoph Oelckers (Graf Zahl)**, **Rachael Alexanderson** and the
GZDoom team and contributors, based on **ZDoom** by **Marisa Heit (Randi)**.
[zdoom.org](https://zdoom.org) · [github.com/ZDoom/gzdoom](https://github.com/ZDoom/gzdoom)

**DOOM** and **DOOM II** by **id Software**.

Sound libraries: [OpenAL Soft](https://openal-soft.org) and
[libsndfile](https://libsndfile.github.io/libsndfile/).

This project is not affiliated with or endorsed by any of the above.

## License

The launcher and builder source in this repository (`Launcher/src`, `Launcher/build.ps1`)
is released under the [MIT License](LICENSE).

Third-party components keep their own licenses:

- **Aliens: Eradication** (pk3, mapset wad, `Readme_2_0.txt`): © Paul Dechene,
  [CC BY-NC 4.0](https://creativecommons.org/licenses/by-nc/4.0/). Included unmodified
  in the release zip. Not for commercial use.
- **GZDoom** (engine embedded in `Builder.exe`): GPL v3. Source:
  [github.com/ZDoom/gzdoom](https://github.com/ZDoom/gzdoom).
- **OpenAL Soft** and **libsndfile** (`Launcher/engine-extra`): LGPL.
- **DOOM II** (`doom2.wad`): © id Software. Not included; you need your own copy.
