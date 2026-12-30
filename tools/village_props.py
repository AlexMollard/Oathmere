"""Procedural village dressing: one authored kit in the same palette as the houses.

Every prop is built with the generator's own Mesh primitives and materials, so it
shares the Poly Haven wear, palette and faceted language of the Kettle, Store and
stall. Records join world.json as `villageProps` and `scenery` with real collision
footprints, examine text and picking bounds derived from the actual geometry.
"""
import json
import math
import shutil
from functools import lru_cache
from pathlib import Path

if __package__:
 from . import generate_art as art,gothic_village
else:
 import generate_art as art,gothic_village

ROOT=Path(__file__).resolve().parents[1]
FIRST_ID=98500
MODEL='VillageDressing'
# Open working ground where dressing belongs; lanes stay clear.
PLAZAS={'Market green','Quarry working ground','Meadow clearing'}
OFFSETS=((0,0),)+tuple((round(r*math.cos(i*math.tau/8),3),round(r*math.sin(i*math.tau/8),3)) for r in (.5,1.0,1.5) for i in range(8))


def _outward(m,points,color,center):
 """Add a polygon wound so its normal faces away from `center`."""
 a,b,c=points[:3]
 u=[b[i]-a[i] for i in range(3)];v=[c[i]-a[i] for i in range(3)]
 n=[u[1]*v[2]-u[2]*v[1],u[2]*v[0]-u[0]*v[2],u[0]*v[1]-u[1]*v[0]]
 mid=[sum(p[i] for p in points)/len(points)-center[i] for i in range(3)]
 if sum(n[i]*mid[i] for i in range(3))<0:points=points[::-1]
 if len(points)==4:m.quad(*points,color)
 else:m.triangle(*points,color)


def _two_sided(m,points,front,back=None):
 m.quad(*points,front);m.quad(*points[::-1],back or front)


def bench(m):
 m.box((0,.46,0),(1.6,.07,.40),'woodlight')
 for x in (-.65,.65):
  m.box((x,.22,0),(.08,.44,.34),'wood');m.box((x,.64,-.18),(.07,.36,.06),'wood')
 m.box((0,.80,-.19),(1.6,.12,.05),'woodlight');m.box((0,.62,-.19),(1.6,.10,.05),'woodlight')


def woodpile(m):
 for layer in range(4):
  count=6 if layer%2==0 else 5
  for i in range(count):
   x=-.78+i*.31+(0 if layer%2==0 else .155)
   m.beam((x,.15+layer*.27,-.36),(x,.15+layer*.27,.36),.145,'woodlight' if (i+layer)%2 else 'wood',7)
 for x in (-.95,.95):
  for z in (-.4,.4):m.box((x,.6,z),(.08,1.2,.08),'wood')


def chopping_block(m):
 m.beam((0,0,0),(0,.52,0),.27,'woodlight',9);m.beam((0,.5,0),(0,.54,0),.255,'wood',9)
 m.beam((.08,.54,-.04),(.50,1.00,.06),.028,'wood',5);m.box((.52,1.0,.07),(.16,.20,.04),'iron')


def haystack(m):
 m.rock((0,.62,0),(1.0,.78,1.0),'grassdry',8,phase=.3)
 m.rock((0,1.15,0),(.62,.55,.62),'grassdry',7,phase=1.1);m.rock((.2,.5,.55),(.32,.2,.3),'grassdry',6,phase=2)
 m.rock((-.55,.35,-.4),(.3,.18,.28),'grassdry',6,phase=.7)


def hay_bales(m):
 for x,y,z,s in ((-.45,.25,0,1),(.45,.25,.05,1),(0,.75,.02,1)):
  m.box((x,y,z),(.84,.5,.56),'grassdry')
  for dx in (-.24,.24):m.box((x+dx,y,z),(.05,.52,.58),'wood')


def handcart(m):
 m.box((0,.62,0),(1.5,.08,.82),'woodlight')
 for z in (-.41,.41):m.box((0,.82,z),(1.5,.34,.06),'wood')
 for x in (-.75,.75):m.box((x,.82,0),(.06,.34,.82),'wood')
 m.beam((0,.38,-.58),(0,.38,.58),.04,'iron',6)
 for z in (-.52,.52):
  m.beam((0,.38,z-.04),(0,.38,z+.04),.38,'wood',12);m.beam((0,.38,z-.07),(0,.38,z+.07),.07,'iron',6)
 for z in (-.3,.3):m.beam((.7,.62,z),(1.55,.52,z),.03,'woodlight',5);m.beam((-.62,.62,z),(-.62,0,z),.03,'wood',5)
 for x,z,s in ((-.35,-.15,1),(.15,.1,1.1),(-.05,.2,.9)):m.rock((x,.82,z),(.32*s,.24*s,.26*s),'plaster',6,phase=x*5)


def crate_stack(m):
 art.crate(m,-.34,0,.72);art.crate(m,.42,.1,.62)
 m.box((-.34,.9,0),(.5,.36,.5),'woodlight');m.box((-.34,1.1,0),(.54,.05,.54),'wood')


def barrel_group(m):
 art.barrel(m,0,0);art.barrel(m,.72,.12);art.barrel(m,.3,-.68)


def sack_stack(m):
 for x,y,z,p in ((-.25,.2,0,0),(.28,.2,.05,2),(0,.2,-.42,4),(0,.5,-.1,1)):
  m.rock((x,y,z),(.34,.23,.27),'plaster',6,phase=p)
 m.box((0,.44,-.1),(.04,.04,.26),'wood')


def trough(m):
 m.box((0,.40,0),(1.7,.50,.56),'wood',open_y=True);m.ground(-.75,-.22,.75,.22,.58,'water')
 m.box((0,.34,0),(1.74,.05,.60),'woodlight')
 for x in (-.72,.72):m.box((x,.18,0),(.10,.36,.5),'woodlight')


def lantern_post(m):
 m.box((0,.08,0),(.26,.16,.26),'stone');m.beam((0,.15,0),(0,2.55,0),.065,'wood',6,end_radius=.045)
 m.beam((0,2.45,0),(.4,2.45,0),.03,'iron',5);m.beam((.4,2.45,0),(.4,2.32,0),.012,'iron',4)
 m.box((.4,2.18,0),(.2,.26,.2),'ember');m.box((.4,2.34,0),(.28,.05,.28),'iron');m.box((.4,2.02,0),(.24,.04,.24),'iron')


def fence(m):
 for x in (-.96,0,.96):m.box((x,.48,0),(.09,.96,.09),'wood')
 for y in (.36,.7):m.box((0,y,0),(2.0,.07,.05),'woodlight')


def fence_gate(m):
 for x in (-.96,.96):m.box((x,.55,0),(.11,1.1,.11),'wood')
 m.box((-.46,.55,0),(.9,.08,.05),'woodlight');m.box((-.46,.85,0),(.9,.08,.05),'woodlight')
 m.beam((-.9,.3,0),(-.05,.9,0),.025,'woodlight',4)


def garden_bed(m):
 m.box((0,.05,0),(2.0,.10,1.0),'soil')
 for sx,sz,w,d in ((0,-.5,2.1,.08),(0,.5,2.1,.08),(-1.0,0,.08,1.0),(1.0,0,.08,1.0)):m.box((sx,.12,sz),(w,.16,d),'wood')
 for ix in range(5):
  for iz in range(2):
   x=-.8+ix*.4;z=-.22+iz*.44;m.rock((x,.23,z),(.14,.16,.14),'leaf' if (ix+iz)%2 else 'leaflight',5,phase=ix+iz*2)
   if (ix*2+iz)%4==0:m.rock((x+.05,.42,z),(.05,.05,.05),'flower',5)


def scarecrow(m):
 m.beam((0,0,0),(0,1.95,0),.035,'wood',5);m.beam((-.72,1.5,0),(.72,1.5,0),.03,'wood',5)
 m.box((0,1.2,0),(.34,.62,.2),'blue');m.rock((0,1.82,0),(.15,.17,.15),'plaster',6)
 m.beam((0,1.95,0),(0,2.32,0),.27,'wood',8,end_radius=.04);m.box((0,1.97,0),(.52,.04,.52),'wood')
 m.box((-.7,1.3,0),(.05,.36,.03),'plaster');m.box((.7,1.3,0),(.05,.36,.03),'plaster')


def washing_line(m):
 for x in (-1.3,1.3):m.beam((x,0,0),(x,2.1,0),.04,'wood',5)
 m.beam((-1.3,2.0,0),(1.3,1.9,0),.012,'plaster',4)
 for i,(x,w,color) in enumerate(((-.9,.55,'cream'),(-.2,.5,'blue'),(.55,.6,'plaster'))):
  y=1.95-(x+1.3)*.038;_two_sided(m,[(x-w/2,y,0),(x+w/2,y,0),(x+w/2,y-.85,0),(x-w/2,y-.85,0)],color)


def beehives(m):
 m.box((0,.5,0),(1.5,.06,.55),'woodlight')
 for x in (-.55,.55):m.box((x,.25,0),(.08,.5,.45),'wood')
 for x in (-.45,0,.45):
  m.rock((x,.74,0),(.19,.2,.19),'gold',7,phase=x*3);m.box((x,.57,.14),(.08,.04,.04),'eye')


def stake_rack(m):
 """Mining tool rack with picks."""
 for x in (-.7,.7):m.box((x,.7,0),(.09,1.4,.09),'wood')
 m.box((0,1.3,0),(1.5,.08,.08),'woodlight');m.box((0,.8,0),(1.5,.07,.07),'woodlight')
 for x in (-.4,0,.4):
  m.beam((x,.4,.02),(x,1.2,.02),.025,'wood',5);m.box((x,1.2,.02),(.3,.05,.05),'iron')


def timber_stack(m):
 for layer in range(3):
  for i in range(3-layer//2):
   x=-.5+i*.5+(layer%2)*.25;m.beam((x-.06,.13+layer*.24,-.6),(x+.06,.13+layer*.24,.6),.13,'woodlight' if (i+layer)%2 else 'wood',7)
 for z in (-.45,.45):m.box((0,.05,z),(1.3,.1,.08),'wood')


def signpost(m):
 m.beam((0,0,0),(0,1.9,0),.05,'wood',5)
 m.box((.3,1.65,0),(.75,.2,.05),'woodlight');m.box((-.28,1.38,0),(.65,.2,.05),'woodlight')
 m.box((.3,1.65,0),(.78,.03,.06),'wood');m.box((-.28,1.38,0),(.68,.03,.06),'wood')


def _stall(m,awning,goods):
 m.box((0,.72,0),(2,.12,1),'woodlight')
 for x in (-.85,.85):
  for z in (-.4,.4):m.box((x,.36,z),(.12,.72,.12),'wood')
 for x in (-1,1):m.beam((x,0,.45),(x,2.3,.45),.05,'wood',4);m.beam((x,0,-.55),(x,2.0,-.55),.05,'wood',4)
 for i in range(6):
  x0=-1.1+i*.3667;x1=x0+.3667;color=awning if i%2==0 else 'cream'
  _two_sided(m,[(x0,2.34,.55),(x1,2.34,.55),(x1,2.0,-.75),(x0,2.0,-.75)],color,'plaster')
 m.box((0,1.9,-.75),(2.2,.04,.05),'wood')
 for i,color in enumerate(goods*3):
  if i>=8:break
  m.rock((-.82+i*.235,.86,.05+(i%2)*.18-.1),(.12,.14,.12),color,5,phase=i)


def stall_blue(m):_stall(m,'blue',['gold','leaflight','ore','flower'])
def stall_ember(m):_stall(m,'ore',['plaster','gold','leaf','blue'])
def stall_green(m):_stall(m,'leaf',['flower','gold','ore'])


def rowboat(m):
 length=1.6;stations=[-1.0+i*.25 for i in range(9)]
 def frame(x):
  t=min(1,abs(x)/length);w=.52*math.sqrt(max(0,1-t*t))+.02;top=.5+.16*t*t
  return [(x,.07,0),(x,.2,w*.75),(x,top,w),(x,top,-w),(x,.2,-w*.75)]
 frames=[frame(x*1.5) for x in stations]
 center=(0,.3,0)
 for a,b in zip(frames,frames[1:]):
  for i in range(len(a)):
   j=(i+1)%len(a)
   if i==2:continue
   _outward(m,[a[i],b[i],b[j],a[j]],'wood',center)
   # The inner skin faces the rowers; it sits just inside the outer planks.
   inner=[(p[0],p[1]+.03,p[2]*.94) for p in (a[i],b[i],b[j],a[j])]
   _outward(m,inner,'woodlight',(0,5,0))
  m.beam(a[2],b[2],.03,'woodlight',4);m.beam(a[3],b[3],.03,'woodlight',4)
 for x in (-.7,0,.7):m.box((x,.36,0),(.12,.05,.95 if x==0 else .8),'woodlight')
 m.ground(-1.2,-.32,1.2,.32,.1,'wood')
 for z in (-.3,.3):m.beam((.1,.6,z),(.5,.35,z*1.8),.02,'wood',4)
 m.beam((.1,.5,-.5),(.4,.45,-1.3),.02,'woodlight',4)


def rock_boulder(m):
 m.rock((0,.42,0),(.9,.7,.8),'stonedark',7,phase=.6);m.rock((.62,.17,.38),(.36,.22,.3),'stone',6,phase=1.4)
 m.rock((-.15,.78,-.05),(.45,.22,.4),'moss',6,phase=2.2)


def rock_slab(m):
 m.rock((0,.14,0),(.85,.2,.58),'stone',7,phase=.2);m.rock((.55,.1,-.36),(.45,.13,.3),'stonelight',6,phase=1.7)
 m.rock((-.5,.1,.38),(.3,.11,.25),'stonedark',6,phase=3)


def rock_cairn(m):
 m.rock((0,.2,0),(.55,.26,.5),'stonedark',7,phase=.9);m.rock((.02,.5,0),(.4,.2,.38),'stone',6,phase=2.1)
 m.rock((0,.76,.02),(.27,.17,.26),'stonelight',6,phase=3.3)


def rock_cluster(m):
 m.rock((-.4,.36,0),(.62,.6,.55),'stonedark',7,phase=.1);m.rock((.45,.24,.25),(.42,.4,.38),'stone',7,phase=1.3)
 m.rock((.1,.15,-.5),(.3,.22,.28),'stonelight',6,phase=2.6);m.rock((.62,.1,-.2),(.2,.13,.2),'moss',5,phase=.8)


def woodshed(m):
 for x in (-1.45,1.45):
  m.box((x,1.0,-.82),(.12,2.0,.12),'wood');m.box((x,.85,.82),(.12,1.7,.12),'wood')
 for y in (.3,.75,1.2,1.65):m.box((0,y,-.9),(3.0,.34,.05),'woodlight' if int(y*10)%2 else 'wood')
 for z in (-.82,.82):m.box((0,1.7 if z>0 else 2.0,z),(3.0,.1,.1),'wood')
 _two_sided(m,[(-1.7,2.08,-1.0),(1.7,2.08,-1.0),(1.7,1.64,1.05),(-1.7,1.64,1.05)],'roof','wood')
 m.box((0,.04,0),(2.8,.08,1.6),'earth')
 for layer in range(3):
  for i in range(8-layer):m.beam((-1.2+i*.3+layer*.15,.15+layer*.27,-.6),(-1.2+i*.3+layer*.15,.15+layer*.27,.45),.14,'woodlight' if (i+layer)%2 else 'wood',6)


def _gable(m,w,d,y0,y1,wall,roof='roof',over=.35):
 """Gabled roof with its ridge along x, plus the two wall triangles."""
 hx,hz=w/2+over,d/2+over
 for s in (-1,1):_two_sided(m,[(-hx,y0,s*hz),(hx,y0,s*hz),(hx,y1,0),(-hx,y1,0)][::s],roof,'wood')
 for x in (-w/2,w/2):
  tri=((x,y0,-d/2),(x,y0,d/2),(x,y1-.1,0));m.triangle(*tri,wall);m.triangle(*tri[::-1],wall)
 m.beam((-hx,y1,0),(hx,y1,0),.09,'wood',4)


def _openings(m,w,d,h,door_x=0,windows=((-.28,.62),(.28,.62)),back=True):
 z=d/2
 m.box((door_x,.98,z+.03),(1.0,1.96,.08),'wood');m.box((door_x,2.0,z+.03),(1.3,.12,.1),'woodlight');m.box((door_x+.3,1.0,z+.08),(.07,.07,.06),'gold')
 m.box((door_x,.06,z+.45),(1.5,.12,.9),'stone')
 for fx,fy in windows:
  x=fx*w;y=h*fy
  m.box((x,y,z+.03),(.86,.84,.06),'woodlight');m.box((x,y,z+.06),(.64,.62,.05),'eye')
  m.box((x,y,z+.1),(.05,.64,.04),'wood');m.box((x,y,z+.1),(.66,.05,.04),'wood');m.box((x,y-.5,z+.12),(1.0,.08,.2),'wood')
  if back:m.box((x,y,-z-.03),(.7,.7,.06),'eye')


def _cottage(m,w,d,h,wall,roof,chimney=True,frame=False):
 m.box((0,h/2,0),(w,h,d),wall);m.box((0,.17,0),(w+.14,.34,d+.14),'stone')
 if frame:
  for x in (-w/2,-w/6,w/6,w/2):m.box((x,h/2,d/2+.02),(.12,h,.08),'wood')
  for y in (.5,h-.1):m.box((0,y,d/2+.02),(w,.12,.08),'wood')
  for x in (-w/2,w/2):m.box((x,h/2,0),(.12,h,d+.04),'wood')
 _gable(m,w,d,h,h+w*.28,wall,roof)
 _openings(m,w,d,h)
 if chimney:
  m.box((w*.3,h+w*.2,-d*.18),(.6,w*.4,.6),'stonedark');m.box((w*.3,h+w*.4,-d*.18),(.75,.12,.75),'stone')


def cottage_plain(m):_cottage(m,5.0,4.0,2.5,'plaster','roof')
def cottage_timber(m):_cottage(m,5.6,4.4,2.6,'cream','roofdark',frame=True)


def cottage_tall(m):
 """Two storeys, the upper floor jettied out over a stone ground floor."""
 w,d=5.2,4.2;m.box((0,1.3,0),(w,2.6,d),'stone');m.box((0,.17,0),(w+.14,.34,d+.14),'stonedark')
 m.box((0,2.7,0),(w+.5,.2,d+.5),'wood');m.box((0,3.9,0),(w+.3,2.2,d+.3),'cream')
 for x in (-w/2-.1,-w/6,w/6,w/2+.1):m.box((x,3.9,(d+.3)/2+.02),(.12,2.2,.08),'wood')
 for x in (-w/2-.1,w/2+.1):m.box((x,3.9,0),(.12,2.2,d+.34),'wood')
 _gable(m,w+.3,d+.3,5.0,5.0+w*.3,'cream','roof');_openings(m,w,d,2.6,windows=((-.3,.62),(.3,.62)))
 for fx in (-.28,.28):
  x=fx*w;m.box((x,3.8,(d+.3)/2+.03),(.86,.9,.06),'woodlight');m.box((x,3.8,(d+.3)/2+.06),(.64,.68,.05),'eye')
 m.box((w*.28,5.8,-d*.2),(.6,1.6,.6),'stonedark')


def granary(m):
 for x in (-1.3,0,1.3):
  for z in (-1.0,1.0):m.beam((x,0,z),(x,.55,z),.17,'stone',6,end_radius=.2)
 m.box((0,.6,0),(3.4,.14,2.8),'wood');m.box((0,1.6,0),(3.2,1.9,2.6),'woodlight')
 for x in (-1.6,-.8,0,.8,1.6):m.box((x,1.6,1.31),(.06,1.9,.04),'wood')
 _gable(m,3.2,2.6,2.55,3.5,'woodlight','roofdark',.3)
 m.box((0,1.4,1.34),(.9,1.4,.06),'wood')
 for x in (-.3,.3):m.beam((x,.58,1.5),(x,.05,2.4),.04,'wood',4)
 m.box((0,.3,2.0),(1.0,.05,1.2),'wood')


def chapel(m):
 w,d,h=4.6,6.2,3.2
 m.box((0,h/2,0),(w,h,d),'stone');m.box((0,.2,0),(w+.2,.4,d+.2),'stonedark')
 # Ridge along z: rotate the gable helper's axes by hand.
 hx,hz,y1=w/2+.35,d/2+.35,h+w*.32
 for s in (-1,1):_two_sided(m,[(s*hx,h,-hz),(s*hx,h,hz),(0,y1,hz),(0,y1,-hz)][::s],'roofdark','wood')
 for z in (-d/2,d/2):
  tri=((-w/2,h,z),(w/2,h,z),(0,y1-.1,z));m.triangle(*tri,'stone');m.triangle(*tri[::-1],'stone')
 m.beam((0,y1,-hz),(0,y1,hz),.09,'wood',4)
 m.box((0,1.1,d/2+.03),(1.3,2.2,.1),'wood');m.box((0,2.4,d/2+.06),(1.5,.7,.06),'eye')
 for z in (-1.4,0,1.4):
  for x in (-w/2-.02,w/2+.02):m.box((x,1.9,z),(.06,1.3,.6),'woodlight');m.box((x+(.03 if x>0 else -.03),1.9,z),(.05,1.1,.44),'eye')
 tz=-d/2-.2;m.box((0,3.6,tz),(1.7,7.2,1.7),'stone')
 m.box((0,6.0,tz+.86),(.7,1.1,.05),'eye')
 for s in (-1,1):
  for t in (((s*.95,7.2,tz-.95),(s*.95,7.2,tz+.95),(0,9.3,tz)),((-.95,7.2,tz+s*.95),(.95,7.2,tz+s*.95),(0,9.3,tz))):
   m.triangle(*t,'roofdark');m.triangle(*t[::-1],'roofdark')
 m.beam((0,9.2,tz),(0,10.1,tz),.05,'gold',4);m.beam((-.28,9.75,tz),(.28,9.75,tz),.05,'gold',4)


def quarry_cliff(m):
 """A terraced working face: stepped stone shelves cut back into the hill."""
 m.box((0,1.4,-.5),(6.4,2.8,1.8),'stonedark')
 for i,x in enumerate((-2.6,-1.55,-.5,.55,1.6,2.65)):
  m.rock((x,2.9+.25*(i%2),-.5),(.8,.85,1.0),('stone','stonelight','stonedark')[i%3],7,phase=i*1.3)
 m.box((0,3.5,-1.0),(5.6,.9,1.3),'stone')
 for i,x in enumerate((-2.2,-1.1,0,1.1,2.2)):
  m.rock((x,4.2+.3*(i%3),-1.0),(.75,.7,.9),('stonelight','stone')[i%2],7,phase=i*2.1)
 m.box((0,.3,.6),(6.0,.6,.8),'stone')
 for x in (-1.6,1.9):m.rock((x,.2,1.1),(.5,.3,.45),'stonedark',6,phase=x)
 # A solid hill behind the face, so the cut reads as a hillside from every angle: a high back mass,
 # a crown of boulders and a mossy ridge, with the sides rounded off by corner lumps.
 m.box((0,2.6,-3.0),(6.4,5.2,3.0),'stonedark')
 for i,x in enumerate((-2.5,-1.25,0,1.25,2.5)):
  m.rock((x,5.3+.25*(i%2),-3.0),(.95,.8,1.7),('stone','stonelight','stonedark')[i%3],7,phase=i*1.9)
 m.rock((0,5.9,-3.2),(2.2,.55,1.5),'moss',7,phase=.7)
 for x in (-3.15,3.15):
  m.rock((x,1.6,-2.6),(.6,1.7,2.2),'stonedark',7,phase=x);m.rock((x,4.2,-2.2),(.55,.9,1.6),'stone',7,phase=x+1)


def mine_adit(m):
 """A timber-framed mine mouth with rails running out onto the working ground."""
 quarry_cliff(m)
 m.box((0,1.3,.4),(2.3,2.6,.3),'eye')
 for x in (-1.3,1.3):m.box((x,1.4,.7),(.3,2.8,.3),'wood')
 m.box((0,2.85,.7),(3.1,.34,.36),'wood');m.box((0,3.15,.62),(3.5,.22,.4),'woodlight')
 for x in (-1.0,1.0):m.beam((x*1.35,.3,.78),(x*.85,2.7,.78),.07,'wood',4)
 for x in (-.5,.5):m.beam((x,.12,.5),(x,.12,3.4),.045,'iron',4)
 for i in range(8):m.box((0,.08,.7+i*.38),(1.4,.07,.14),'wood')
 m.box((-1.6,2.2,.95),(.5,.1,.06),'woodlight');m.box((1.6,2.0,.9),(.14,.14,.14),'ore')
 for x,r in ((-2.5,.55),(2.3,.5)):m.rock((x,.25,1.9),(r,.35,r*.9),'stonedark',6,phase=x)


def ore_cart(m):
 for x in (-.45,.45):m.beam((x,.1,-1.4),(x,.1,1.4),.045,'iron',4)
 for i in range(7):m.box((0,.05,-1.3+i*.43),(1.3,.07,.14),'wood')
 m.box((0,.7,0),(.9,.5,1.5),'wood');m.box((0,.4,0),(.95,.08,1.55),'iron')
 for z in (-.55,.55):
  for x in (-.45,.45):m.beam((x,.3,z),(x+(.07 if x>0 else -.07),.3,z),.22,'iron',8)
 for z in (-.74,0,.74):m.box((0,.7,z),(.96,.54,.06),'iron')
 m.rock((0,1.0,-.1),(.45,.3,.7),'ore',6,phase=.4);m.rock((.15,1.05,.3),(.25,.2,.28),'stonedark',5,phase=2)


def crane(m):
 m.beam((0,0,0),(0,3.6,0),.17,'wood',6,end_radius=.12)
 m.beam((0,3.45,0),(2.4,3.05,0),.1,'wood',5);m.beam((0,1.3,0),(1.5,3.2,0),.07,'wood',4)
 m.beam((2.3,3.05,0),(2.3,1.5,0),.02,'eye',3);m.box((2.3,1.4,0),(.16,.2,.16),'iron')
 m.box((2.3,.95,0),(.72,.55,.6),'stonelight')
 m.beam((.2,3.4,0),(-1.0,2.4,0),.05,'wood',4);m.box((-1.0,2.3,0),(.5,.5,.5),'stone')
 for a in (0,2.1,4.2):m.rock((math.cos(a)*.5,.13,math.sin(a)*.5),(.3,.2,.28),'stonedark',5,phase=a)


def scaffold(m):
 for x in (-1.3,1.3):
  for z in (-.6,.6):m.box((x,1.7,z),(.14,3.4,.14),'wood')
 for y in (1.0,2.0):m.box((0,y,.6),(2.7,.1,.1),'woodlight');m.box((0,y,-.6),(2.7,.1,.1),'woodlight')
 m.box((0,2.0,0),(2.8,.12,1.4),'woodlight')
 for x in (-1.3,1.3):m.beam((x,.1,.6),(x,2.9,-.6),.04,'wood',4)
 for y in (.5,1.0,1.5):m.box((1.55,y,0),(.05,.05,.7),'wood')
 m.beam((1.5,0,-.5),(1.1,2.1,-.3),.04,'wood',4);m.beam((1.5,0,.5),(1.1,2.1,.3),.04,'wood',4)
 m.rock((-.5,2.2,0),(.4,.2,.3),'stone',6,phase=1)


def rubble(m):
 for i,(x,z,r,c) in enumerate(((0,0,.6,'stonedark'),(.55,.3,.4,'stone'),(-.5,.35,.38,'ore'),(.1,-.55,.34,'stonedark'),(-.4,-.4,.28,'stone'),(.8,-.2,.22,'stonelight'))):
  m.rock((x,r*.55,z),(r,r*.7,r*.9),c,6,phase=i*1.7)


def stone_blocks(m):
 for layer,n in enumerate((3,2,1)):
  for i in range(n):
   x=-(n-1)*.45+i*.9;m.box((x,.25+layer*.5,0),(.85,.48,.7),'stonelight' if (i+layer)%2 else 'stone')
 m.box((1.4,.12,.2),(.8,.24,.6),'stone');m.box((1.38,.37,.2),(.6,.24,.5),'stonelight')
 m.beam((-1.4,.1,.5),(-1.1,.7,.4),.04,'wood',4);m.box((-1.05,.78,.38),(.22,.14,.12),'iron')


def quarry_hut(m):
 w,d,h=3.8,3.0,2.2
 m.box((0,h/2,0),(w,h,d),'woodlight')
 for x in (-1.6,-.8,0,.8,1.6):m.box((x,h/2,d/2+.02),(.06,h,.04),'wood')
 m.box((0,.1,0),(w+.1,.2,d+.1),'stonedark');_gable(m,w,d,h,h+.95,'woodlight','roofdark',.4)
 m.box((-.7,.9,d/2+.03),(.9,1.8,.08),'wood');m.box((.9,1.3,d/2+.03),(.8,.7,.06),'eye')
 m.box((.9,1.3,d/2+.07),(.9,.07,.06),'wood');m.box((1.3,2.0,d/2+.2),(.5,.4,.05),'ore')
 m.box((w*.25,h+.7,-.5),(.45,1.0,.45),'stonedark')


def lime_kiln(m):
 m.beam((0,0,0),(0,1.9,0),1.0,'stone',10,end_radius=.72);m.beam((0,1.85,0),(0,2.1,0),.82,'stonedark',10,end_radius=.5)
 m.box((0,.7,.84),(.9,1.3,.4),'eye');m.box((0,1.4,.9),(1.2,.2,.35),'stonelight')
 for y in (.6,1.2):m.beam((0,y,0),(0,y+.07,0),1.03-y*.15,'iron',10)
 m.rock((.9,.2,.7),(.4,.25,.36),'stonedark',6,phase=1)


KINDS={
 'bench':dict(build=bench,name='Village bench',examine=('A weathered oak bench. The seat is polished by years of waiting for carts that did not come.','A plain bench worn smooth. Neighbours sit here to count what the flood left them.'),shape='rect'),
 'woodpile':dict(build=woodpile,name='Stacked firewood',examine=('Split logs stacked to dry between four posts. Every household is stocking for a hard winter.',),shape='rect'),
 'block':dict(build=chopping_block,name='Chopping block',examine=('A scarred stump with a hand axe left in it. The village splits its wood close to the hearth.',),shape='circle'),
 'haystack':dict(build=haystack,name='Haystack',examine=('A rounded stack of dry hay. It will feed the village stock through the winter.',),shape='circle'),
 'hay_bales':dict(build=hay_bales,name='Hay bales',examine=('Tied bales stacked against the weather. Good dry hay is worth more than copper this year.',),shape='rect'),
 'handcart':dict(build=handcart,name='Handcart',examine=('A two-wheeled handcart with a load of sacks. Since the cart road failed, everything moves by hand.','A sturdy village handcart, its wheels crusted with dried mud.'),shape='rect'),
 'crates':dict(build=crate_stack,name='Stacked crates',examine=('Crates of tools and goods wait to be sorted. Tamsin has already counted them twice.',),shape='rect'),
 'barrels':dict(build=barrel_group,name='Barrels',examine=('Iron-hooped barrels of rainwater and salted stores.',),shape='circle'),
 'sacks':dict(build=sack_stack,name='Grain sacks',examine=('A stack of mended sacks. Some are full; most are not.',),shape='circle'),
 'trough':dict(build=trough,name='Water trough',examine=('A plank trough filled from the well. Stock and travellers both drink here.',),shape='rect'),
 'lantern':dict(build=lantern_post,name='Lantern post',examine=('An iron-bracketed lantern on an oak post. Someone lights it every dusk.',),shape='circle',light=True),
 'fence':dict(build=fence,name='Wooden fence',examine=('A low post-and-rail fence keeping stock out of the gardens.',),shape='rect',thin=.4),
 'gate':dict(build=fence_gate,name='Fence gate',examine=('A latched gate between two heavy posts. It is propped open by day.',),shape='rect',thin=.4),
 'garden':dict(build=garden_bed,name='Vegetable bed',examine=('Beans, cabbages and roots in a raised bed. Every plant is counted.','A kitchen bed edged with planks. Weeding it is the first job of the morning.'),shape='rect'),
 'scarecrow':dict(build=scarecrow,name='Scarecrow',examine=('A patched scarecrow in a blue tunic. The crows have stopped taking it seriously.',),shape='circle',collide=.4),
 'washing':dict(build=washing_line,name='Washing line',examine=('Linen pegged to dry. The wind off the mere keeps it fresh.',),shape='rect',thin=.3),
 'beehives':dict(build=beehives,name='Skeps and bench',examine=('Straw skeps on a low bench. The bees are quiet in the cool.',),shape='rect'),
 'toolrack':dict(build=stake_rack,name='Tool rack',examine=('Picks and hammers hung ready on a pegged frame.',),shape='rect'),
 'timber':dict(build=timber_stack,name='Cut timber',examine=('Timber set aside for shoring the Scar and mending the cart road.',),shape='rect'),
 'signpost':dict(build=signpost,name='Signpost',examine=('Painted boards point toward the green, the mere and the quarry.',),shape='circle',collide=.3),
 'stall_blue':dict(build=stall_blue,name='Market stall',examine=('A blue-striped stall of root vegetables and honey. Trading is not open yet.',),shape='rect',pad=.15),
 'stall_ember':dict(build=stall_ember,name='Market stall',examine=('A rust-striped stall with bread boards and dried herbs. Trading is not open yet.',),shape='rect',pad=.15),
 'stall_green':dict(build=stall_green,name='Market stall',examine=('A green-awninged stall piled with late fruit. Trading is not open yet.',),shape='rect',pad=.15),
 'rowboat':dict(build=rowboat,name='Rowboat',examine=('A clinker rowboat drawn up on the bank. The old landing is unsafe, so it has not been in the water since the flood.',),shape='rect'),
 'rock_boulder':dict(build=rock_boulder,name='Boulder',examine=('A lichened boulder left where the ice dropped it.','Moss holds the damp side of this old stone.'),shape='circle'),
 'rock_slab':dict(build=rock_slab,name='Flat stones',examine=('Flat stones, worn smooth by passing feet.',),shape='circle'),
 'rock_cairn':dict(build=rock_cairn,name='Waymarker cairn',examine=('A small cairn that travellers add to as they pass.',),shape='circle'),
 'rock_cluster':dict(build=rock_cluster,name='Rock outcrop',examine=('A tumble of weathered stone, rooted into the meadow.','Rain has rounded the edges of this outcrop.'),shape='circle'),
 'woodshed':dict(build=woodshed,name='Woodshed',examine=('An open-fronted lean-to stacked with seasoned logs. The roof is the best-mended on the lane.',),shape='rect'),
 'cottage_plain':dict(build=cottage_plain,name='Plastered cottage',examine=('A small plastered cottage with a smoking chimney. The shutters are latched against the damp.','Someone keeps the doorstep swept. The family inside is rationing lamp oil.'),shape='rect'),
 'cottage_timber':dict(build=cottage_timber,name='Timber-framed house',examine=('A timber-framed house, its cream infill freshly limewashed. A hand-lettered ledger hangs by the door.','Oak framing grey with age. Smoke rises from the chimney even at midday.'),shape='rect'),
 'cottage_tall':dict(build=cottage_tall,name='Two-storey house',examine=('A stone-footed house with its upper floor jettied over the lane. Lamplight shows at the shutters.',),shape='rect'),
 'granary':dict(build=granary,name='Granary',examine=('A plank granary raised on staddle stones to keep the rats out. The grain bins are low.',),shape='rect'),
 'chapel':dict(build=chapel,name='Wayside chapel',examine=('A small stone chapel with a slate bell tower. The bell has not rung since the flood.','Candles burn behind the narrow windows. Villagers leave small offerings on the sill.'),shape='rect'),
 'quarry_cliff':dict(build=quarry_cliff,name='Quarry face',examine=('Stepped shelves of cut stone where the village has dug for generations. The ledges are slick with damp.',),shape='rect'),
 'mine_adit':dict(build=mine_adit,name='Mine entrance',examine=('A timber-framed adit driven into the hill, rails running out of the dark. Warm air smelling of iron breathes from it.','The Scar. Shoring posts creak in the tunnel mouth; nobody goes in without a lantern and a friend.'),shape='rect'),
 'ore_cart':dict(build=ore_cart,name='Ore cart',examine=('A rail cart loaded with rust-coloured ore. The wheels are worn bright on the track.',),shape='rect'),
 'crane':dict(build=crane,name='Quarry crane',examine=('A wooden derrick for lifting cut stone. The rope is new; the post is not.',),shape='circle',collide=.55),
 'scaffold':dict(build=scaffold,name='Shoring scaffold',examine=('A scaffold of lashed timber where the miners work the upper face.',),shape='rect'),
 'rubble':dict(build=rubble,name='Spoil heap',examine=('Broken stone and ore-bearing waste tipped from the cart.','A heap of spoil. Every rock here has been picked over twice.'),shape='circle'),
 'stone_blocks':dict(build=stone_blocks,name='Dressed stone',examine=('Squared blocks waiting for the mason, with a mallet left on top.',),shape='rect'),
 'quarry_hut':dict(build=quarry_hut,name='Quarrymen\'s hut',examine=('A plank hut where the quarry crew keeps tallies and wet boots. A tin sign says "Ore weighed here".',),shape='rect'),
 'lime_kiln':dict(build=lime_kiln,name='Lime kiln',examine=('A squat stone kiln burning limestone for mortar. The vent still glows faintly.',),shape='circle',collide=1.15),
}


@lru_cache(maxsize=None)
def build_mesh(kind):
 mesh=art.Mesh();KINDS[kind]['build'](mesh);return mesh


def model_name(kind):
 return 'VillageProp_'+''.join(part.capitalize() for part in kind.split('_'))


def _bounds(mesh):
 points=[v for part in mesh.parts.values() for v in part]
 return [min(p[i] for p in points) for i in range(3)],[max(p[i] for p in points) for i in range(3)]


def _rotate(x,z,yaw):
 a=math.radians(yaw);c,s=math.cos(a),math.sin(a);return x*c+z*s,-x*s+z*c


def _footprint(kind,yaw,scale):
 spec=KINDS[kind];lo,hi=_bounds(build_mesh(kind));sx,sy,sz=scale
 xs=[];zs=[]
 for x in (lo[0]*sx,hi[0]*sx):
  for z in (lo[2]*sz,hi[2]*sz):
   rx,rz=_rotate(x,z,yaw);xs.append(rx);zs.append(rz)
 box=[min(xs),max(xs),min(zs),max(zs)]
 thin=spec.get('thin')
 if thin:
  for lowi,highi in ((0,1),(2,3)):
   if box[highi]-box[lowi]<2*thin:mid=(box[lowi]+box[highi])/2;box[lowi]=mid-thin;box[highi]=mid+thin
 return box


def specification(world,index,kind,x,z,yaw,scale):
 spec=KINDS[kind];scale=list(scale) if isinstance(scale,(list,tuple)) else [scale]*3
 lo,hi=_bounds(build_mesh(kind));box=_footprint(kind,yaw,scale)
 corners=[art.triangulated_ground_height(x+px,z+pz,world) for px in (box[0],box[1]) for pz in (box[2],box[3])]
 base=min(corners)
 record=dict(id=FIRST_ID+index,kind='prop',name=spec['name'],examine=spec['examine'][index%len(spec['examine'])],x=x,z=z,
  blocksMovement=True,model=MODEL,propKind=kind,yaw=yaw,scale=[round(v,4) for v in scale],baseY=round(base,5),
  pickHalfX=round(max(abs(box[0]),abs(box[1])),4),pickHalfZ=round(max(abs(box[2]),abs(box[3])),4),pickBaseY=round(base+lo[1]*scale[1],5),
  pickHeight=round((hi[1]-lo[1])*scale[1],4),villageProp=True,composition=True)
 if spec['shape']=='circle':
  record['radius']=round(spec.get('collide',max(math.hypot(max(abs(box[0]),abs(box[1])),max(abs(box[2]),abs(box[3]))),.12)*(.62 if kind.startswith('rock') else .8 if kind in('barrels','sacks','haystack') else 1)),4)
 else:
  pad=spec.get('pad',0)
  record.update(minX=round(x+box[0]-pad,4),maxX=round(x+box[1]+pad,4),minZ=round(z+box[2]-pad,4),maxZ=round(z+box[3]+pad,4),
   radius=round(math.hypot(box[1]-box[0],box[3]-box[2])/2,4))
 if spec.get('light'):
  ox,oz=_rotate(.4*scale[0],0,yaw);record['light']=[round(x+ox,3),round(base+2.2*scale[1],3),round(z+oz,3)]
 return record


def _kept(record,world,clear,placed):
 """Authored points are never relocated; a blocked point is reported and omitted."""
 if 'minX' in record:
  x0,x1,z0,z1=(record[k] for k in ('minX','maxX','minZ','maxZ'))
  samples=[(x0+(x1-x0)*i/4,z0+(z1-z0)*j/4) for i in range(5) for j in range(5)]
  extent=max(x1-x0,z1-z0)/2
 else:
  samples=[(record['x']+math.cos(i*math.tau/12)*record['radius'],record['z']+math.sin(i*math.tau/12)*record['radius']) for i in range(12)]+[(record['x'],record['z'])]
  extent=record['radius']
 on_path_ok=record['propKind'] in ('signpost','lantern','rock_cairn','fence','gate')
 if any(not clear(px,pz) for px,pz in samples):return 'blocked'
 lanes=[p for p in world['paths'] if p['name'] not in PLAZAS]
 if not on_path_ok and any(art.path_distance(px,pz,p)<=.1 for px,pz in samples for p in lanes):return 'on a path'
 if any(math.hypot(record['x']-s['x'],record['z']-s['z'])<=extent+2.2 for s in world.get('stations',[])):return 'near a station'
 if any(math.hypot(record['x']-r['x'],record['z']-r['z'])<=extent+1.4 for r in world.get('resources',[])):return 'near a resource'
 for resident in world.get('residents',[]):
  stops=resident.get('routine',[resident])
  for a,b in zip(stops,stops[1:]+stops[:1]):
   dx,dz=b['x']-a['x'],b['z']-a['z'];length=dx*dx+dz*dz;t=max(0,min(1,((record['x']-a['x'])*dx+(record['z']-a['z'])*dz)/length)) if length else 0
   if math.hypot(record['x']-a['x']-t*dx,record['z']-a['z']-t*dz)<=extent+1.1:return 'on a resident route'
 for point,reach in (((.5,-9.5),extent+3.0),((24.5,-16.5),extent+4.5),((2.5,1.5),extent+1.8)):
  if math.hypot(record['x']-point[0],record['z']-point[1])<=reach:return 'near spawn, slime or guide'
 for other in placed:
  if 'minX' in record and 'minX' in other:
   if record['minX']-.05<other['maxX'] and other['minX']-.05<record['maxX'] and record['minZ']-.05<other['maxZ'] and other['minZ']-.05<record['maxZ']:return 'overlaps a village prop'
  elif math.hypot(record['x']-other['x'],record['z']-other['z'])<=record['radius']+other['radius']+.15:return 'overlaps a village prop'
  if 'minX' in record and 'minX' not in other and max(record['minX']-other['x'],0,other['x']-record['maxX'])**2+max(record['minZ']-other['z'],0,other['z']-record['maxZ'])**2<(other['radius']+.15)**2:return 'overlaps a village prop'
  if 'minX' in other and 'minX' not in record and max(other['minX']-record['x'],0,record['x']-other['maxX'])**2+max(other['minZ']-record['z'],0,record['z']-other['maxZ'])**2<(record['radius']+.15)**2:return 'overlaps a village prop'
 return None


def compose(world):
 """Idempotent: owned records are rebuilt from the authored table every time."""
 if __package__:from . import lived_world,village_layout
 else:import lived_world,village_layout
 # Our own trees from a previous run must not steer this run's placement.
 world['resources']=[r for r in world['resources'] if not r.get('villageTree')]
 base={**world,'scenery':[p for p in world.get('scenery',[]) if not p.get('composition')]}
 clear=lived_world._blocks(base)
 extra=[p for p in world.get('compositionProps',[]) if p.get('blocksMovement')]
 # World landmarks are composed after this module but already own their ground.
 if __package__:from . import world_landmarks
 else:import world_landmarks
 extra+=world_landmarks.specifications(world)
 def free(x,z):
  return clear(x,z) and not any(math.hypot(x-p['x'],z-p['z'])<=p['radius']+.22 for p in extra)
 placed=[];dropped=[]
 for index,row in enumerate(village_layout.PLACEMENTS):
  kind,x,z,yaw,*rest=row;scale=rest[0] if rest else 1
  # A blocked point may slide up to 1.5 m in a fixed search order; the result is deterministic.
  for dx,dz in OFFSETS:
   record=specification(world,index,kind,round(x+dx,3),round(z+dz,3),yaw,scale)
   why=_kept(record,world,free,placed)
   if not why:break
  if why:dropped.append(dict(kind=kind,x=x,z=z,reason=why));continue
  placed.append(record)
 world['villageProps']=placed;world['villagePropsDropped']=dropped
 obstacles=[]
 def tree_fits(x,z,radius):
  record=dict(x=x,z=z,radius=radius,propKind='tree')
  # Trees stand on level ground like the original oaks: their felled stumps and picking assume y=0.
  if any(abs(art.triangulated_ground_height(x+dx*radius,z+dz*radius,world))>.02 for dx,dz in ((0,0),(1,0),(-1,0),(0,1),(0,-1))):return False
  return _kept(record,world,free,placed+obstacles) is None
 def tree_commit(x,z,radius):obstacles.append(dict(x=x,z=z,radius=radius))
 if __package__:from . import village_trees
 else:import village_trees
 village_trees.compose(world,tree_fits,tree_commit)
 return world


def generate(assets,world):
 assets=Path(assets);previous=art.ASSETS;art.ASSETS=assets;models=[]
 try:
  if world.get('villageProps'):
   baked_mesh(world).save(MODEL)
   gltf=assets/'models'/f'{MODEL}.gltf';doc=json.loads(gltf.read_text())
   doc['asset']['generator']='Oathmere original procedural village kit'
   gltf.write_text(json.dumps(doc,separators=(',',':'))+'\n',encoding='utf-8')
   for image in doc.get('images',[]):
    destination=(gltf.parent/image['uri']).resolve();source=(ROOT/'game/assets/models'/image['uri']).resolve()
    if destination!=source:
     destination.parent.mkdir(parents=True,exist_ok=True);shutil.copyfile(source,destination)
   models.append(MODEL)
 finally:art.ASSETS=previous
 return models


def baked_mesh(world):
 """World-space geometry for every record; planar UVs keep one texel size across the village."""
 mesh=art.Mesh()
 for record in world.get('villageProps',[]):
  sx,sy,sz=record['scale']
  visual=gothic_village.PROPS.get(record['propKind'])
  if visual:
   detail=art.Mesh();visual(detail)
   gothic_village.merge(mesh,detail,record['yaw'],(record['x'],record['baseY'],record['z']),(sx,sy,sz));continue
  def place(p):
   rx,rz=_rotate(p[0]*sx,p[2]*sz,record['yaw'])
   return (record['x']+rx,record['baseY']+p[1]*sy,record['z']+rz)
  for color,vertices in build_mesh(record['propKind']).parts.items():
   for index in range(0,len(vertices),3):mesh.triangle(*(place(v) for v in vertices[index:index+3]),color)
 return mesh


def scene_additions(world):
 """One entity per material: the whole kit is baked into VillageDressing."""
 lines=[]
 if world.get('villageProps'):lines.append(art.mesh_entities(MODEL,list(baked_mesh(world).parts)))
 for record in world.get('villageProps',[]):
  if record.get('light'):
   lines+=['','[[entities]]','name = '+json.dumps('Warm lantern '+str(record['id'])),'position = '+json.dumps([record['light'][0],round(record['light'][1]-.5,5),record['light'][2]]),'[entities.point_light]','color = [1.0,0.62,0.28]','intensity = 16','radius = 8','shadow = false']
 return '\n'.join(lines).rstrip()+'\n' if lines else ''
