-- ManaDryad's walking sheet, after Echidna from Re:Zero but in purple: ankle-length white hair, a high-collared cape with
-- a scalloped edge, a zigzag belt and a pinstriped skirt. The gold brooch and earrings and the camera are her own.
-- Writes the layered .aseprite; aseprite_export.lua makes the sheet from it. This draws the .aseprite afresh, so once
-- it has been edited by hand, edit that instead.
--   Aseprite -b --script-param out=art/sprites/ManaDryad.aseprite --script tools/sprites/manadryad_art.lua
local PAL = {
  ["#"] = "221830", W = "fcfcff", w = "d8daec", v = "a6aacc", x = "bcdcec",           -- outline, hair and its cool tips
  S = "ffece0", s = "f4d0c0", c = "fabcb8", E = "2e2440", i = "ffffff", M = "c86878",  -- face
  N = "b47ee4", n = "8048b8", k = "56308a", L = "ecdcfc", Y = "fcd048",               -- robe, lace, gold
  C = "4a4a58", G = "96d4f6",                                                         -- camera
}
-- Front and back are left halves; the other half is their mirror.
local FRONT = [[
................
...........#####
.........##WWWWW
........#WWWWWWw
.......#WWWWWWwW
......#WWWWwWWwW
......#WWWwWWwWW
......#WWwWWwWWW
......#WWwWWwSWW
......#WwWWwSSwW
......#WwWwSSSSw
......#WwWS###SS
......#WwWSiEESS
......#WwWSiEESS
......#WwWccSSMS
......#WWwYSSSSM
......#WWwW#sSSS
......#WWwW#Nk#s
.....##WWwWNNnkY
....#NN#WwWNNNnY
....#Nnn#wWNNnnk
....#LnL#wWLnLnL
.....#nk#Wwknnnn
......###wvLnnLn
.........#wnLLnL
........#nkNnnNn
........#nNnnNnn
.......#nnNnnNnn
.......#nNnnnNnn
......#nnNnnnNnn
......#LnLLnLLnL
.......#########
]]
local BACK = [[
................
...........#####
.........##WWWWW
........#WWWWWWw
.......#WWWwWWwW
......#WWWwWWwWW
......#WWwWWwWWw
......#WWwWWWwWW
......#WwWWWwWWW
......#WwWWWwWWw
......#WwWWwWWWw
......#WWwWWWwWW
......#WwWWWwWWW
......#WwWWWwWWw
......#WwWWwWWWw
......#WWwWWwWWw
......#WWwWWWwWW
.....##WwWWWwWWw
....#N#WwWWwWWWw
....#NN#WwWWwWWw
....#Nnn#WwWWwWW
....#LnL#WwWWwWW
.....#nk#WWwWWwW
......###wWwWWwW
........#vWwWWwW
........#vwWwWwW
........#n#xWwWx
.......#nNn#xwWx
.......#nNnn#xxW
......#nnNnnN#xx
......#LnLLnLL##
.......#########
]]
local LEFT = [[
................................
............######..............
..........##WWWWWW##............
.........#WWWWwWWWWw#...........
........#WWWwWWwWWWWw#..........
.......#WWWwWWwWWWwWWw#.........
.......#WWwWWwWWWwWWWw#.........
.......#WWSWwWWWwWWWww#.........
.......#WSSWwWWwWWWwWWw#........
.......#wSSSwWWwWWWwWWw#........
.......#SSSSwWwWWWwWWWw#........
......#S##SSWwWwWWwWWWw#........
......#SEiSSWwWwWWwWWWw#........
......#SEiScWwWwWWwWWww#........
.......#SSScYwwWWwWWWww#........
.......#MSSSWwwWWwWWwWw#........
........#SssWwwWWwWWwWw#........
.........##NWwWWwWWwWWw#........
..........#YNwWWwWWwWWwW#.......
..........#NNNwWWwWWwWWw#.......
.........#NNNNnwWWwWWwWw#.......
.........#LnLnLwWWwWWwWWw#......
..........#nnnk#wWWwWWwWw#......
..........#SSnk#wWWwWWwWw#......
..........#LnnL#vwWWwWWwx#......
..........#nLLnk#vwWwWWwx#......
.........#nNnnNnk#vwWwWxw#......
.........#nNnnNnnk#vxwWx#.......
........#nNnnnNnnnk#vxwx#.......
........#nNnnnNnnnNn####........
.......#LnLLnLLnLLnLLnL#........
........###############.........
]]
local CAMERA = [[
.########.
#CCC##CCC#
SCC#GG#CCS
SCC#GG#CCS
#CCC##CCC#
]]
local CAMERA_SIDE = [[
..###.
##CCC#
GG#CCS
GG#CCS
##CCC#
..###.
]]
-- Where the camera goes in each direction, as {picture, x, y, mirrored}. Her back hides it.
local HELD = {
  down = { CAMERA, 11, 20 },
  left = { CAMERA_SIDE, 5, 21 },
  right = { CAMERA_SIDE, 21, 21, true },
}

local function rows(text) local r = {} for l in text:gmatch("[^\n]+") do r[#r + 1] = l end return r end
local function whole(half) local r = rows(half) for i, l in ipairs(r) do r[i] = l .. l:reverse() end return r end
local function mirror(r) local m = {} for i, l in ipairs(r) do m[i] = l:reverse() end return m end
-- The robe hides the feet, so she glides: on a step the hem sways and the rest dips a pixel.
local function step(r, sway)
  if sway == 0 then return r end
  local o = { r[1] }
  for i = 1, 25 do o[#o + 1] = r[i] end
  for i = 27, 32 do
    local l = r[i]
    o[#o + 1] = sway > 0 and ("." .. l:sub(1, 31)) or (l:sub(2) .. ".")
  end
  return o
end
local function draw(img, r, ox, oy)
  for y, l in ipairs(r) do
    for x = 1, #l do
      local c = l:sub(x, x)
      if c ~= "." then
        local h = assert(PAL[c], "no colour " .. c)
        img:drawPixel(ox + x - 1, oy + y - 1, app.pixelColor.rgba(tonumber(h:sub(1, 2), 16), tonumber(h:sub(3, 4), 16), tonumber(h:sub(5, 6), 16), 255))
      end
    end
  end
end

local spr = Sprite(32, 32, ColorMode.RGB)
spr.layers[1].name = "body"
local camera = spr:newLayer()
camera.name = "camera"
for _ = 2, 12 do spr:newEmptyFrame() end
local views = { down = whole(FRONT), left = rows(LEFT), right = mirror(rows(LEFT)), up = whole(BACK) }
for d, name in ipairs({ "down", "left", "right", "up" }) do
  for f = 0, 2 do
    local n = (d - 1) * 3 + f + 1
    for i, l in ipairs(views[name]) do assert(#l == 32, name .. " row " .. (i - 1) .. " is " .. #l) end
    local img = Image(32, 32, ColorMode.RGB)
    draw(img, step(views[name], f - 1), 0, 0)
    spr:newCel(spr.layers[1], n, img, Point(0, 0))
    local e = HELD[name]
    if e then
      local r = rows(e[1])
      if e[4] then r = mirror(r) end
      local o = Image(32, 32, ColorMode.RGB)
      draw(o, r, e[2], e[3] + (f == 1 and 0 or 1))
      spr:newCel(camera, n, o, Point(0, 0))
    end
    spr.frames[n].duration = 0.15
  end
  spr:newTag(d * 3 - 2, d * 3).name = name
end
spr:saveAs(app.params.out)
