# Encoding a video

A video is an encode of a run. In Chimera it is one act, in one window, and it is over when the window closes.

## What it replaced

The BizHawk lineage made a video out of three commands that had nothing to do with each other, in an order nobody told you:

1. `File > A/V Writer > Config and Record A/V...` - pick a writer, pick a codec, pick a file, and the recording starts *now*, wherever the emulator happens to be sitting.
2. Play the movie. However you like. At whatever speed. If you forgot, you recorded nothing; if you started late, you recorded part.
3. `File > A/V Writer > Stop A/V Writer`. If you forgot this one, the file was never closed and some of it was never written.

Every one of those steps could be done wrongly, and the result of doing them wrongly was a file that looked plausible and was not what you asked for.

## What it is now

`File > Encode Video...` opens a window that asks for everything at once:

- **the file** to write
- **the ffmpeg command** that fills it, written by hand or put there by a **preset**; the container it names (`-f`) decides the file's extension
- **the two markers** to encode between, inclusive at both ends
- **the picture**: an output size (or the size the core draws), whether to pad or scale to it, whether to sync to audio, and whether the OSD and the Lua layer are in shot - the same settings the A/V writer has always read out of the config, written to the same place

Start Encode winds the run to the first marker, reproduces it as fast as the machine will go, writes each frame out, closes the file, and puts the emulator back on the frame you were on. A video already at that name is not replaced without asking: the window opens on the same suggested name every time, and trying another size over the run you just made used to overwrite it with no word said. The window shows how far along it is, how many frames a second it is managing and roughly how much longer it will take. Stop ends it early and leaves a playable file of what got written. Closing the window stops it too: nothing keeps running behind the dialog.

## Presets

The Preset box above the command offers ready-made commands by name (issue 323): the default (H.264 and AAC in an MP4), four for YouTube at 2160 lines - landscape or portrait, scaled smoothly (lanczos, for pictures drawn as photographs) or sharply (nearest neighbour, for pixel art), at a quality YouTube keeps - and four that keep every pixel (H.264, H.264 in RGB, H.265 and UT Video, in Matroska); and **Lossless 16x for pixel games**, which is unlike the others: Chimera makes the H.264 itself, one 16x16 block per machine pixel, straight from the small picture without ever making the large one, and ffmpeg only copies it into the file (its command names the codec chimera_16x, which the encode replaces with copy when it starts ffmpeg). A NES game becomes a 4096x3840 video, written much faster than the YouTube presets. Pictures up to 256x544 at up to 120 frames a second are taken; larger ones, and Capture OSD, are refused with a message. Capture Lua, Resize to and One file at the largest size work. Picking one writes its command into the command box and nothing else; the command box is still what the encode uses, and an edit to it makes the Preset box say "Your own command". A command typed that is a preset's shows that preset.

## Markers, not frame numbers

The stretch is named by markers because a run already knows where it starts, where its input stops and where it ends - Chimera gives every movie those three permanently, and they follow every edit. The window opens on **Run start** to **Run end**, which is the whole run, which is most encodes. **Last input** is there for the common case of not wanting to publish a minute of an idle character after the final press.

## Read only, always

An encode reproduces a movie; it does not author one. While one is running the movie plays read only and `MovieSession.SuppressStateCapture` is set, so no greenzone state is kept and no lag is written down for the frames that go by. A run of a hundred thousand frames costs no memory and leaves the project exactly as it was found - looking at something should not change it.

Where the emulator was when the encode borrowed it is kept as a state file in the project's cache folder (`encode-restore-<id>.state`), written and read by the engine the way a branch's state is, and deleted when the emulator is handed back. It used to be kept in memory, and a machine whose state is bigger than 2 GB (a PlayStation 3's often is) could not start an encode at all (chimera issue 282).

The frames that go into the file are the frames the emulator produced, not a second rendering of them: the job does not emulate anything itself. It only makes the main run loop run a frame every iteration, unthrottled, and decides when to stop. `AvFrameAdvance` writes them out exactly as it always has.

## Frame 0

An encode whose first frame is 0 powers the machine on again instead of loading the state kept for frame 0 (upstream 639). A core can be set to keep no picture in its saved states (RPCS3's "Pictures in States"), and the first frames of the video then held whatever was on screen before the encode began - the screen at the frame the encode borrowed the machine from, not frame 0. Frame 0 is exact for every core this way; an encode that starts after frame 0 is unchanged and still loads the nearest state.

Powering on means closing the machine, which takes its greenzone with it. The greenzone is therefore written to a file beside the one kept to come back to (`encode-history-<id>.history`), and read back before that state is restored, so the project is left with the greenzone it had. The project, its movie, markers, branches, rerecords and settings are the ones that were open. RAM Search keeps its addresses here: they are addresses, not a borrow of the machine's memory. If the machine cannot be opened again it is tried once more; if it still cannot, the inputs are saved to `inputs-after-failed-encode.chimeraProject` in the project's cache and the project is closed, and the window says where they went.

An encode started while a Lua script is running loads the state at frame 0 as every other frame does: the script's own call is on the stack that closing the machine would tear down. Upstream does the same while a core's own window holds a frame (issue 610).

Starting an encode unpauses the machine and wakes the scripts that wait for a frame, once, before the first frame is written (upstream 2dbcc1bc, issue 843): a script waiting in `while client.ispaused() do emu.yield() end` wakes there and draws onto every encoded frame from the first, instead of starting a frame late. An encode a script starts itself does not wake them: its own call is on the stack.

## When the picture changes size

Some machines change the size of their picture as they run. A PlayStation game often does, between its menus, its videos and its game. A video file holds pictures of one size, so with no output size set, a frame of a new size starts a new segment: `name.mp4`, then `name_1.mp4`, `name_2.mp4` and so on, each holding the frames of one size in the order they came (issue 815).

There are two ways to get one file instead:

- **Resize to** a size of your own. Every frame is made that size, with black bars or stretched, as the Pad box says.
- **One file at the largest size** (off at first, kept with the window's other settings). Start Encode first plays the marked range once without writing anything, looking at each frame only to learn its size; the status line says "Step 1 of 2" while it does. It then plays the range again and writes one file at the largest width and height it saw ("Step 2 of 2"). With Pad ticked, a smaller picture goes in the middle of that size with black borders round it; without Pad it is stretched to fill it. Stop works in both steps; stopped in the first, nothing is written.

The two passes are one borrow of the machine: where the marked range starts is kept in a scratch state file (`encode-measure-<id>.state`), written when the first pass reaches it and read back to start the second, then deleted with the rest. Scripts have their turns in both passes, as in any encode.

With Resize to ticked the box is greyed out, and the window says the video is already one file at that size: the option changes nothing then.

A machine whose pixels change shape with the size (a picture 640 by 240 shown as tall as one 640 by 480, its pixels twice as tall as wide) is written in the shape it is shown in. If every picture in the range has pixels of the same shape, the file keeps that shape, as a file of one size does. If they differ, the file has square pixels, and a picture whose pixels are not square is first stretched along one side, the side that keeps every pixel, to its shown shape: that 640 by 240 picture counts as 640 by 480 when the largest size is found, and is written as 640 by 480.

## ffmpeg

ffmpeg ships in the bundle, in `dll/`, put there at build time by `tools/fetch-ffmpeg.sh`. Chimera used to name a version, a URL and a checksum and ask the person to go and fetch it the first time they wanted a video; there is nothing to ask any more.

It is the same static 4.4.1 build the frontend used to fetch on its own, pinned and checked twice: the archive by its own SHA256, and the binary inside it by the SHA256 the old code demanded before it would run one. The archive is a .7z, so the script bootstraps a static 7-Zip out of a .tar.xz when the machine has none - a build machine needs nothing installed for any of this. Downloads are cached in `build/deps`, so it costs nothing after the first build.

It is a separate GPL v3 program run over a pipe, and `dll/ffmpeg-LICENSE.txt` carries its licence, both hashes and the release it was built from.

## From a script

The same job, without the window:

```lua
local err = client.encodevideo("/tmp/run.mkv", 0, 1799, "-c:v ffv1 -c:a pcm_s16le -f matroska")
if err ~= nil then error(err) end
while client.encodingvideo() do emu.frameadvance() end
```

Two more answers may follow the command, one file at the largest size and padding, in that order; leaving both out reads the window's choices:

```lua
local err = client.encodevideo("/tmp/run.mkv", 0, 1799, "-c:v ffv1 -c:a pcm_s16le -f matroska", true, true)
```

That is what `tests/synth/run-witness.sh` uses to prove the whole path on every run: it encodes a stretch of a real project with the synthetic core and checks that the file holds exactly the frames that were asked for, both ends included, and that the emulator was handed back on the frame it was borrowed from. It counts them with the ffmpeg the build ships, not a system ffprobe: a gate must not depend on a tool the machine happens to have, and a CI runner has none. An encode from frame 0 started this way takes the state load rather than the power-on (see "Frame 0"); a second leg checks that it runs and hands the machine back. A third leg turns the synthetic core's `changingSize` setting on and encodes with one file at the largest size, checking the one file holds every frame at the largest size and no scratch file is left behind.

The command line's `--dump-type` / `--dump-name` / `--dump-length` still exist and still work; that is a different thing, for a build machine dumping a run nobody is watching.
