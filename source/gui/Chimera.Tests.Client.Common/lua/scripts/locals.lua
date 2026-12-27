local counter = 0
local function bump(n)
	counter = counter + n
	return counter
end
print("ready")
emu.frameadvance()
print("counter=" .. counter)
