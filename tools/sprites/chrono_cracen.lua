-- Draws Cracen in the Chrono Trigger style, small, then grows him by half to fit the rooms (48x72 cells, 3 steps x down, left, right, up),
-- and his head in bed, asleep and awake (CracenInBed.png).
--   Aseprite -b --script-param "dir=assets/graphics/Characters/Styles/Chrono" --script tools/sprites/chrono_cracen.lua
local C=app.pixelColor
local function H(s) return C.rgba(tonumber(s:sub(1,2),16),tonumber(s:sub(3,4),16),tonumber(s:sub(5,6),16),255) end
local K={k="2c2028",h="50301c",H="7e4e2c",L="b88450",s="b8644c",S="f0a070",F="fcdca8",g="181820",w="f0f0f8",p="40286c",P="6a40b0",V="a07ce4",t="ece8f4",T="a8a0c0",m="6c4828",b="2c3c68",B="4668a4",l="7c9cd0",a="5c5460",A="b8b0bc"}
local headF={".....kkkkkk.....","...kkhHHHHhkk...","..khHHLLLHHHhk..","..kHHLLLHHHHHk..",".khHLLHHHHHHHhk.",".kHHLHHHHhHHHHk.",".kHHHHhHHHhHHHk.",".kHhHhFHhFhHhHk.",".khhhFFFFFFhhhk.",".khgggggggggghk.",".kSgwwgFFgwwgSk.",".kSgwkgFFgkwgSk.","..kSggFFFFggSk..","..kkSFFssFFSkk..","...kkSFFFFSkk...","....kksSSskk...."}
local bodyF={"..kkPVtSStVPkk..",".kVPPVtttTVPPVk.",".kVPpPVttVPpPVk.",".kPPkpVttVpkPPk.",".kPPkpVttVpkPPk.",".kPpkpPtTPpkpPk.",".kVVkpPtTPpkVVk.",".kSSkpPmmPpkSSk.","..kkkpBBBBpkkk.."}
local bodyFs={"..kkPVtSStVPkk..",".kVPPVtttTVPPVk.",".kVPpPVttVPpPVk.",".kPPkpVttVpkPPk.",".kPPkpVttVpkPpk.",".kPpkpPtTPpkVVk.",".kVVkpPtTPpkSSk.",".kSSkpPmmPpkkk..","..kkkpBBBBpk...."}
local legs={"...kBBlBBlBBk...","...kBlBbbBlBk...","...kBlBkkBlBk...","...kBBbkkBBbk...","...kBBbkkBBbk...","..kkAAakkaAAkk..","..kAAaakkaaAAk..","..kkkkkkkkkkkk.."}
local legs2={"...kBBlBBlBBk...","...kBlBbbBlBk...","...kBlBkkBBbk...","...kBlBkkbbbk...","...kBBbkkaAAk...","..kkBBbkkkkkk...","..kAAaak........","..kkkkkk........"}
local headB={".....kkkkkk.....","...kkhHHHHhkk...","..khHHLLLHHHhk..","..kHHLLLHHHHHk..",".khHLLHHHHHHHhk.",".kHHLHHHHHHHHHk.",".kHHHHHHHHHHHHk.",".kHHHHHHHHHHHHk.",".khHHHHHHHHHHhk.",".khHHhHHHHhHHhk.",".kShHHhHHhHHhSk.",".kShhHHhhHHhhSk.","..khhHhHHhHhhk..","..kkhhhHHhhhkk..","...kkhhhhhhkk...","....kksSSskk...."}
local bodyB={"..kkPVVPPVVPkk..",".kVPPPVVVVPPPVk.",".kVPpPPVVPPpPVk.",".kPPkPPPPPPkPPk.",".kPPkPPPPPPkPPk.",".kPpkpPPPPpkpPk.",".kVVkpPPPPpkVVk.",".kSSkppppppkSSk.","..kkkpBBBBpkkk.."}
local bodyBs={"..kkPVVPPVVPkk..",".kVPPPVVVVPPPVk.",".kVPpPPVVPPpPVk.",".kPPkPPPPPPkPPk.",".kPPkPPPPPPkPpk.",".kPpkpPPPPpkVVk.",".kVVkpPPPPpkSSk.",".kSSkppppppkkk..","..kkkpBBBBpk...."}
local headL={"....kkkkkk......","..kkHHHHHhkk....",".kHHLLLHHHHhk...",".kHLLLHHHHHHhk..","kHHLLHHHHHHHhk..","kHLHHHHHHHHHHk..","kHHHHhHHHHHHHk..","kHhHhHHhHHHHhk..",".kFhFhHHhHHHhk..",".gggggggggsHhk..",".kwwgFFSshhHhk..",".kwkgFFSsShhk...",".kFggFFFSShhk...",".kFFFFFSSskk....","..kkSFFSkkk.....","....ksSSk......."}
local bodyL={"...kVtSPPkk.....","..kVtPVVPPPk....","..ktTPVVPPpk....","..kttPVPPPpk....","..kttPVPPppk....","..kTtPPPPppk....","..kPPkVVkppk....","..kPPkSSkppk....","..kkBkkkkBkk...."}
local legsL={"...kBBlBBBbk....","...kBlBBBbbk....","....kBlBBbk.....","....kBlBBbk.....","....kBBBbbk.....","...kkAAAaak.....","..kAAAAaaak.....","..kkkkkkkkk....."}
local stepL={"...kBBlBBBbk....","..kBBlBkBBbbk...","..kBlBkkkBBbk...",".kBBBk..kBBbkk..",".kBBbk...kBbaAk.","kkAAak...kkaAAk.","kAAAak....kkkk..","kkkkkk.........."}
local armA={[7]="..kPVVkPPppk....",[8]="..kSSkkPPppk....",[9]="..kkkBBBBBkk...."}
local armB={[7]="..kPPPkkPVkk....",[8]="..kPPppkkSSk....",[9]="..kkBBBBBkkk...."}
local function join(...) local o={} for _,t in ipairs{...} do for _,r in ipairs(t) do assert(#r==16,r); o[#o+1]=r end end return o end
local function flip(t) local o={} for i,r in ipairs(t) do o[i]=r:reverse() end return o end
local function with(b,a) local o={} for i,r in ipairs(b) do o[i]=a[i] or r end return o end
local down,up,left={join(headF,bodyFs,legs2),join(headF,bodyF,legs)},{join(headB,bodyBs,legs2),join(headB,bodyB,legs)},{join(headL,with(bodyL,armA),stepL),join(headL,bodyL,legsL),join(headL,with(bodyL,armB),stepL)}
local function third(t,h,b) local s=join(h) local f=flip(b); for _,r in ipairs(f) do s[#s+1]=r end; for _,r in ipairs(flip(legs2)) do s[#s+1]=r end; t[3]=s end
third(down,headF,bodyFs); third(up,headB,bodyBs)
local o=Image(96,192,ColorMode.RGB); o:clear(0)
local function put(img,t,x,y) for j,r in ipairs(t) do for i=1,16 do local c=r:sub(i,i); if c~="." then img:drawPixel(x+i-1,y+j-1,H(K[c])) end end end end
local rows={down,left,{flip(left[1]),flip(left[2]),flip(left[3])},up}
for r=1,4 do for c=1,3 do put(o,rows[r][c],(c-1)*32+8,r*48-34) end end
-- growing: edge-aware doubling twice, then the commonest colour in each cell
local function cell(img,cx,cy,w,h) local o={w=w,h=h}; for y=0,h-1 do for x=0,w-1 do local v=img:getPixel(cx*w+x,cy*h+y); o[y*w+x]=C.rgbaA(v)>127 and v or 0 end end return o end
local function dbl(i) local o={w=i.w*2,h=i.h*2}; local function g(x,y) if x<0 or y<0 or x>=i.w or y>=i.h then return 0 end return i[y*i.w+x] end
  for y=0,i.h-1 do for x=0,i.w-1 do local p,a,b,c,e=g(x,y),g(x,y-1),g(x+1,y),g(x-1,y),g(x,y+1); local q,r,t,u=p,p,p,p
    if c==a and c~=e and a~=b then q=a end if a==b and a~=c and b~=e then r=b end if e==c and e~=b and c~=a then t=c end if b==e and b~=a and e~=c then u=e end
    local k=y*2*o.w+x*2; o[k]=q;o[k+1]=r;o[k+o.w]=t;o[k+o.w+1]=u end end return o end
local function grow(i,f) local b=dbl(dbl(i)); local o={w=math.floor(i.w*f),h=math.floor(i.h*f)}; local st=4/f
  for y=0,o.h-1 do for x=0,o.w-1 do local n,best,bv={},0,0; local cx,cy=(x+.5)*st,(y+.5)*st
    for j=-1,1 do for k=-1,1 do local a,c=math.floor(cx+k*st*.3),math.floor(cy+j*st*.3); local v=(a<0 or c<0 or a>=b.w or c>=b.h) and 0 or b[c*b.w+a]; n[v]=(n[v] or 0)+((j==0 and k==0) and 1.5 or 1); if n[v]>best then best=n[v];bv=v end end end
    o[y*o.w+x]=bv end end return o end
local big=Image(144,288,ColorMode.RGB); big:clear(0)
for r=0,3 do for c=0,2 do local g=grow(cell(o,c,r,32,48),1.5); for y=0,71 do for x=0,47 do if g[y*48+x]~=0 then big:drawPixel(c*48+x,r*72+y,g[y*48+x]) end end end end end
-- his glasses are too fine to grow, so they are drawn again
local function glasses(img,x0,y0,t) for y,r in ipairs(t) do for x=1,#r do img:drawPixel(x0+x-1,y0+y-1,H(K[r:sub(x,x)])) end end end
local open={"gggggggggggggg","gwwwwgFFgwwwwg","gwwgggFFgggwwg","gwwgggFFgggwwg","SggggFFFFggggS","SFFFFFFFFFFFFS"}
local shut={"gggggggggggggg","gFFFFgFFgFFFFg","gFFFFgFFgFFFFg","gsssSgFFgSsssg","SggggFFFFggggS","SFFFFFFFFFFFFS"}
for c=0,2 do glasses(big,c*48+17,34,open) end
big:saveAs(app.params.dir.."/$Cracen.png")
local bed=Image(96,22,ColorMode.RGB); bed:clear(0)
for i=0,1 do for y=0,21 do for x=0,47 do bed:drawPixel(i*48+x,y,big:getPixel(48+x,21+y)) end end end
glasses(bed,17,13,shut); bed:saveAs(app.params.dir.."/CracenInBed.png")
