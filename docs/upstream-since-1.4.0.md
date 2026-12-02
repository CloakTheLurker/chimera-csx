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
