# Upstream since Chimera CSX 1.4.0

2026-11-16. Chimera CSX 1.4.0 carries the cores batch. The earlier assessment, [upstream-since-1.0.0.md](outdated/upstream-since-1.0.0.md), judged upstream through 1241bff3 on 2026-11-14. Upstream rebased main after that, so the last ten commits it judged have new SHAs and the same content (the table below). Main is now c98a3565 (2026-11-15), 17 commits after that point, and the official roster has grown from 63 cores to 72.

## The short answer

The 17 commits add nine cores and a gamepad model.

- **Portable: five commits, nine cores.** Gearboy, Gearsystem, Gearcoleco, Geargrafx, Gearlynx, Pokket, Geartowns, blueMSX and Sonic 3 A.I.R. join the upstream roster in five commits. They change `official-cores.json`, the README table, `docs/platforms.md` and the design log. The nine packages are published and pass this fork's package contract (below). The 1.4.1 batch is those nine roster rows, nine README rows and the cores set; no engine or window change.
- **Engine candidate: one commit.** The TAS Studio long seek adds `ce_session_measured_fps`, an export that says how fast a replay is running so the window can estimate a seek. The rest of that feature is Qt. A C# window would need a progress dialog and a cancel, and the export is a new declaration, so this is a separate decision rather than part of the cores batch.
- **Held: one commit.** Gamepads move from SDL 2 to SDL 3. That replaces an extern and the Qt window's gamepad model; in the C# window it would be an input rewrite, not a port.
- **Skip: ten commits.** The Qt window's own: four gamepad features and their settings document, two menus, a project-scripts fix, a greenzone status line, and the long seek's threshold setting. `source/ui` does not exist here.

## The commits since the last assessment

| Commit | Subject | Verdict |
| --- | --- | --- |
| 266cfb1a | fix(qt): a project's scripts are recognised as listed on Windows too (#587) | skip (Qt) |
| cd79b207 | feat(cores): Gearboy, Gearsystem, Gearcoleco, Geargrafx and Gearlynx join (#581) | portable (roster) |
| 559edb41 | feat(cores): Pokket joins the official cores (#575) | portable (roster) |
| 72a45c2a | feat(cores): Geartowns joins the official cores (#581) | portable (roster) |
| 74789237 | build(gamepads): read gamepads through SDL 3 instead of SDL 2 | hold (extern and C# input) |
| 8256593a | feat(gamepads): face buttons kept by place, shown as the pad prints them | skip (Qt) |
| bead0292 | fix(gamepads): a pad's labels show as soon as a bindings window opens | skip (Qt) |
| 3ca43d8e | feat(gamepads): a pad's face buttons can be swapped and relabelled by hand | skip (Qt) |
| 3e426635 | fix(gamepads): pads plugged in and out are followed again | skip (Qt) |
| 3060b792 | docs(gamepads): the owner decided the face buttons and the two pad settings | docs only (the Qt model) |
| 443f3597 | feat(qt): menus are windows of their own and reach past the window (#593) | skip (Qt) |
| c3e2716a | test(qt): the menus test checks a menu the way Qt shows it (#593) | skip (Qt) |
| 63bd69b0 | feat(cores): blueMSX joins the official cores (#591) | portable (roster) |
| ca01fe69 | feat(tastudio): a long seek asks first, shows its progress and can be cancelled (#595) | ported (this window's own seek; the export is not) |
| f6598133 | feat(tastudio): a long seek's threshold is a setting | skip (Qt) |
| 9cd20fb4 | feat(cores): Sonic 3 A.I.R. joins the official cores, a game core (#594) | portable (roster) |
| c98a3565 | fix(greenzone): a greenzone thrown away at close is said in the status line | skip (Qt) |

## The rebase

The ten commits the earlier assessment judged last now have these SHAs. The content and the verdicts are unchanged.

| Old | Now on main | Subject |
| --- | --- | --- |
| ced1d661 | 9ea9143b | docs(agents): AGENTS.md says who the owner is (#580) |
| 6ba3049f | 47475179 | fix(tastudio): a double click on a button's cell changes it twice (#582) |
| 08c40487 | d356af53 | fix(greenzone): Clear Greenzone gives back a budget halved for lack of memory (#577) |
| 9de4c502 | 1bd017c0 | test(project): a slot with no formats takes any file (#567) |
| f2a3293b | 7be82a7b | feat(qt): a long menu has arrows at its ends that scroll its rows (#588) |
| 9b1e0da9 | 7d54075d | feat(lua): the Lua Console's Script column can be widened (#586) |
| a4ecc4e5 | 80504307 | feat(greenzone): a marker on the machine's frame keeps its state at once (#578) |
| 93b881b8 | d9eea61b | feat(project): a project can reopen its tool windows and their files (#587) |
| c9d78d33 | 1d1cc953 | fix(greenzone): a greenzone anchor no longer makes a frame late on Windows (#548) |
| 1241bff3 | 28396378 | Merge pull request #589 from P-AS/fix/light-theme-on-kde |

## The nine cores

All nine are published. The package column is the nightly tested here (the newest when this was written) and its x86_64 package; each except Sonic 3 A.I.R. also publishes an aarch64 package.

| Core | Systems | Package | What it needs | Terms |
| --- | --- | --- | --- | --- |
| Gearboy | Game Boy, Game Boy Color, Super Game Boy, Game Boy Link | nightly-2026-11-15, 7aaf5a77, 1.1 MB | Boot ROMs are optional and on by default; an SGB ROM for the Super Game Boy | GPL-3.0 |
| Gearsystem | Master System, Game Gear, SG-1000, Game Gear Link, Mark III Link | nightly-2026-11-15, fbd5a45f, 0.8 MB | A BIOS is optional; games run without one | GPL-3.0; its FM sound chip is non-commercial, as Genesis Plus GX's is |
| Gearcoleco | ColecoVision, Coleco ADAM | nightly-2026-11-16, a61de165, 0.8 MB | The ColecoVision OS7 ROM; the ADAM's EOS and SmartWriter ROMs for the ADAM | GPL-3.0 |
| Geargrafx | PC Engine / TurboGrafx-16, SuperGrafx, PC Engine CD | nightly-2026-11-15, 040d7547, 1.8 MB | A System Card ROM for a CD; HuCards need none | GPL-3.0 |
| Gearlynx | Atari Lynx, Atari Lynx Link | nightly-2026-11-15, 0c7ad05d, 1.1 MB | The Lynx boot ROM, unless the game is `.o` homebrew; one per linked Lynx | GPL-3.0 |
| Pokket | Sony PocketStation | nightly-2026-11-15, d1d44136, 87 KB | Sony's PocketStation BIOS, 16 KiB, pinned to revision J110 | MIT (the emulation core) |
| Geartowns | FM Towns, FM Towns II, FM Towns Marty | nightly-2026-11-15, ce607094, 1.8 MB | The chosen model's system and OS ROMs, or the free TOWNSROM set through `freeTownsRoms` | GPL-3.0-or-later |
| blueMSX | MSX, MSX2, MSX2+, MSX turbo R | nightly-2026-11-15, 72c20df7, 1.3 MB | The chosen machine's BIOS; C-BIOS is built in for MSX, MSX2 and MSX2+ cartridges | GPL-2.0-or-later; the V9938 command engine's own terms allow any MSX emulator, and nothing else |
| Sonic 3 A.I.R. | Sonic 3 A.I.R. (a game core) | nightly-2026-11-15, 24e19755, 8.2 MB, x86_64 only | The Sonic & Knuckles + Sonic 3 ROM; the remastered soundtrack is an optional slot | GPL-3.0; its Mega Drive sound chips are non-commercial, and the package is declared non-commercial |

The cores' own repositories measured each one: its test script, the frontend test script and Chimera's package checks, on x86_64 and aarch64; and games and firmware played natively, in the sandbox, and with a savestate saved and loaded. The details are in each `chimera-core-<id>` repository's `docs/PLAN.md`. Geartowns' Marty and Gearcoleco's ADAM were the least proved: the Marty was not booted, and the ADAM ran on stand-in ROMs until the owner's EOS and SmartWriter arrived. Upstream's own log says so.

## What the fork's contract measured

On 2026-11-16 the nine x86_64 packages were fetched from those nightlies into a folder and the four contract classes were run with `CHIMERA_CORES_DIR` pointing at it: `InstalledCorePackagesTests` 17 of 17 passed, `MnemonicUniquenessTests` 9 of 9, `CoreLanguageTableTests` 6 of 6, and `RosterNamesTests` 2 passed with 2 inconclusive because the roster does not name these cores yet. In all, 36 tests, 0 failed, 2 skipped.

That says the packages are read, their factories build, and their settings, file slots, firmware conditions, language tables and controller names hold in this window's engine. Nothing new is needed. Two details already have support here: Gearlynx writes `optionLabels` as an array, the form Mesen needed in 1.4.0, and the packages gate slots and firmware with nested `all`, `any`, `not` and `slot` conditions, which the engine evaluates and the wizard asks it about.

The systems the nine declare have no name conflicts. The systems already in the roster - GB, GBC, SGB, GBL, SMS, GG, SG, CV, PCE, SGX, PCECD, LYNX, MSX, MSX2 - carry the same names these packages do, so the one-name test stays as it is, with its Mesen/Snes9x SNES split. GGL, M3L, ADAM, LYNXLINK, POCKETSTATION, FMTowns, MSX2P, MSXTR and S3AIR are new rows only.

Not run: a game in each core, a project made through the C# wizard, and the window with these packages. The packages' own repositories measured gameplay; this fork has not.

## The 1.4.1 batch (user-decided, 2026-11-16)

The owner took the batch as 1.4.1: nine cores are a patch, not a minor, so 1.5.0 was not used. The batch is:

- The nine rows in `official-cores.json`, in upstream's order.
- The nine README rows, with Sonic 3 A.I.R. under Game cores and the other eight in their systems' places.
- The nine x86_64 packages in the cores set, which becomes 72 cores; Cemu and ScummVM stay in the oversize release.
- The design log section for the batch, adapted from upstream's five entries with this fork's measurements added.

No engine, C# or miniBox change is needed. The release is 1.4.1, cut by hand when the batch is in.

The README's licence note now names the new non-commercial terms too: Gearsystem's FM sound chip, Sonic 3 A.I.R.'s sound chips and its declared package, beside Genesis Plus GX and the others already there.

## Asked for, not built

Seven open `core-request` issues were on upstream on 2026-11-16. None has a repository yet, so none is a core to assess:

| Issue | Request | Opened |
| --- | --- | --- |
| 608 | SMBX Legacy and TheXTech (SMBX port) | 2026-11-16 |
| 605 | Switch 2 emulators | 2026-11-16 |
| 604 | OpenGMK (GameMaker) | 2026-11-16 |
| 603 | Sonic 1 Forever and Sonic 2 Absolute | 2026-11-16 |
| 601 | Heroes of Might and Magic II and III game engines | 2026-11-16 |
| 596 | CPS2 modded games | 2026-11-15 |
| 592 | Unleashed Recompiled and Marathon Recompiled | 2026-11-14 |

## The other changes

The long seek's engine export is the only engine work. It adds one function to `engine.h`, `ce_session_measured_fps`, and counts the frames of a replay in `session.cpp`; the ABI stays version 1. The Qt window uses it to estimate a seek and show a progress dialog with a cancel. The C# window already has `ce_session_seek_stop` in the engine but does not bind it, so this would be an engine export plus a C# binding and dialog, and the engine's export list is the owner's to change.

The gamepad commits would need SDL 3 in place of SDL 2 and a C# version of the face-button-by-place model. They are held, not taken: the C# window's controller configuration is its own and the fork's goal is the behaviour its projects were made with.

The rest is the Qt window. There is nothing in them for this fork.

## The second batch: upstream after 1.4.2 (2026-11-19)

Upstream main is 99adbca8 (2026-11-19), 17 commits after c98a3565, the tip the first assessment judged; main was not rebased. The official roster is 74 cores, up from 72: fheroes2 and TheXTech, both game cores.

The new cores are one commit; the other 16 are four groups.

- **A core's windows (#610), 8 commits.** A core draws QML windows of its own from its package (`windows/`, declared in `waterbox.config`) and may hold its frame while a window is open. Chimera loses its own Export Save Data, CPU Registers, Trace Logger and Surface Viewer; miniBox's kit (`waterbox_windows.h`, `add-windows.py`) gives the cores ready-made ones from the exports they already have. This is the Qt window's architecture: QML, a view model and a package window host. It is not a port for the C# window: the host would have to be written in WinForms, the tools removed and re-provided by the packages, and the miniBox kit is an extern bump that changes replay determinism. The C# window keeps its own tools and ignores a package's `windows/` QML. Held or skipped, not in a batch.
- **Input headers (#607), 2 commits.** A button's header may be any printable Unicode character, one to eight characters counted as characters and not ASCII only. The engine half is a small port and it is the fix for the current published-cores failure: the newest RPCS3 package (70d2a537) declares the PlayStation symbols by code point (`U+25B3` triangle, `U+25CB` circle, `U+2715` cross and `U+25A1` square), and this fork's engine and the C# test that mirrors it still take ASCII only, so the test refuses the package. The C# test must adopt the same rule. The other commit shows a column's header to a script in the Qt view model; skip.
- **New project large files (#611), 3 commits.** A large file is hashed away from the window with a progress bar and Cancel, through two new engine exports (`ce_sha1_file_progress` and `ce_sha1_file_known`). Taken on 2026-11-19: both exports are in the engine, and the C# wizard uses them - a file of 16 MB or more is read with the bar and a Cancel, a stopped read leaves the file in its slot shown "(not read)", Compile reads it again, and the firmware scan and a hand-picked firmware file go through the same bar. The third commit only fixes upstream's own view-model test on Windows and is not ported.
- **Three single commits.** The Windows OpenAL build takes only Windows's sound backends (`meson.build`; a portable build fix), Dolphin's roster row lists Triforce (portable roster and README), and `--measure` with `--play` counts from the machine's start (Qt; skip).

### The two new cores

Both are game cores, and both packages passed the four contract classes here: 34 passed, 2 inconclusive because the roster does not name them yet, 0 failed. Each is x86_64 only and carries a `windows/` SaveData QML from miniBox's kit, which the C# window ignores; its own Export Save Data remains.

| Core | Game | Package | What it needs | Terms |
| --- | --- | --- | --- | --- |
| fheroes2 | Heroes of Might and Magic II | nightly-2026-11-19, 0645d327, 5.6 MB | `HEROES2.AGG` from the game, or its free demo | GPL-2.0 |
| TheXTech | Super Mario Bros. X (SMBX 1.3) | nightly-2026-11-19, 5372b92b, 4.4 MB | An SMBX asset pack in the file slots | GPL-3.0 |

The roster row for Dolphin gains Triforce, the arcade board its package already runs.

### What was proposed, and what was done

- **1.4.3, a patch**: port #607's engine rule and update the C# test that mirrors it. No roster change. Done and published on 2026-11-19 from `798543b0`; the published-cores job is green again, and the RPCS3 package was not pinned or skipped.
- **The cores batch**: fheroes2, TheXTech and Dolphin's Triforce row were taken on 2026-11-19. The roster is 74 cores and the README's game-core table has the two new rows. The 74-package set is published in [chimera-csx-cores](https://github.com/CloakTheLurker/chimera-csx-cores) now, ahead of the release it is named for: `1.5.0Cores` with `cores-1.5.0.json` (published as 1.4.4Cores in c768c8a, renamed in 8acf0eb). No engine or C# change is needed for these packages; the `windows/` QML is ignored and the C# window's tools remain.
- **#611, the large-file wizard**: taken on 2026-11-19, on the owner's word. The two engine exports and the C# wizard's bar and Cancel are in; a stopped read leaves its file in the slot, marked "(not read)", and Compile reads it again. Why it was first held: the C# window's progress dialog had no Cancel, and the two exports are declarations that are the owner's to add; both are here now. The engine exports change what a frontend may ask of the engine, so the next release carries them.
- **The rest of the ports, taken on 2026-11-19**: the Windows OpenAL backends (e778d80d), the greenzone's raw copies freed on the packer's thread (1d1cc953), the budget a clear gives back (08c40487) and a marker storing the machine's frame at once (a4ecc4e5), chimera-run's `--movie` with its two fixes (8e888145, 6afea84e, 530b5591), and the long seek in this window's own shape (ca01fe69's behaviour, without its engine export, which this window has nothing to measure with). `readsDeadStack` (4629dcfd) needed miniBox's compare-writes, so the submodule moved to `ba7cbc54`; the witness then passed 117 legs with RAM and VRAM byte-identical. The design log has what each changes and what was not proved.
- **Not taken**: the core windows architecture. It is the Qt window's: the host would have to be written in WinForms and the miniBox kit is an extern bump.

Measured here on 2026-11-19 against the 74-row roster: the 1.2.0, 1.4.0 and 1.4.1 set files with the two new x86_64 packages (72 files; the two oversize, Cemu and ScummVM, were not downloaded) passed 39 tests with 0 failed and 0 skipped, where the same two packages alone had left two tests inconclusive for the roster rows they lacked.

### Asked for, not built (2026-11-19)

Three open `core-request` issues were on upstream. Two of the earlier seven are now cores: TheXTech for 608, and fheroes2 for 601's HoMM II part; 601 stays open for HoMM III.

| Issue | Request |
| --- | --- |
| 604 | OpenGMK (GameMaker) |
| 601 | Heroes of Might and Magic II and III (II is fheroes2; III remains) |
| 592 | Unleashed Recompiled and Marathon Recompiled |

The current CI: witness level A and the full frontend pass; published cores fails on the RPCS3 package's Unicode headers, which the #607 port fixes.

### The 17 commits

| Commit | Subject | Verdict |
| --- | --- | --- |
| 46d9b817 | feat(cores): a core may add windows of its own and hold its frame (#610) | skip (Qt) and hold (miniBox kit) |
| c9b68913 | docs(readme): Dolphin lists Triforce among its systems (#606) | portable (roster and README) |
| ad7c30ac | fix(cores): a core's window reaches a file only through Chimera's dialog (#610) | skip (Qt) |
| e7ebf0c9 | feat(cores): Chimera has no tools of its own for a core (#610) | skip (Qt) |
| e778d80d | fix(build): the Windows build's OpenAL takes only Windows's own sound backends | ported (the CMake backend flags) |
| faa98d77 | fix(cores): a core's save exported in windows reaches the zip whole (#610) | hold (miniBox kit) |
| 4a2afeb2 | fix(cores): a core's window writes the file Chimera gave it (#610) | hold (miniBox kit) |
| 07463056 | fix(cores): every core's windows link, whatever its code model (#610) | hold (miniBox kit) |
| cc7fda63 | feat(input): a button's header may be any printable characters (#607) | engine candidate (fixes RPCS3) |
| e5734a6e | feat(tastudio): a script sees a column's header, not only its mnemonic (#607) | skip (Qt) |
| bf3fe228 | feat(new-project): a large file is read away from the window, with progress and Cancel (#611) | ported (engine exports and the C# wizard) |
| f38820fc | feat(new-project): Cancel keeps the file, and a firmware scan reads large files away (#611) | ported (the C# wizard's rule; the Qt half is not) |
| 9e5dae9a | fix(cores): a core's windows kit compiles in a C core built with -std=c11 (#610) | hold (miniBox kit) |
| 49ecb065 | test(new-project): the large-file test makes its files right on Windows (#611) | skip (Qt test) |
| e2b51565 | test(cores): a core window's refused pictures are checked on a Qt without its network module (#610) | skip (Qt test) |
| 53341840 | fix(window): --measure with --play counts from when the machine starts | skip (Qt) |
| 99adbca8 | feat(cores): fheroes2 and TheXTech join the official cores (#601, #608) | portable (roster) |

## The third batch: upstream after 1.5.0 (2026-11-21)

Upstream main is 9d65d5d5 (2026-11-21), 21 commits after 99adbca8, the tip the second batch judged; main was not rebased. The official roster is 77 cores, up from 74: OpenGMK, XaviXEmu and OpenSurge join, and Supermodel declares Sega Model 2 and Model 1 beside Model 3.

### The short answer

- **Portable: four commits, three cores and two systems.** The rows, the README, and the packages. The four packages (OpenGMK 9.8 MB, XaviXEmu 165 KB, OpenSurge 42 MB, Supermodel 31 MB) were fetched here and the four contract classes run on them: 36 tests, 35 passed, 1 skipped, 0 failed. No engine, C# or miniBox change is needed to read or run them.
- **Engine candidate: one commit (#614).** A save names the build it runs on, and a replayed branch gets a new state. The window's own save already names the running core (`RunningCoreIdentity` in `TasMovie.Project.cs`), so that half is not needed here; the engine's MCP save and the branch state written after a replay are not in this fork. It would be a new engine export (`ce_package_core_version`), the MCP save, and TAStudio's branch load - a decision of its own, not part of a cores batch.
- **The rest: 16 commits, the Qt window and its view model.** TAS Studio's roll (#621, #622, #625), the new project's suggestions and compile page (#626, #618), the RAM Watch file drop (#623), the right-click menu (#616), the media maker's text (#619), the Lua Console's separator text (#624), two test-only commits, and the issue-intake rule. Two of them are worth a look in the C# window but are not ports: #622's unbound players (this window shows every player's columns, which is its own choice) and #618's compile bar (this window counts the manifest, so it cannot show "116 of 95", but its bar reads zero while one big module compiles).

### The 21 commits

| Commit | Subject | Verdict |
| --- | --- | --- |
| 9d65d5d5 | feat(cores): OpenSurge joins the official cores (#628) | portable (roster) |
| d14105a9 | feat(cores): XaviXEmu joins the official cores (#631) | portable (roster) |
| 4553f606 | feat(cores): OpenGMK joins the official cores (#604) | portable (roster) |
| ccb542e7 | feat(cores): Supermodel offers Sega Model 2 and Model 1 besides Model 3 (#627) | portable (roster) |
| 29e9bebe | chore(issues): a core request must name the TAS it is for | docs only |
| b2f3de7b | test(ram-watch): the drop test compares paths as paths (#623) | skip (Qt test) |
| 9f8e23b7 | test(vm): three races in the view model tests | skip (Qt test) |
| 30a5942f | docs(design): the issue 626 section is marked as the owner's decision | docs only |
| f6a666f8 | fix(newProject): the core is asked for suggestions again when any file changes (#626) | skip (Qt view model; this window asks again when the files page is left) |
| 8c52c147 | fix(newProject): the compile page counts right, its bar moves and its list follows (#618) | engine comment and Qt; the C# page counts the manifest (see above) |
| a3e0cd42 | fix(tastudio): a key on a device that is not plugged in does not make its player bound (#622) | skip (Qt view model) |
| c49c663b | fix(tastudio): an unbound player has no columns, with no exceptions (#622) | skip (Qt view model; a behaviour choice here) |
| a5384c72 | feat(tastudio): the roll has no columns for a player nothing is bound to (#622, #621) | skip (Qt view model; a behaviour choice here) |
| 6f7ef5c0 | fix(tastudio): the roll scrolls, drags, picks cells, plays on the middle button, Edit shows its keys (#621, #625) | skip (Qt) |
| 20432557 | feat(ram-watch): a .wch file dropped on the RAM Watch window opens (#623) | skip (Qt; this window's RAM Watch already takes dropped files) |
| 5987b981 | fix(new-project): the wizard's last line is red only for an error (#620) | skip (Qt) |
| f11fc5e8 | fix(media-maker): the result text wraps and the buttons stay clear of it (#619) | skip (Qt) |
| 1fc144bd | fix(window): a right click opens the menu unless a machine button holds the right button (#616) | skip (Qt; this window already suppresses it for a bound right button) |
| d691e058 | fix(lua): the Lua Console's Insert Separator text has one key, spelt right (#624) | skip (Qt); the C# context item still says "Insert Seperator", a one-word fix |
| 78c389b1 | test(project): the other-build test closes its project first (#614) | skip (Qt test; it guards #614) |
| d22e1ebe | fix(project): a save names the build it runs on, and a replayed branch gets a new state (#614) | engine candidate |

### The three new cores and Supermodel's two

All packages are x86_64 only except where said; each carries miniBox's `windows/kit/*.qml` (Save Data, Registers), which the C# window ignores and replaces with its own tools.

| Core | Systems | Package | What it needs | Terms |
| --- | --- | --- | --- | --- |
| OpenGMK | GameMaker 8 | nightly-2026-11-21, e8f34d3c, 9.8 MB (game core) | The person's GameMaker 8.0 or 8.1 game (its `.exe`); no firmware. A GameMaker function OpenGMK lacks stops the machine with a sentence naming it | GPL-2.0-only |
| XaviXEmu | XaviX | nightly-2026-11-21, cac105e3, 165 KB | The set's own ROM. Excite Boxing plays; MX Dirt Rebel and IDATEN Jump are accepted but not tried; the 26 sets with motion sensors, sticks, keyboards or a card scanner, and the XaviX 2, are refused with a reason | BSD-3-Clause |
| OpenSurge | Open Surge Engine | nightly-2026-11-21, 2f0e2e70, 42 MB (game core) | Ships Surge the Rabbit's free assets; another game made with the engine is given as a zip; a gamepad is not tried. Software OpenGL costs about 0.37 s of CPU a drawn frame, so it does not play in real time | GPL-3.0 |
| Supermodel | Adds Model 2 and Model 1 to Model 3 | nightly-2026-11-21, 87c38407, 31 MB | The board's ROM sets. Model 2 ran only the core's own test program and Model 1 only a start-up test; no real Model 2 or Model 1 game has been run | as before |

Supermodel now declares miniBox's machine spec 3 (Model 1 crashed under spec 2, where llvmpipe's code generator mapped memory over the picture). This fork's miniBox is ba7cbc54 and its host accepts spec 2 and 3 (`source/host/host.c`), so that is not a blocker; the packages themselves are built on miniBox 3a483f31, newer than the submodule.

### What the fork's contract measured

On 2026-11-21 the four packages were fetched to a folder and the four contract classes were run with `CHIMERA_CORES_DIR` pointing at it: 36 tests, 35 passed, 1 skipped, 0 failed. The skip is the split-name check, which has nothing to ask when no installed package names a system whose roster row is split. `InstalledCorePackagesTests` reads all four packages, their factories, settings, slots, language tables and controllers; `MnemonicUniquenessTests` finds no two controls of one controller with the same movie letter; the roster-drift check compares Supermodel's Model 3 row (the only one this fork has) and has nothing to ask of the three cores the roster does not name yet.

### Proposed (the owner's decision)

- **Take the four roster commits**: three rows, Supermodel's two systems, the README's rows (OpenGMK and OpenSurge under game cores, XaviXEmu in the emulation table), and the four packages in the next core set. Roster 77.
- **#614 on its own**, if wanted: the engine export, the MCP save and TAStudio's branch state. It is not part of a cores batch and it changes what a frontend may ask of the engine.
- **Two one-evening fixes**: the C# Lua Console's context menu still says "Insert Seperator", and the compile bar could be busy until the first module lands, as upstream made it.
- **Not taken**: nothing from the Qt window itself.

### Asked for, not built (2026-11-21)

Three open `core-request` issues, all from before the new rule that a request must name the TAS it is for:

| Issue | Request |
| --- | --- |
| 617 | Legacy PlayStation cores: pcsx-rr, psxjin, mednafen, nymashock |
| 601 | Heroes of Might and Magic II and III (II is fheroes2; III remains) |
| 592 | Unleashed Recompiled and Marathon Recompiled |

### Not proved

No game was played in any of the four here: the contract classes read the packages, and each core's own repository measured gameplay. Model 2 and Model 1 have not run a real game anywhere. OpenSurge's package has not been run at all here, and cannot play in real time in software by its own measurement. The windows the packages carry are ignored by this window, so their Save Data and Registers tools are not exercised.

## The fourth batch: upstream after 1.5.3 (2026-11-22)

Upstream main is 0bad0112 (2026-11-22), six commits after 9d65d5d5, the tip the third batch judged; main was not rebased. The roster is unchanged at 77, so there is no core to fetch or contract-test.

### The short answer

- **Engine candidate: the greenzone budget (#577), one commit.** Running out of memory used to halve the budget until the capture fit - a 20 GB budget became 628 MB in one capture on a computer holding about 13 GB - and Clear Greenzone gave the whole 20 GB back, so it collapsed again. It now fits the budget to what the history held when the allocation failed, keeps that fit for the session (a clear keeps it; setting a different budget replaces it) and warns, when a budget is set or a project opens, if it is above three quarters of the memory the computer can spare. This fork has the earlier budget fixes (`budget_now`, the clear that gives back a halved budget) but not this one, so the collapse is still reachable here. Porting means the engine's fit and the two new calls (`ce_greenzone_budget_advice`, `ce_session_greenzone_held`), plus a C# binding and a status-line warning; the engine's part is the fix.
- **Portable: two Media Maker commits (#633, #637), engine and window.** The engine now refuses an output file that lies inside the folder being packed, before reading anything, and the 4 GiB message names a file that looks like an earlier image and asks for it to be moved out. `ce_media_earlier_images` lists the files of a folder that look like an earlier disc image or archive (.iso .zip .img .7z .rar, or "(Media Maker" in the name; .bin is not on the list), and the window asks before packing when there are any. This window calls `ce_media_make_with` and shows the engine's refusal already; it needs the binding, the question and the new texts.
- **Skip: #635 and the two tests.** Controls of a device that is not plugged in get no column is the Qt roll's model: this window's roll has every player's column and no notion of an unplugged device. That is a behaviour choice rather than a port. The other two commits are Qt tests (a fast-forward timing test and a 5 GiB file test that skips where the filesystem cannot make one).

### The six commits

| Commit | Subject | Verdict |
| --- | --- | --- |
| 0bad0112 | feat(media-maker): ask before packing a folder that already holds a packed game (#637) | portable (engine call and the C# question) |
| 7cbd9da7 | test(vm): the fast forward speed check measures the time that passed, and tries three times | skip (Qt test) |
| 41e2641f | test(media): the 5 GiB file test skips where resize_file cannot make one (#633) | skip (Qt test) |
| bcb8e9d3 | feat(tastudio): controls of a device that is not plugged in get no column (#635) | skip (Qt view model; a behaviour choice here) |
| 4bfc3b17 | fix(media-maker): an old image saved in the folder is named as one, and the file is never written inside the folder (#633) | portable (engine, and the window shows its text) |
| 8c0cdbb9 | fix(greenzone): when memory runs out, fit the budget to what was held, and warn when it is too big (#577) | engine candidate |

### Not proved

Nothing was fetched or run: no package changed, so the 1.5.3 set's contract result stands, and the three engine commits were read rather than built here. Their tests are upstream's (the greenzone fit test, the media maker tests and the 4 GiB message), and the window halves - the greenzone warning and the Media Maker question - do not exist in this fork yet.

## The fifth batch: upstream after 1.6.0 (2026-11-25)

Upstream main is f3aef488 (2026-11-25), five commits after 0bad0112, the tip the fourth batch judged; main was not rebased. The roster is unchanged at 77, so there is no core to fetch or contract-test.

### The short answer

- **Portable: the encode from frame 0 (#639), one fix and its test.** An encode whose first frame is 0 winds the machine by loading the state stored for frame 0. A core whose saved states keep no picture (RPCS3's "Pictures in States") then records the screen that was there before the encode for the first frames. This fork does exactly that: `MainForm.Encode.cs` loads `movie.States.Nearest(0)`, and its comment says "Frame zero always has a state, so this never needs to reboot the core". Upstream now powers the machine on again for frame 0, as Restart does: the project, movie, rerecord count, markers, frozen addresses and settings are given to the new session, the greenzone is written to `encode-restore-<id>.history` and read back, RAM Search's list alone is cleared, and a machine that will not open is retried; if that fails the inputs are saved and the project closed. Porting means a reboot in `BeginVideoEncode` - this fork's `RebootProject` is that act and already says the greenzone does not survive it, and the bindings have `HistorySave` and `HistoryLoad` - the history saved before and read back in `FinishVideoEncode`, before the position state, and the failure sentences. The synthetic core can show a wrong picture for a few frames after a state load (`synth_wbx.c`, chimera#190), so a test can reproduce the fault here. Three upstream details do not map: this fork has no `ce_session_held`, so there is no core-window guard to keep (its tool windows do not hold a frame across calls); its texts are English literals, not 26 language tables; and `RebootProject` tells TAStudio the project was rebooted, where upstream closes the engine silently.
- **Already here: the firmware "sha1s" (f3aef488).** This fork made that declaration in 1.5.3 (`ee0f01a8`) for the ares core's pull request 3, before upstream carried it: `"sha1"` is the dump the core was verified with, `"sha1s"` the others of the same file, any of them is the core's file, and a project pins the exact file it used. Upstream's shape and wording agree; nothing to port, and a package written for either frontend reads in the other.
- **Skip: the number box (9ce0f772).** It is Qt's QML style: a box showing "-1,000" refused "-,000" while a digit was being deleted. This fork's number boxes are WinForms `NumericUpDown`, which takes its text as it is typed rather than refusing it, and the one box that turns thousands separators on is the subtitle frame box. The fault is not here.
- **Skip: the macOS Window menu (d957ec6c)**, which is Qt and AppKit only, **and the Qt view-model test (89ff7b02)**, whose Lua capture count falls from 12 to 11 and whose Windows half skips, both following the encode change.

### The five commits

| Commit | Subject | Verdict |
| --- | --- | --- |
| f3aef488 | feat(firmware): a firmware entry may list other dumps of the same file in "sha1s" | already here (1.5.3, `ee0f01a8`) |
| 9ce0f772 | fix(ui): number boxes show plain numbers, so every digit can be edited | skip (Qt QML; WinForms boxes do not refuse the text) |
| d957ec6c | fix(macos): the Window menu's Move & Resize keys work in every window, not the main one alone | skip (Qt/macOS) |
| 89ff7b02 | test(vm): two checks follow an encode from frame 0 powering on again (#639) | skip (Qt test; the count follows the port) |
| 41a3bfed | fix(encode): an encode from frame 0 starts from a fresh power-on (#639) | portable (the C# encode path, and a test) |

### Not proved

Nothing was fetched or run: no package changed, so the 1.5.3Cores contract result stands, and the encode fix was read rather than built here. Its behaviour is upstream's measurement (a synthetic core showing a stale picture, 10 frames in 233 ms); this fork still loads the state at frame 0.

## The sixth batch: upstream after 1.6.1 (2026-11-28)

Upstream main is 1a7758ec (2026-11-27), nineteen commits after f3aef488, the tip the fifth batch judged: seventeen changes and the two merges that brought in the Node 24 actions and the trackpad scroll. Main was not rebased. The roster is unchanged at 77, so there is no core to fetch or contract-test.

### The short answer

- **Portable, and a batch of its own: #655, the folders stop naming systems.** The owner decided Chimera should not know systems for organising files: one `output` folder (settable in Config > Paths, made on first use), a folder per core inside it (`output/flycast`), and the id is the core's name in lower case with dashes for spaces (`genesis-plus-gx`). The per-system paths and the by-System tab go, the unused Savestates path goes, and the window scale is kept per core instead of per system. The system ids go too: `emu.getsystemid()`, the Platform header of projects and movies, and the SystemID line of `.wch` watch files; a project or watch file that carries them still opens. This fork still makes a path and a folder for every system (`PathEntryCollection` and `ScreenshotAbsolutePathFor(Game.System)`), so the whole of #655 applies. Porting means the paths model and its window, screenshots and Lua's canvas save, the scale setting, a new engine call (`ce_session_core_id`), the project, movie and watch writers and readers, and a migration rule: old per-system settings and folders are ignored and never read.
- **Engine candidate: #660, with the greenzone off a marker or a branch is still a place to go back to.** With TAStudio's Greenzone off, a seek or an edit far behind the machine replays from frame 0. Upstream now stores a pinned marker's frame as a whole state even with the period at 0, offers a branch's own state file to the engine as an external place to restore from (only while the branch's input up to its frame is the movie's, dropped when an edit comes before it), and seeks to the frame after a state rather than the state's own frame. This fork has the pins and `ce_session_greenzone_nearest` but not the external branch states, and nothing stores a pin while the period is 0. Porting means the engine (`ce_session_greenzone_external_add`, capture and pin with the period off, drop on edit), the window's check that a branch still fits the movie, and the seek change - which also alters a greenzone that stores every Nth frame.
- **Portable, small, each with its own window path:**
  - #664: New Project refuses a file whose kind a slot does not take and names the slot that takes it; a closed slot that still holds files says where they go. This fork says the extension is unexpected and adds it anyway ("SAID rather than refused"), and a slot closed by the chosen machine is only greyed with "unavailable with the current files".
  - #658: files added together (Add..., or dropped as a group) go in natural name order, so Disc 2 comes before Disc 10. This fork adds them in the order the picker hands them over.
  - #657: a file stays picked after Remove - the one that took its place, or the last. Up and Down already keep it here; Remove does not.
  - #654: the default hidden columns never hide every control. This fork's `IsHiddenByDefault` has the same `Key ` rule and no floor, so a core whose keypad is all "Key ..." would show no input column.
  - #648: the message line under TAStudio goes when the project changes, and "TAStudio engaged" comes back. This fork sets that line from its own actions and nothing resets it on an open or a close.
  - #659's rule, not its Qt code: a report attaches only a crash note written after the last report was saved, and one from the open project. `IssueReport.FilesToAttach` here takes the newest note and its dump, whatever they are.
  - Node.js 24 for every action (checkout v6, cache v6, upload-artifact v7). This fork's workflows are still on checkout v4, setup-dotnet v4, upload-artifact v4 and stale v9, except publish-core, which is already on checkout v6.
- **Check: #659, a drag ends when the roll scrolls itself.** The Qt roll could go on painting rows while the roll moved under the pointer; this fork's roll is a different control with its own drag painting and its own `ScrollToIndex`, so whether a drag survives the current frame's self-scroll needs looking before it is called portable.
- **Skip: #663** (a core's own windows open again - the whole feature, issue 610, does not exist here), **the trackpad wheel fix** (a Qt diagonal swipe), and **the tests that travel with #657, #658, #660, #661 and #655** (their code is what is ported or not).

### The nineteen commits

| Commit | Subject | Verdict |
| --- | --- | --- |
| 1a7758ec | fix(new project): a file goes only in a slot that takes it; a closed slot says where its files go (#664) | portable, small |
| fc59b5fb | test(branches): a branch loaded in a reopened project keeps the movie's length (#661) | skip (test) |
| fe756e15 | feat(greenzone): with the greenzone off, markers and branches are places to go back to (#660) | engine candidate |
| 828a3886 | fix(cores): a core's windows open again, Export Save Data included (#663) | skip (feature absent) |
| 73d6efac | feat(help): a report attaches only a crash note not reported yet, of the open project | portable, small |
| 886b0674 | test(paths): the canvas-save checks hold on Windows too (#655) | skip (test) |
| b09d5244 | feat(paths): core folder from the core's name; remove the BizHawk system ids (#655) | portable, batch with the two below |
| ceb75d40 | fix(paths): a core's folder is its repository's id; window scale is kept per core (#655) | portable, batch |
| 578fd70f | feat(paths): one Output folder, a folder per core in it, none per system (#655) | portable, batch |
| 47de6249 | test(roll): the roll over TAStudio's own wiring; design log for #659 | skip (test) |
| 57b295fb | fix(roll): a drag that was drawing stops when the roll scrolls by itself (#659) | check |
| 4f4f772e | feat(new-project): files dropped together are added in name order (#658) | portable, small |
| 622c4b28 | fix(new-project): a file stays picked after Up, Down and Remove (#657) | portable, small (Remove only) |
| 918d9d57 | fix(tastudio): the message under TAStudio goes when the project changes (#648) | portable, small |
| 0ea2521b | fix(tastudio): a keypad whose buttons are all named "Key ..." is not hidden whole (#654) | portable, small |
| 1603f93b | ci: every GitHub action runs on Node.js 24, not the deprecated Node.js 20 | portable, mechanical |
| 47255eb2 | fix(tastudio): a touchpad swipe that is not quite straight scrolls the rows | skip (Qt input) |

### Not proved

Nothing was fetched or run: no package changed, so the 1.5.3Cores contract result stands, and every commit was read rather than built here. No port is made by this assessment.

## The seventh batch: upstream after the sixth batch (2026-12-01)

Upstream main is aad05dc6 (2026-12-01), thirteen commits after 1a7758ec, the tip the sixth batch judged. Main was not rebased. The official roster is 78 cores, up from 77: mGBA joins for the Game Boy Advance, Game Boy, Game Boy Color and Super Game Boy.

### The short answer

- **Portable: mGBA, one core.** A row in `official-cores.json`, a row in the README's emulation table, and the package in the next cores set. The package is nightly-2026-11-29 (1db6d537), 557,185 bytes for x86_64. It passes this fork's package contract here: 26 tests, 26 passed, 0 failed. It is not in the 77-row roster nor in the 1.5.3Cores set, and the roster is the owner's to change.
- **Ported (2026-12-01): #698, the report names the system and the renderer.** The report form asks for the renderer only among the changed settings, so a core at its default renderer has no renderer line. It should always have a System line (the package's own name for the system, with its id when that differs) and a Renderer line (the setting the package names "renderer", at its default too). The C# window already knows both: the engine's `SystemName` (from `ce_session_system_name`) and `SystemId`, or the package's `SystemNameOf`, and the declarations in `WaterboxSettingsBase`. The work is `IssueReport`, `VersionReport`, the call in `MainForm.Events.cs`, tests, and the `System` field in `.github/ISSUE_TEMPLATE/bug_report.md`; `docs/history/issue-intake.md` is a record and is not rewritten.
- **Portable, the C# window: #697, a screenshot keeps the shape the picture is shown in.** `MakeScreenshotImage` saves the machine's pixels as they are, so a core whose pixels are not square is saved too wide (an Amstrad CPC at 768x272 instead of 768x576 at 4:3). The port must take the shape the C# display uses, including its own aspect choices (`DispFixAspectRatio`, `DispManagerAR` and the virtual size), keep one side at the machine's pixels and grow the other, and leave the crop out. Capture OSD, Screen Raw to Clipboard, the bug report's picture and the MCP server's picture are unchanged; `client.screenshot` goes through the same `TakeScreenshot` and changes with it.
- **Portable, the C# window: #682 and #690, undo and redo in RAM Watch, and separators.** This fork's `WatchList` keeps no history, so the port is not a menu port: the list must keep itself after each change (add, remove, edit, duplicate, split, move, sort, separator, paste, purge, new list, open, append), 500 at most, with the file it was in, and never write that to the `.wch` file. The port adds an Edit menu with Undo (Ctrl+Z), Redo (Ctrl+Y and Ctrl+Shift+Z), Copy, Paste and Select All. A separator's row is still cut by the column lines, and Edit Separator starts empty: the C# `InputPrompt` sets no `PromptText`. The fix is to draw a separator's row without the column lines and to start the prompt from the first picked separator's `Notes`.
- **Ported (2026-12-01): #692, a Delete button for the branch list.** The branch panel has Add, Add with Text, Update, Jump, Undo and Load, and removal only in the context menu and on Alt+Delete. The button is the last one under the list, with Markers' Delete picture, and removes every picked branch. The C# undo keeps one branch in `_backupBranch`, so deleting several and bringing them all back needs the undo to grow; otherwise the button removes all and the undo brings one back.
- **Portable, a C# change only: #696, the recovery copy is written off the run loop.** `ProjectRecovery.Tick` runs on the run loop and writes the whole movie there, so a long movie stops the machine for a growing time. Upstream copies the project on the machine's thread and writes the copy on another. This fork's project is the C# `TasMovie`, so the engine's new `ce_project_copy` is not needed: the port copies the movie's data on the loop and writes it on a thread of its own, with waits before the recovery folder is deleted, a journal is started, the project is saved, and before and after the work is kept. The other half of upstream issue 696, the state history, is not in this commit.
- **Ported (2026-12-02): #693, each MCP call on a thread of its own.** Taken with the owner's agreement for the one new export, `ce_mcp_cancelled`. `chimera-mcp` answers what is not a tool call at once and runs each tool call on a thread of its own, so a slow call holds nothing after it; the agent's program can cancel a call, which the window stops between two frames; a call behind one that has run ten seconds, or that has waited twenty-five, is answered "busy"; and a call that carries a progress token says it is still running. The link to the window gained a thread of its own for the pipe, a number for each connection and a map of the answers, and the pipe gained the Windows fix: a read is cancelled by the thread that owns the connection, not by whichever thread happens to end. The stop is asked in `MainForm.Mcp.cs`, at `seek`, `advance_until`, `capture_series` and `run_lua` with frames, this fork having no `search_steps`, `diff_memory` or `try_input`. Taken with it: the follow-up `7fc83089`, which stops a call failing when the link reaches the window again at once.
- **Ported (2026-12-01): #691, get_input and set_input say whether the game read its input.** Taken with the owner's agreement, since it adds two exports (`ce_session_input_read`, `ce_session_input_forget`). The engine notes the core's lag answer after every frame it runs, a seek's replay too, and forgets it from an edit on; `get_input` has `polled` (true, false for a lag frame, or null when not known) and `set_input` has `polled` and `polled_before`. It is not upstream's port line for line: this fork has no `staleFrom` or `editedFrom`, and its window edits the movie in C# rather than in the engine, so the engine's own edits forget where it invalidates the history and TAStudio tells the core where its notes stop being true after a person's edit or a branch load.
- **Already here: the TAS Studio fixes of c784f7b4 and #689.** The C# roll receives the arrows, Page Up and Down, Home and End itself, so a bound control does not take them (672). `AxisSpec.MaxCharacters` already counts the minus of -32768 (673). The analog editor sets each typed digit and Enter ends it (676); only how a number sits in a picked cell is worth a look, since the C# roll draws that cell itself. A C# branch is made at once, in the frame the person pressed the button in, so its number does not tick (679). The controller window builds its players from `ControllerDefinition`, which holds only the controls the machine has, so it already lists what is plugged in (677). A C# drag is one batch: `MouseButtonHeld` and `_batchEditing` collect the frames and `FrameEdited` runs once on mouse-up, so the machine goes back once (689).
- **Skip: #688.** This fork stores a branch as an engine state file and shows the frame that state draws; it keeps no note with a picture for a branch, so there is no stored picture to bring back at the wrong size.
- **Done (2026-12-01): the third-party core list.** `third-party-cores.json` and the README list the cores published outside the official roster: UnrealSpeccyP, Gens-Rerecording, NP2kai, ZX-Poly and SRB2. Eden is not listed (owner, 2026-12-01). Nothing reads the file to download or check a core. The view-model test's time limit is still upstream's test.

### The thirteen commits

| Commit | Subject | Verdict |
| --- | --- | --- |
| aad05dc6 | feat(help): bug reports always name the system and the renderer (#698) | ported (the C# report) |
| bdc238ae | feat(mcp): get_input and set_input say whether the game read its input (#691) | ported (two new exports, and the window's edit hook) |
| 97f7f566 | fix(mcp): a slow or failed call no longer holds up the calls after it (#693) | ported (the server, the link, and the window's ask) |
| 24da938a | fix(recovery): the copy kept against a crash is written on a thread of its own (part of #696) | portable (a C# change here) |
| dbdaf79e | fix(screenshots): a screenshot is saved in the shape the picture is shown in (#697) | portable (the C# screenshot path) |
| dcae9da1 | feat(tastudio): the Branches panel has a Delete button, as Markers has (#692) | ported (the undo now puts several back) |
| ddbf0a32 | test(view models): the test may take up to 600 s, not 300 | skip (test) |
| 1c7ad86a | feat(ram watch): undo and redo in an Edit menu; separators span their row and keep their text to edit (#682 #690) | portable (the C# list has no history) |
| 3b7975a0 | fix(tastudio): a drag over many frames goes back once, not a frame at a time (#689) | already here (a C# drag is one batch) |
| 03ab1239 | fix(branches): a branch's picture is shown at the size the machine's frames are (#688) | skip (no stored branch picture here) |
| 69320423 | docs(cores): list ZX-Poly, CloakTheLurker's core, as a third-party core | done (the third-party list, without Eden) |
| 225854f0 | feat(cores): mGBA joins the official cores, for the Game Boy Advance, Game Boy, Game Boy Color and Super Game Boy | portable (roster, README and the next set) |
| c784f7b4 | fix(tastudio): roll keys when bound, analog minus sign, Enter sets a value, branch frame, controller window lists the machine's controls (#672 #673 #676 #677 #679) | already here (one drawing check) |

### The new core

| Core | Systems | Package | What it needs | Terms |
| --- | --- | --- | --- | --- |
| mGBA | Game Boy Advance, Game Boy, Game Boy Color, Super Game Boy | nightly-2026-11-29, 1db6d537, 557,185 bytes (x86_64) | a BIOS dump for the model, unless the core's `bios` setting is turned off; the package asks for `gba_bios.bin`, `gb_bios.bin`, `gbc_bios.bin`, `mgb_bios.bin`, `agb_bios.bin`, `sgb_bios.bin` and `sgb2_bios.bin` | MPL-2.0 |

### Not proved

#698, #692, #691 and the third-party list were taken on 2026-12-01, and #693 on 2026-12-02; the design log records what was measured. The other commits were read, not built, and #697, #696 and #682/#690 are not ported: their behaviour is upstream's measurement on their machines. The mGBA package was fetched and the contract classes run on it: 26 tests, 26 passed, 0 failed. The installed test folder held a `libchimera.dll` from 2026-11-15, before `ce_session_greenzone_held`, which the package asks for, so the first run failed to load it; the Windows engine was rebuilt and the test folder's DLLs refreshed, and the same run then passed. The aarch64 package was not fetched, no game was run, and the core was not added to the roster or to a cores set. The package's own `windows/` QML is ignored by the C# window, as before, and its own tools remain.

## The eighth batch: upstream after the #693 port (2026-12-03)

Upstream main is 0d5c0897 (2026-12-03), thirty commits after 7fc83089, the tip the #693 port ends at (the seventh batch's table stops at aad05dc6; #693 and its follow-up were ported on 2026-12-02). Main was not rebased. The official roster does not change: upstream's is 78 cores, and no commit here touches `official-cores.json` or the README's table (this fork's file is at 77, mGBA not having been added here). The miniBox submodule moves from 3a483f3 to c4b8f14, two commits: the kit for a core's own Lua functions (e694c17c) and Export Save Data as a zip (26276f22). This fork has no `languages/` folder, so the 26 language files those commits change have no counterpart here.

### The short answer

- **Engine candidates: one commit.** Export Save Data as a zip that a save slot can open (26276f22) changes what a save slot holds, so it is the owner's to decide and was not ported.
- **Ported (2026-12-04): three commits.** de5e199d (a long greenzone no longer slows Windows down: a body of 64 KB or more comes from `VirtualAlloc`, and each thread keeps the zstd streams and buffers it packs, unpacks and merges with), baf4b474 (a branch asked for while an edit waits is caught up first, and one taken from outside the window keeps its input alone), e040f65d (a saved history keeps no state from the machine changed outside its movie: the session records the first frame a write or a state load changed it, a saved history drops the states from there, the movie's own state loads are a new pair of engine calls, and a branch made after the change keeps no state). Four new exports: `ce_session_changed_at`, `ce_session_domain_write`, `ce_session_load_movie_state`, `ce_session_movie_state_load_file`. This fork's window drives the machine with `ce_session_frame_advance`, not upstream's `ce_session_movie_at`, so the frame recorded is the session's own `machineFrame` and a caller's state load marks the frame the next stored state is taken on. 26276f22, Export Save Data as a zip, was not ported.
- **Already here or not applicable: six.** The seek past the movie's end already authors its new frames from what is held (5face1b7, ed26ac49). The frame-advance mute is computed per frame, not latched (f0d7aca3). The locate-files wait is a modal dialog here, so no other project can be opened during it (91808db2). This fork has no core windows (3a0f5da6). Project Settings already puts the old settings back and boots them (e8a01d27, in part).
- **Ported (2026-12-03): twelve commits.** 2568b620 (the hash cache keeps no hash of a file written within a moment), 3cf4f650 (a branch's state is chosen by the input each row gives the machine, not by its text), 4682397a (a saved history keeps the movie's fingerprint and is dropped when it does not match), e694c17c (a core declares Lua functions of its own, called as `core.<name>`: the engine's declarations, calls and answers, the window's `core` table and its entries in the Lua Functions List and `lua_functions`, the synthetic core's six functions, the witness legs, and `publish-core.sh`'s check), 9ccec5a8 (a restart with changes not saved asks Save, Don't Save or Cancel first, titled by what restarts the machine, and a save that wrote nothing - a cancelled Save As - stops the restart; the journal was already begun before a restart by `KeepWorkSafe`, so its engine half had nothing to add), 903ba2a8 (a project with no game file is named after its game, else its core), 059efa81 (a report's zip holds the project's save data; da1c6c0c needed nothing, the report taking each file's name with `Path.GetFileName`), 94cdefba (a lost sound device is looked for until one opens), eb6db6d3 (Tools > TAStudio brings the window back), e4af7c2e (the Media Maker's Browse and Save as open in the ROM folder set in Paths) and 8997b002 (Export Core Log offers its file in the core's folder of Output, made as the dialog opens). The five window ports are one commit: their changes meet in the same files (`TAStudio.cs`, `MainForm.Events.cs`). 0277a9fe is this fork's own: two C# hash tests wait the cache's 2 s. 26276f22, Export Save Data as a zip, was not ported.
- **Skip: eight.** Qt and QML changes, and tests: the list rows and the scroll bar (0d5c0897), the New Project firmware headings and their resizing (ae24a033, e9396f17), the captured mouse past the picture's edge (16627896), and four tests (5781799e, 0bec66c7, 2f56c1d5, a15d5c0a). The last one only moves test points in the pipe for a Mac, which this fork does not build for.

### The thirty commits

| Commit | Subject | Verdict |
| --- | --- | --- |
| a15d5c0a | test(mcp): the test of reaching the window again works on a Mac | skip (test points; no Mac build here) |
| 4682397a | fix(history): a project's stored states are dropped when its movie is different | ported (the id's movie hash; the Qt status line is not) |
| ed26ac49 | fix(tastudio): a seek past the movie's end no longer adds an empty frame before it plays | already here (the C# authors past the end) |
| 903ba2a8 | fix(projects): a project with no game file is suggested under its core's name (#705) | ported (`MovieService.ProjectName`, the Save As name and both titles) |
| 3a0f5da6 | fix(core windows): a file a core's window saves starts in the core's output folder (#717) | not here (no core windows) |
| 16627896 | fix(qt): with the mouse captured, its movement goes on past the picture's edges (#703) | skip (Qt window) |
| f0d7aca3 | fix(sound): letting go of frame advance always ends its mute | not here (the mute is per frame) |
| 94cdefba | fix(sound): a lost sound device is opened again | ported (`SoundDeviceRetry`, and the output that keeps trying) |
| 2f56c1d5 | fix(tests): the lost sound device test is no longer run on Windows | skip (test) |
| 059efa81 | fix(help): a bug report's zip holds the project's save data (#719) | ported (`IsSaveSlot` and the session's save files) |
| 91808db2 | fix(projects): opening another project ends the wait of the one waiting to open | not here (the C# wait is modal) |
| e4af7c2e | fix(media maker): Browse starts in the ROM folder set in Paths (#702) | ported (`BrowseFolder`, and the Media Maker's two dialogs) |
| e9396f17 | feat(new project): the firmware page's columns resize and show cut names whole (#706) | skip (Qt) |
| da1c6c0c | fix(help): a report lists save files with the system's own separators (#719) | already here (the report takes each file's name with `Path.GetFileName`) |
| baf4b474 | fix(branches): a branch made as an edit comes keeps a state of its own movie | ported (one export; the catch-up, the refusal and the witness leg) |
| 3cf4f650 | fix(branches): with the greenzone off, a branch's state is used by its input | ported (one export; `OfferBranchStates`) |
| e040f65d | fix(history): no stored state is kept from a machine changed outside its movie | ported (four exports; the write and state-load paths, the branch guards, `LoadMovieState*` and the witness leg; no core windows here, so no window-request half) |
| eb6db6d3 | fix(tastudio): Tools > TAStudio brings TAStudio back, however it was lost (#704) | ported (`WindowPlacement`, the Tools item and the restore) |
| 26276f22 | feat(save data): Export Save Data names its zip after the game and the time, and a save slot opens a zip (#716) | engine candidate and portable (the owner's) |
| 9ccec5a8 | fix(projects): a restart with changes not saved asks to save them first | ported (the window's four restart paths ask, titled by what restarts; a cancelled Save As stops the restart; `KeepWorkSafe` already began the journal) |
| e8a01d27 | fix(projects): new settings that do not start put back the ones the project had | already here in part (the fallback is here) |
| 5face1b7 | fix(tastudio): a seek past the movie's end adds its new frames from what is held | already here (issue 95's rule) |
| e694c17c | feat(lua): a core declares Lua functions of its own, called as core.<name> (#711) | ported (the engine, the window's `core` table and its list entries, the synthetic core and the witness legs; this fork has no texts table, so a `help` is plain words, and the 26 language files have no counterpart) |
| 2568b620 | fix(engine): a file hashed within a moment of being written is not taken from the cache | ported (the cache rule; two window tests wait 2 s) |
| 0bec66c7 | test(new project): the large-file step picks a file that was not written a moment ago | skip (test) |
| 8997b002 | feat(core log): Export Core Log starts in the core's own folder of Output (#722) | ported (`CoreLogDialogDir` and the folder it makes) |
| ae24a033 | fix(new project): the firmware headings end where the table does (#723) | skip (Qt) |
| 5781799e | test(core log): the test reads the dialog's folder on every system (#722) | skip (test) |
| de5e199d | fix(history): a long greenzone no longer slows Windows down (#718) | ported (`bigBlockNew`/`VirtualAlloc` and the thread `Scratch`) |
| 0d5c0897 | fix(lists): a list's rows end where its scroll bar begins (#724) | skip (Qt) |

### The engine candidates

**de5e199d, a long greenzone no longer slows Windows down (#718).** On Windows the heap took longer to hand out a history body the more bodies the history held: upstream measured a frame's delta going from 0.15 ms to 4.94 ms over 200,000 frames, and the machine's thread waiting 31.5 s for merges in the last 20,000. The fix has two parts: a body of 64 KB or more comes from `VirtualAlloc`, not the heap, and each thread keeps the zstd streams and buffers it packs, unpacks and merges with. This fork's history is its own implementation (it packs on a thread, spills to a file, and holds bodies in a vector with the `NoInit` allocator), but both seams are here: `NoInit::allocate` calls `::operator new`, and every restore and pack makes its zstd stream. The Windows measurement is upstream's; nothing was measured on Windows here. Ported on 2026-12-04: `bigBlockNew` and `bigBlockDelete` are a `VirtualAlloc` region on Windows and the C heap elsewhere, `NoInit` allocates through them, and `Scratch` keeps the zstd streams, the merge buffers and the pack frame between bodies; the design log records what was measured.

**4682397a, a project's stored states are dropped when its movie is different.** A saved history was checked against the machine but not against the movie, so after a row was changed outside Chimera, seeks went on from the old movie's states. The fix writes a fingerprint (SHA-1) of the whole movie's input with the states, and drops them when it does not match; a file from an older Chimera has none and is dropped the first time. The fork's `ce_session_history_save` and `_load` take exactly the signature this commit changes (path and machine id), and `TasMovie.SaveGreenzoneTo` has the movie at hand. It changes three existing exports' signatures, which this fork has done before, but it is a file-format change.

**e040f65d, no stored state is kept from a machine changed outside its movie.** A memory, bus, property or register write, a state a script or an agent loaded, or a core window's command changed the machine in a way the movie does not hold; the states after it were saved and used as the movie's. Upstream records the first such frame and drops the saved states from there. The fork has `ce_session_greenzone_invalidate` for timeline changes, and its MCP uses it for an edited movie, but the write tools (`write_memory`, `set_property`, `set_register`) only set `wroteMemoryAt` and never invalidate: a saved history keeps states from after an agent's write. The fork has no `ce_session_changed_at`, and its state loads do not distinguish the movie's from a script's. Ported on 2026-12-04: `changedOutsideMovie` on every write path, a new `ce_session_domain_write`, the movie-state pair of loads, `IStateHistory.ChangedAt`, the branch guards and the witness leg `M:mcp:window:history`. The core-window half has no counterpart here, and the frame recorded is `machineFrame`, because this window drives the machine a frame at a time.

**3cf4f650, with the greenzone off, a branch's state is used by its input.** `TasMovie.OfferBranchStates` compares each line as text: `branch.InputLog[i] == GetInputLogEntry(i)`. Lines under columns in another order are the same input but compare unequal, and the same lines under other columns compare equal though the input differs. Upstream adds `ce_session_input_divergent_point`, which compares by the input each row gives the machine, and uses it here. One new export and one call site.

**baf4b474, a branch made as an edit comes keeps a state of its own movie.** The movie changes before the machine has played the edit, so a branch asked for in between kept a movie with the edit and a machine without it. Upstream adds `ce_session_edits_waiting`, and the machine plays what it owes before the branch's frame. Ported on 2026-12-04: `ce_session_edits_waiting`, `CatchUpBeforeBranch`, `SaveBranchState`'s refusal and the witness leg `E:edits-past`.

**2568b620, a file hashed within a moment of being written is not taken from the cache.** The cache remembers a hash by path, size, modified and change times, volume and index. A system stamps those times in ticks (about 16 ms on Windows, 2 s on FAT), so two versions of a file of one size written within a tick look the same and the second gets the first's hash. The fix remembers a hash only when the file's change time (modified where it has none) is 2 s or more before the read. The cost, accepted by the owner upstream, is that New Project rereads a file picked within 2 s of being written. The fork's `sha1.cpp` has the cache and the identity check and no such rule, so the bug is here.

**e694c17c, a core declares Lua functions of its own (#711).** A package would list `luaFunctions` in `waterbox.config` (name, help key, arguments, returns, writes, example), scripts would call `core.<name>`, and Chimera would check each call and each answer against the declaration. It adds five exports and two optional exports a core answers through (`FunctionRequestBuffer` and `FunctionRequest`), the miniBox kit `waterbox_functions.h`, `run_lua` and the Lua Functions List, `chimera-run --call-function` and `--check-functions`, and a `publish-core.sh` check. It changes what a core package may declare, which this repository's rules put to the owner, and it moves the miniBox submodule.

**26276f22, Export Save Data names its zip after the game and the time, and a save slot opens a zip (#716).** The fork already exports a zip, named `{game} (save data).zip`. Upstream always writes a zip, including for one file, suggests `{game} {date}.zip`, and - the larger half - opens a zip put in a save slot, with the project recording it and the engine's project check and New Project taking it. It needs the miniBox kit commit 28de8e7 and changes what a save slot may hold, so it is the owner's.

### The C# window fixes

- **903ba2a8.** `SuggestedTasProjName` is `Game.FilesystemSafeName()` alone, and TAStudio's title is `CurrentTasMovie.Name`; a game core's project with no game file has neither. Upstream's rule is title, else the file's name, else the game's, else the core's.
- **059efa81 and da1c6c0c.** `IssueFilesOfThisSession` lists the project, the crash copy and the core log, not the save files the project found. Upstream adds every slot whose id starts with `save` to the report's zip and counts them against the 25 MB warning. da1c6c0c is its Windows half: the engine joins such a file to the project's folder with `/`, and the list needs the system's separators.
- **94cdefba.** `OpenALSoundOutput.ResetToDefaultDeviceIfDisconnected` already reopens the system's device once when `ALC_EXT_disconnect` says it is gone. Upstream tries the device chosen in Config > Sound first, then the system's, once a second until one opens, and says once on standard error. The C# already has the extension loaded, so the rest is small.
- **eb6db6d3.** Tools has no TAStudio item: only "Show TAStudio >>" while TAStudio is hidden. Upstream adds the item and brings the window back from minimized or off the screens, raising it and giving it the keys.
- **9ccec5a8.** Ported: the window's four restart paths - System > Reboot Core, its hotkey, the core log's reboot and Project Settings - ask `Tools.AskSave` with the name of what restarts the machine, the box's title comes from `SaveQuestion.Caption`, and a Save As whose picker was closed wrote nothing, so `SaveQuestion.WroteTheFile` stops the restart. The tools' `AskSaveChanges` takes the name as an optional parameter. `RebootCore` itself, which a script or the MCP server reaches, does not ask. `RebootProject` already called `KeepWorkSafe()` before the machine goes, which is upstream's journal half.
- **e4af7c2e.** Ported: `PathEntryCollection.BrowseFolder` answers the ROM folder set in Paths, or the nearest folder above it that is there, and "" otherwise so the dialog opens where it was last used; `MediaMakerForm` takes it and gives it to the folder picker and to Save as... with nothing named. The fork's dialogs remember their own last folder, which is what upstream passes "the last pick" for.
- **8997b002.** Ported: `MainForm.CoreLogDialogDir` answers `OutputForCore` and makes it as the dialog opens; with no core open it is Output itself. The rest of that commit is the core log's questions moved into a QML window with its own test, which this fork does not have.

### Already here, or not here

- **5face1b7 and ed26ac49, the seek past the movie's end.** `TAStudio.IToolForm.UpdateBefore` authors a frame past the end from `MovieIn` when `WasRecording`, else from the sticky source and the autoholds, which is issue 95's rule; the comment says as much. `GoToFrame` loads the nearest state and plays on, so a state stored at the end is loaded and nothing is replayed, and the next frame past the end is authored rather than empty. The Qt view model's own parts (Turbo seek's one-by-one new frames, a branch's Jump To) have C# counterparts in `GoToFrame` and `IsTurboSeeking`; I did not run a seek past the end to see the frame.
- **f0d7aca3.** The mute is not latched: `MainForm.cs` sets `atten = 0` on each frame while `_runloopFrameAdvance && Config.MuteFrameAdvance`, and letting go clears the flag, so a rewind cannot leave it on.
- **91808db2.** `ProjectResolutionForm` is shown modally, so no script, agent or second start can open another project while it waits.
- **3a0f5da6.** This fork has no core windows; the core package's `windows/` QML is not read.
- **e8a01d27.** `ApplyProjectSettings` already changes the settings, reboots, and on a failed boot puts the old settings back and boots them again. Upstream's extra cases - a file the new settings need not found, and settings a core applies by a script - are not shown to exist here.

### Not proved

2568b620, 3cf4f650, 4682397a, e694c17c and 9ccec5a8 were taken on 2026-12-03, and de5e199d, baf4b474 and e040f65d on 2026-12-04; the design log records what was measured for each; the rest of this section is a reading of the thirty commits against this fork's files. The Windows numbers in de5e199d, and the tick and FAT cases in 2568b620, are upstream's measurements. The C# verdicts for the commits not ported name the code path each one turns on; none of their behaviours was reproduced here. The four Qt-only commits and the four tests were read, not run. de5e199d, baf4b474 and e040f65d were run on 2026-12-04: the engine suite is 27 of 31 (two filesystem failures and two timeouts that the `/mnt/c` share gives it; both timeouts pass from ext4), the witness is 124 ok and 1 failed (`E:core-working`, the share's compile cache, before and after this work), the interface tests are 1341, 0 failed and 25 skipped, and both engine builds compile. The Windows timing that de5e199d is for was not measured on Windows here. No package was fetched, no core was built, and the roster and the cores sets are untouched. 26276f22 and 8f57bff6 were not ported, the owner having asked for the rest.

## The ninth batch: upstream after the eighth (2026-12-07)

Upstream main is 0effb5f3 (2026-12-07), 22 commits after 0d5c0897, where the
eighth batch's table stops. The oldest of them, 8f57bff6, is the commit the
owner asked to leave out on 2026-12-04; the other 21 were not seen before. Main
was not rebased.

Upstream's roster grows by two cores - UZDoom, for Doom mods that need GZDoom or
UZDoom, and QEMU, an IBM PC compatible - and the MAME Home Systems row gains the
Funtech Super A'Can. This fork's roster was at 77 where upstream's was 80: the
roster is the owner's, and mGBA was never added here either. The miniBox
submodule moves twice upstream, from c4b8f14 to 8408b3a, four commits: the
aarch64 return-address fix that is the half of 8f57bff6 living in miniBox, the
machine spec that check-wbx now refuses, and two tests. This fork's submodule
was at c4b8f14 when this was written and held none of the four; the bump to
8408b3a landed on 2026-12-07, and docs/history/design-principles.md says what
was measured for it.

### The short answer

- **Engine candidates: none.** All five are in, on 2026-12-08: the MCP pipe's
  client counting any bytes as proof the window is alive (71ec5a7b), a greeting
  answered by another client (0ee48179), a call held up for ever behind its own
  send and a send that never gave up on a Mac (6f624b10), and `polled` becoming
  an option (#709, ad2ac067), which this fork had taken as always given with
  the #691 port. `docs/history/design-principles.md` has what was measured.
- **Window candidates: none.** The two left on 2026-12-07 are in: the
  core-stopped text (143b6de5, #745) and the four C# issues of 039e9f0d (#733,
  #736, #738, #739). `docs/history/design-principles.md` has what was measured
  for them.
- **Not here or skipped: four.** The Qt menu's own window, the per-frame
  hand-over of what Lua drew (this window draws in process), the counters over
  the picture (this window's frame counter reads a stored frame and the lag count
  is the core's), and the MCP agent's `resume` tolerance (the answer still lands
  on frame 10 here).
- **Already here: two.** The firmware entry that takes any file of its size
  (e5b5612e, ported as 22280bbc) and the MAME Home Systems row (f269f7f6, ported
  as 60d0a904).
- **The owner's: none.** The UZDoom and QEMU roster rows were added on the
  owner's word in f565bfb0, and the roster's third new row, Odin (66c9c363), in
  the commit after this reading (see "Odin joins the roster" below).
- **Submodule: one.** d4278682 moves miniBox to 8408b3a, and a bump there
  carries 8f57bff6's aarch64 fix with it, the fix the owner asked to leave out
  on its own.
- **Now in: 8f57bff6**, which the owner had asked to leave out: its miniBox
  half came with the bump to 8408b3a that the owner then asked for, and this
  fork's `docs/porting-a-core.md` carries the paragraph for a core author.

### The twenty-two commits

| Commit | Subject | Verdict |
| --- | --- | --- |
| 0effb5f3 | feat(project): the copy kept against a crash is a setting and writes only what changed (#746) | in (C#: the setting, the two files a copy holds, and the recovery that reads them) |
| e37cb847 | fix(qt): a menu's own window is opaque, drawn as the main window is (#687) | skip (Qt) |
| d4278682 | build(minibox): check-wbx refuses a machine spec the host cannot see | in (c5591597: the submodule is at 8408b3a) |
| 6f03d612 | test(mcp): resume's answer may already be a frame or two on | not needed here (the answer is still frame 10) |
| 143b6de5 | fix(ui): The core stopped shows the core's last lines cleanly (#745) | in (C#: the lines, the capital and the codes; RawReason keeps the sandbox's) |
| 25ab564f | docs(cores): the UZDoom core, for Doom mods that need GZDoom or UZDoom (#694) | in (f565bfb0: the row in the roster and the README) |
| 3a82b894 | fix(project): the copy kept against a crash no longer copies an unchanged movie and its branches (#744) | in (d448ccaf: the engine stamps, the shared text and the C# skip) |
| b86d4642 | fix(ui): the game no longer waits for the window when no script drew anything new (#726) | not here (this window draws in process) |
| 496a47da | fix(ui): the counters over the picture cost the same on a long movie (#734) | not here (a stored frame and the core's own lag count) |
| 039e9f0d | fix(window): ten window issues: layout, numbers, menus, Turbo seek, branch names, no-core note (#729 #733 #736-#743) | partly: #733, #736, #738 and #739 are in; six are Qt |
| 4adf66f7 | docs(cores): the QEMU core, an IBM PC compatible (#728) | in (f565bfb0: the row in the roster and the README) |
| fc5bf53d | feat(mcp): choose which tools an agent may use (#732) | in (the engine's list, the refusal and the change note; the C# Choose Tools dialog) |
| f269f7f6 | docs(cores): the MAME home-systems core runs the Funtech Super A'Can (#640) | already here (60d0a904) |
| 0fb70702 | test(history): the check on where merged states are freed leaves room for the other helpers (#727) | not needed here (the check is of the merge thread, which this fork does not have) |
| 6c75cc45 | feat(mcp): get_input and set_input give 'polled' only when asked (#709) | in (ad2ac067: `with_polled`, the descriptions, the agent's checks) |
| e5b5612e | feat(firmware): a firmware entry may take any file of its size and name its known dumps (#725) | already here (22280bbc) |
| 864d5d20 | fix(mcp): a send gives up after 5 seconds by the clock, also on macOS | in (6f624b10: the five seconds timed by the clock) |
| 64b3a490 | fix(mcp): no call waits for ever, and each greeting starts on a new line | in (6f624b10: the lock let go, the drop, the new line; `engine_mcp_partly_sent` added) |
| 8e2971ad | fix(mcp): a client takes only the answer to its own greeting | in (0ee48179: the ids, the two-ends check, the tests) |
| 9dec41d1 | fix(history): a long seek slows down less as it goes (#727) | in (041a26d6: the band, the block size and the test; the merge-thread part is not here) |
| b3863372 | fix(mcp): a client knows the window has written only from a whole line of it | in (71ec5a7b: only a whole line counts as heard, and the tests) |
| 8f57bff6 | fix(cores): an aarch64 core no longer saves different states from run to run (#721) | in through miniBox 8408b3a (the owner asked for the bump on 2026-12-07, overtaking the exclusion) |

### What the larger commits changed

- **b3863372, 8e2971ad, 64b3a490 and 864d5d20, the MCP pipe: in.** This fork's
  `local_pipe.cpp` was the code they fix: `heard` was set by any bytes read, and
  a send waited `poll(..., 5000)` per write. Only a whole line now counts as the
  window having written, and a line said to be another client's does not; the
  five seconds are timed by the clock, since a FIFO that says it has room and
  does not spins on `poll` (macOS; this fork's Linux code takes the same change);
  every greeting carries a random 128-bit id that the window gives back, and a
  client checks that both of its pipe ends lead to the same Chimera;
  `chimera-mcp` keeps reading while it sends, a connection whose answer cannot
  be sent whole is dropped, each greeting begins on a new line, a call is logged
  as answered only when its answer went whole, and the window runs no call that
  comes before its connection's greeting. The greetings' checks are in
  `test_mcp`; the part-sent ones are `engine_mcp_partly_sent` (test_mcp
  --partly-sent), a test of their own so that `engine_mcp` stays under the 30 s
  limit. Upstream's `engine_mcp_greetings` was not made a test of its own here.
- **9dec41d1, a long seek.** Three costs that grew with the history: the band of
  a frame worked out from band 0 with a division at every band (one division
  now), bodies of a few dozen KB still from the C heap on Windows (16 KB or more
  now, where de5e199d set 64 KB), and the two bodies a merge replaces freed on
  the machine's thread (the merger frees them now). Which frames are kept does
  not change. Upstream measured 2,512 s against 2,531 s over 387,320 frames on
  Linux and merges of 3.8 to 5.1 ms against 4.2 to 7.4 on Windows. The merge
  thread is not here, so 0fb70702, the test that asks for three quarters of the
  merged bodies to be freed elsewhere instead of all but 4, has nothing to
  adjust.
- **6c75cc45, polled only when asked: in.** As the owner decided upstream on
  2026-12-02: `get_input` and `set_input` take `with_polled`, off when left out,
  and the answers without it are what they were before #691. This fork's
  `mcp.cpp` gave `polled` every time and had no `with_polled`; the port changes
  that, and the witness agent's checks, which now ask for the lists where they
  read them. The descriptions also say a lag frame is whatever the core calls
  one, with Dolphin as the example in `docs/mcp-server.md`.
- **3a82b894, the crash copy's movie.** The engine stamps every change of a movie
  (`ce_movie_log_changes`, `ce_session_movie_changes`), the movie and branches go
  into the copy only when they changed, and a copy shares their text rather than
  copying it. Upstream measured 250 MB and 70 to 190 ms a copy for a
  1,099,041-frame movie with 16 branches, and 24 ms after. Both exports and the
  C# half are in (d448ccaf): a copy now puts the movie and the branches in only
  when they changed, and the copy shares their text.
- **fc5bf53d, choosing the tools.** A list of the server's 54 tools with a tick
  box each; an unticked tool is not listed to an agent and a call of it is
  refused with where to turn it on; the list is sent again when it changes
  (`notifications/tools/list_changed`). It is in: the engine keeps the tools a
  person turned off and says each tool's area (`ce_mcp_tools_off`,
  `ce_mcp_tools`), the window's greeting carries its own list, and
  Tools > MCP Server... has Choose Tools..., grouped by area. This fork keeps
  the choice in `Config.McpToolsOff`; upstream keeps it in its own settings
  file.
- **0effb5f3, the crash copy as a setting.** TAStudio Settings gains "Crash copy
  every ... seconds", 60 by default where it was 5, and 0 keeping none. Each copy
  after the first writes only the rest of the project
  (`details.chimeraProject`); the whole one (`snapshot.chimeraProject`) is
  written at the first copy, when the journal starts over, after the core
  stopped and while there is no journal. Upstream measured 5.79 MB and 4.6 to
  5.9 s a copy on a growing movie, 536 bytes and 2 to 7 ms after. The owner
  decided it upstream on 2026-12-07.
- **143b6de5, the core stopped.** In. The reason starts with a capital, each of
  the core's last lines is on its own line with an empty line between them, and
  colour and other escape codes are left out of what the window shows. The text
  is made where this fork made it before (`CoreStoppedText`, from the engine's
  `death`, into `CoreStoppedException`), and the exception now also keeps the
  sandbox's own words, codes and all, as `RawReason` for the log.
- **039e9f0d, four of its ten.** In. #733: a new branch takes a number no branch
  of the project has had, kept in the project as `LastBranchNumber`, so a
  deleted branch's number is not given again; this window used to number a
  branch by its place. #736: New Project with no core says where cores come
  from, links to the list of cores and can open the cores folder, and looks at
  the folder again when the person comes back to the wizard. #738: Turbo seek is
  on unless the person's settings say otherwise, turned on once for a config
  written before the change, since every property is written there. #739: the
  long-seek question says, with Turbo seek off, that turning it on in TAStudio's
  Playback box makes the seek much faster; upstream gives a time once a replay
  speed has been measured, and this fork has no such export, so no time is
  given. The reworded branch question has no counterpart here: this window has
  no long-branch question to reword. The other six issues are Qt work this
  window does not have.

### Not proved

This was a reading of the 22 commits against this fork's files on 2026-12-07;
nothing was ported, built or run for it then, and no package was fetched. The
numbers of that reading are upstream's measurements on their machines. Since
then the two window candidates have been ported, and on 2026-12-08 the five
engine candidates and the Odin row too; `docs/history/design-principles.md` has
what was measured for each. Each C#
verdict named the code path it rested on (`ProjectRecovery.SnapshotEvery`,
`OSDManager`, the branch column, `Config.TurboSeek`, the wizard,
`TAStudio.Navigation`). The Qt-only work in e37cb847, b86d4642 and 496a47da was
read, not run, and the Qt parts of 039e9f0d and 143b6de5 were read rather than
looked at on a screen; the C# counterparts of those two were driven as the
design log says. The roster counts were read
from `official-cores.json` on both sides, and the submodule's four missing
commits from `git log c4b8f14..origin/main`. The two "already here" rows are this
fork's own commits 22280bbc and 60d0a904.

## Odin joins the roster (2026-12-08)

Upstream added a third core row on 2026-12-07, after the twenty-two commits the
ninth batch covers: 66c9c363, the Odin core, for the Sega Hikaru arcade hardware.
Its row is in this fork's `official-cores.json` and README table on the owner's
word on 2026-12-08, and the roster is 80 cores.

| Commit | Subject | Verdict |
| --- | --- | --- |
| 66c9c363 | docs(cores): the Odin core, for the Sega Hikaru (#651) | in (the row, copied from upstream; the roster is 80) |

Upstream published the row before the core had been seen on a real graphics
card - its picture has only been drawn by Mesa's llvmpipe, a software OpenGL -
and the README row says so. The package was not fetched and no game was run
here: nothing in this checkout downloads a core.

mGBA remains the one upstream core this fork does not list. It was left out when
it joined upstream's roster on 2026-11-29, and the roster is the owner's.

## The tenth batch: upstream after the ninth (2026-12-08)

Upstream main is 80d37d8a (2026-12-08), eight commits after 0effb5f3, where the
ninth batch's table stops. Two features the owner decided upstream the same
morning make up most of it: a package's OpenGL profile (#650) and a core's
memory held at a fixed address (#652). The rest are the miniBox moves that
carry their guest side, two build fixes, the Odin row, and one test of the Qt
window. Upstream's roster and this fork's differed only by mGBA, which the
owner left out on 2026-11-29 and added the same day this batch closed (the
roster is now 81; "mGBA joins the roster" in the design log).

This fork's submodule is at 8408b3a; the batch moves it to 469befb4, seven
miniBox commits: a guest's memory may start below 4 GiB, on a 64 KiB boundary
(0914d25); a low block may not cover Windows' page at 0x7ffe0000 (c56f24f);
the run_guest test builds with GCC 14 again (08ef81b); no block below 4 GiB on
macOS, where the system reserves it (c8861f8); the compatibility profile's
entry points (1a65fa7); a kept range and what holds one (16552f4); and a macOS
header (469befb). This fork's checkout held none of the seven when this was
written. Nothing was ported, built or run for this reading, and no package was
fetched.

### The short answer

- **The owner's: two features.** #650 adds a package field, `video.glProfile`
  ("core" or "compatibility"), and #652 adds a range kept at every start
  (`--keep-range`, and the window's "Start Chimera again?"). Both are new
  declarations, which is the owner's to decide; this fork's owner decided both
  on 2026-12-08 and they are in, below.
- **With #650: one small engine fix.** 4c8c4018 tells the bridge the package's
  profile before it makes the context: three lines moved in `session.cpp`, with
  nothing to fix until #650 is here.
- **Not here: two.** 80d37d8a is a test of the Qt window's view model, and
  66c9c363 is the Odin row, already in.
- **The submodule: one bump.** 8408b3a to 469befb4, seven commits, which either
  feature needs and which carries the two build fixes on its own.
- **Free with the bump: two.** 77e4853b (the run_guest test with GCC 14) and
  e473170c (no low block on macOS).
- **Already here: one.** 66c9c363, ported as afcd5879.

### The eight commits

| Commit | Subject | Verdict |
| --- | --- | --- |
| 80d37d8a | fix(ui): the crash recovery test waits for the whole copy before it copies the folder (#746) | not here (a test of the Qt window's view model) |
| 77bc6758 | feat: a core's memory held at a fixed address: say what holds it, and start again keeping it (#652) | in (f7843c04: the engine, the C# window's question, chimera-run and the witness) |
| 4c8c4018 | fix(gl): a package's video.glProfile reaches the bridge before its context is made (#650) | in (fa4fcbea) |
| dd7b5d5a | feat(gl): a core may ask for the compatibility profile of OpenGL (#650) | in (fa4fcbea) |
| e473170c | build(minibox): no core memory below 4 GiB on macOS | in (fa4fcbea, the submodule move) |
| 77e4853b | build(minibox): miniBox's run_guest test builds with GCC 14 again | in (fa4fcbea, the submodule move) |
| 4a95e3d0 | build(minibox): a core's memory may start below 4 GiB (#650, #652) | in (fa4fcbea, the submodule move) |
| 66c9c363 | docs(cores): the Odin core, for the Sega Hikaru (#651) | in (afcd5879: the row, and the roster is 80) |

### What the two features change

- **#650, the OpenGL profile.** A package's `video.glProfile`, "core" (absent:
  as before) or "compatibility" (user-decided upstream, 2026-12-08). The GPU
  bridge makes a context of the compatibility profile, 2.1 or later, with the
  old OpenGL: immediate mode, the matrix stacks, display lists, assembly
  shaders. Linux and a Mac's Mesa through EGL, Windows through WGL, Apple's own
  OpenGL its legacy profile. A fresh context after a state load is made the
  same way, and a session asking for the other kind while one holds the context
  is refused a GPU, with the reason. Display lists and assembly programs are
  two more kinds of name a load keeps from new objects, a package stating
  another value does not open, and a contract test says so. glad is made again
  with `gl:compatibility=4.6` in place of `gl:core=4.6`. This fork has
  `extern/glad` and the engine's bridge, so the same regeneration applies, and
  the package parser, the session and the contract test are here. What this
  fork does not have is upstream's `languages/` files - its C# window carries
  its own texts - so any window wording, if the profile needs any, is C# work.
  Upstream's `test_gl_profile` and the Lindbergh core's frontend check are the
  proofs to bring with it.
- **#652, a fixed-address memory.** A core whose memory must be at a fixed
  address (a program built for one) is first placed where it is; if something
  in Chimera's process holds part of that memory, Chimera says what, and offers
  to start again with the range kept from the new process's first moment.
  `--keep-range` and `CHIMERA_KEEP_RANGE` keep a range at every start, which
  stays an option, off by default; a program started so is not offered it
  again. On Windows the new process starts suspended and the range is reserved
  in it before it runs; on Linux it is kept as its first act. Not on macOS,
  where the system reserves a program's first 4 GiB. The engine's part is a new
  `fixed_memory.cpp` (`ce_process_start`, first in the window's and
  chimera-run's main), a session that asks before it makes such a core and
  fails naming the range and what holds it, and `ce_restart_keeping_memory`;
  chimera-run gains `--keep-range` and `--restart-if-taken`. The window's part
  is the question with its two answers, 26 languages upstream and this fork's
  C# texts. The tests link the synthetic core low too (`synth-low.wbx`,
  `low-package.py`) and hold a range with `CHIMERA_HOLD_RANGE_FOR_TEST`.
  Upstream measured its engine suite at 107 ok and its witness at 130 ok, 0
  failed, 1 known; nothing of it was run here.

### Closed (2026-12-08)

The owner decided both features for this fork in the same words as upstream,
and they are in: #650, with the submodule move from 8408b3a to 469befb4, in
fa4fcbea; #652 in f7843c04, with the engine, the C# window's question and its
two answers, chimera-run and the witness. Measured here: the engine suite is
33 tests, 29 passed, the four this checkout's `/mnt/c` share
(`engine_ram_search` passes with `--timeout-multiplier 20`,
`engine_state_history` as a binary, and `engine_sha1` and `engine_media` from
ext4); the witness is 127 passed and one failed (`E:core-working`, the share's
compile cache), the three fixed-memory tests passing; the interface tests are
1382, 0 failed and 25 skipped; the Windows engine build compiles with no
errors, and the C# solution builds. On Windows, chimera-run held names the
range and its holder (`0x10100000-0x10110000 private`), `--restart-if-taken`
plays the movie to RAM byte-identical to a plain run, and the window headless
asks "Start Chimera again?" and exits 64. Not here: 80d37d8a, the test of the
Qt window's view model. Not proved: the Yes clicked in a window, a real core
linked low, a real graphics card for #650, and macOS. No package was fetched,
and this batch changed neither the roster nor the cores sets.

## The eleventh batch: upstream after the tenth (2026-12-10)

Upstream main is efc71ad9 (2026-12-10), 54 commits after 80d37d8a, where the
tenth batch's table stops: 40 changes and 14 merges. Main was not rebased.
Upstream's roster is unchanged at 81, the same as this fork's, and no commit
here touches `official-cores.json` or the README's table. This fork's
miniBox submodule is at 469befb4; the batch moves it to 2eb33d64, eight
commits: five around an aarch64 long double leaving the x18 register alone,
two making a guest breakpoint stop the core rather than Chimera (#761), and
the zip64 Export Save Data (#788). Nothing was ported, built or run for this
reading, and no package was fetched.

### The short answer

- **Engine candidates: three.** 2504693e (#759) marks the history epoch where
  a restore lands, before the core is told of it, so what a core writes on
  hearing of a restore (QEMU frees and allocates its heap) is in the delta
  of the frames after it; without it a later restore through those deltas
  builds a machine that never existed, and QEMU's malloc crashes. This
  fork's `greenzoneLoaded` does not mark it either, so the fault is
  reachable here. dfe9d9ef (#770) and 4ef75138 (#772) are kept-pictures
  performance (a reused block, packing buffer kept); this fork's
  `kept_pictures.hpp` is identical to upstream's parent, and its test is
  here. 5c277e1c's engine half (a core window's file written as `.part`
  until its answer has no error, #788) has no consumer here - core windows
  do not exist in this window - and its zip64 half is the miniBox kit's
  Export Save Data window, which this window likewise ignores; both ride
  on the submodule bump below.
- **The submodule: one bump.** 469befb4 to 2eb33d64, eight commits. The
  breakpoint and x18 fixes are host and guest-toolchain fixes any core
  built here benefits from; the zip64 kit window is ignored here. Previous
  bumps landed with the feature that needed the guest side; this one would
  be on its own merits, at the owner's word.
- **An MCP batch candidate: one large commit.** 30941b34 (#731, owner
  decided 2026-12-09) adds `get_pixels` (the frame's raw pixels as base64
  or in a shared-memory block, carried on seek/status/advance_until/
  load_branch answers with `follow`), a window `draw` tool over the
  picture, controls by name with analog values in `set_input`/`try_input`
  and axis ranges from `controls`, and `ce_mcp_on_call` so a sleeping
  frontend wakes when a call comes in. The engine parts port as the other
  MCP batches did; `draw` is C# window work beside Lua's canvas; the wake
  is one export and a `BeginInvoke` in this window's loop. It is the only
  new-tool batch here, and it is the owner's to take.
- **Window candidates, each small in C#.** bba97de3 (#775: `client.speedmode`
  sets the person's persisted speed here too, through
  `ClickSpeedItem` into `Config.SpeedPercent`); d994e18d (#768: the clock
  throttle resets its timetable to now when more than the catch-up behind,
  the same lines in this fork's `Throttle.cs`); 5050e016 (#762: with
  "allow editing hidden columns" off, a held key on a hidden column is not
  recorded here either); e98e072f (#786: a "keep playing after loading a
  branch" TAStudio setting, off first); 67142c14 (#766: branch screenshots
  can keep the window's picture with its OSD, which this fork's branch
  screenshots and `CaptureLua` make a small C# change); 7ebe07f1 (#757:
  Capture Mouse with nothing bound says how to bind it). 8191cbaf (#757,
  the mouse wheel bound as a one-frame press) is bigger: Controller
  Config's boxes, wheel over the picture, presses recorded, and the two
  binding names accepted by the package rules - a batch of its own.
- **Portable docs: two.** 7f746ea1 (#748) says a stick's Y axis is negative
  pushed up in `docs/porting-a-core.md` and `docs/new-core.md`, both of
  which this fork has. 3b435e3e (#774) only measures status calls during
  playback; its note belongs in `docs/mcp-server.md` if taken.
- **Already here: one.** c4e8c7f1 (#739's follow-up, no estimated time
  until a replay speed is measured): this fork's long-seek question
  already gives no time, there being no measured-speed export here.
- **Skip: the rest.** The Qt window and its tests (the menu batch #755,
  #756, #767, the tooltip and stacking fixes, dialog width #764, shared
  key combinations #754's Qt half and its design record, the picture
  lock/copy and performance-core commits #771, #773, #776, whose C#
  counterparts are different code), the view-model tests (320dc395,
  8a24ee10, efc71ad9), and the Windows-dialog focus fix 60a8004b (#747),
  whose WinForms counterparts take focus as dialogs open. 3e6763d6's
  performance-core affinity is Qt/`main.cpp` work with no C# counterpart
  taken here. 5a3dda76 is upstream's CI script, which this fork does not
  have; 32b9fb0f is its macOS release job's meson install, for the next
  time this fork's workflows are touched.

### The forty commits

| Commit | Subject | Verdict |
| --- | --- | --- |
| efc71ad9 | fix(tests): a save is seen as done only when the file can be read again | skip (Qt view-model test) |
| 32b9fb0f | ci(macos): the Intel jobs get meson from pipx and keep the runner's tools | skip for now (this fork's workflows differ; macOS note) |
| 5c277e1c | fix(engine): Export Save Data writes a file of any size, and a failed one leaves no file (#788) | engine half has no consumer here (core windows); zip64 rides the miniBox bump |
| 8a24ee10 | fix(tests): the crash tests copy the recovery folder only when no write is in progress | skip (Qt view-model test) |
| e98e072f | feat(tastudio): an option keeps the game playing after a branch loads (#786) | portable (a TAStudio setting) |
| 779c32a5 | test(mcp): the agent test opens get_pixels' block as each system does (#731) | with 30941b34 if taken |
| 8bbae776 | build(minibox): Windows on ARM's breakpoint is reported as one (#761) | in (the submodule bump) |
| 30941b34 | feat(mcp): a program of its own gets the picture as pixels, draws over it and sets analog controls (#731) | MCP candidate (owner's) |
| 4ef75138 | perf(engine): the kept-pictures helper packs with room it keeps (#772) | portable (engine) |
| f8258d43 | perf(ui): the window draws from the picture's own pixels, not a copy (#776) | skip (Qt view model) |
| 49dcbf93 | perf(ui): the window's picture is made outside the lock it is read with (#771) | skip (Qt view model) |
| dfe9d9ef | perf(engine): a kept picture is copied into a block used before (#770) | portable (engine) |
| c4e8c7f1 | fix(ui): a branch's load says no time until a replay speed is measured (#739) | already here (no time is given) |
| 3d487a46 | build(minibox): a core's breakpoint stops the core, not Chimera (#761) | in (the submodule bump) |
| 7f746ea1 | docs(cores): a stick's Y axis is negative pushed up, said where a core binds it (#748) | portable (docs) |
| d15480e2 | fix(ui): the render thread's cores variable is declared for the Windows build too (#773) | skip (Qt) |
| 3ca31ba2 | build(minibox): an aarch64 core's long double code leaves x18 alone | in (the submodule bump) |
| 4e23d40e | fix(ui): the render thread's asked cores is kept outside main (#773) | skip (Qt) |
| 320dc395 | test(vm): a branch load's frame is waited for, not read once | skip (test) |
| 3b435e3e | docs(mcp): status calls during playback were measured to cost no frames (#774) | docs only |
| 3e6763d6 | feat(ui): Chimera's busy threads run on the processor's performance cores (#773) | skip (Qt main) |
| bba97de3 | fix(ui): a Lua script's speed is not kept as the person's speed (#775) | portable (C#) |
| fcaa154c | test(qt): the menu choices test hands each click to the row's own window (#767) | skip (Qt test) |
| 5a3dda76 | ci: Qt's folder is made before aqt unpacks into it, so two unpacks don't race | skip (no such script here) |
| 9630bb79 | test(qt): the menu choices test clicks a row as a person does, and checks it acted (#767) | skip (Qt test) |
| 67142c14 | feat(tastudio): branch screenshots can show the OSD (#766) | portable (C#) |
| 16e4f6a6 | docs(design): the owner accepted the throttle's four-frame catch-up (#768) | with d994e18d if taken |
| d994e18d | fix(ui): the clock throttle costs a machine that cannot keep up nothing (#768) | portable (C#) |
| 3c782e27 | fix(qt): a menu's choice clicked while it is ticked stays ticked (#767) | skip (Qt) |
| 262f3291 | fix(qt): a dialog that says one thing is as wide as its text, in the middle of its window (#764) | skip (Qt) |
| 5050e016 | fix(ui): a key held while recording is recorded, even when its column is hidden (#762) | portable (C#) |
| 8191cbaf | feat(ui): the mouse wheel can be bound, a notch a one-frame press (#757) | portable, larger (C# and the package rules) |
| 7ebe07f1 | fix(ui): Capture Mouse with nothing bound says how to bind the mouse (#757) | portable (text) |
| 2504693e | fix(engine): what a core writes when told of a restore is kept with the frames after it (#759) | engine candidate |
| eb194dfa | docs(design): the owner decided the rule for shared key combinations (#754) | skip (Qt record) |
| 6818383c | fix(qt): a menu opens in front of the window it was opened from, every time (#755) | skip (Qt) |
| f1ad2264 | fix(qt): a tooltip over a menu's row shows whole, beside the row (#756) | skip (Qt) |
| 7bbbb4e7 | fix(ui): a key combination goes to the window in front, then to the main window (#754) | skip (Qt shortcut owners) |
| 4026205e | fix(tests): the menu prompts test is defined on Linux only | skip (test) |
| 60a8004b | fix(ui): a window opened from a menu has its box ready to type in (#747) | skip (Qt focus) |

### What the larger commits change

- **2504693e, a restore's writes (#759).** `StateHistory::landed` opens the
  epoch where a restore lands, called first in `greenzoneLoaded`, before
  the core is told anything; a delta is still taken only on the stretch's
  last frame. The synth core's `StateLoaded` can count the loads it hears
  of on a page no frame writes (`countLoads`, through its Mailbox), and a
  new witness leg `E:state-loaded` holds the fix. This fork's
  `greenzoneLoaded` (session.cpp) tells the core first and marks no epoch
  there; its history opens the epoch at the next advance, as upstream's
  did. Porting is `landed()` in the history, one call in
  `greenzoneLoaded`, the synth setting and the leg.
- **30941b34, pixels for a program of its own (#731).** `get_pixels` reads
  the frame's pixels engine-side (`mcp_pixels.cpp`), as base64 text or
  into a named shared-memory block with a 64-byte header, and with
  `follow` every answer that lands on a frame carries the picture.
  `draw` draws over the window's picture with the Lua gui code. Input by
  name with analog values reaches `set_input`/`try_input` (and
  `set_buttons` refuses an out-of-range axis), and `controls` gains each
  axis's range, from `sessionAxisRange` over the package's declared axes
  (this fork's AxisSpec has the same min/max). `ce_mcp_on_call` wakes a
  sleeping frontend when a call comes in. Each part has a C# counterpart
  here except the wake's `BeginInvoke`; the shared-memory block is
  Windows named mapping here, POSIX shm there.
- **5c277e1c, Export Save Data (#788).** The zip64 writing is miniBox's
  kit window, ignored here; the engine's `.part` move is
  `ce_session_window_file`, whose only caller here would be a core window,
  which this window does not host. Nothing in this fork calls it today.
- **The kept-pictures pair (#770, #772).** One reused block for a kept
  picture's copy, and packing through a buffer kept open; both in
  `kept_pictures.hpp` with their tests, identical here to upstream's
  parent.

### Not proved

This was a reading of the 40 commits against this fork's files on
2026-12-10; nothing was ported, built or run for it, and no package was
fetched. The numbers in the larger commits are upstream's measurements on
their machines (the QEMU project at 500 MHz, the #731 speeds, the zip64
sizes). Which of the candidates are taken, and whether the miniBox bump
and the #731 batch are the owner's, are decisions for the owner; the
roster is unchanged either way.

## The twelfth batch: upstream after the eleventh (2026-12-12)

Upstream main is 414da0c9 (2026-12-12), 35 commits after efc71ad9, where the
eleventh batch's table stops: 23 changes and 12 merges. Main was not rebased.
Upstream's roster grows by one, to 82: the Codename Engine core (641b71ed,
#785; a row in `official-cores.json` and in the README's table, nothing in
`source/`), on top of the 81 both forks had. Changing this fork's roster is
the owner's call. This fork's miniBox submodule is at 2eb33d64 (the eleventh
batch's bump, since taken); upstream's is at d6750696, five commits on: a
full pool of entry thunks also clearing the callee-saved registers, the
fault frame keeping all of the guest's registers, a stored state holding
nothing of the host process that stored it, two loads of one state giving
the guest the same handles (Vulkan), and a macOS CI fix. Since the
eleventh batch was written, this fork took the miniBox bump, the wheel
binding (#757), the pixel/draw/analog batch (#731), scriptable Trace
Logger (Lua and MCP), and cut 1.8.0 and 1.8.1. Nothing was ported, built or
run for this reading, and no package was fetched.

### The short answer

- **Engine candidates: three, in two groups.** c3bb680a (#801, with
  da806246) keeps a kept picture in bands unpacked and packed on a few
  threads at once, and stops retrying a band worker that will not start;
  it is performance only (the same bytes, packed faster), a medium-large
  engine port including its new band pool and the kept-pictures test this
  fork already has. 3c6bdc6d and 172d14cb are gpu-bridge correctness: a
  stored state holds nothing of the host process that stored it (no host
  handles survive in it), and two loads of one state give a core the same
  names and handles. Both touch this fork's `gl_bridge.cpp` and tests and
  ride the miniBox bump below; the synth checks that go with them
  (009340d4, a state stored without drawing is the one stored drawn;
  90783719, a Turbo seek's stored state is the one stored while playing)
  are test candidates with them.
- **The submodule: one bump.** 2eb33d64 to d6750696, five commits plus two
  merges: the callee-saved thunk fix and the fault-frame registers are
  host fixes any core benefits from, and the state and handle fixes are
  the gpu-bridge pair's other half. On its own merits or with that pair,
  at the owner's word.
- **Window candidates, each small in C#.** fb76668e (#802: a long seek's
  dialog gains Stop here - leave the machine paused on the frame reached,
  where Cancel returns to the start; this fork's long-seek dialog and
  Cancel Seek already exist). The #794 group (80126e83, cae7cc55,
  d9e66ff9, 00e75aeb: a frame Turbo did not draw is drawn before a pause
  is told, and a frame advanced by hand is drawn at any speed) is a check
  rather than a port: this fork's run loop has the same quiet-frame shape
  for turbo and seeking, and the hand-advance case it names is the one to
  verify. a039a19a (opening a project over itself no longer offers its own
  unsaved work as a crash's) is a check in this fork's project-open and
  recovery path. 5540bec2 (#799, Locate Project Files' columns widened by
  their headings) is a QML dialog here replaced by a WinForms list whose
  columns already resize; nothing to take.
- **Skip: the rest.** The Qt tooltip pair (#791), the sideways-scrolling
  lists (#796), the piano roll's row ends (#795) and the Linux Qt build
  (#792) are Qt items and QML; the view-model test (9db7866a) is a test;
  5958d214 (a build folder can be anywhere, #793) is build plumbing this
  fork's scripts do not need (they assume `build/`) plus a new check tool
  this fork does not have.

### The twenty-three commits

| Commit | Subject | Verdict |
| --- | --- | --- |
| 6ef73191 | fix(minibox): a full pool of entry thunks clears the callee-saved registers too | in (the submodule bump) |
| a3fa591a | docs: the fault frame keeps all of the guest's registers; a kept GL context's fences | in (the submodule bump) |
| 3c6bdc6d | fix(gpu-bridge): a state holds nothing of the host process that stored it | portable (engine + the bump) |
| 172d14cb | fix(gpu-bridge): two loads of one state give a core the same names and handles | portable (engine + the bump) |
| 009340d4 | feat(chimera-run): a check that a state stored without drawing is the one stored drawn | test candidate (with the gpu-bridge pair) |
| 90783719 | fix(synth): a state a Turbo seek stores is the same as one stored while playing | test candidate (with the gpu-bridge pair) |
| 9db7866a | fix(tests): Stop here's seek back may start from any state the first stop kept | skip (view-model test) |
| 641b71ed | docs(cores): the Codename Engine core, for Friday Night Funkin' and its mods (#785) | owner's (the roster, 81 to 82) |
| 00e75aeb | fix(ui): Stop here draws an undrawn frame before the pause is told, as Pause does | with the #794 group if taken |
| d9e66ff9 | fix(ui): a frame Turbo did not draw is drawn before the pause is told (#794) | portable-check (C# run loop) |
| da806246 | fix(engine): a band worker that will not start is not tried again forever | with c3bb680a if taken |
| c3bb680a | perf(engine): a kept picture is kept in bands, unpacked and packed on a few threads at once (#801) | portable (engine) |
| fb76668e | feat(tastudio): a long seek's dialog can stop the seek where it has got to (#802) | portable (C#) |
| 5540bec2 | feat(ui): Locate Project Files' columns can be widened by their headings (#799) | skip (QML dialog) |
| cae7cc55 | feat(ui): a pause on a frame Turbo did not draw shows that frame (#794) | portable-check (C# run loop) |
| fc681e0f | fix(ui): a recent project's tooltip shows only when its path is cut short (#791) | skip (Qt) |
| 2609e3e8 | fix(ui): lists whose columns are wider than them scroll sideways (#796) | skip (Qt) |
| 41aafc0c | fix(tastudio): the piano roll's rows end where its scroll bar along the columns begins (#795) | skip (Qt item) |
| e693b8e4 | fix(ui): a tooltip's window goes when menu closes (#791) | skip (Qt) |
| a039a19a | fix(ui): opening a project over itself no longer offers its own unsaved work as a crash's (Windows) | portable-check (C# project open) |
| 5958d214 | fix(build): a build folder can be anywhere, not only build/<name> (#793) | skip for now (build plumbing) |
| f8496ef1 | fix(qt): the Linux Qt build can be the Windows build's host Qt (#792) | skip (Qt) |
| 80126e83 | fix(session): a frame advanced by hand is drawn at any speed (#794) | portable-check (C# run loop) |

The numbers in the larger commits are upstream's measurements on their
machines. Which of the candidates are taken, and whether the miniBox bump
and the roster change are the owner's, are decisions for the owner.

## The thirteenth batch: upstream after the twelfth (2026-12-15)

Upstream main is afa1be3c (2026-12-15), 41 commits after 414da0c9, where
the twelfth batch's table stops: 27 changes and 14 merges. Main was not
rebased. Upstream's roster grows by one, to 83: the Geardox core
(ea2fe28b, #805; a row in `official-cores.json` and in the README's
table, nothing in `source/`), and QuickerNesHawk's repository is renamed
from `chimera-core-neshawk` to `chimera-core-quickerneshawk` (081210be;
the core id is unchanged, old links redirect). Changing this fork's
roster is the owner's call. No commit here touches the miniBox submodule.
Since the twelfth batch was written, this fork took the gpu-bridge pair,
the turbo-states check, kept pictures in bands, the long-seek Stop here,
the hand-advance draw, the recovery retry, the Codename Engine roster
row, the test-packages checker, the gameinfo trim, and cut 1.8.2.
Nothing was ported, built or run for this reading, and no package was
fetched.

### The short answer

- **Engine candidates: three.** e4cb9a19 (Update now: a project's id is
  hex digits only, so a project file somebody sends cannot name a folder
  outside the cache to delete; the rule lost with the C# window) is a
  security fix: the engine half (a `ce_project_id_is_plain` check where a
  project is parsed) ports directly, and this window's C# side already
  gates the same way (`ProjectCache.Safe` hex-gates an id before it names
  a directory). 1037c7f3 (#808: a cancelled or abandoned call no longer
  holds the server - a minimized window's `with_lua` screenshot waited
  forever, and a disconnected agent's calls waited with it) is an engine
  port with a small C# adaptation: this window answers `with_lua` through
  the same path and already asks `EngineMcp.Cancelled` on seeks and
  playback, but has no give-up timer and no per-call id of the engine's
  own. 0e872958 (the state history check compares the game's memory:
  `ce_session_memory_digest` and `ce_session_memory_difference`, so GPU
  cores whose renderers remake their objects after a load stop failing
  the check) is engine-portable, but this window has no such check to
  feed it - no counterpart to port the view-model half against.
- **Window candidates, each small in C#.** 28a2951d (#813: Sound
  Configuration changes are heard at once, and Cancel puts every sound
  setting back; this fork's `SoundConfig` still applies on OK only).
  81db9946 (#816: Export Video suggests the current project's name after
  Save As; check this fork's `EncodeVideoForm` against the same
  staleness). The #825 pair (4bf10659, 616506c2: Configure Hotkeys wraps
  its tips and sizes to its names) is a check of this fork's WinForms
  `HotkeyConfig` rather than a port.
- **A larger C# batch, at the owner's word.** 1530629b (#815: Export Video
  writes one file at the largest picture size, with a first pass that
  learns each picture's size) lives in upstream's encoder and session
  view models; this window encodes down a different path
  (`MainForm.Encode.cs`), so it needs a design of its own, not a port.
- **Portable docs: one line.** 73e9d6d4 (count frames from 0 when
  comparing a loaded state: chimera-run numbers from 0, so
  `--save-state 149` stores the machine after 150 frames) belongs in this
  fork's `docs/porting-a-core.md` where the same comparison is described.
  f6054a3a is policy, not code: upstream decided `engine.h` is its own
  interface (additions and removals named in the pull request, no frozen
  ABI) and that `docs/mcp-server.md` changes only through a pull request
  - noted here because this fork ports `engine.h` changes and edits its
  own `docs/mcp-server.md`.
- **Skip: the rest.** The Qt window work (#687 popup graphics devices,
  #825 to #828 hotkey/tooltip/firmware/paths windows and the piano-roll
  thin column, the window-texts and scroll-bar checks) is Qt and QML;
  8096951d (Lua forms `destroyall` with many forms open) is Qt's row
  model - this window's WinForms forms library is unaffected. The
  view-model timing tests (6601580d, e2524a79), the kept-pictures thread
  test (709ea0f4, test-only), the MCP greeting test (31607b18, rides
  with #808 if taken), the release-notes grouping (#822, upstream's
  release workflow, which this fork does not share), the AGENTS.md
  maintenance note (upstream's file; this fork keeps its own), and the
  Codename-adjacent roster rename's own merges, which carry nothing else.

### The twenty-seven commits

| Commit | Subject | Verdict |
| --- | --- | --- |
| f6054a3a | docs(engine): engine.h is the engine's own interface, and mcp-server.md changes through a pull request | policy note, no code |
| acdaf348 | test(ui): the window texts test names its screen file without a folder, so it runs on Windows | skip (Qt test) |
| 8a53cf84 | test(ui): the scroll bar check allows the renderer's rounding, which differs on arm64 | skip (Qt test) |
| e4cb9a19 | fix(project): a project's id is hex digits only, so a project file cannot name a folder to delete | portable (engine; C# side already gates) |
| 62655ae3 | test(ui): the scroll bar check says which pixels change, and what is shown over the window | skip (Qt test) |
| 4bf10659 | fix(hotkeys): Configure Hotkeys' tips wrap, so the window fits a small screen (#825) | check (WinForms HotkeyConfig) |
| c9cf1c2a | fix(tastudio): a click in the thin column left of the frame numbers picks that frame too (#828) | skip (Qt roll) |
| 86663d03 | fix(paths): Special Commands is as large as its texts (#827) | skip (QML) |
| 6f52353f | fix(ui): the Firmware window opens with its columns in view, and rows no longer show through scroll bars (#826) | skip (QML) |
| 616506c2 | fix(hotkeys): every action's name shows whole in Configure Hotkeys (#825) | check (WinForms HotkeyConfig) |
| b1c5f7a0 | docs(agents): AGENTS.md says how Chimera is maintained, for a new agent to take over | skip (upstream's file) |
| c3d293ec | fix(release): notes say no rating when only internal changes are described (#822) | skip (upstream release workflow) |
| 4ed8f29e | feat(release): nightly notes group changes by how much they matter to a TASer (#822) | skip (upstream release workflow) |
| 8096951d | fix(lua): forms.destroyall returns with many forms open | skip (Qt rows; WinForms unaffected) |
| 31607b18 | test(mcp): the issue 808 tests read the greeting's answer, as chimera-mcp does (#808) | with 1037c7f3 if taken |
| ea2fe28b | docs(cores): Geardox is an official core (#805) | owner's (the roster, 82 to 83) |
| 6601580d | test(view models): the "keeping up" speed check allows a slow runner | skip (view-model test) |
| 1530629b | feat(export video): one file at the largest picture size (#815) | larger C# batch (owner's) |
| 28a2951d | feat(sound): Sound Configuration changes are heard at once (#813) | portable (C#) |
| 1f5bdacc | fix(window): a menu's window lets go of its graphics device while hidden (#687) | skip (Qt) |
| 1037c7f3 | fix(mcp): a cancelled or abandoned call no longer holds the server (#808) | portable (engine + small C#) |
| 709ea0f4 | test(kept pictures): the thread count waits for threads already joined to leave | skip (test-only) |
| 81db9946 | fix(export video): suggest the current project's name after Save As (#816) | portable-check (C#) |
| 081210be | chore(cores): QuickerNesHawk's repository is now chimera-core-quickerneshawk (#804) | owner's (roster rename, id unchanged) |
| 0e872958 | feat(tastudio): the state history check compares the game's memory | portable (engine exports; no check here to feed them) |
| e2524a79 | test(view models): two speed checks allow a runner that is slow for a moment | skip (view-model test) |
| 73e9d6d4 | docs(porting): count frames from 0 when comparing a loaded state | portable (docs) |

The numbers in the larger commits are upstream's measurements on their
machines. Which of the candidates are taken, and whether the roster
changes are the owner's, are decisions for the owner.

## The fourteenth batch: upstream after the thirteenth (2026-12-16)

Upstream main is 3422b18d (2026-12-16), 100 commits that are not merges
(159 with merges) after afa1be3c, where the thirteenth batch's table stops.
The miniBox submodule moves from d6750696 to c6550548 in nine of these
commits. The roster stays at 83 cores: no core joins or leaves, but two
fields only one upstream tool read (`emulator` and `tested`) are taken out
of `official-cores.json` (972da573); this fork's roster still carries both
in all 83 rows. Since the thirteenth batch was written, this fork took the
thirteenth batch's candidates and #815, and cut nothing new. Nothing was
ported, built or run for this reading; the fork surfaces named below were
checked by reading the C# that binds or paints the thing in question.

### The short answer

- **Engine candidates, in groups.** The GL bridge set (9491aa7d settled
  answers wait for the card, 06df89bb NV queries and every getter,
  5985f76b a load keeps the old context past a name limit, 5b5446a0 a
  deleted held shader's name is freed, and 7cc81fd2 live-name bitsets,
  which rides the miniBox bump) touches the same `gl_bridge.cpp` this fork
  carries, so each ports as an engine commit; the measured figures are
  upstream's and want remeasuring here. The compile-cache trailer pair
  (2fefd2d4 a damaged object's CRC is checked at fetch, cf2760b6 a cut or
  damaged file is compiled again and stored under a `.chimera` name,
  22dd0372 the engine half) also ports as engine commits, and is worth
  taking for the same reason upstream took it: a damaged file is code a
  core is about to run. Copy-only memory reads (88a787b4) and the clock
  start reaching start-up code (a7228e65) port as engine commits and
  degrade cleanly without the miniBox bump: the copy call is bound
  optionally with a read-view fallback, and a project with its own clock
  start is refused on a miniBox without `wbx_create_host_with`. The
  empty-folder media fix (7dc92a88) ports as an engine commit.
- **Engine batches that change what a project record means.** Savestate
  format 3 (c4363f7b drops format 1 states and old history files,
  fd2069a6 a marker behind the greenzone's end keeps its state, 5e6a3411
  kept marker states drop when unpinned) is one raise of the format
  number with the marker keeping inside it; this fork's engine is at
  format 2 (`CESTATE2`, and it still reads `CESTATE1`), so taking any of
  the three means taking the raise. One machine in a process (dc4cc461,
  with ebc683c4 on questions holding the place and scripts ending a held
  frame first) ports as an engine commit, with one caution: probe opens
  (`ce_project_suggest_settings`, `ce_package_run_tool`) are refused
  while a machine is open, and this fork's wizard asks for suggested
  settings before it opens (checked in `NewProjectWizard`), so every
  fork call site of a probe wants an audit before the refusal lands.
  The `.chimeraMultiFile` removal (25cc994f) is a clean engine cleanup
  here, as nothing in this fork binds `ce_multifile_*`; its
  `docs/multi-file.md` would go with it.
- **New and changed engine exports (the owner's word, as with every
  addition upstream's `engine.h` policy now names).** `ce_package_settings`
  (6a6d5081: a setting a project leaves out starts at its machine's own
  default), the five `ce_package_*` functions behind chimera-run's
  `--new-project` sharing New Project's rules (1c20e549),
  `ce_session_movie_lines` and `ce_session_movie_set_range` (b3af145a:
  one line read without the whole movie, a paste writing the journal
  once, with a84e1d71 writing large edits in pieces),
  `ce_media_make_floppy` (28494b3c: FAT12 sizes, blank floppies, raw
  sector writes; this fork has a MediaMaker window to check against it),
  `ce_cache_object_sha1` (2fefd2d4, with the trailer pair above), the
  `required` field of `ce_firmware_evaluate` (aef7751b), and the changed
  signature of `ce_mcp_service` (8e1ecdce drops its frame argument; this
  fork's `EngineMcp` passes one). The firmware window's row rules ride
  the `required` field: dac3b6bf (a row is optional only when every
  declaration is), 8b1d10c5 (a merged row shows the requiring
  declaration's condition) and 476699e3 (firmware picked with the
  machine's own settings) are checks against this fork's firmware
  window, as are the New Project checks be3c83c2 (a machine named only
  by its id), 376a6182 (a value the new machine does not offer goes back
  to its default, and is said) and 12938ebf (the package tests read such
  a machine as the engine does).
- **The engine removals do not port as-is.** 805c705c (the zip-of-lumps
  state container), b269fd79 (asking a core for its surfaces), e1faefde
  (driving the history by hand), dfe7e9d7 (the control-name functions)
  and most of 0c5ff867 remove functions upstream nothing calls. This fork
  calls them: `ZipStateSaver` and the branch state files use
  `ce_state_writer_*` and `ce_state_reader_*`, the surface viewer uses
  `ce_session_surface_*`, `ChimeraEngine` drives the greenzone by hand
  with `ce_session_greenzone_capture` and kin, RAM Search uses
  `ce_ramsearch_would_remove`, and the naming rules use
  `ce_control_mnemonic` and kin. Only `ce_session_frozen`,
  `ce_session_stops_reported`, `ce_session_greenzone_disk_bytes` and the
  `ce_multifile_*` set have no caller here. Taking the removals means
  dropping those bindings and what uses them, which is C# work of its
  own, not a port.
- **The miniBox bump is the owner's.** d6750696 to c6550548 carries the
  refused-memory-protection stops (2b45660e, a0b1de70, 5829aaf9: a page
  the system refuses to make read-only, or a core's own refused change,
  stops the machine instead of losing writes), the copy call (88a787b4),
  the GL live-name bitsets (7cc81fd2), the TLS check in `check-wbx.sh`
  (641859a3) and the specification's wording on what a state holds of a
  game's files (caecc0c6). Nothing in the bump runs here until it is
  taken; the copy call and the clock start above are the only engine
  pieces that degrade gracefully without it.
- **Window candidates, each checked against the WinForms window.**
  Settings always restart the machine (69becd38, with 3930f56c's honest
  restart question and 729dc337's unsaved mark for a script's change) is
  the larger one: this fork binds `ce_session_apply_settings` and
  applies a script's settings to the running machine, so the batch is
  dropping that path for a restart here too. Recovery follows upstream's
  decisions (8954570a compares the kept work instead of deleting it by
  file time, f6cd0d82 keeps a folder per window and offers every ended
  window's, a015284d compares a copy whose journal does not read); this
  fork's `ProjectRecovery` keeps one folder per project, so the concepts
  port and the code is a C# rewrite. Quitting (2bf9272d, ff00c527) is
  mostly already here: this window's tools answer `AskSaveChanges` and
  `ToolManager.AskSave` asks each of them; what wants checking is the
  failed-save-stops-the-quit and Escape-at-Macro-Input nuances. Lua
  wants three checks: Stop ends a script whose code never waits
  (887968f3; this fork sets a hook only inside an agent's chunk),
  `closerom` and `openproject` say when unsaved changes go (d1afa023,
  edbb9958; no such line here), and paused scripts wake during an encode
  (2dbcc1bc's #843; this fork's encode unpauses the machine, so
  `client.ispaused()` wants checking against that). The same commit's
  #840 (branch rows keep their own lag colour) is a check of this fork's
  Branches list. TAStudio wants the undo history's byte budget (941be6ef;
  this fork caps by step count only), the context menu's order (19764afb,
  #836), Up and Down on a picked analog cell (d189627a) and the
  previous-frame-input colour in the OSD (51e401b8). The theme roles
  taken out (c344249a) want a fork audit of their own: all 60 shipped
  themes here carry the 29 roles, but WinForms paints with some that Qt
  does not (the level meter's `ShadedBackground`, for one), so upstream's
  list is not this fork's. Menu shortcut letters (48d16ab5), list
  colours (ab168a0c), key names on every system (9d2d03aa), the Output
  folder a cancelled save dialog leaves (5ecc48ab) and the hotkey old
  names (9ba839e3; this fork still calls them Open ROM, Close ROM and
  Load Last ROM, so there is no alias to drop until it renames) are
  checks. 11c68302 (a save records the build and format again) is
  already here: this fork writes all four headers and says the
  format note at open.
- **Portable docs.** 54bfa68c's rule (a declared default must not
  override an emulator's own per-game settings) is not in
  `docs/porting-a-core.md` yet. ba067303 (`rebuildOnStateLoad` is for
  OpenGL renderers), 8072944f (Mesa first on a Mac), ff862133 (the
  compiled-code list is information only), e8ff5955 and c05538fc (media
  order and empty folders) and 48ce0985 (format 3's date, riding the
  format raise) port as docs. fb8d1de4, 5440d777 and 06099936 want a
  check of this fork's publishing, core-manager and single-instance
  words.
- **Skip: the rest.** The Qt and QML work (0a9bd8a5, f30c716c, b7748f22,
  30d5642a), the Qt test changes (2a80ccd9, cc98019e, 8d623862), the
  view-model file moves (66d589c8, 907c076b, c0ee08e9, d0048679), the
  upstream CI, release and issue workflows (07c2e728, 336450f7, 22a282f0,
  50581f20), the upstream design-log-only commits (5c67703b, 1bec453e),
  the Lua errors' translation (1ecdf4e9; this fork has no Lua message
  tables), and the comment for a removal not taken (7ddc33d7, 4879058b,
  a649d21e beyond a comment check).


### Fork theme audit (2026-12-17), for c344249a, ab168a0c and 0a9bd8a5 (#850)

The fork audit of upstream's theme changes, done role by role against this
fork's enum (`ThemeColorRole`, 107 roles - exactly the set upstream had
before c344249a left 78), every `ThemeColorRole.X` reference in the C#
(windows, custom controls, theme engine, preview and tests separated), all
60 shipped themes, the two built-in themes, and `tools/theme-contrast.py`:

- **28 of the 29 roles upstream took out paint here.** The menus and strips
  (MenuSelectedBackground, MenuSelectedText, MenuBorder,
  ToolStripBackground, ToolStripText, StatusBarBackground, StatusBarText)
  are drawn by `ThemeToolStripRenderer` and the theme engine's tool-strip
  walk; the selection states (InactiveSelection, InactiveSelectionText,
  HoverBackground) are the ListView row colours in `ThemeEngine`;
  GlyphForeground is the drop-down arrow and check glyphs; AccentReady is
  NewProjectWizard's already-there text; AccentWarningBackground tints RAM
  Search and RAM Watch rows; the five AnalogRange roles are the
  analog-range widget; the six Meter roles are the Encode Video level
  meter; EmulatorViewport is behind the picture in the viewport panels;
  OsdStickyInput and OsdCurrentAndPreviousInput are two of the input
  display's colours in `OSDManager`; ShadedBackground backs that meter.
  Theme authors use them too: across the 60 shipped themes each of the 29
  takes 54 to 60 distinct values (the two OSD input colours 34, the rest
  inherited defaults).
- **ReadOnlyBackground is the one with no paint here.** Its only uses are
  the theme chooser's preview mock and the tests. `ThemeEngine` colours a
  read-only box as an ordinary field and says a box that should look
  different opts in with `SetBackRole(ReadOnlyBackground)`; no control
  does. Removing it is still a format change, not a cleanup: `ThemeFile`
  refuses a colour name this build does not know, so the role would leave
  the enum, all 60 shipped themes, both built-ins, the preview, the
  contrast tests and `theme-contrast.py`'s pairs in one change.
- **ab168a0c already conforms here.** List grids take GridLines (property
  grid, DataGridView, the custom-drawn lists), ListView column headers
  are owner-drawn in HeaderBackground and HeaderText, and state rows take
  the Row roles (RAM Watch, RAM Search, the Lua console's script list,
  breakpoints). Plain rows in the rolls are the roll's paper
  (`RollBackground`) by design, which is upstream's RollGridLines
  complaint with the names swapped.
- **#850's marker values are a check by eye, not a port.** Upstream moved
  its Light and Dark permanent-marker colours to lavender so a selected
  roll row stays readable in Qt. This fork's built-ins are #C9E4FF (Light)
  and #1F3350 (Dark), chosen as a colder tint than the marker yellow
  (`TAStudioPalette`), and the 60 shipped themes each carry their own.
  Whether a selected permanent-marker row reads well here is a look at
  the window, not a diff to copy.
- Baseline on this machine, code untouched: ThemeContrastTests and
  LightThemeBaselineTests pass (5 of 5). ThemeChooserFormTests passes 5
  of 6; `TheDrawingIsInThePickedThemesColours` reads dark shades off the
  screen where Light's are expected, the same capture mismatch as the
  window round-trip tests on this machine.

So c344249a does not apply to this fork beyond the one preview-only role,
and that one is a format decision with the shipped themes in it. No theme
file was changed for this audit.

### The hundred commits

| Commit | Subject | Verdict |
| --- | --- | --- |
| 07c2e728 | ci(release): a nightly is made only from a commit that passed the macOS tests too | skip (upstream release workflow) |
| 336450f7 | ci(issues): a reply from the reporter reopens an issue closed for missing information | skip (upstream issue workflow) |
| 25cc994f | refactor(engine): the unused .chimeraMultiFile descriptor code is removed | portable (engine cleanup; nothing here binds ce_multifile_*) |
| 972da573 | chore(tools): remove core-versions.py and the two roster fields only it read | owner's cleanup (two roster fields; check fork readers first) |
| 8072944f | docs(gpu-bridge): on a Mac the bridge uses Mesa's OpenGL first, then Apple's, as the code does | portable (docs, gpu-bridge Mac) |
| d189627a | fix(tastudio): Up and Down change a picked analog cell's value in the piano roll | check (C# TAStudio roll analog keys) |
| ba067303 | docs(gpu-bridge): video.rebuildOnStateLoad is for OpenGL renderers only | portable (docs, rebuildOnStateLoad is GL only) |
| 51e401b8 | fix(qt): the input display shows the Previous Frame Input colour while recording | check (C# OSD previous-input colour) |
| 8954570a | fix(recovery): a crash's unsaved work is no longer deleted because the project file is newer | portable-check (C# ProjectRecovery: compare, do not delete by file time) |
| 9d2d03aa | fix(keys): a key has the same stored name on Windows, Linux and macOS | check (C# key-name tables) |
| f7ff86cd | chore(tools): remove detach-core-checkout.sh, a tool for the one move of 2026-09-07 | check (fork tools/ still has the script) |
| fb8d1de4 | docs(publishing): the cores' version index is written for Chimera builds from before 2026-10-07 | portable-check (docs/tools wording on the version index) |
| 22a282f0 | ci(issues): the reply workflow reopens only an issue the clock closed, not one a person closed | skip (upstream issue workflow) |
| 5440d777 | docs(core-manager): the old data folder's count is gone, and why the cores' version index is still written | docs check (fork core-manager.md) |
| 06099936 | docs(window): single instance mode keeps Chimera's names when several people share a Windows computer | docs check (single-instance names) |
| 805c705c | refactor(engine): the unused zip-of-lumps state container is removed | skip as-is (fork binds ce_state_writer_*/ce_state_reader_*) |
| 6a6d5081 | fix(engine): a setting a project leaves out starts at its machine's own default | portable (engine; new ce_package_settings, owner's word) |
| 7ddc33d7 | chore(build): a comment no longer names the removed state container test | skip (comment for 805c705c) |
| 9ba839e3 | fix(hotkeys): keys saved under the old names Open ROM, Close ROM and Load Last ROM are no longer read | check (fork still names these Open/Close/Load Last ROM) |
| 2b45660e | fix(minibox): a page the system refuses to make read-only stops the machine instead of losing writes | rides the miniBox bump (owner's) |
| 48d16ab5 | fix(menus): no two items of one menu share a shortcut letter, in any language | check (WinForms menu shortcut letters) |
| ab168a0c | fix(qt): RAM Watch, RAM Search, the Lua Console and column headings take the theme's list colours | check (theme list colours in WinForms lists) |
| aef7751b | fix(firmware): a firmware entry that says "required": false is optional everywhere | portable (engine required field) + check (C# firmware window) |
| dc4cc461 | fix(engine): one emulated machine in a process; a second open is refused | portable engine, with caution (probe opens while a machine is open are refused; audit fork call sites) |
| b269fd79 | refactor(engine): the engine no longer asks a core for its surfaces | skip as-is (fork binds ce_session_surface_*) |
| e1faefde | refactor(engine): remove the history functions nothing calls | skip as-is (fork binds the manual greenzone drive) |
| dfe7e9d7 | refactor(engine): remove the control-name functions nothing calls | skip as-is (fork binds the control-name functions) |
| 0c5ff867 | refactor(engine): remove six more engine functions nothing calls | skip as-is (fork binds most of the six) |
| 8e1ecdce | refactor(mcp): ce_mcp_service takes no frame | portable (engine + C# signature change in EngineMcp) |
| 4879058b | docs(state): the checksum paragraph no longer names the removed archive | docs check (rides 805c705c, not taken) |
| f6cd0d82 | feat(recovery): each window keeps its own crash copy, and every window that ended is offered | portable-check (C# recovery: a folder per window) |
| a649d21e | docs(engine): say truly why ce_gl_available stays, and what a failed write of the history to disk tells nobody | docs check (engine comments) |
| a0b1de70 | fix(minibox): a core stopped by a refused memory protection stays stopped, and the message says how to fix it | rides the miniBox bump (owner's) |
| 2bf9272d | fix(window): quitting asks about unsaved RAM Watch, Lua Console and Macro Input changes, and a failed save stops it | check (fork AskSave already asks per tool; failed-save nuance) |
| 69becd38 | fix(settings): every change of a core's settings starts the machine again, after a question that says what is lost | larger C# batch (fork binds ce_session_apply_settings; behaviour decision is the owner's) |
| c4363f7b | fix(state): savestate format 3 drops format 1 states and the old history files | engine batch with fd2069a6 (savestate format 2 to 3; owner's word) |
| 941be6ef | feat(tastudio): the undo history forgets its oldest steps past 1 GiB of memory | portable-check (C# undo byte budget beside the step count) |
| c344249a | refactor(themes): the 29 colour roles that painted nothing are taken out | check (fork themes carry the roles, but WinForms uses some: ShadedBackground) |
| 476699e3 | fix(firmware): the window picks firmware with the machine's own settings | rides 6a6d5081 (engine) + check (C# firmware picking) |
| 12938ebf | fix(packages): the package tests read a machine with only an id as the engine does | check (package tests read a machine by id only) |
| 376a6182 | fix(new-project): a value the new machine does not offer goes back to its default, and is said | check (C# New Project wizard value fallback) |
| 09a39fad | fix(mcp): create_project takes a renderer and refuses the machine setting | check (C# MCP create_project renderer/machine; docs through a change named to the owner) |
| 729dc337 | fix(settings): new settings from a script mark the project as not saved | rides 69becd38 (script settings mark the project unsaved) |
| b7748f22 | fix(qt): integer scale counts the screen's own pixels on a screen scaled to 125% or 150% | skip (Qt picture placing) |
| 9491aa7d | fix(gl): the OpenGL bridge waits for the card before it answers how far the card has got | portable (engine GL bridge; same file here) |
| 11c68302 | fix(project): a save records the Chimera build and savestate format again, and an open says when the states cannot be read | already here (fork writes all four headers and the open note) |
| 88a787b4 | feat(engine): memory reads that only copy go through miniBox's new copy call | portable engine, rides the miniBox bump (optional bind, falls back) |
| f30c716c | fix(qt): a paused picture is placed again when the window moves to a screen of another scale | skip (Qt picture item) |
| be3c83c2 | fix(new-project): a machine with only an id is chosen as the engine chooses it | check (C# New Project wizard machine choice) |
| fd2069a6 | feat(history): a marker behind the end of the greenzone keeps its state | engine batch with c4363f7b (marker states in format 3; owner's word) |
| ebc683c4 | fix(engine): a question to a core holds the one machine; a script ends a held frame first | rides dc4cc461 |
| b3af145a | perf(tastudio): one movie line is read without the whole movie, and a paste writes the journal once | portable (engine new exports; owner's word) + check (C# movie reads/edits) |
| ff862133 | docs(project): a project's list of compiled code is for information only | portable (docs) |
| 2fefd2d4 | fix(cache): a damaged compiled-code file is compiled again instead of run | portable (engine cache trailer; same file here) |
| dac3b6bf | fix(firmware): a firmware row stands for every declaration of its id, and is optional only when all are | check (C# firmware window row optionality) |
| 7dc92a88 | fix(media): an empty folder is packed into the image, as it is on the dump | portable (engine media) |
| e8ff5955 | docs(media): the order of records inside an ISO folder is kept, and a test holds it | portable (docs) |
| a015284d | fix(recovery): a crash copy with no readable journal is compared, not deleted, and nothing a window keeps goes unmentioned | portable-check (C# recovery with no readable journal) |
| d0048679 | refactor(session): TAStudio's part of the project is read and written by two functions of their own | skip (upstream file move) |
| c0ee08e9 | refactor(session): TAStudio's part of the project moves to a file of its own | skip (upstream file move) |
| 907c076b | refactor(recovery): the crash copy's folder format is a class of its own, RecoveryFolder | skip (upstream file move) |
| 5985f76b | fix(gl): a load keeps the old context when the names it would take again pass a limit | portable (engine GL bridge load limit; same file here) |
| 50581f20 | fix(ci): the theme roles test is left out of a build for another system | skip (upstream CI packing) |
| 48ce0985 | docs(state): format 3 refuses every state from before 2026-10-18, not only those from before 2026-09-20 | portable (docs; rides format 3) |
| ff00c527 | fix(window): the quit's questions end the program from the close button, and a question left with Escape stops the quit for good | check (rides 2bf9272d; close-button and Escape nuances) |
| 06df89bb | fix(gl): settled answers also cover NV occlusion queries and every getter, with the measured figures corrected | portable (engine GL bridge; rides 9491aa7d) |
| 5ecc48ab | fix(window): a folder made in Output for a save dialog goes again when nothing is saved there | check (C# save dialogs in Output) |
| 3930f56c | fix(settings): the restart question says truly what a restart does | rides 69becd38 (restart question wording) |
| a84e1d71 | perf(tastudio): lengthening the movie and undoing a paste write the journal once, and large edits go in pieces | portable engine (rides b3af145a journal writes) + check (C# edits) |
| cf2760b6 | fix(cache): a compiled-code file cut short or damaged at its end is compiled again too | portable (engine cache .chimera trailer; rides 2fefd2d4) |
| 5829aaf9 | fix(minibox): a core's own refused memory protection stops it in the call, and the advice is Linux's only | rides the miniBox bump (owner's) |
| 1ecae031 | docs(engine): RAM Search still keeps a read view of a core's memory, and a test checks the copy call is there | docs check (rides 88a787b4) |
| 8b1d10c5 | fix(firmware): a merged firmware row shows the condition of the declaration that makes it required | check (C# firmware row condition) |
| c05538fc | docs(media): the table of what is kept constant names an empty folder's mode, and the test reads every tree back | portable (docs; rides 7dc92a88) |
| 5b5446a0 | fix(gl): a core that deletes a held shader's name after a load frees it, and the loads that kept the old context are counted aloud | portable (engine GL bridge) |
| 66d589c8 | refactor(recovery): RecoveryFolder's functions move to a file of their own | skip (upstream file move) |
| 5c67703b | docs(design): the crash copy's folder code and TAStudio's part of the project get files of their own | skip (upstream design log) |
| 5e6a3411 | fix(state): kept marker states drop when unpinned, leave no hole on replay, and clarify seek timing | rides the format-3 batch (engine state history) |
| 22dd0372 | fix(cache): Pre-Compiled Modules checks .chimera files, piece buffer drops thread_local, and old caches stay unchecked | portable engine (rides the cache trailer) + view-model part skip |
| 30d5642a | fix(window): closing a file or folder dialog gives no answer on every system, and the quit test answers both dialogs | skip (Qt file dialogs) |
| 54bfa68c | docs(cores): a declared default must not override an emulator's own settings for a game | portable (docs/porting-a-core.md rule; not here yet) |
| 1bec453e | docs(design): record the survey for per-game emulator settings vs declared defaults | docs note (upstream survey) |
| 19764afb | feat(tastudio): put editing actions at the top of the piano roll right-click menu (#836) | check (C# TAStudio context-menu order, #836) |
| 8d623862 | test(ui): wait for recorded frames in quit-questions and sidebar places in test_theme | skip (Qt tests) |
| 887968f3 | feat(lua): Stop, Toggle and Stop All end a running script whose code never waits | portable-check (C# Lua host must stop a script that never waits) |
| bfba44bf | fix(mcp): the MCP server answers an agent in English whatever the window's language | check (fork MCP answers are English text already) |
| 1ecdf4e9 | fix(lua): the Lua functions' own errors are in the window's language | skip (fork has no Lua translation tables) |
| d1afa023 | fix(lua): client.closerom and client.openproject say when they let unsaved changes go | portable-check (C# closerom/openproject unsaved-changes line; absent here) |
| 39f6a2f5 | docs(ui): say what a Lua script reaches of the view models, as it is | docs check (what a script reaches) |
| edbb9958 | fix(mcp,lua): keep session MCP answers English and report unsaved changes when openproject closes a project that cannot start | portable-check (rides d1afa023) |
| caecc0c6 | docs(minibox): the sandbox's specification says what a state holds of a game's files | rides the miniBox bump (owner's) |
| a7228e65 | feat(engine): a project's clock start reaches the core's start-up code | portable (engine; optional miniBox bind, clean refusal without the bump) |
| 641859a3 | chore(minibox): check-wbx.sh checks x86-64 thread-local images for Intel Macs | rides the miniBox bump (owner's) |
| 1c20e549 | feat(engine,ui): chimera-run --new-project uses the same settings and slot rules as New Project | portable engine (new ce_package_* exports; owner's word) |
| cc98019e | test(ui): normalize framesIn speed checks via rateIn helper | skip (view-model test helper) |
| 7cc81fd2 | feat(gl): return deleted OpenGL names using guest live-name bitsets (WP-39) | portable engine, rides the miniBox bump (GL live-name bitsets) |
| 2dbcc1bc | fix(ui): keep branch row colors per branch, wake paused Lua scripts during encode, and test core-window quit (#840, #842, #843) | mixed: #840 check (C# branch rows), #843 portable-check (wake paused Lua in encode), #842 skip (Qt test) |
| 2a80ccd9 | test(ui): combine floating-tool and core-window quit checks in quit questions (#842) | skip (Qt test) |
| 0a9bd8a5 | fix(qt): fix settings wrapping, inline analog edit, marker contrast, and theme refresh (#847, #849, #850, #851) | skip (Qt bundle) |
| 28494b3c | feat(media-maker): support FAT12 floppy sizes, blank floppies, and raw sector writes | portable engine (new ce_media_make_floppy; owner's word) + check (C# MediaMakerForm) |

The numbers in the larger commits are upstream's measurements on their
machines. Which of the candidates are taken, whether the miniBox bump,
the new exports and the format raise are the owner's, are decisions for
the owner.

## The fifteenth batch: upstream after the fourteenth (2026-12-19)

Upstream main has not moved since the fourteenth batch was assessed:
`git ls-remote upstream refs/heads/main` still answers 3422b18d
(2026-12-16), verified 2026-12-19, and the topic branches upstream still
carries (`decisions-1215-*` and the like) are already merged into it
(`decisions-1215-1` checked to be an ancestor). So there is no fifteenth
batch of new upstream work to assess. What follows instead is where the
fourteenth table stands after this fork cut 1.9.0 (0f8de104) from it:
what was taken, what checks found the work already here, and what
remains. Nothing was ported, built or run for this reading; it is git
history and reading the C# and docs named below.

### Taken into 1.9.0 since the fourteenth assessment

- **Engine rounds A, B and C** (`092be8a4`, `e247edff`, `508d9dd8`): one
  machine in a process (dc4cc461, ebc683c4); the GL bridge set (9491aa7d,
  06df89bb, 5985f76b, 5b5446a0) and the compile-cache trailer pair with
  its engine half (2fefd2d4, cf2760b6, 22dd0372); the clock start at
  creation (a7228e65); machine defaults (6a6d5081); copy-only reads
  (88a787b4); empty folders in media (7dc92a88); the `.chimeraMultiFile`
  removal (25cc994f); `ce_mcp_service` without its frame (8e1ecdce); the
  miniBox bump to c6550548, which carries the refused-memory stops
  (2b45660e, a0b1de70, 5829aaf9), the TLS check (641859a3) and the
  specification wording (caecc0c6); savestate format 3 (c4363f7b,
  fd2069a6, 5e6a3411); firmware `required` everywhere (aef7751b,
  dac3b6bf, 8b1d10c5, and the wizard half of 476699e3); the shared
  `ce_package_*` new-project rules (1c20e549); `ce_session_movie_lines`
  and `ce_session_movie_set_range` (b3af145a, a84e1d71 as engine
  exports); and `ce_media_make_floppy` with the Media Maker window's
  size and sector fields (28494b3c).
- **The four window candidates:** settings always restart the machine
  (69becd38, 3930f56c, 729dc337; `5b3bd252`); per-window recovery
  (8954570a, f6cd0d82, a015284d; `5142514d`); the quit questions
  (2bf9272d, ff00c527; `0f6c5c61`); and the Lua four - stop for code
  that never waits in this window's scoped form (887968f3), the
  `closerom`/`openproject` unsaved-changes line (d1afa023, edbb9958),
  paused scripts waking at encode start and branch rows keeping their
  lag colour (2dbcc1bc's #843 and #840; `283c7b7a`).
- **Two release fixes CI found on the 1.9.0 commit:** the missing
  `<algorithm>` include for `std::stable_sort` in `project.cpp`
  (`aa06fd76`), and the kept-pictures thread-count test fix (709ea0f4;
  `0f8de104`), which the thirteenth assessment had left as skip
  (test-only) until the runner failed it.

### Already here when checked

- 51e401b8 (the input display's Previous Frame Input colour while
  recording): `OSDManager` already picks `LastInputColor` while the
  movie is recording and `MovieInputColor` otherwise.
- d189627a (Up and Down on a picked analog cell): already the fork's
  `Analog Increment` / `Analog Decrement` hotkeys (Up, Down, Shift+Up,
  Shift+Down), driving `TAStudio.AnalogIncrementByOne` and kin.
- be3c83c2 and 12938ebf, engine-reading half: a machine with no `when`
  list is selected by its `id` (`MachineConfig.Selects` falls back to
  the id, and `MachineFor` falls back to the first machine declared),
  which is also what the package tests read. The wizard's
  value-not-offered half is separate, below.
- ab168a0c (theme list colours): already conforms, per the fork theme
  audit above - the lists take their row, header and gridline colours
  from the theme.
- bfba44bf and edbb9958's English half: this fork has no translation
  tables, so session MCP answers are English literals already.

### Still open

- **The owner's calls.** 972da573's roster cleanup: `emulator` and
  `tested` are still in all 83 rows of `official-cores.json`. The
  engine removals (805c705c, b269fd79, e1faefde, dfe7e9d7, 0c5ff867)
  stay untaken - this fork binds those functions and uses them. The
  theme-role removal (c344249a) stays untaken: the audit above found
  28 of the 29 roles paint here.
- **#815 is ported but not merged.** Export Video writing one file at
  the largest size (1530629b) is done on `feat/815-one-file-largest-size`
  (`81a20b57`, `f7b2d30c`) and is in neither `chimera-csx` nor 1.9.0.
  Merging that branch, or leaving it, is the owner's.
- **C# checks not yet done:** the undo history's byte budget (941be6ef;
  `TasMovie.History` caps by step count only); the piano-roll
  right-click menu's order (19764afb, #836; in this window the editing
  actions still sit below Markers, Deselect and the seek items in
  `RightClickMenu`); MCP `create_project` taking a renderer and
  refusing the machine setting (09a39fad; `McpProjectRequest` has no
  renderer field, and `docs/mcp-server.md` changes go through a change
  named to the owner); a wizard value the new machine does not offer
  going back to its default and being said (376a6182; no such path was
  found in `NewProjectWizard` in this reading); no two items of one
  menu sharing a shortcut letter (48d16ab5; no check or test for it was
  found); key names stored the same on every system (9d2d03aa; not
  settled by this reading - bindings are name strings such as
  `Shift+R` and `Equals`, parsed on the input side); the empty Output
  folder a cancelled save dialog leaves (5ecc48ab;
  `MainForm.CoreLog.CoreLogDialogDir` makes the folder as the dialog
  opens and nothing removes it on cancel); the old hotkey names
  (9ba839e3; this fork still calls them Open ROM, Close ROM and Load
  Last ROM and reads them, so there is nothing to drop until it
  renames); and `tools/detach-core-checkout.sh` (f7ff86cd; still in
  `tools/`).
- **Docs still to write:** the declared-default rule (54bfa68c; not in
  `docs/porting-a-core.md`); format 3's date (48ce0985:
  `docs/state-manager.md` and the `state_format.hpp` comment still say
  the refused files were written before 2026-09-20, where the code
  refuses every format 1 state by number - everything before
  2026-10-18; the code is right and the words are wrong); Mesa first on
  a Mac (8072944f; not in `docs/gpu-bridge.md`); the compiled-code list
  being information only (ff862133; wording not found); the media
  order and empty-folder table (e8ff5955, c05538fc; the engine halves
  are in, the docs wording is unchecked); RAM Search's read view and
  the copy call (1ecae031; wording not found); single instance mode on
  a shared Windows computer (06099936; the mutex and pipe names here
  are computer-wide GUIDs, the same behaviour, undocumented); and what
  a Lua script reaches (39f6a2f5; no counterpart document here).
  `rebuildOnStateLoad` being for OpenGL renderers (ba067303) is
  implied by `docs/gpu-bridge.md` but never said in so many words.
- **a649d21e does not apply as-is.** Upstream corrected comments for
  functions it had removed. This fork kept
  `ce_session_greenzone_spill_failed` and its window asks it
  (`ChimeraEngine.GreenzoneSpillFailed`), and binds `ce_gl_available`;
  the corrections become relevant only if the removals are ever taken.

The numbers in the larger commits are upstream's measurements on their
machines. Which of the candidates that remain are taken, whether the
roster fields go, and whether the #815 branch merges, are decisions for
the owner.

## The sixteenth batch: upstream after the fifteenth (2026-12-22)

Upstream main is acc41af8 (2026-12-21), 8 commits that are not merges
(13 with merges) after 3422b18d, where the fifteenth batch stopped. The
miniBox submodule does not move in this range. The topic branch upstream
still carries (`fix/issues-860-861`) is already merged into main. One of
the eight, the falling snow (ef64d66a), was ported on 2026-12-21 as
e4483994 on this fork's feat/fifteenth-remainder branch. Nothing else was
ported, built or run for this reading; upstream was fetched, its diffs
read, and the fork surfaces named below checked by reading the C# and
C++ cited.

### The short answer

- **Portable: the poke refresh and the Lua Console trim (48bd628a,
  #854 and #857).** The engine export `ce_ramsearch_refresh_current`
  ports directly: this fork's `ram_search.cpp` has the same
  `snapshotImage` and `readValues` it reads through, and the new engine
  test travels with it. The window half is small: this fork's
  `RamPoke.Ok_Click` writes the watches with no word to the other RAM
  tools, which refresh only through their own `UpdateValues`, so a poke
  from one window is invisible in the others while paused until a refresh
  happens by other means. The Lua Console here trims its kept lines with
  `RemoveAt(0)` on a list past 2,000 lines (the output box itself stops
  growing at its own 100-message flood cap), which is the same
  shift-on-every-line shape upstream replaced with a deque and
  incremental removals; trimming in batches, or keeping the lines in a
  queue, is the same fix at this fork's smaller cap. The commit's third
  part, keeping TAStudio in place across fullscreen (#856), is Qt window
  geometry: this fork's TAStudio is its own form and fullscreen changes
  only the main window, so there is nothing to port.
- **Portable, small: the average beside the instant FPS (084dbd7e,
  #864).** This fork's Encode Video window already shows a recent rate -
  a trailing window of 120 frames or one second - and uses it for the
  remaining-time estimate, so the instant half is here in substance. What
  upstream adds is the cumulative average in parentheses ("42 fps (avg
  60 fps)"): a small display change in `VideoEncode.Snapshot` and
  `EncodeVideoForm.ShowProgress`, which have the start time and the count
  to say it. Its other half, View > Display FPS staying live while
  encoding, needs checking in this window, where an encode runs through
  the presenting run loop rather than a borrowed machine.
- **Check: the re-entrant Lua turn guard (fb93ca61, one half).** Upstream
  tracks coroutines already active on the call stack so a re-entrant
  yield turn cannot resume one and stop its script. This fork pumps
  paused scripts differently - `emu.yield()` yields the NLua thread
  (`LuaLibraries.EmuYield`) under callback prohibitions, from the one UI
  thread - so whether the same re-entry can happen here needs a look at
  that pump before the guard is borrowed or dismissed. The commit's
  other halves do not apply: the crash-recovery race is upstream's
  two-thread save (this fork's journal appends synchronously per change
  and closes with removal on a clean end), and the rest is Qt test
  stabilisation.
- **Taken: ef64d66a** (falling snow), as e4483994.
- **Skip: 5ca72beb** (removing the BizHawk Christmas snow egg: this fork
  never had it - no Christmas code was here before the falling snow was
  ported, and TV static is a separate idle choice that stays), which is
  the predecessor of the ported ef64d66a in any case.
- **Skip: c21c8698 (#860, #861)**, Qt and QML throughout (the piano roll
  item, the Lua Console's QML). This fork's InputRoll has no
  picked-analog-cell highlight to clear on a focus change, and the Lua
  Functions List here is a WinForms list whose columns the person already
  resizes.
- **Skip: 7dbcab5f (#862).** The leak it fixes is upstream's queued Lua
  shape tables, serialised to QML on the next script start. This fork's
  `gui.*` calls draw at once onto GDI+ display surfaces (`GuiApi`), which
  are cleared wholesale, so shapes cannot accumulate in Lua. The one
  visible difference: stopping a script leaves its last drawings until
  the next frame clears the surface, where upstream clears them at once.
- **Skip: 4303fce4** (a Qt test's timing wait).
- **Still the owner's, unchanged by this batch:** the roster fields
  (972da573: `emulator` and `tested` are still in all 83 rows of this
  fork's `official-cores.json`), the engine removals and the theme-role
  removal left untaken in the fifteenth batch, and whether the #815
  branch merges.

### The eight commits

| Commit | Subject | Verdict |
| --- | --- | --- |
| 4303fce4 | test(qt): wait for pause to settle before saving in quit-questions.py | skip (Qt test) |
| 084dbd7e | feat(encoder,session): show live instant FPS while encoding a video (#864) | portable, small (average beside recent rate); Display FPS half to check |
| fb93ca61 | fix(vm,qt): drop crash recovery right after save, guard re-entrant Lua turns, and stabilize CI tests | check (Lua guard); rest skip or already here |
| 7dbcab5f | fix(lua): replace paused emu.yield() draw shapes per pass, clear on stop, and cap draw list (#862) | skip (no shape queue here) |
| c21c8698 | fix(qt): unpick TAStudio analog cells on outside focus, draw a 1px translucent cell border, and fix Lua Functions List grid (#860, #861) | skip (Qt) |
| ef64d66a | feat(ui): falling snow over the idle eye replaces the Snowy null core's white noise | taken (e4483994) |
| 5ca72beb | refactor(ui): remove BizHawk Christmas snow easter egg | skip (never here) |
| 48bd628a | fix(ui): refresh RAM tools on poke, keep TAStudio in place on fullscreen, and avoid Lua Console resets at 10K lines (#854, #856, #857) | portable (engine export, poke hook, console trim); fullscreen half skip |

### Not proved

Nothing was ported, built or run for this assessment: upstream was
fetched, the eight diffs read, and the fork surfaces checked by reading
the code named. The numbers in the larger commits are upstream's
measurements on their machines. Which candidates are taken is the
owner's decision.

## The seventeenth batch: upstream after the sixteenth (2026-12-26)

Upstream main is 6cf09616 (2026-12-26), 15 commits that are not merges
(20 with merges) after acc41af8, where the sixteenth batch stopped. Four
of the fifteen are README-only presentation changes (dc056b29, a2b7df96,
f769dbcf, f35240a9), disregarded here as instructed; the eleven below are
assessed. The miniBox submodule does not move in this range. Nothing was
ported, built or run for this reading; upstream was fetched, the diffs
read, and the fork surfaces named below checked by reading the C# and
C++ cited.

### The short answer

- **Engine candidate: the greenzone nearest clamp (cd47f431, #872).**
  When an edit waits to be applied, `ce_session_greenzone_nearest` now
  clamps to the edit frame, so no caller planning a seek sees the states
  the seek itself will drop. This fork's engine has the same
  `editedFrom` bookkeeping and the same pre-fix `greenzone_nearest`
  (with the external-file maximum from 48bd628a ported here), so the
  engine half ports as written: split the raw nearest out, clamp in the
  exported call, and point the two internal callers that must not clamp
  (the rerecord count in `ce_session_movie_load` and
  `rerecordIfDropping`) at the raw one. The view-model half mostly
  follows by itself: this fork's seek planning asks the history for the
  state at or before its target minus one and loads that state, so a
  clamped nearest is what its long-seek question and its replay already
  start from. Its turbo-seek piece starting past a pending edit is the
  part to check while porting, as upstream's test names it: seeking when
  the machine stands past an un-applied edit.
- **Window candidate: keep playing after rewinding (97588401, #868).**
  A setting beside this fork's existing "Keep playing after loading a
  branch" (`KeepPlayingAfterBranchLoad`, in TAStudio's settings):
  rewinding while playing keeps playing on release, for the rewind
  button, the rewind hotkey and wheel-up, turbo or not, while rewinding
  paused, pausing mid-rewind and ordinary seeks still pause. The fork
  surfaces are the same shapes - the settings checkbox, `RestorePosition`'s
  pause, the PlaybackBox rewind button - so it ports as a window batch
  of its own.
- **A batch of its own: the MCP and Lua inputs (cf945cf2, #876).** Three
  parts. The build-mismatch details are the portable small part: engine
  exports for the connected chimera-mcp's path and missing tools, carried
  in `status` and `server_info`; this fork's engine MCP service is the
  shared code and its window-side server_info is `McpHostTools`, so both
  halves have homes here. The `lua_input` tool (a host keyboard and
  pointer overlay scripts poll through `input.get()` while paused, never
  touching game controllers) is window-side in upstream's host-input
  view model; here it is a window tool in `McpHostTools` plus somewhere
  for the Lua input libraries to read - a design of its own, not a port
  as-is. The `run_lua` script scope (calling functions and reading
  locals inside a running script through a live `_ENV` proxy over its
  coroutine) is the largest part; this fork's scripts are NLua threads
  under `LuaLibraries`, so the upstream bridge code does not carry over
  mechanically. Any of it also edits `docs/mcp-server.md`, which changes
  only named to the owner (the thirteenth batch's policy note).
- **The owner's roster rows (7f74ab67, 6cf09616):** PCBox and
  PCSX-Reloaded join upstream's official roster; this fork's
  `official-cores.json` has neither row (its pcsx row is PCSX2). Taking
  them, and the count wording that rides with 6cf09616 in upstream's
  AGENTS.md and new-core.md, is the owner's, as before. Their README
  parts are disregarded here.
- **The owner's third-party sync (26eb9ed0):** five more of the owner's
  own cores (AmiArcadia, Exodus, MAME 2003-Plus, Minima68, Z80 TV Game)
  join upstream's `third-party-cores.json`. This fork's file still lists
  the earlier five. Syncing it (and the README's third-party table) is
  the owner's to decide, as the file is information only.
- **Already diverged, deliberately (c1098ead):** upstream generalised
  its credits line to "different LLM agents" and dropped commit
  trailers. This fork's credits were changed on 2026-12-22 to the
  owner's wording (OpenCode and various models) with assisted-commit
  trailers kept, so there is nothing to take.
- **Skip: the #877 Fusion controls** (a3db2e7e, f306df24, c6f1a3c0), Qt
  widget styling and sizing throughout. This fork's Controller
  Configuration is a WinForms form; it has no Fusion TabBar to
  re-highlight and no QML sizing to settle.
- **Skip: 32e42e35** (making upstream's macOS test workflow manual-only).
  This fork has no macOS workflow; its release workflow builds Windows
  and Linux only.

### The eleven commits

| Commit | Subject | Verdict |
| --- | --- | --- |
| 6cf09616 | docs(cores): add PCSX-Reloaded (PS1) to official roster and README (#884) | owner's (roster row; README part disregarded) |
| 26eb9ed0 | docs(cores): add five third-party cores by CloakTheLurker (#883) | owner's (sync this fork's third-party file) |
| 32e42e35 | ci(macos): make macOS test workflow optional (manual only) | skip (no macOS workflow here) |
| c1098ead | docs(credits): generalize AI assistant note to different LLM agents | already diverged (owner's 2026-12-22 wording) |
| a3db2e7e | fix(ui,controls): replace Fusion TabBar highlight range in player tabs (#877) | skip (Qt Fusion) |
| f306df24 | fix(ui,controls): settle overflowing player TabBar scroll origin on macOS (#877) | skip (Qt/macOS) |
| c6f1a3c0 | fix(ui,controls): size Controller Configuration to fit analog controls and all core tabs (#877) | skip (Qt QML sizing) |
| cf945cf2 | feat(mcp,lua): add lua_input, run_lua script scope, and build mismatch details (#876) | batch of its own (mismatch details portable small; lua_input and script scope are designs here) |
| cd47f431 | fix(engine,session): ignore stale greenzone states after un-applied edits when seeking (#872) | portable (engine; fork seeks follow) |
| 7f74ab67 | chore(cores): add PCBox official core (#870) | owner's (roster row) |
| 97588401 | feat(tastudio): option to keep playing after rewinding (#868) | portable (window candidate) |

### Not proved

Nothing was ported, built or run for this assessment: upstream was
fetched, the diffs read, and the fork surfaces checked by reading the
code named. The numbers in the larger commits are upstream's
measurements on their machines. Which candidates are taken is the
owner's decision.

## The eighteenth batch: upstream after the seventeenth (2026-12-30)

Upstream main is 3c5afcbe (2026-12-30), 14 commits that are not merges
after 6cf09616, where the seventeenth batch stopped. Two are README-only
(badge switch and its revert) and are not assessed, as before. The
miniBox submodule does not move in this range. Nothing was ported, built
or run for this reading; upstream was fetched, the diffs read, and the
fork surfaces named below checked by reading the C# and C++ cited.

### The short answer

- **Taken already: the CI overhaul (70b39877, 2b25a28).** Adapted on
  2026-12-29 as 472bf91f with its follow-up fixes (5f21d787, 9e7c4a8c,
  81665398, 2547d41b): preflight with the parent-passed docs skip, the
  miniBox/setting caches, one synth build shared by artifact, apt
  retries, 02:00 schedule. One deliberate divergence stands: upstream
  pins ubuntu-24.04 runners, this fork reverted to ubuntu-latest because
  AboutWindow's theme roundtrip fails deterministically on the 24.04
  image and passes on ubuntu-latest and locally (recorded in the design
  log's correction). Upstream's Qt static-library sharing, test_vm
  sharding and arm64 matrix were not taken (no Qt or view-model tests
  here, x64-only).
- **The owner's call, and it cuts against this fork's 2026-12-29
  decision: SQLite removed upstream (dd48f2b0).** Upstream removed the
  Lua SQL library and the e_sqlite3 build altogether (owner-decided
  there, 2026-12-29): nothing in the engine, movies, projects or window
  used it, and the submodule was 1.6 GB. This fork vendored the
  amalgamation the same day (9ce1e277) at the owner's instruction that
  e_sqlite3 be bundled from this repository rather than built from the
  upstream tree - which already answers upstream's clone-size reason
  (9.5 MB of two files here, not 1.6 GB). What remains is a straight
  choice: keep the BizHawk-compatible Lua SQL library and its ~1 MB
  (compressed) in the bundle, or follow upstream and delete the library,
  `SQLiteApi`, the vendored files and the e_sqlite3 target, breaking
  scripts that use SQL. Either way the vendored build is not a
  halfway state upstream has: there, SQL is gone.
- **Portable, small: the processor name on ARM Linux (b4715019, #892).**
  The engine's host-machine name is read with an x86-only instruction;
  upstream falls back to `/proc/cpuinfo`'s model name, then
  `/proc/device-tree/model`. This fork's `host_machine.cpp` is the same
  engine file with the same x86-only read, and its reports name the
  processor from it, so the engine half ports as written with its test.
- **Portable, internal: system libraries for Linux builds (56151eda).**
  A `system_libraries` Meson option (lua, openal, sdl3, sqlite, zstd
  there) lets a distribution build against its own libraries, refusing
  the option on Windows and macOS and stopping the build when a named
  library is missing. Adapted here it would name lua, openal, sdl2 (this
  fork is on SDL2), zstd and - while SQLite stays - sqlite. Its one
  behaviour line is already met by the vendored build: upstream turns
  foreign keys on in the SQL library because a system's SQLite may not;
  this fork's vendored e_sqlite3 is compiled with them on. CI does not
  build with the option upstream, and neither would this fork; it is
  for distribution packaging only. dc273f84 only records the owner
  approval for it.
- **A larger batch: lossless 16x encode preset (443b6262, #890).** Each
  machine pixel becomes a sharp 16x16 H.264 block, written from the
  small picture without materialising the large one (`h264_blocks.cpp`,
  385 lines, fed to ffmpeg as a copy stream through the nut muxer).
  This fork's encode path is different: `FFmpegWriter` streams raw
  frames to an ffmpeg subprocess, and its presets live in
  `FFmpegWriterForm.FormatPreset`. A C# version that upscales each
  frame sixteenfold before handing it to ffmpeg would work but gives
  back exactly the memory and speed the upstream design exists to avoid
  (a NES frame is 4096x3840), so this wants its own design here, not a
  port as-is.
- **An engine batch: bounded headless MCP stalls (f8c51a03 and 3c5afcbe,
  #897).** Opt-in request/stall timeouts and heartbeat for chimera-mcp,
  mid-call cancellation between frames (`ce_session_seek_stop`, live
  frame/step counters on the session), structured stall errors, status
  answered while busy, and wedged-core escalation through
  `wbx_stop_guest`. The headless code is the shared engine code this
  fork also ships (`mcp_local.cpp`, `chimera-mcp.cpp`), and this fork's
  session has the internal `wbx_stop_guest` already but none of the
  seek-stop or live-frame machinery, so it ports in principle as a
  large engine batch with its `engine_mcp_headless_bounds` test. The
  window's MCP tools are out of its scope (they run on the UI thread),
  and it edits `docs/mcp-server.md`, which changes only named to the
  owner.
- **The owner's roster rows (fec4a8cf):** OpenCDi and BoxedWine join
  upstream's official roster (85 to 87 there; both had published
  nightlies). This fork's roster has neither row. Their README parts
  are not assessed; the JSON rows are the owner's to add or not, as
  PCBox and PCSX-Reloaded were.
- **Skip: c98b5d03** (piano roll wheel speed on native Wayland). The
  change is in upstream's Qt roll, which follows scroll-event pixels; on
  Wayland Qt gives pixels for a wheel too, at about 15 a notch. This
  fork's WinForms roll receives wheel deltas, not Qt pixel events, and
  runs through X11/XWayland under Mono, where the event shape upstream
  already handled is the one it gets. b18acdd9 only records the owner
  approval behind it.
- **Skip: b18acdd9** (design-log record of that approval; no code).

### The twelve commits

| Commit | Subject | Verdict |
| --- | --- | --- |
| 3c5afcbe | fix(mcp): satisfy machine-change and text checks after #897 | with f8c51a03 |
| f8c51a03 | feat(mcp): make headless chimera-mcp stalls visible and bounded (#897) | engine batch |
| dd48f2b0 | build(sqlite): remove SQLite and the Lua SQL library | owner's call (against this fork's vendoring) |
| dc273f84 | docs(design): record owner approval for system_libraries option (#893) | skip (approval record) |
| 56151eda | build(meson): a Linux build can use the system's libraries | portable, internal |
| b18acdd9 | docs(design): record owner approval for Wayland trackpad scrolling (#891) | skip (approval record) |
| 443b6262 | feat(encode): a lossless 16x preset for pixel games, encoded by Chimera (#890) | larger batch (own design here) |
| b4715019 | fix(report): a bug report names the processor on ARM Linux (#892) | portable, small (engine) |
| c98b5d03 | fix(tastudio): the piano roll scrolls at full speed on native Wayland | skip (Qt Wayland) |
| 2b25a28d | fix(ci): fix job-level env context and dynamic matrix syntax | taken (in 472bf91f) |
| 70b39877 | ci: overhaul CI for speed, reliability, and simpler matrix | taken, adapted (472bf91f and fixes) |
| fec4a8cf | docs(cores): register OpenCDi and BoxedWine official cores (#887, #885) | owner's (roster rows) |

### Not proved

Nothing was ported, built or run for this assessment: upstream was
fetched, the diffs read, and the fork surfaces checked by reading the
code named. The numbers in the larger commits are upstream's
measurements on their machines. Which candidates are taken is the
owner's decision.
