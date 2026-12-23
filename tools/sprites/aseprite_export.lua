-- Exports a character .aseprite to the game's 3x4 walking sheet, by tag:
-- rows down, left, right, up; three frames each (step, stand, step).
-- Frames can be any size: the game works the frame size out from the sheet.
-- Optionally also writes one tag (an emote) as a horizontal strip, with its
-- frame durations as JSON.
--   Aseprite -b --script-param src=X.aseprite --script-param out=SHEET.png
--     [--script-param emote=happy --script-param emote_out=STRIP.png] --script aseprite_export.lua
local s = app.open(app.params.src)
local w, h = s.width, s.height

local function tag(name)
  for _, t in ipairs(s.tags) do
    if t.name == name then return t end
  end
  error("no tag named '" .. name .. "' in " .. app.params.src)
end

local sheet = Image(3 * w, 4 * h, ColorMode.RGB)
for row, name in ipairs({ "down", "left", "right", "up" }) do
  local t = tag(name)
  if t.frames ~= 3 then error("tag '" .. name .. "' must have 3 frames, has " .. t.frames) end
  for col = 0, 2 do
    sheet:drawSprite(s, t.fromFrame.frameNumber + col, Point(col * w, (row - 1) * h))
  end
end
sheet:saveAs(app.params.out)

if app.params.emote and app.params.emote ~= "" then
  local t = tag(app.params.emote)
  local strip = Image(t.frames * w, h, ColorMode.RGB)
  local ms = {}
  for i = 0, t.frames - 1 do
    local fr = t.fromFrame.frameNumber + i
    strip:drawSprite(s, fr, Point(i * w, 0))
    ms[#ms + 1] = math.floor(s.frames[fr].duration * 1000 + 0.5)
  end
  strip:saveAs(app.params.emote_out)
  local f = io.open(app.params.emote_out .. ".json", "w")
  f:write(json.encode({ w = w, h = h, durations = ms }))
  f:close()
end
