-- Level B-encode of the synthetic witness: Chimera encodes part of a real run
-- into a real video file, through the same job Encode Video runs.
--
-- What it is here to catch is everything that used to be assembled by hand and
-- could therefore be assembled wrongly: a writer that never opened, a range off
-- by one at either end, a file never closed, and an emulator left somewhere
-- else when it was over.
--
-- Job description is read from the file named by the CHIMERA_JOB env var:
--   out=<path for the video>
--   meta=<path for result metadata>
--   from=<first movie frame>
--   to=<last movie frame>
--   command=<the middle of the ffmpeg command line>
--   onefile=<1 for one file at the largest picture size, else omitted>
--   pad=<1 to letterbox that file rather than scaling it, else omitted>

local function writeAll(path, data)
	local f = assert(io.open(path, "wb"))
	f:write(data)
	f:close()
end

local meta = {}
local function finish(status, detail)
	local lines = {
		"status=" .. status,
		"detail=" .. (detail or ""),
		"before=" .. (meta.before or -1),
		"after=" .. (meta.after or -1),
	}
	if meta.metaPath then
		writeAll(meta.metaPath, table.concat(lines, "\n") .. "\n")
	end
	client.exit()
end

local jobPath = os.getenv("CHIMERA_JOB")
if jobPath == nil then error("CHIMERA_JOB env var not set") end
local job = {}
for line in io.lines(jobPath) do
	local k, v = line:match("^([^=]+)=(.*)$")
	if k then job[k] = v end
end
meta.metaPath = job.meta

if not movie.isloaded() then
	finish("ERROR", "no movie is loaded - did --project fail?")
end

pcall(function() client.invisibleemulation(true) end)

-- The picture frame 0 has when the machine is powered on, before anything is
-- loaded, is what an encode from frame 0 must put in the video (upstream 639).
-- A script holds the machine, though, and it cannot be closed under the
-- script's own call, so an encode started from a script loads state 0 as
-- before; warming the run first puts a state with a picture there for the
-- witness to exercise that fallback.
if job.poweron == "1" then
	local warm = tonumber(job.warm or "30")
	while emu.framecount() < warm do
		emu.frameadvance()
	end
end

-- Where the person was. An encode borrows the emulator and has to give it back.
meta.before = emu.framecount()

local err
if job.onefile ~= nil or job.pad ~= nil then
	err = client.encodevideo(job.out, tonumber(job.from), tonumber(job.to), job.command, job.onefile == "1", job.pad == "1")
else
	err = client.encodevideo(job.out, tonumber(job.from), tonumber(job.to), job.command)
end
if err ~= nil then
	finish("ERROR", err)
end

-- The run loop does the encoding; this only keeps turning the crank until it
-- says it is finished. The guard is so a broken encode fails the gate rather
-- than hanging it.
local guard = 0
while client.encodingvideo() and guard < 100000 do
	emu.frameadvance()
	guard = guard + 1
end

meta.after = emu.framecount()
if client.encodingvideo() then
	finish("ERROR", "the encode never finished")
end

finish("OK", "")
