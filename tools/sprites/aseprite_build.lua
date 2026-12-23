-- Builds a layered, indexed-colour .aseprite from the JSON written by a
-- tools/sprites/*_art.py script. Run through Aseprite in batch mode:
--   Aseprite -b --script-param json=IN.json --script-param out=OUT.aseprite --script aseprite_build.lua
local f = assert(io.open(app.params.json, "r"))
local data = json.decode(f:read("a"))
f:close()

local w, h = data.w, data.h
local spr = Sprite(w, h, ColorMode.INDEXED)
spr.transparentColor = 0

local pal = Palette(#data.palette)
for i, c in ipairs(data.palette) do
  pal:setColor(i - 1, Color{ r = c[1], g = c[2], b = c[3], a = (i == 1) and 0 or 255 })
end
spr:setPalette(pal)

-- Layers, bottom to top. The new sprite starts with one layer: reuse it.
local layers = { spr.layers[1] }
layers[1].name = data.layers[1]
for i = 2, #data.layers do
  local l = spr:newLayer()
  l.name = data.layers[i]
  layers[i] = l
end

for _ = 2, #data.frames do spr:newEmptyFrame() end

for fi, fr in ipairs(data.frames) do
  local frame = spr.frames[fi]
  frame.duration = fr.duration / 1000
  for li, name in ipairs(data.layers) do
    local px = fr.cels[name]
    local img = Image(w, h, ColorMode.INDEXED)
    img:clear(0)
    local any = false
    for y = 0, h - 1 do
      for x = 0, w - 1 do
        local v = math.tointeger(px[y * w + x + 1])
        if v ~= 0 then
          img:drawPixel(x, y, v)
          any = true
        end
      end
    end
    if any then spr:newCel(layers[li], frame, img, Point(0, 0)) end
  end
end

for _, t in ipairs(data.tags) do
  local tag = spr:newTag(t.from, t.to)
  tag.name = t.name
  tag.aniDir = t.pingpong and AniDir.PING_PONG or AniDir.FORWARD
end

spr:saveAs(app.params.out)
