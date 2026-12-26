<p align="center">
	<a href="https://discord.gg/VsKDT9XB6u"><img src="https://img.shields.io/discord/1537060793894314097?logo=discord&logoColor=white&label=discord&color=5865F2" alt="toolAssisted.run on Discord"></a>
</p>

<p align="center">
	<picture>
		<source media="(prefers-color-scheme: dark)" srcset="docs/icon-dark.svg">
		<img src="docs/icon.svg" alt="Chimera CSX - four pixel modules around the beast's eye" width="140" align="middle">
	</picture>
	&nbsp;&nbsp;
	<picture>
		<source media="(prefers-color-scheme: dark)" srcset="docs/logotype-dark.svg">
		<img src="docs/logotype.svg" alt="CHIMERA CSX" width="330" align="middle">
	</picture>
</p>

<p align="center">Chimera CSX is a modular frontend for creating tool-assisted speedruns (TAS), keeping the WinForms C# frontend for convenience and stability.</p>

## Goals

- **Stability.** This fork keeps the WinForms C# frontend that [Chimera Nightly 2026-10-27 (e9b74216)](https://github.com/ToolAssisted-run/chimera/releases/tag/nightly-2026-10-27) shipped, instead of following upstream to a Qt window. It is the interface the existing projects, movies and hotkeys were made with, it starts on Windows with only the .NET Framework and its native libraries, and its behaviour is frozen so that work recorded against it keeps opening the same way.

- **Adapted, not carried along.** Upstream Chimera moves on - a new window, new file formats, changed behaviour. When a change there would break what this window already does (a project that no longer opens the same way, a movie that plays differently, a setting that means something else), this fork takes the change adapted to its own frontend and engine instead: the same feature, in the shape its users already rely on.

- **Modularity.** Emulation cores are external, self-contained packages (`.chimeraCore`), each maintained in its own repository under its own license, loaded explicitly like a ROM. The frontend contains no core and no system-specific knowledge.

- **Performance.** All functional machinery (the sandbox host, movies, savestates, file formats, the running machine itself) lives in `libchimera`, a native C++ engine the GUI calls into.

- **Stronger reproducibility guarantees.** Every core runs inside the [miniBox](https://github.com/ToolAssisted-run/chimera-common-minibox) sandbox, so the same project and input files play the same movie on any machine.

Chimera is not designed for casual play. For that, use the original emulators directly, or a multi-emulation frontend such as [RetroArch](https://github.com/libretro/RetroArch).

## Cores

To use a core, download its `.chimeraCore` package (hosted on [this repository](https://github.com/CloakTheLurker/chimera-csx-cores)) or build it yourself, and put it in the `Cores` folder beside Chimera.

**File > Core Manager** lists the cores in that folder and lets you point Chimera at a different one ([docs/core-manager.md](docs/core-manager.md)).

### CSX cores

Cores made for this fork, published from their own repositories:

| Core | Systems |
| --- | --- |
| [MAME 2003-Plus](https://github.com/CloakTheLurker/chimera-core-mame2003plus) | Arcade machines (the libretro MAME 2003-Plus machine set, based on MAME 0.78) |
| [AmiArcadia](https://github.com/CloakTheLurker/chimera-core-amiarcadia) | Arcadia 2001, VC 4000, Elektor TV Games Computer (Signetics 2650 machines) |
| [GambatteTrace](https://github.com/CloakTheLurker/chimera-core-gambattetrace) | Game Boy / Game Boy Color, Super Game Boy, Game Boy Link (two to four Game Boys joined by cable), with CPU trace, registers, breakpoints and watchpoints |
| [Minima68](https://github.com/CloakTheLurker/chimera-core-minima68) | Minima68 (Inufuto's fictional MC6800 machine) |
| [Ren'Py 8.5](https://github.com/CloakTheLurker/chimera-core-renpy8) | Ren'Py 8.x games (Ren'Py 8.5 with Python 3.12) |
| [Exodus](https://github.com/CloakTheLurker/chimera-repo-exodus) | Sega Mega Drive / Genesis |
| [Z80 TV Game](https://github.com/CloakTheLurker/chimera-core-z80tvgame) | Z80 TV Game and Z80 TV Game 2 (Mr. Isizu's 1987 homebrew Z80 consoles) |
| [UnrealSpeccyP](https://github.com/CloakTheLurker/chimera-core-unrealspeccyp) | ZX Spectrum 128K (Pentagon), ZX Spectrum 48K |
| [FuseTrace](https://github.com/CloakTheLurker/chimera-core-fusetrace) | ZX Spectrum 16K / 48K / 128K / +2 / +3, Timex, Pentagon, Scorpion, with trace_cpu/trace_memory debugging support |
| [ZX-Poly](https://github.com/CloakTheLurker/chimera-core-zxpoly) | ZX-Poly (four ZX Spectrum 128s on a shared 512K) |

### Official and third-party cores

Chimera CSX does not include cores and does not download them. To use a core, download its `.chimeraCore` package from the core's own project (linked below) or build it yourself, and put it in the `Cores` folder beside Chimera.

| Category | Official cores (84) |
| --- | --- |
| **Multi-system** (3) | [Mesen](https://github.com/ToolAssisted-run/chimera-core-mesen) &middot; [ares](https://github.com/ToolAssisted-run/chimera-core-ares) &middot; [Mednafen](https://github.com/ToolAssisted-run/chimera-core-mednafen) |
| **Nintendo** (11) | [quickerNES](https://github.com/ToolAssisted-run/chimera-core-quickernes) &middot; [QuickerNesHawk](https://github.com/ToolAssisted-run/chimera-core-quickerneshawk) &middot; [Snes9x](https://github.com/ToolAssisted-run/chimera-core-snes9x) &middot; [bsnes v115](https://github.com/ToolAssisted-run/chimera-core-bsnes115) &middot; [Dolphin](https://github.com/ToolAssisted-run/chimera-core-dolphin) &middot; [Cemu](https://github.com/ToolAssisted-run/chimera-core-cemu) &middot; [Azahar](https://github.com/ToolAssisted-run/chimera-core-azahar) &middot; [melonDS](https://github.com/ToolAssisted-run/chimera-core-melonds) &middot; [Gambatte](https://github.com/ToolAssisted-run/chimera-core-gambatte) &middot; [Gearboy](https://github.com/ToolAssisted-run/chimera-core-gearboy) &middot; [mGBA](https://github.com/ToolAssisted-run/chimera-core-mgba) |
| **Sega** (5) | [Genesis Plus GX](https://github.com/ToolAssisted-run/chimera-core-gpgx) &middot; [Gearsystem](https://github.com/ToolAssisted-run/chimera-core-gearsystem) &middot; [Flycast](https://github.com/ToolAssisted-run/chimera-core-flycast) &middot; [Supermodel](https://github.com/ToolAssisted-run/chimera-core-supermodel) &middot; [Odin](https://github.com/ToolAssisted-run/chimera-core-odin) |
| **PlayStation & Xbox** (8) | [DuckStation](https://github.com/ToolAssisted-run/chimera-core-duckstation) &middot; [Pokket](https://github.com/ToolAssisted-run/chimera-core-pokket) &middot; [PCSX2](https://github.com/ToolAssisted-run/chimera-core-pcsx2) &middot; [PPSSPP](https://github.com/ToolAssisted-run/chimera-core-ppsspp) &middot; [Vita3K](https://github.com/ToolAssisted-run/chimera-core-vita3k) &middot; [RPCS3](https://github.com/ToolAssisted-run/chimera-core-rpcs3) &middot; [xemu](https://github.com/ToolAssisted-run/chimera-core-xemu) &middot; [Xenia](https://github.com/ToolAssisted-run/chimera-core-xenia) |
| **Arcade** (2) | [FBNeo](https://github.com/ToolAssisted-run/chimera-core-fbneo) &middot; [MAME](https://github.com/ToolAssisted-run/chimera-core-mame) |
| **Classic Consoles & Handhelds** (9) | [Geargrafx](https://github.com/ToolAssisted-run/chimera-core-geargrafx) &middot; [Gearlynx](https://github.com/ToolAssisted-run/chimera-core-gearlynx) &middot; [MAME Home Systems](https://github.com/ToolAssisted-run/chimera-core-mamehome) &middot; [XaviXEmu](https://github.com/ToolAssisted-run/chimera-core-xavixemu) &middot; [Opera](https://github.com/ToolAssisted-run/chimera-core-opera) &middot; [Zeebx](https://github.com/ToolAssisted-run/chimera-core-zeebx) &middot; [Stella](https://github.com/ToolAssisted-run/chimera-core-stella) &middot; [Gearcoleco](https://github.com/ToolAssisted-run/chimera-core-gearcoleco) &middot; [Virtual Jaguar](https://github.com/ToolAssisted-run/chimera-core-virtualjaguar) |
| **PC & Home Computers** (14) | [AppleWin](https://github.com/ToolAssisted-run/chimera-core-applewin) &middot; [PUAE](https://github.com/ToolAssisted-run/chimera-core-puae) &middot; [VICE](https://github.com/ToolAssisted-run/chimera-core-vice) &middot; [Fuse](https://github.com/ToolAssisted-run/chimera-core-fuse) &middot; [ZEsarUX](https://github.com/ToolAssisted-run/chimera-core-zesarux) &middot; [blueMSX](https://github.com/ToolAssisted-run/chimera-core-bluemsx) &middot; [MAME X68000](https://github.com/ToolAssisted-run/chimera-core-x68k) &middot; [Geartowns](https://github.com/ToolAssisted-run/chimera-core-geartowns) &middot; [DOSBox-X](https://github.com/ToolAssisted-run/chimera-core-dosbox-x) &middot; [PCem](https://github.com/ToolAssisted-run/chimera-core-pcem) &middot; [86Box](https://github.com/ToolAssisted-run/chimera-core-86box) &middot; [PCBox](https://github.com/ToolAssisted-run/chimera-core-pcbox) &middot; [QEMU](https://github.com/ToolAssisted-run/chimera-core-qemu) &middot; [Geardox](https://github.com/ToolAssisted-run/chimera-core-geardox) |
| **Fantasy, Mobile & Game Engines** (14) | [Cadmium](https://github.com/ToolAssisted-run/chimera-core-cadmium) &middot; [TIC-80](https://github.com/ToolAssisted-run/chimera-core-tic80) &middot; [Uzem](https://github.com/ToolAssisted-run/chimera-core-uzem) &middot; [Ruffle](https://github.com/ToolAssisted-run/chimera-core-ruffle) &middot; [EKA2L1](https://github.com/ToolAssisted-run/chimera-core-eka2l1) &middot; [touchHLE](https://github.com/ToolAssisted-run/chimera-core-touchhle) &middot; [FreeJ2ME-Plus](https://github.com/ToolAssisted-run/chimera-core-freej2me) &middot; [Godot 4.7](https://github.com/ToolAssisted-run/chimera-core-godot47) &middot; [Godot 4.6](https://github.com/ToolAssisted-run/chimera-core-godot46) &middot; [Godot 4.5](https://github.com/ToolAssisted-run/chimera-core-godot45) &middot; [Godot 4.4](https://github.com/ToolAssisted-run/chimera-core-godot44) &middot; [OpenBOR](https://github.com/ToolAssisted-run/chimera-core-openbor) &middot; [Ikemen GO](https://github.com/ToolAssisted-run/chimera-core-ikemen) &middot; [ScummVM](https://github.com/ToolAssisted-run/chimera-core-scummvm) |
| **Games** (18) | [SDLPoP](https://github.com/ToolAssisted-run/chimera-core-sdlpop) &middot; [SDLPoP2](https://github.com/ToolAssisted-run/chimera-core-sdlpop2) &middot; [OpenSamurai](https://github.com/ToolAssisted-run/chimera-core-opensamurai) &middot; [SyndicatFX](https://github.com/ToolAssisted-run/chimera-core-syndicatfx) &middot; [rawgl](https://github.com/ToolAssisted-run/chimera-core-rawgl) &middot; [RSDKv3](https://github.com/ToolAssisted-run/chimera-core-rsdkv3) &middot; [RSDKv4](https://github.com/ToolAssisted-run/chimera-core-rsdkv4) &middot; [RSDKv5](https://github.com/ToolAssisted-run/chimera-core-rsdkv5) &middot; [RSDKv5U](https://github.com/ToolAssisted-run/chimera-core-rsdkv5u) &middot; [Sonic 3 A.I.R.](https://github.com/ToolAssisted-run/chimera-core-sonic3air) &middot; [DSDA-Doom](https://github.com/ToolAssisted-run/chimera-core-dsda) &middot; [UZDoom](https://github.com/ToolAssisted-run/chimera-core-uzdoom) &middot; [Open4DBoxing](https://github.com/ToolAssisted-run/chimera-core-open4dboxing) &middot; [fheroes2](https://github.com/ToolAssisted-run/chimera-core-fheroes2) &middot; [TheXTech](https://github.com/ToolAssisted-run/chimera-core-thextech) &middot; [OpenGMK](https://github.com/ToolAssisted-run/chimera-core-opengmk) &middot; [OpenSurge](https://github.com/ToolAssisted-run/chimera-core-opensurge) &middot; [Codename Engine](https://github.com/ToolAssisted-run/chimera-core-codenameengine) |

| Category | Third-party cores (6) |
| --- | --- |
| **Emulation** (5) | [UnrealSpeccyP](https://github.com/CloakTheLurker/chimera-core-unrealspeccyp) ([CloakTheLurker](https://github.com/CloakTheLurker)) &middot; [Eden](https://github.com/mayonnaisegoodfellas/chimera-core-eden) ([mayonnaisegoodfellas](https://github.com/mayonnaisegoodfellas)) &middot; [Gens-Rerecording](https://github.com/DmytroM1998/chimera-core-gens) ([DmytroM1998](https://github.com/DmytroM1998)) &middot; [NP2kai](https://github.com/ShinobiWannabe/chimera-core-np2kai) ([ShinobiWannabe](https://github.com/ShinobiWannabe)) &middot; [ZX-Poly](https://github.com/CloakTheLurker/chimera-core-zxpoly) ([CloakTheLurker](https://github.com/CloakTheLurker)) |
| **Games** (1) | [SRB2](https://github.com/P-AS/chimera-core-srb2) ([P-AS](https://github.com/P-AS)) |

<details>
<summary><strong>Full list of cores and supported systems (84 official, 6 third-party)</strong></summary>

### Official cores

Made, published and supported by the Chimera project. Report a problem with one in [Chimera CSX's issues](https://github.com/CloakTheLurker/chimera-csx/issues).

#### Emulation

| Core | Systems |
| --- | --- |
| [quickerNES](https://github.com/ToolAssisted-run/chimera-core-quickernes) | Nintendo Entertainment System / Famicom |
| [QuickerNesHawk](https://github.com/ToolAssisted-run/chimera-core-quickerneshawk) | Nintendo Entertainment System / Famicom, Famicom Disk System |
| [Mesen](https://github.com/ToolAssisted-run/chimera-core-mesen) | Nintendo Entertainment System / Famicom, Famicom Disk System (with the EPSM sound expansion), Super Nintendo, Super Game Boy, Game Boy / Game Boy Color, Game Boy Advance, PC Engine / TurboGrafx-16, SuperGrafx, PC Engine CD, Master System, Game Gear, SG-1000, ColecoVision, WonderSwan / WonderSwan Color, Pocket Challenge V2 |
| [ares](https://github.com/ToolAssisted-run/chimera-core-ares) | Nintendo Entertainment System / Famicom, Super Nintendo, Satellaview, Sufami Turbo, Nintendo 64, Nintendo 64DD, Game Boy / Game Boy Color, Game Boy Advance, Mega Drive / Genesis, Mega Drive 32X, Sega CD / Mega CD, Sega CD 32X, Master System, Game Gear, SG-1000, PlayStation, Atari 2600, Atari 5200, ColecoVision, MSX / MSX2, PC Engine / TurboGrafx-16 / SuperGrafx, PC Engine CD / TurboDuo, Neo Geo AES, Neo Geo Pocket / Color, WonderSwan / WonderSwan Color |
| [Snes9x](https://github.com/ToolAssisted-run/chimera-core-snes9x) | Super Nintendo |
| [bsnes v115](https://github.com/ToolAssisted-run/chimera-core-bsnes115) | Super Nintendo, Super Game Boy |
| [Dolphin](https://github.com/ToolAssisted-run/chimera-core-dolphin) | GameCube, Wii, Triforce (arcade) |
| [Cemu](https://github.com/ToolAssisted-run/chimera-core-cemu) | Wii U |
| [Azahar](https://github.com/ToolAssisted-run/chimera-core-azahar) | Nintendo 3DS / New Nintendo 3DS |
| [melonDS](https://github.com/ToolAssisted-run/chimera-core-melonds) | Nintendo DS, Nintendo DSi |
| [Gambatte](https://github.com/ToolAssisted-run/chimera-core-gambatte) | Game Boy / Game Boy Color, Super Game Boy, Game Boy Link (two to four Game Boys joined by cable) |
| [Gearboy](https://github.com/ToolAssisted-run/chimera-core-gearboy) | Game Boy / Game Boy Color, Super Game Boy, Game Boy Link (two Game Boys joined by cable) |
| [mGBA](https://github.com/ToolAssisted-run/chimera-core-mgba) | Game Boy Advance, Game Boy / Game Boy Color, Super Game Boy |
| [Genesis Plus GX](https://github.com/ToolAssisted-run/chimera-core-gpgx) | Mega Drive / Genesis, Sega CD / Mega CD, Master System, Game Gear, SG-1000, Sega Pico |
| [Gearsystem](https://github.com/ToolAssisted-run/chimera-core-gearsystem) | Master System, Game Gear, SG-1000, Gear-to-Gear and Mark III links (two consoles joined by cable) |
| [Flycast](https://github.com/ToolAssisted-run/chimera-core-flycast) | Dreamcast, Sega NAOMI / NAOMI 2 (arcade), Sammy Atomiswave (arcade) |
| [Supermodel](https://github.com/ToolAssisted-run/chimera-core-supermodel) | Sega Model 3, Model 2 and Model 1 (arcade) |
| [Odin](https://github.com/ToolAssisted-run/chimera-core-odin) | Sega Hikaru (arcade); its picture has only been seen on a software OpenGL so far |
| [Mednafen](https://github.com/ToolAssisted-run/chimera-core-mednafen) | Sega Saturn, Sega ST-V (arcade), Virtual Boy, PC-FX, Atari Lynx |
| [Geargrafx](https://github.com/ToolAssisted-run/chimera-core-geargrafx) | PC Engine / TurboGrafx-16, SuperGrafx, PC Engine CD |
| [Gearlynx](https://github.com/ToolAssisted-run/chimera-core-gearlynx) | Atari Lynx, ComLynx (two to four Lynxes joined by cable) |
| [FBNeo](https://github.com/ToolAssisted-run/chimera-core-fbneo) | Capcom CPS-1 / CPS-2 / CPS-3 (arcade), Neo Geo MVS (arcade), Neo Geo CD, Sega System 16 (arcade) |
| [MAME](https://github.com/ToolAssisted-run/chimera-core-mame) | Arcade (the arcade machines of MAME) |
| [MAME Home Systems](https://github.com/ToolAssisted-run/chimera-core-mamehome) | Atari 7800, Intellivision, Vectrex, Odyssey 2 / Videopac, Channel F, Amstrad CPC / CPC+ / GX4000, TI-83, BBC Micro, Super A'Can |
| [XaviXEmu](https://github.com/ToolAssisted-run/chimera-core-xavixemu) | XaviX plug-and-play TV games with plain controls (Excite Boxing, MX Dirt Rebel, IDATEN Jump) |
| [DuckStation](https://github.com/ToolAssisted-run/chimera-core-duckstation) | PlayStation, Namco System 11 (arcade), Konami GQ (arcade) |
| [Pokket](https://github.com/ToolAssisted-run/chimera-core-pokket) | Sony PocketStation |
| [PCSX2](https://github.com/ToolAssisted-run/chimera-core-pcsx2) | PlayStation 2 |
| [PPSSPP](https://github.com/ToolAssisted-run/chimera-core-ppsspp) | PlayStation Portable |
| [Vita3K](https://github.com/ToolAssisted-run/chimera-core-vita3k) | PlayStation Vita |
| [RPCS3](https://github.com/ToolAssisted-run/chimera-core-rpcs3) | PlayStation 3 |
| [xemu](https://github.com/ToolAssisted-run/chimera-core-xemu) | Xbox |
| [Xenia](https://github.com/ToolAssisted-run/chimera-core-xenia) | Xbox 360 |
| [Opera](https://github.com/ToolAssisted-run/chimera-core-opera) | 3DO Interactive Multiplayer |
| [Zeebx](https://github.com/ToolAssisted-run/chimera-core-zeebx) | Zeebo |
| [Stella](https://github.com/ToolAssisted-run/chimera-core-stella) | Atari 2600 |
| [Gearcoleco](https://github.com/ToolAssisted-run/chimera-core-gearcoleco) | ColecoVision, Coleco ADAM |
| [Virtual Jaguar](https://github.com/ToolAssisted-run/chimera-core-virtualjaguar) | Atari Jaguar, Atari Jaguar CD |
| [Cadmium](https://github.com/ToolAssisted-run/chimera-core-cadmium) | CHIP-8, SUPER-CHIP, XO-CHIP and their relatives |
| [TIC-80](https://github.com/ToolAssisted-run/chimera-core-tic80) | TIC-80 (fantasy computer) |
| [Uzem](https://github.com/ToolAssisted-run/chimera-core-uzem) | Uzebox |
| [AppleWin](https://github.com/ToolAssisted-run/chimera-core-applewin) | Apple II / II Plus / IIe (and the Pravets, TK3000 and Base64A clones) |
| [PUAE](https://github.com/ToolAssisted-run/chimera-core-puae) | Commodore Amiga, Amiga CD32, Commodore CDTV |
| [VICE](https://github.com/ToolAssisted-run/chimera-core-vice) | Commodore 64 |
| [Fuse](https://github.com/ToolAssisted-run/chimera-core-fuse) | ZX Spectrum 16K / 48K / 128K / +2 / +3, Timex, Pentagon, Scorpion |
| [ZEsarUX](https://github.com/ToolAssisted-run/chimera-core-zesarux) | ZX Spectrum Next |
| [blueMSX](https://github.com/ToolAssisted-run/chimera-core-bluemsx) | MSX, MSX2, MSX2+, MSX turbo R |
| [MAME X68000](https://github.com/ToolAssisted-run/chimera-core-x68k) | Sharp X68000 |
| [Geartowns](https://github.com/ToolAssisted-run/chimera-core-geartowns) | Fujitsu FM Towns, FM Towns II and FM Towns Marty |
| [DOSBox-X](https://github.com/ToolAssisted-run/chimera-core-dosbox-x) | MS-DOS, Windows 3.1 / 95 / 98 |
| [PCem](https://github.com/ToolAssisted-run/chimera-core-pcem) | MS-DOS, Windows 3.1 / 95 / 98, Windows XP, Linux (x86) |
| [86Box](https://github.com/ToolAssisted-run/chimera-core-86box) | IBM PC compatibles: IBM PC, XT and AT, a 486 and a Pentium board (MS-DOS) |
| [PCBox](https://github.com/ToolAssisted-run/chimera-core-pcbox) | IBM PC compatibles: classic PC/XT/AT, 486, Pentium, Pentium II/III (i440BX) and Pentium 4 (i845) boards with NVIDIA RIVA TNT / GeForce 256 / GeForce2 cards (CPU software and Vulkan compute) |
| [QEMU](https://github.com/ToolAssisted-run/chimera-core-qemu) | IBM PC compatibles: a Pentium III-class PC with VGA, Sound Blaster 16 and floppy (MS-DOS, Windows 98, Linux) |
| [Geardox](https://github.com/ToolAssisted-run/chimera-core-geardox) | IBM PC compatibles: twelve PC/AT machines from a 386SX-20 to a Pentium 200 (MS-DOS) |
| [Ruffle](https://github.com/ToolAssisted-run/chimera-core-ruffle) | Flash |
| [EKA2L1](https://github.com/ToolAssisted-run/chimera-core-eka2l1) | Symbian / Nokia N-Gage |
| [touchHLE](https://github.com/ToolAssisted-run/chimera-core-touchhle) | iPhone OS 2.x-4.0 (iPhone, iPod touch and iPad apps) |
| [FreeJ2ME-Plus](https://github.com/ToolAssisted-run/chimera-core-freej2me) | J2ME (Java games of 2000s phones) |
| [Godot 4.7](https://github.com/ToolAssisted-run/chimera-core-godot47) | Godot 4.7 (games made with the Godot Engine) |
| [Godot 4.6](https://github.com/ToolAssisted-run/chimera-core-godot46) | Godot 4.6 |
| [Godot 4.5](https://github.com/ToolAssisted-run/chimera-core-godot45) | Godot 4.5 |
| [Godot 4.4](https://github.com/ToolAssisted-run/chimera-core-godot44) | Godot 4.0 to 4.4 |
| [OpenBOR](https://github.com/ToolAssisted-run/chimera-core-openbor) | OpenBOR (2D beat 'em up games) |
| [Ikemen GO](https://github.com/ToolAssisted-run/chimera-core-ikemen) | Ikemen GO (fighting games made with it, and M.U.G.E.N characters and stages) |
| [ScummVM](https://github.com/ToolAssisted-run/chimera-core-scummvm) | ScummVM (adventure games of LucasArts, Sierra and others, run from their own files) |

#### Games

One game each, run from the game's own files ([docs/game-cores.md](docs/game-cores.md)).

| Core | Games |
| --- | --- |
| [SDLPoP](https://github.com/ToolAssisted-run/chimera-core-sdlpop) | Prince of Persia (DOS) |
| [SDLPoP2](https://github.com/ToolAssisted-run/chimera-core-sdlpop2) | Prince of Persia 2: The Shadow and the Flame (DOS) |
| [OpenSamurai](https://github.com/ToolAssisted-run/chimera-core-opensamurai) | Sword of the Samurai (DOS) |
| [SyndicatFX](https://github.com/ToolAssisted-run/chimera-core-syndicatfx) | Syndicate (DOS) |
| [rawgl](https://github.com/ToolAssisted-run/chimera-core-rawgl) | Another World |
| [RSDKv3](https://github.com/ToolAssisted-run/chimera-core-rsdkv3) | Sonic CD (the 2011 remake) |
| [RSDKv4](https://github.com/ToolAssisted-run/chimera-core-rsdkv4) | Sonic the Hedgehog and Sonic the Hedgehog 2 (the 2013 remasters) |
| [RSDKv5](https://github.com/ToolAssisted-run/chimera-core-rsdkv5) | Sonic Mania |
| [RSDKv5U](https://github.com/ToolAssisted-run/chimera-core-rsdkv5u) | Sonic Origins (Sonic 1, Sonic 2, Sonic CD) |
| [Sonic 3 A.I.R.](https://github.com/ToolAssisted-run/chimera-core-sonic3air) | Sonic 3 & Knuckles (the A.I.R. remaster, from your own Sonic & Knuckles + Sonic 3 ROM) |
| [DSDA-Doom](https://github.com/ToolAssisted-run/chimera-core-dsda) | Doom, Doom II, Final Doom, Heretic, Hexen, Chex Quest, Freedoom |
| [UZDoom](https://github.com/ToolAssisted-run/chimera-core-uzdoom) | Doom-engine games and mods that need GZDoom/UZDoom (ZScript), with any IWAD: Doom, Doom II, Freedoom |
| [Open4DBoxing](https://github.com/ToolAssisted-run/chimera-core-open4dboxing) | 4D Sports Boxing (DOS) |
| [fheroes2](https://github.com/ToolAssisted-run/chimera-core-fheroes2) | Heroes of Might and Magic II (from your own game's data file, or its free demo's) |
| [TheXTech](https://github.com/ToolAssisted-run/chimera-core-thextech) | Super Mario Bros. X (SMBX 1.3) and its episodes, with an asset pack you bring |
| [OpenGMK](https://github.com/ToolAssisted-run/chimera-core-opengmk) | GameMaker 8.0 and 8.1 games, from your own game's .exe |
| [OpenSurge](https://github.com/ToolAssisted-run/chimera-core-opensurge) | Surge the Rabbit (included) and games made with the Open Surge Engine |
| [Codename Engine](https://github.com/ToolAssisted-run/chimera-core-codenameengine) | Friday Night Funkin' and its mods made for Codename Engine, with the assets you bring from Codename Engine's own release |

### Third-party cores

Made and published by other people from their own repositories, and listed here for information only. This project does not maintain or support them: report a problem with one in its own repository.

#### Emulation

| Core | Author | Systems |
| --- | --- | --- |
| [UnrealSpeccyP](https://github.com/CloakTheLurker/chimera-core-unrealspeccyp) | [CloakTheLurker](https://github.com/CloakTheLurker) | ZX Spectrum 128K (Pentagon), ZX Spectrum 48K |
| [Eden](https://github.com/mayonnaisegoodfellas/chimera-core-eden) | [mayonnaisegoodfellas](https://github.com/mayonnaisegoodfellas) | Nintendo Switch |
| [Gens-Rerecording](https://github.com/DmytroM1998/chimera-core-gens) | [DmytroM1998](https://github.com/DmytroM1998) | Mega Drive / Genesis |
| [NP2kai](https://github.com/ShinobiWannabe/chimera-core-np2kai) | [ShinobiWannabe](https://github.com/ShinobiWannabe) | NEC PC-9801 / PC-9821 (IA-32 CPU), NEC PC-9801 (286 CPU) |
| [ZX-Poly](https://github.com/CloakTheLurker/chimera-core-zxpoly) | [CloakTheLurker](https://github.com/CloakTheLurker) | ZX-Poly (four ZX Spectrum 128s on a shared 512K) |

#### Games

| Core | Author | Games |
| --- | --- | --- |
| [SRB2](https://github.com/P-AS/chimera-core-srb2) | [P-AS](https://github.com/P-AS) | Sonic Robo Blast 2 |

</details>

## Documentation

Help > Open Documentation shows this repository's documents inside the window - the project format, the Core Manager, the game cores, the compile cache and the rest - so they are at hand without the repository.

## Getting a build

The frontend is built for Linux and Windows and published here:

- [**Releases**](https://github.com/CloakTheLurker/chimera-csx/releases) - versioned, immutable, and kept forever. A run is only reproducible while the build that recorded it still exists, and this is what a TAS submitted to toolAssisted.run should be made on.

A bundle carries no cores, and Chimera never reaches the network - it downloads nothing, not a core and not a list of them. To set one up:

1. Download a build above and unpack it.
2. Download the `.chimeraCore` package of each core you want from that core's releases page (the [Cores](#cores) tables link them), or build it.
3. Put the packages in the `Cores` folder beside `Chimera.exe`, and start Chimera.

Each core publishes a nightly release the same way, and its nightlies are never deleted - which is what lets a movie name the exact package that recorded it and still be replayable years later.

Every bundle carries `BUILD.txt`, naming the exact commit it was built from, and `LICENSES.md`, stating its terms. **Adding a core adds that core's terms**, and some of them (Genesis Plus GX, Gearsystem, Opera, Snes9x, Sonic 3 A.I.R.) forbid commercial use, which binds whatever they are installed into; Chimera shows a core's licence once it is in the folder.

## Working with an AI agent

An AI agent (Claude Code, or any program that speaks MCP) can look at the project you have open and, if you allow it, edit it. Start the server from **Tools > MCP Server...**, which also shows the command that sets the agent up; it is off until you start it, and nothing leaves your machine. An agent can also work with no window at all, on a machine of its own. See [docs/mcp-server.md](docs/mcp-server.md).

## Building

The canonical build is Linux-hosted and meson-mediated, and produces the artifacts for both operating systems: the managed frontend is built once (platform-neutral IL, .NET Framework on Windows / Mono on Linux), and every native library is built twice: gcc for Linux, mingw-w64 cross for Windows. Clone with `--recursive`; the repository contains no precompiled binaries, and no cores - `tools/fetch-cores.sh` puts the published ones in `build/Cores` if you want a working set without opening the frontend.

```
meson setup build/meson-linux   --prefix "$(pwd)/build" --libdir dll
meson setup build/meson-windows --prefix "$(pwd)/build" --libdir dll --cross-file extern/meson/mingw-w64.ini
meson compile -C build/meson-linux && meson install -C build/meson-linux
meson compile -C build/meson-windows && meson install -C build/meson-windows
meson compile -C build/meson-linux frontend   # the managed solution (dotnet)
```

Linux requirements: meson, ninja, cmake, gcc, mingw-w64, and Microsoft's own .NET SDK binary (`curl -sSL https://dot.net/v1/dotnet-install.sh | bash -s -- --channel 8.0`); distro-built SDKs omit the WindowsDesktop targets the net48/WinForms frontend needs.

The frontend ships no cores, so get at least one before running it - either the published packages, or a core repository cloned wherever you like:

```
tools/fetch-cores.sh                                # every published core -> build/Cores
<core checkout>/waterbox/build-package.sh -r $PWD   # or build one yourself
tools/build-bundle.sh --platform linux --out <dir>  # the distributable (no cores)
```

To run: `build\Chimera.exe` on Windows, `build/ChimeraMono.sh` on Linux, then `File > New Project...` and pick a core. To play a rom with no project, pass `--core=<package> <rom>` on the command line.

The witness gate runs with `tests/synth/run-witness.sh`. The engineering log (objectives, procedure, and the sharp edges found along the way) is in [docs/history/design-principles.md](docs/history/design-principles.md); the engine migration is chronicled in [docs/history/engine-migration.md](docs/history/engine-migration.md). Building a new core, and joining it to this bundle, is [docs/porting-a-core.md](docs/porting-a-core.md).

## Reporting a problem

Open an issue on this repository, whichever core it concerns - one inbox, and the issue template asks for what a fix needs. What settles most reports before anybody opens a debugger:

- **Help > Report an Issue** shows the link to the report form and fills in its first lines for you: build, core, system, processor and memory, files and changed settings. It can also save the files worth attaching as one zip.
- **The build strings.** Help > Copy Version Info puts the frontend's build and the running core's version on the clipboard, in the template's words. A frontend and a core from different days may not understand each other's states, so before reporting a save/load problem, match them.
- **The project file.** A `.chimeraProject` is small and names every file by hash, so attach it rather than describing it.
- **The three crash files.** When Chimera or a core dies it writes a crash note and a minidump, `<date> pid<N>.txt` and `.dmp`, into the `Crashes` folder of the data directory (Config > Data Directory... opens it; `%LOCALAPPDATA%\Chimera` by default on Windows), and the sandbox writes `minibox-diag.log` next to `Chimera.exe`. Attach all three: the note carries the faulting instruction and the machine's last words, and two of three crashes in one recent report were fixed off those files alone.
- **The core's log.** Tools > Export Core Log... keeps everything the core says in a file you choose; it is off until asked for, and reboots the core so the log starts at boot. Use it again to turn it off, and attach the file.

## Contributing

A contribution is judged on its merits: it should build, pass the witness gate, and keep to the project's scope. The one firm requirement is legal cleanliness: you must have the right to submit the code under this repository's MIT license, and anything derived from other works must respect their licenses and carry the attribution they require.

## Credits and license

**Chimera CSX is a fork of [Chimera](https://github.com/ToolAssisted-run/chimera), a derivative of [BizHawk](https://github.com/TASEmulators/BizHawk).** Chimera CSX is provided under the MIT License, preserving the BizHawk team's copyright; see [LICENSE](LICENSE) for the terms and [NOTICE](NOTICE) for whose work it is and what the terms do not cover: the native libraries built from `extern/`, the vendored test suite, and why core packages carry their own licenses. The people behind Chimera CSX itself are in [CREDITS.md](CREDITS.md).
