-- The drawing side of sprite_kit.ps1: run that, not this. Only reads sprites; writes only to `out`.
--   job=preview|check|dump|tile  list=FILE of "path|character"  out=DIR  scale=N
-- A path is a walking sheet PNG ("$Name.png" holds one character, other sheets eight) or a character
-- .aseprite with the tags down, left, right and up. The first in the list is the one being worked on.
local p, pc = app.params, app.pixelColor
local BG = pc.rgba(106, 150, 92, 255)
local ROWS = { "down", "left", "right", "up" }

local function lum(c) return .3 * pc.rgbaR(c) + .59 * pc.rgbaG(c) + .11 * pc.rgbaB(c) end
local function hex(c) return string.format("%02x%02x%02x", pc.rgbaR(c), pc.rgbaG(c), pc.rgbaB(c)) end

local function flat(path)
  local s = assert(app.open(path), "can't open " .. path)
  local im = Image(s.width, s.height, ColorMode.RGB)
  im:drawSprite(s, 1)
  s:close()
  return im
end

-- One character as { name, w, h, [row][col] = Image }.
local function load(path, index)
  local ch = { name = path:match("[^/\\]+$") }
  if path:match("%.aseprite$") then
    local s = assert(app.open(path), "can't open " .. path)
    ch.w, ch.h = s.width, s.height
    for r, name in ipairs(ROWS) do
      local tag
      for _, t in ipairs(s.tags) do if t.name == name then tag = t end end
      assert(tag and tag.frames == 3, ch.name .. ": needs a tag '" .. name .. "' with 3 frames")
      ch[r] = {}
      for c = 1, 3 do
        ch[r][c] = Image(ch.w, ch.h, ColorMode.RGB)
        ch[r][c]:drawSprite(s, tag.fromFrame.frameNumber + c - 1)
      end
    end
    s:close()
    return ch
  end
  local im = flat(path)
  local one = ch.name:match("^!?%$")
  local across, down = one and 3 or 12, one and 4 or 8
  assert(im.width % across == 0 and im.height % down == 0,
    string.format("%s: %dx%d doesn't divide into %d x %d frames", ch.name, im.width, im.height, across, down))
  ch.w, ch.h = im.width // across, im.height // down
  if not one then ch.name = ch.name .. " #" .. index end
  local bx, by = one and 0 or (index % 4) * 3 * ch.w, one and 0 or (index // 4) * 4 * ch.h
  for r = 1, 4 do
    ch[r] = {}
    for c = 1, 3 do
      ch[r][c] = Image(ch.w, ch.h, ColorMode.RGB)
      ch[r][c]:drawImage(im, Point(-bx - (c - 1) * ch.w, -by - (r - 1) * ch.h))
    end
  end
  return ch
end

local function at(im, x, y)
  if x < 0 or y < 0 or x >= im.width or y >= im.height then return 0 end
  return im:getPixel(x, y)
end
local function filled(im, x, y) return pc.rgbaA(at(im, x, y)) > 0 end

local function differing(a, b)
  local n = 0
  for y = 0, a.height - 1 do for x = 0, a.width - 1 do
    local c, d = at(a, x, y), at(b, x, y)
    if c ~= d and (pc.rgbaA(c) > 0 or pc.rgbaA(d) > 0) then n = n + 1 end
  end end
  return n
end

local jobs = {}

-- FAIL is always a mistake; "look" may be on purpose (a small creature, a deliberately simple style).
function jobs.check(chars)
  for _, ch in ipairs(chars) do
    local fails, looks = {}, {}
    local cols, n, soft, stray, edge, edges, dark = {}, 0, 0, 0, {}, 0, 0
    local off = {}
    for r = 1, 4 do for c = 1, 3 do
      local im, bottom = ch[r][c], -1
      for y = 0, ch.h - 1 do for x = 0, ch.w - 1 do
        local v = at(im, x, y)
        local a = pc.rgbaA(v)
        if a > 0 then
          bottom = y
          if a < 255 then soft = soft + 1 end
          if not cols[v] then cols[v] = true; n = n + 1 end
          local near = false
          for dy = -1, 1 do for dx = -1, 1 do
            if (dx ~= 0 or dy ~= 0) and filled(im, x + dx, y + dy) then near = true end
          end end
          if not near then stray = stray + 1 end
          if not (filled(im, x - 1, y) and filled(im, x + 1, y) and filled(im, x, y - 1) and filled(im, x, y + 1)) then
            edges = edges + 1
            edge[v] = (edge[v] or 0) + 1
            if lum(v) < 60 then dark = dark + 1 end
          end
        end
      end end
      if bottom < 0 then fails[#fails + 1] = "empty frame: " .. ROWS[r] .. " " .. c
      elseif bottom ~= ch.h - 1 then off[#off + 1] = ROWS[r] .. " " .. c end
    end end
    local ink, most = 0, 0
    for v, k in pairs(edge) do if k > most then ink, most = v, k end end
    local share = edges > 0 and 100 * dark // edges or 0
    if soft > 0 then fails[#fails + 1] = soft .. " half-transparent pixels" end
    if stray > 0 then fails[#fails + 1] = stray .. " stray pixels touching nothing" end
    if n > 40 then looks[#looks + 1] = "more colours than any of the cast (40)" end
    if share < 65 then looks[#looks + 1] = "outline is dark on only " .. share .. "% of the edge" end
    if #off > 0 then looks[#looks + 1] = "feet not on the bottom row: " .. table.concat(off, ", ") end
    local step = {}
    for r = 1, 4 do
      step[r] = differing(ch[r][1], ch[r][3])
      if step[r] == 0 then looks[#looks + 1] = "the two " .. ROWS[r] .. " steps are the same" end
    end
    print(string.format("%-4s %s: %dx%d, %d colours, outline %s (%d%% dark), step change %s",
      #fails > 0 and "FAIL" or #looks > 0 and "look" or "ok", ch.name, ch.w, ch.h, n, hex(ink), share, table.concat(step, "/")))
    for _, m in ipairs(fails) do print("       FAIL " .. m) end
    for _, m in ipairs(looks) do print("       look " .. m) end
  end
end

-- compare.png: a line for each character, the one being worked on at the top: down, left, right, up,
-- three frames each. walk.gif: the first character walking in all four directions.
function jobs.preview(chars)
  local scale = tonumber(p.scale)
  local w, h = 0, 0
  for _, ch in ipairs(chars) do w, h = math.max(w, ch.w), math.max(h, ch.h) end
  local sheet = Image(12 * w + 5 * 4, #chars * (h + 4) + 4, ColorMode.RGB)
  sheet:clear(BG)
  for i, ch in ipairs(chars) do
    for r = 1, 4 do for c = 1, 3 do   -- centred, feet lined up
      sheet:drawImage(ch[r][c], Point(4 * r + ((r - 1) * 3 + c - 1) * w + (w - ch.w) // 2, i * (h + 4) - ch.h))
    end end
  end
  sheet:resize(sheet.width * scale, sheet.height * scale)
  sheet:saveAs(app.fs.joinPath(p.out, "compare.png"))

  local ch = chars[1]
  local walk = Sprite(4 * (ch.w + 4) + 4, ch.h + 8, ColorMode.RGB)
  for i, c in ipairs({ 1, 2, 3, 2 }) do
    local frame = i == 1 and walk.frames[1] or walk:newEmptyFrame()
    frame.duration = .15
    local im = Image(walk.width, walk.height, ColorMode.RGB)
    im:clear(BG)
    for r = 1, 4 do im:drawImage(ch[r][c], Point(4 + (r - 1) * (ch.w + 4), 4)) end
    walk:newCel(walk.layers[1], frame, im, Point(0, 0))
  end
  walk:resize(walk.width * scale, walk.height * scale)
  walk:saveCopyAs(app.fs.joinPath(p.out, "walk.gif"))
  for i, c in ipairs(chars) do print("line " .. i .. ": " .. c.name) end
end

-- The standing frames as letters, a letter a pixel, with the colour each letter stands for.
function jobs.dump(chars)
  local letters = "#abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789+*=%&@"
  local key, n = {}, 0
  for _, r in ipairs({ 1, 2, 4 }) do
    print(ROWS[r])
    for y = 0, chars[1].h - 1 do
      local line = {}
      for x = 0, chars[1].w - 1 do
        local v = at(chars[1][r][2], x, y)
        if pc.rgbaA(v) == 0 then line[#line + 1] = "."
        else
          if not key[v] then
            n = n + 1
            assert(n <= #letters, "too many colours to write as letters")
            key[v] = letters:sub(n, n)
          end
          line[#line + 1] = key[v]
        end
      end
      print(string.format("%2d %s", y, table.concat(line)))
    end
  end
  local names = {}
  for v, l in pairs(key) do names[#names + 1] = l .. "=" .. hex(v) end
  table.sort(names)
  print(table.concat(names, " "))
end

-- tile.png: one 32px map tile repeated 5 x 5, to judge seams and repetition by eye.
function jobs.tile()
  local im = flat(p.src)
  local x, y = tonumber(p.x) * 32, tonumber(p.y) * 32
  assert(x >= 0 and y >= 0 and x + 32 <= im.width and y + 32 <= im.height, "no such tile in this sheet")
  local t = Image(im, Rectangle(x, y, 32, 32))
  local out = Image(160, 160, ColorMode.RGB)
  out:clear(BG)
  for j = 0, 4 do for i = 0, 4 do out:drawImage(t, Point(i * 32, j * 32)) end end
  out:resize(160 * tonumber(p.scale), 160 * tonumber(p.scale))
  out:saveAs(app.fs.joinPath(p.out, "tile.png"))
end

local ok, err = pcall(function()
  local chars = {}
  if p.list then
    for line in io.lines(p.list) do
      local path, index = line:match("^(.-)|(%d+)%s*$")
      if path then chars[#chars + 1] = load(path, tonumber(index)) end
    end
  end
  jobs[p.job](chars)
end)
print(ok and "KIT DONE" or "KIT ERROR " .. tostring(err))
