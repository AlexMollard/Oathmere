"""Original, deterministic village activity and creature art; standard library only.

Also called by generate_art.py: this owns only six adventure prefabs/models and three
item icons. Character rigs, scene, world data and existing village remain intact.
"""
import argparse
import math
from pathlib import Path
import struct
import zlib

if __package__:
 from . import generate_art as base
 from . import creature_rig
else:
 import generate_art as base
 import creature_rig


def furnace():
 m=base.Mesh()
 m.box((0,.10,0),(1.42,.20,1.12),'stonedark')
 # Real open mouth: separate jambs, back and barrel arch rather than a painted box.
 m.box((0,.58,-.35),(1.18,.96,.35),'stone')
 for x in (-.48,.48):
  m.box((x,.45,.10),(.26,.68,.75),'stone')
  for y in (.28,.52):m.box((x,y,.49),(.28,.027,.035),'stonedark')
 for i in range(9):
  a=i*math.pi/9; b=(i+1)*math.pi/9
  def p(r,t,z):return (r*math.cos(t),.66+r*math.sin(t),z)
  front=[p(.35,a,.49),p(.57,a,.49),p(.57,b,.49),p(.35,b,.49)]
  m.quad(*front,'stonelight' if i%2 else 'stone')
  m.quad(p(.35,a,-.12),p(.35,a,.49),p(.35,b,.49),p(.35,b,-.12),'stonedark')
  m.quad(p(.57,a,.49),p(.57,a,-.12),p(.57,b,-.12),p(.57,b,.49),'stone')
 m.box((0,1.15,-.25),(.76,.25,.70),'stone')
 # Four chimney walls leave a visible dark open flue.
 for x in (-.26,.26):m.box((x,1.62,-.25),(.16,.78,.62),'stone')
 for z in (-.49,-.01):m.box((0,1.62,z),(.38,.78,.14),'stonedark')
 for x in (-.29,.29):m.box((x,2.04,-.25),(.18,.12,.76),'stonelight')
 for z in (-.54,.04):m.box((0,2.04,z),(.40,.12,.18),'stonelight')
 m.box((0,1.35,-.25),(.36,.02,.30),'eye')
 m.box((0,.23,.12),(.68,.12,.55),'eye')
 for i in range(7):
  x=(i%3-1)*.19; z=.04+(i//3)*.14
  m.rock((x,.32,z),(.11,.07,.09),'ore' if i%2 else 'gold',6,phase=i)
 for x in (-.25,-.08,.09,.26):m.beam((x,.26,-.12),(x,.26,.44),.018,'iron',4)
 # Face the worker's clear central aisle. Preserve the existing plinth footprint
 # by fitting the existing full depth -.63..+.56; the ore tray stays in place.
 m.transform_positions(lambda p:(-p[2]*(1.42/1.12),p[1],p[0]*(1.19/1.42)-.035))
 m.box((.94,.16,.02),(.35,.22,.62),'woodlight')
 m.box((.94,.29,.02),(.32,.04,.59),'ore')
 # Keep the open working hearth intact; compress only the oversized flue.
 m.transform_positions(lambda p:(p[0],p[1] if p[1]<=1.25 else 1.25+(p[1]-1.25)*(.35/.85),p[2]))
 return m


def anvil():
 m=base.Mesh()
 m.beam((-.28,.04,0),(-.28,.62,0),.37,'wood',9)
 for y in (.15,.49):m.beam((-.28,y-.035,0),(-.28,y+.035,0),.38,'iron',9)
 m.box((-.28,.67,0),(.62,.14,.50),'iron')
 m.box((-.28,.83,0),(.28,.22,.30),'iron')
 m.box((-.28,1.02,0),(.80,.18,.43),'blue')
 m.box((-.28,1.12,0),(.77,.035,.40),'stonelight')
 # Tapered horn, recognizable above the stump at gameplay distance.
 m.beam((.10,1.035,0),(.57,1.035,0),.18,'iron',4,end_radius=.025)
 m.box((-.78,1.02,0),(.22,.14,.28),'iron')
 m.transform_positions(lambda p:(p[0],p[1]*(.96/1.1375),p[2]))
 # Side workbench, copper stock and a large diagonal smith's hammer.
 for x in (.75,1.24):
  for z in (-.27,.27):m.box((x,.38,z),(.09,.76,.09),'wood')
 m.box((1,.81,0),(.75,.15,.75),'woodlight')
 m.box((1,.39,0),(.70,.07,.60),'wood')
 m.box((.85,.94,-.15),(.34,.09,.18),'ore')
 m.beam((.85,.92,.32),(1.22,1.14,-.18),.035,'wood',6)
 m.box((1.23,1.14,-.18),(.29,.16,.20),'iron')
 m.box((1.23,1.235,-.18),(.25,.025,.17),'stonelight')
 return m


def loaf(m,x,y,z,size=1):
 m.rock((x,y,z),(.15*size,.075*size,.09*size),'gold',8)
 for dx in (-.055,.035):
  m.beam((x+dx*size,y+.06*size,z-.035*size),(x+(dx+.025)*size,y+.07*size,z+.025*size),.012*size,'cream',4)


def baker():
 m=base.Mesh()
 # Indoor bakery counter: no outdoor canopy cutting through an inn ceiling.
 m.box((0,.44,0),(1.88,.88,1.0),'wood')
 m.box((0,.90,0),(2.0,.10,1.10),'woodlight')
 for x in (-.73,-.36,0,.36,.73):m.box((x,.46,.512),(.30,.68,.035),'woodlight')
 for x in (-.88,.88):m.box((x,1.30,-.49),(.075,1.0,.075),'wood')
 for y in (1.30,1.75):m.box((0,y,-.47),(1.84,.075,.14),'wood')
 for x in (-.46,0,.46):
  m.box((x,.99,.04),(.40,.06,.56),'wood')
  for z in (-.11,.15):loaf(m,x,1.10,z,1.15)
 m.box((.75,.55,.54),(.27,.28,.02),'blue')
 loaf(m,.75,.55,.565,.65)
 return m


def board():
 m=base.Mesh()
 for x in (-.56,.56):
  m.box((x,.88,0),(.12,1.76,.16),'wood')
  m.box((x,.07,0),(.24,.14,.35),'stone')
 m.box((0,1.14,0),(1.24,.88,.14),'woodlight')
 for x in (-.62,.62):m.box((x,1.14,.09),(.09,.95,.08),'wood')
 for y in (.69,1.61):m.box((0,y,.09),(1.34,.09,.09),'wood')
 # Cream sheets, distinct dark strokes and a copper seal read as notices.
 for x,y,w,h in ((-.31,1.25,.38,.45),(.25,1.12,.40,.56)):
  m.box((x,y,.085),(w,h,.025),'cream')
  m.rock((x,y+h*.38,.112),(.025,.025,.015),'iron',5)
  for row in range(3):m.box((x-.025,y+.075-row*.07,.105),(w*.63,.017,.012),'wood')
  m.rock((x+w*.27,y-h*.31,.117),(.045,.045,.02),'roof',7)
 # Shallow gable shelters the notices.
 for sign in (-1,1):
  points=[(0,1.88,-.24),(0,1.88,.28),(sign*.78,1.68,.28),(sign*.78,1.68,-.24)]
  if sign<0:points.reverse()
  m.quad(*points,'roof'); m.quad(*reversed(points),'roofdark')
 m.beam((-.72,1.69,.28),(.72,1.69,.28),.035,'wood',4)
 return m


def warden():
 m=creature_rig.WardenMesh()
 for sign in (-1,1):
  side='l' if sign==1 else 'r'
  x=sign*.22
  m.joint='foot_'+side
  m.rock((x,.15,.06),(.20,.16,.28),'stonedark',6)
  m.joint='calf_'+side
  m.beam((x,.19,.06),(sign*.21,.40,.04),.105,'wood',6)
  m.rock((x,.32,.10),(.14,.13,.11),'stone',5,phase=sign)
  m.joint='thigh_'+side
  m.beam((sign*.21,.40,.04),(sign*.17,.63,0),.105,'wood',6)
  m.rock((sign*.20,.51,.07),(.14,.13,.11),'stone',5,phase=sign)
 m.joint='spine'
 m.rock((0,.86,0),(.40,.43,.24),'leafdark',7)
 # Three separate overlapping stone chest scales and broad shoulder plates.
 for y,width in ((.69,.27),(.90,.34),(1.10,.29)):
  m.rock((0,y,.18),(width,.14,.105),'stone' if y!=.9 else 'stonedark',6)
 for sign in (-1,1):
  side='l' if sign==1 else 'r'
  m.joint='upperarm_'+side
  m.beam((sign*.34,1.13,0),(sign*.57,.79,.015),.105,'wood',6)
  m.rock((sign*.43,1.18,0),(.23,.19,.23),'stonedark',5)
  m.joint='lowerarm_'+side
  m.beam((sign*.57,.79,.015),(sign*.55,.53,.08),.10,'leafdark',6)
  m.joint='hand_'+side
  m.rock((sign*.55,.57,.07),(.14,.17,.15),'stone',6)
  m.joint='upperarm_'+side
  for i in range(3):
   x=sign*(.30+i*.045)
   m.beam((x,1.15,-.08),(x+sign*.10,1.43+i*.055,-.13),.025,'reed',4,end_radius=.008)
 m.joint='Head'
 m.rock((0,1.39,.015),(.23,.24,.20),'stonedark',6)
 m.box((0,1.40,.188),(.33,.075,.045),'eye')
 for x in (-.105,.105):m.box((x,1.415,.216),(.075,.035,.024),'gold')
 m.rock((0,1.29,.20),(.10,.10,.06),'stone',5)
 for sign in (-1,1):
  m.beam((sign*.13,1.52,-.03),(sign*.24,1.76,-.06),.07,'stone',5,end_radius=.018)
  m.joint='spine'
  m.beam((sign*.21,1.02,-.17),(sign*.33,1.55,-.21),.026,'reed',4,end_radius=.009)
  m.joint='Head'
 return m


def slime():
 m=base.Mesh()
 # Wide soft scalloped footprint with a crown and a clearly front-facing face.
 m.rock((0,.32,0),(.67,.35,.55),'slime',12,phase=.1)
 m.rock((-.09,.56,-.06),(.43,.25,.36),'leaflight',10)
 for x,z in ((-.48,.08),(.46,.06),(-.30,-.35),(.28,-.33)):
  m.rock((x,.12,z),(.23,.115,.22),'slime',7)
 for x in (-.22,.22):
  m.box((x,.48,.478),(.14,.17,.043),'eye')
  m.box((x-.027,.526,.504),(.043,.045,.015),'cream')
 m.box((0,.31,.535),(.17,.035,.027),'leafdark')
 for x in (-.34,.34):m.rock((x,.33,.46),(.075,.035,.025),'leaflight',6)
 m.rock((-.22,.68,.10),(.12,.045,.075),'cream',6)
 return m


def models():
 return dict(zip(('VillageFurnace','VillageAnvil','VillageBaker','ContractBoard','MireWarden','MeadowSlime'),
                 (furnace(),anvil(),baker(),board(),warden(),slime())))


def icon(name):
 """Small original flat-shaded silhouettes, supersampled for a clean alpha edge."""
 scale=3; size=64*scale; pixels=bytearray(size*size*4)
 colors={'outline':(65,44,30,255),'copper':(181,100,49,255),'light':(231,159,83,255),
         'shade':(126,64,35,255),'grip':(80,62,42,255),'bread':(199,137,63,255),
         'crust':(239,183,97,255),'score':(255,220,153,255)}
 def polygon(points,color):
  points=[(x*scale,y*scale) for x,y in points]; rgba=colors[color]
  for y in range(max(0,int(min(p[1] for p in points))),min(size,int(max(p[1] for p in points))+1)):
   for x in range(max(0,int(min(p[0] for p in points))),min(size,int(max(p[0] for p in points))+1)):
    inside=False
    for a,b in zip(points,points[1:]+points[:1]):
     if (a[1]>y+.5)!=(b[1]>y+.5) and x+.5<(b[0]-a[0])*(y+.5-a[1])/(b[1]-a[1])+a[0]:inside=not inside
    if inside:pixels[(y*size+x)*4:(y*size+x)*4+4]=bytes(rgba)
 if name=='copper_bar':
  polygon([(7,27),(43,16),(58,29),(53,45),(18,53),(6,40)],'outline')
  polygon([(10,28),(43,19),(54,30),(20,40)],'light')
  polygon([(10,30),(20,42),(20,49),(9,39)],'copper')
  polygon([(22,42),(54,33),(51,42),(22,49)],'shade')
 elif name=='copper_sword':
  polygon([(42,5),(57,7),(55,22),(31,44),(34,49),(29,54),(23,48),(15,58),(8,52),(17,43),(11,37),(16,32),(22,35)],'outline')
  polygon([(44,9),(53,10),(50,21),(27,41),(23,37)],'copper')
  polygon([(44,9),(53,10),(25,39),(23,37)],'light')
  polygon([(15,37),(17,35),(31,48),(29,50)],'light')
  polygon([(20,44),(23,47),(14,55),(11,52)],'grip')
  polygon([(9,52),(14,56),(11,59),(6,55)],'copper')
 else:
  polygon([(6,37),(10,24),(21,15),(38,14),(52,22),(59,34),(57,45),(47,51),(20,52),(9,46)],'outline')
  polygon([(9,36),(13,25),(23,18),(37,17),(50,25),(55,35),(52,43),(44,47),(21,48),(12,43)],'bread')
  polygon([(13,29),(23,20),(36,20),(49,28),(52,34),(45,40),(20,42),(12,37)],'crust')
  for x,y in ((22,24),(32,22),(42,27)):
   polygon([(x,y),(x+3,y),(x-1,y+12),(x-4,y+10)],'score')
 # Box-filter premultiplied coverage avoids dark fringes around alpha.
 raw=bytearray()
 for y in range(64):
  raw.append(0)
  for x in range(64):
   samples=[pixels[((y*scale+dy)*size+x*scale+dx)*4:((y*scale+dy)*size+x*scale+dx)*4+4] for dy in range(scale) for dx in range(scale)]
   covered=[p for p in samples if p[3]]
   raw.extend(bytes([round(sum(p[c] for p in covered)/len(covered)) for c in range(3)]+[round(255*len(covered)/9)]) if covered else bytes(4))
 def chunk(kind,data):return struct.pack('>I',len(data))+kind+data+struct.pack('>I',zlib.crc32(kind+data)&0xffffffff)
 return b'\x89PNG\r\n\x1a\n'+chunk(b'IHDR',struct.pack('>IIBBBBB',64,64,8,6,0,0,0))+chunk(b'IDAT',zlib.compress(raw,9))+chunk(b'IEND',b'')


def generate(assets=None):
 original=base.ASSETS
 try:
  base.ASSETS=Path(assets) if assets is not None else original
  for name,mesh in models().items():
   if name=='MireWarden':creature_rig.prefab(mesh)
   else:base.prefab(name,mesh)
  folder=base.ASSETS/'ui/items'; folder.mkdir(parents=True,exist_ok=True)
  for name in ('copper_bar','copper_sword','bread'):(folder/f'{name}.png').write_bytes(icon(name))
 finally:base.ASSETS=original


if __name__=='__main__':
 parser=argparse.ArgumentParser(description=__doc__)
 parser.add_argument('--assets',type=Path,help='Alternate output assets directory')
 generate(parser.parse_args().assets)
 print('Generated six original adventure models/prefabs and three RGBA item icons.')
