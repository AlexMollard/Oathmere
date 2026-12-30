"""Bodies for the gear tiers: creatures, outdoor stations, ore seams and fish.

Built from the same smooth limbs and rough blocks as the village, in its own materials.
"""
import math
import random
from pathlib import Path

if __package__:
 from . import generate_art as base,creature_rig,gothic_village as g
else:
 import generate_art as base,creature_rig,gothic_village as g


def _mirror(points,side):return [(x*side,y,z) for x,y,z in points]


def _ear(m,root,tip,width,color):
 """A thin two-sided leaf of skin."""
 axis=g.unit(g.sub(tip,root));side=g.unit(g.cross(axis,(0,0,1)))
 middle=g.add(root,g.sub(tip,root),.45);points=[root,g.add(middle,side,width),tip,g.add(middle,side,-width)]
 for out in ((0,0,1),(0,0,-1)):g.face(m,color,points,out)


def _hackles(m,rng,spine,color,length,count,lean=-.7):
 """Coarse guard hair standing off the back."""
 for i in range(count):
  t=(i+rng.random())/count*(len(spine)-1);k=min(int(t),len(spine)-2);f=t-k
  p=tuple(spine[k][0][a]*(1-f)+spine[k+1][0][a]*f for a in range(3));r=spine[k][1]*(1-f)+spine[k+1][1]*f
  a=(rng.random()-.5)*1.9;n=(math.sin(a),math.cos(a),0);root=g.add(p,n,r*.86);tip=g.add(g.add(root,n,length*(.55+rng.random()*.5)),(0,0,lean),length)
  side=(math.cos(a)*length*.18,-math.sin(a)*length*.18,0)
  for s in (1,-1):g.face(m,color,[g.sub(root,side),g.add(root,side),tip],(n[0]*s,n[1]*s,.6*s),.55+.4*rng.random())


def bog_rat():
 """Knee-high, hunched and wet; it faces +Z like every actor."""
 m=base.Mesh();rng=random.Random(41)
 spine=[((0,.25,-.44),.06),((0,.30,-.34),.17),((0,.33,-.14),.215),((0,.32,.08),.19),((0,.29,.24),.145),((0,.28,.33),.115),((0,.265,.42),.095),((0,.235,.53),.055),((0,.225,.60),.026)]
 g.tube(m,[p for p,_ in spine],[r for _,r in spine],'pelt',11)
 _hackles(m,rng,spine[1:6],'pelt',.13,70)
 g.tube(m,[(0,.225,.585),(0,.222,.625)],[.026,.012],'rawskin',6)
 tail=[(.0,.25,-.42),(.03,.17,-.58),(.10,.09,-.74),(.20,.05,-.88),(.33,.045,-.95),(.46,.05,-.92)]
 g.tube(m,tail,[.045,.036,.028,.021,.014,.005],'rawskin',7)
 for s in (-1,1):
  g.tube(m,_mirror([(.10,.24,-.22),(.19,.21,-.20),(.21,.10,-.10),(.19,.035,-.16)],s),[.10,.105,.055,.03],'pelt',8)
  g.tube(m,_mirror([(.19,.035,-.17),(.19,.025,-.05),(.20,.012,.02)],s),[.030,.028,.012],'rawskin',6)
  g.tube(m,_mirror([(.09,.21,.20),(.135,.12,.23),(.13,.035,.27)],s),[.065,.04,.022],'pelt',7)
  g.tube(m,_mirror([(.13,.028,.26),(.135,.018,.34)],s),[.022,.010],'rawskin',5)
  _ear(m,(s*.075,.355,.34),(s*.165,.465,.30),.055,'rawskin')
  m.rock((s*.062,.300,.455),(.017,.017,.014),'beasteye',8)
  g.tube(m,_mirror([(.010,.205,.60),(.011,.165,.612)],s),[.008,.003],'bone',4)
  for k in range(3):g.tube(m,_mirror([(.03,.235,.56),(.15,.25+.03*(k-1),.58+.02*k)],s),[.003,.001],'crow',3)
 return m


def cave_hound():
 """Waist-high and starved: ribs, high shoulders, too many teeth."""
 m=base.Mesh();rng=random.Random(53)
 spine=[((0,.66,-.56),.07),((0,.70,-.46),.135),((0,.68,-.24),.12),((0,.67,-.02),.165),((0,.72,.18),.205),((0,.79,.32),.17),((0,.86,.44),.125),((0,.90,.54),.118),((0,.88,.64),.085),((0,.845,.78),.052),((0,.835,.85),.028)]
 g.tube(m,[p for p,_ in spine],[r for _,r in spine],'houndpelt',12)
 _hackles(m,rng,spine[3:7],'houndpelt',.17,80);_hackles(m,rng,spine[1:4],'houndpelt',.07,40)
 for z in (-.14,-.05,.04,.13):
  for s in (-1,1):g.tube(m,[(s*.05,.80,z),(s*.17,.70,z+.02),(s*.135,.56,z+.05)],[.012,.017,.010],'houndpelt',5,1.25)
 g.tube(m,[(0,.80,.60),(0,.775,.72),(0,.775,.81)],[.060,.034,.016],'houndpelt',8,.8)
 g.tube(m,[(0,.66,-.54),(0,.56,-.68),(.02,.44,-.80),(.05,.36,-.93)],[.045,.035,.026,.006],'houndpelt',7)
 for s in (-1,1):
  g.tube(m,_mirror([(.09,.64,-.42),(.15,.52,-.40),(.145,.36,-.30),(.14,.24,-.46),(.14,.06,-.42)],s),[.125,.11,.055,.032,.028],'houndpelt',8)
  g.tube(m,_mirror([(.14,.045,-.43),(.145,.03,-.33)],s),[.034,.018],'houndpelt',6)
  g.tube(m,_mirror([(.12,.68,.20),(.165,.52,.20),(.155,.36,.14),(.15,.06,.22)],s),[.11,.075,.042,.026],'houndpelt',8)
  g.tube(m,_mirror([(.15,.045,.21),(.155,.03,.32)],s),[.033,.017],'houndpelt',6)
  for k in (-1,0,1):
   for z in (-.33,.32):g.tube(m,_mirror([(.150+k*.02,.03,z),(.152+k*.024,.008,z+.05)],s),[.009,.002],'bone',4)
  _ear(m,(s*.06,.97,.52),(s*.13,1.15,.44),.05,'houndpelt')
  m.rock((s*.058,.925,.645),(.019,.013,.014),'beasteye',8)
  for k in range(4):
   z=.70+k*.036;g.tube(m,[(s*(.036-k*.004),.815,z),(s*(.034-k*.004),.778,z+.004)],[.009,.002],'bone',4)
 return m


class GhoulMesh(creature_rig.WardenMesh):
 """Man-sized on the Warden's skeleton, so it shares the same authored clips."""
 def limb(self,joint,path,radii,color,sides=9,tint=1):
  g.tube(self,path,radii,color,sides,tint);self.bind(joint)
 def bind(self,joint):
  for color,vertices in self.parts.items():
   names=self.vertex_joints.setdefault(color,[]);names.extend([joint]*(len(vertices)-len(names)))


def quarry_ghoul():
 m=GhoulMesh();rng=random.Random(67);flesh='deadflesh'
 m.limb('pelvis',[(0,.62,-.02),(0,.76,-.02),(0,.86,-.02)],[.13,.145,.115],'burlap',10)
 m.limb('spine',[(0,.80,-.02),(0,.94,-.01),(0,1.08,-.05),(0,1.20,-.05),(0,1.27,.01)],[.105,.135,.185,.165,.075],flesh,12)
 for i in range(5):
  y=.92+i*.055;w=.115+.022*i
  for s in (-1,1):m.limb('spine',[(s*.02,y+.02,.10+.012*i),(s*w*.75,y+.01,.10),(s*w*1.12,y+.02,-.02)],[.010,.014,.008],flesh,5,1.3)
 for i in range(6):m.limb('spine',[(0,.86+i*.07,-.155-.03*math.sin(i*.6)),(0,.875+i*.07,-.205-.03*math.sin(i*.6))],[.022,.006],'bone',5,.7)
 # The head hangs forward; the jaw has dropped further than it should.
 m.limb('Head',[(0,1.25,.00),(0,1.31,.05),(0,1.36,.10)],[.060,.055,.06],flesh,8)
 m.limb('Head',[(0,1.34,.02),(0,1.42,.05),(0,1.52,.08),(0,1.60,.07),(0,1.635,.05)],[.075,.112,.128,.090,.02],flesh,12)
 m.limb('Head',[(0,1.355,.12),(0,1.325,.19),(0,1.335,.225)],[.058,.044,.016],flesh,8,.85)
 m.box((0,1.385,.165),(.095,.050,.055),'crow');m.bind('Head')
 for s in (-1,1):
  m.rock((s*.050,1.468,.178),(.030,.024,.018),'crow',9);m.rock((s*.050,1.466,.192),(.011,.011,.008),'gravelight',8);m.bind('Head')
  for k in range(3):m.limb('Head',[(s*(.012+k*.018),1.415,.196-k*.006),(s*(.012+k*.018),1.375,.200-k*.006)],[.008,.002],'bone',4)
  m.limb('Head',[(s*.115,1.45,.04),(s*.165,1.50,.0)],[.022,.004],flesh,5)
 for i in range(16):
  a=(i/16-.5)*4.2;x,z=math.sin(a)*.105,.03-math.cos(a)*.09
  m.limb('Head',[(x,1.56,z),(x*1.35,1.45,z*1.5-.02),(x*1.45+rng.random()*.03,1.27+rng.random()*.09,z*1.5-.03)],[.014,.010,.002],'crow',4)
 for s,side in ((1,'l'),(-1,'r')):
  m.limb('thigh_'+side,[(s*.10,.74,0),(s*.155,.58,.03),(s*.19,.42,.05)],[.095,.072,.050],'burlap',9)
  m.limb('calf_'+side,[(s*.19,.43,.05),(s*.21,.30,.02),(s*.215,.14,.03)],[.048,.044,.030],flesh,8)
  m.limb('foot_'+side,[(s*.215,.13,.02),(s*.22,.05,.05),(s*.225,.035,.17),(s*.225,.02,.23)],[.034,.040,.034,.012],flesh,7)
  # Arms reach past the knee, and the digging hand is worn to the bone.
  shoulder=next(b[2] for b in m.bones if b[0]=='upperarm_'+side);elbow=next(b[2] for b in m.bones if b[0]=='lowerarm_'+side);hand=next(b[2] for b in m.bones if b[0]=='hand_'+side)
  m.limb('upperarm_'+side,[(s*.13,1.17,-.03),(s*.22,1.18,-.03),shoulder if abs(shoulder[0])<.24 else (s*.26,1.10,-.02),elbow],[.075,.075,.055,.036],flesh,8)
  m.limb('lowerarm_'+side,[elbow,g.add(elbow,g.sub(hand,elbow),.45),hand],[.038,.042,.025],flesh,8)
  m.limb('hand_'+side,[hand,g.add(hand,(0,-.07,.02))],[.034,.040],flesh,7)
  for k in range(4):
   root=g.add(hand,((k-1.5)*.021,-.065,.022))
   m.limb('hand_'+side,[root,g.add(root,((k-1.5)*.008,-.08,.035)),g.add(root,((k-1.5)*.006,-.15,.005))],[.012,.010,.003],flesh if k%2 else 'bone',5)
  m.limb('pelvis',[(s*.07,.70,.12),(s*.09,.52,.13),(s*.075,.40,.10+.02*s)],[.055,.045,.008],'burlap',5,.8)
 return m


def slate_wight():
 """The quarry dead again, but this crew was buried in the company's mail and still carries a pick."""
 m=quarry_ghoul()
 for table in (m.parts,m.vertex_joints):table['wightflesh']=table.pop('deadflesh')
 steel='gravesteel'
 # Dented breastplate, open down the back, over a rotten coat.
 m.limb('spine',[(0,.90,.015),(0,1.00,.02),(0,1.11,-.01),(0,1.20,-.03),(0,1.25,-.02)],[.175,.205,.225,.205,.125],steel,14)
 for y,r in ((.905,.186),(1.235,.140)):m.limb('spine',[(0,y-.012,.01),(0,y+.012,.01)],[r,r],'blackiron',14)
 m.limb('spine',[(0,.92,.205),(0,1.04,.232),(0,1.18,.190)],[.010,.016,.008],'blackiron',5)
 for i in range(9):
  a=(i/8-.5)*4.6;x,z=math.sin(a),math.cos(a)
  m.limb('pelvis',[(x*.165,.93,z*.165),(x*.205,.76,z*.20),(x*.225,.60+.05*(i%3),z*.215)],[.052,.050,.016],steel if i%2 else 'burlap',6,.9)
 # A miner's cap with a cracked rim and a candle that should have gone out.
 m.limb('Head',[(0,1.525,.065),(0,1.56,.065),(0,1.63,.055),(0,1.685,.045),(0,1.70,.04)],[.158,.150,.128,.070,.012],steel,14)
 m.limb('Head',[(0,1.520,.07),(0,1.535,.07)],[.185,.180],'blackiron',14)
 m.limb('Head',[(0,1.545,.205),(0,1.560,.215),(0,1.565,.215)],[.012,.045,.045],'blackiron',9);m.limb('Head',[(0,1.560,.215),(0,1.640,.213)],[.022,.018],'bone',8);m.limb('Head',[(0,1.642,.213),(0,1.672,.213),(0,1.735,.205)],[.004,.017,.001],'gravelight',7)
 for s,side in ((1,'l'),(-1,'r')):
  shoulder=next(b[2] for b in m.bones if b[0]=='upperarm_'+side);elbow=next(b[2] for b in m.bones if b[0]=='lowerarm_'+side);hand=next(b[2] for b in m.bones if b[0]=='hand_'+side)
  top=g.add(shoulder,(0,.05,0))
  for k in range(3):m.limb('upperarm_'+side,[g.add(top,g.sub(elbow,top),.02+k*.17),g.add(top,g.sub(elbow,top),.18+k*.17)],[.088-.010*k,.110-.012*k],steel,10)
  m.limb('lowerarm_'+side,[g.add(elbow,g.sub(hand,elbow),.15),g.add(elbow,g.sub(hand,elbow),.85)],[.060,.046],steel,9)
  m.limb('calf_'+side,[(s*.195,.40,.05),(s*.21,.28,.035),(s*.215,.13,.04)],[.066,.062,.050],steel,9)
 grip=g.add(next(b[2] for b in m.bones if b[0]=='hand_r'),(0,-.09,.03))
 m.limb('hand_r',[g.add(grip,(0,.10,-.30)),grip,g.add(grip,(0,-.10,.42))],[.022,.020,.024],'barkwood',7,.7)
 head=g.add(grip,(0,-.09,.40))
 m.limb('hand_r',[g.add(head,(0,.30,-.02)),g.add(head,(0,.14,.05)),head,g.add(head,(0,-.13,.02)),g.add(head,(0,-.24,-.07))],[.004,.026,.036,.024,.004],'blackiron',7)
 return m


def blight_boar():
 """Chest-high at the shoulder, half bald, with shelf fungus feeding along its back."""
 m=base.Mesh();rng=random.Random(109)
 spine=[((0,.60,-.72),.10),((0,.64,-.62),.235),((0,.66,-.38),.285),((0,.70,-.08),.320),((0,.76,.20),.345),((0,.74,.42),.290),((0,.66,.60),.225),((0,.57,.76),.160),((0,.49,.92),.115),((0,.455,1.02),.092),((0,.450,1.05),.050)]
 g.tube(m,[p for p,_ in spine],[r for _,r in spine],'boarpelt',14)
 _hackles(m,rng,spine[3:7],'boarpelt',.26,150);_hackles(m,rng,spine[1:4],'boarpelt',.13,90)
 g.tube(m,[(0,.452,1.035),(0,.450,1.065)],[.082,.070],'rawskin',10)
 for s in (-1,1):m.rock((s*.026,.455,1.068),(.013,.018,.006),'crow',7)
 g.tube(m,[(0,.66,-.76),(.03,.56,-.86),(.02,.42,-.88),(.04,.34,-.86)],[.028,.018,.012,.020],'boarpelt',6)
 for s in (-1,1):
  g.tube(m,_mirror([(.13,.62,-.50),(.21,.46,-.48),(.20,.28,-.40),(.19,.14,-.50),(.19,.05,-.47)],s),[.215,.160,.078,.048,.046],'boarpelt',9)
  g.tube(m,_mirror([(.15,.62,.24),(.22,.44,.25),(.21,.26,.23),(.20,.05,.27)],s),[.200,.130,.064,.046],'boarpelt',9)
  for x,z in ((.19,-.45),(.20,.29)):
   for k in (-1,1):g.tube(m,_mirror([(x+k*.020,.055,z),(x+k*.024,.0,z+.045)],s),[.030,.016],'crow',6)
  _ear(m,(s*.13,.82,.56),(s*.27,.98,.46),.075,'rawskin')
  m.rock((s*.128,.660,.735),(.022,.019,.020),'beasteye',8)
  g.tube(m,_mirror([(.070,.425,.90),(.150,.420,.97),(.190,.510,1.02),(.175,.620,1.00)],s),[.026,.025,.018,.003],'bone',7)
  g.tube(m,_mirror([(.075,.430,.83),(.135,.440,.87),(.150,.500,.88)],s),[.018,.015,.003],'bone',6)
 # Shelves of fungus, thickest where the hide has split.
 for i in range(13):
  z=-.52+.075*i+.03*rng.random();a=(.35+.75*rng.random())*(1 if i%3 else -1);k=min(range(len(spine)),key=lambda q:abs(spine[q][0][2]-z));(_,y,_),r=spine[k]
  n=(math.sin(a),math.cos(a),0);root=g.add((0,y,z),n,r*.93);w=.09+.07*rng.random()
  for lift,scale in ((0,1),(.045,.62)):
   at=g.add(g.add(root,n,.02+lift*.4),(0,lift,0));g.tube(m,[g.add(at,(0,-.022,0)),at,g.add(at,(0,.014,0))],[w*scale*.35,w*scale,w*scale*.72],'fungus',10,.75+.4*rng.random())
 return m


def hearth():
 """A ring of fire-cracked stones, a tripod and the village's one good pot."""
 m=base.Mesh();rng=random.Random(71)
 for i in range(11):
  a=i*math.tau/11;axes=((math.cos(a),0,-math.sin(a)),(0,1,0),(math.sin(a),0,math.cos(a)))
  g.block(m,rng,(.47*math.sin(a),.09,.47*math.cos(a)),(.24,.17+.06*rng.random(),.17),'stonework',.42+.25*rng.random(),axes,.03)
 m.rock((0,.035,0),(.38,.05,.38),'crow',12)
 for i in range(6):
  a=i*math.tau/6+.3;g.tube(m,[(.33*math.cos(a),.07,.33*math.sin(a)),(.03*math.cos(a),.20,.03*math.sin(a))],[.045,.038],'barkwood',7,.45)
 for i in range(7):
  a=i*2.4;r=.05+.018*i;h=.20+.13*rng.random();x,z=r*math.cos(a),r*math.sin(a)
  g.tube(m,[(x,.09,z),(x*1.25,.09+h*.45,z*1.25),(x*.7+.02,.09+h,z*.7)],[.048,.040,.003],'flame',6)
 top=(0,1.52,0)
 for i in range(3):
  a=i*math.tau/3+.5;g.tube(m,[(.68*math.cos(a),0,.68*math.sin(a)),top,(-.05*math.cos(a),1.63,-.05*math.sin(a))],[.034,.026,.022],'barkwood',7,.7)
 g.tube(m,[(0,1.50,0),(0,.90,0)],[.010,.010],'blackiron',5)
 g.tube(m,[(0,.46,0),(0,.50,0),(0,.60,0),(0,.72,0),(0,.79,0),(0,.83,0)],[.02,.15,.215,.205,.165,.185],'blackiron',14)
 g.tube(m,[(0,.79,0),(0,.805,0)],[.158,.158],'silt',12)
 g.tube(m,[(-.18,.80,0),(-.10,.90,0),(0,.93,0),(.10,.90,0),(.18,.80,0)],[.009]*5,'blackiron',5)
 # Fish drying on a line between two legs.
 legs=[(.68*math.cos(i*math.tau/3+.5)*.42,.88,.68*math.sin(i*math.tau/3+.5)*.42) for i in range(2)]
 g.tube(m,legs,[.007,.007],'blackiron',4)
 for t in (.25,.5,.75):
  p=tuple(legs[0][k]*(1-t)+legs[1][k]*t for k in range(3));g.tube(m,[p,g.add(p,(0,-.07,0)),g.add(p,(0,-.17,0)),g.add(p,(0,-.205,0))],[.006,.030,.012,.026],'fishskin',6)
 return m


def campfire():
 """What a player leaves behind: crossed logs over embers, no stones."""
 m=base.Mesh();rng=random.Random(97)
 m.rock((0,.012,0),(.34,.028,.34),'crow',12)
 for i in range(5):
  a=i*math.tau/5+.2;c,s=math.cos(a),math.sin(a);g.tube(m,[(.37*c,.045,.37*s),(.16*c,.13,.16*s),(-.05*c,.235,-.05*s)],[.050,.052,.040],'barkwood',7,.5)
 for i in range(6):
  a=i*2.4;r=.03+.022*i;m.rock((r*math.cos(a),.045,r*math.sin(a)),(.045,.028,.045),'flame',6)
 return m


def arrow():
 """In flight along +Z."""
 m=base.Mesh();g.tube(m,[(0,0,-.40),(0,0,.36)],[.0075,.0075],'barkwood',5);g.tube(m,[(0,0,.34),(0,0,.37),(0,0,.44)],[.008,.022,.001],'blackiron',4)
 for i in range(3):
  a=i*math.tau/3+math.pi/2;x,y=math.cos(a),math.sin(a);n=(-y,x,0);corners=[(0,0,-.39),(x*.035,y*.035,-.41),(x*.035,y*.035,-.30),(0,0,-.25)]
  g.face(m,'bone',corners,n);g.face(m,'bone',corners[::-1],(y,-x,0))
 return m


def tanning_racks():
 """Two frames of stretched hide, a scraping beam and a tub nobody stands close to."""
 m=base.Mesh();rng=random.Random(83)
 for cx,lean,color in ((-.46,.10,'rawhide'),(.42,-.07,'pelt')):
  for s in (-1,1):g.beam(m,rng,(cx+s*.36,0,-.14),(cx+s*.33,1.62,-.14+lean),.065,.065,'oak',.8)
  for y in (.24,1.50):g.beam(m,rng,(cx-.42,y,-.14+lean*y/1.6),(cx+.42,y+.02,-.14+lean*y/1.6),.055,.055,'oak',.9)
  # The hide sags between its lacings.
  outline=[(-.10,1.36),(.10,1.36),(.27,1.30),(.20,1.08),(.17,.80),(.27,.48),(.10,.42),(0,.36),(-.10,.42),(-.27,.48),(-.17,.80),(-.20,1.08),(-.27,1.30)]
  z=lambda y,x:-.14+lean*y/1.6-.05*math.cos(x*5)*math.sin((y-.36)*3.1)
  points=[(cx+x,y,z(y,x)) for x,y in outline];middle=(cx,.86,z(.86,0)-.02)
  for a,b in zip(points,points[1:]+points[:1]):
   for s in (1,-1):g.face(m,color,[middle,a,b],(0,0,s),.95 if s>0 else .7)
  for x,y in outline[::2]:
   edge=(cx+math.copysign(.34,x) if abs(x)>.12 else cx+x,y if abs(x)>.12 else (1.5 if y>1 else .24),-.14+lean*y/1.6)
   g.tube(m,[(cx+x,y,z(y,x)),edge],[.006,.006],'rawhide',4,.7)
 g.tube(m,[(.0,.10,.26),(.0,.12,.26),(.0,.42,.26),(.0,.50,.26)],[.24,.26,.29,.275],'planking',12,.7)
 for y in (.18,.40):g.tube(m,[(0,y,.26),(0,y+.035,.26)],[.283,.288],'blackiron',12)
 g.tube(m,[(0,.455,.26),(0,.47,.26)],[.25,.25],'silt',12,.6)
 g.tube(m,[(-.80,.10,.30),(-.42,.62,.24)],[.085,.075],'barkwood',9,.8)
 for s in (-1,1):g.beam(m,rng,(-.50+s*.12,0,.24),(-.44+s*.03,.58,.24),.05,.05,'oak')
 for i in range(3):g.block(m,rng,(.62,.05+i*.045,.24),(.46-.03*i,.035,.32),'rawhide',.6+.2*i,wear=.03)
 return m


def iron_rock(vein=(1.45,.50,.20),body=.62,reach=.30,seed=97):
 """A broken outcrop with its ore weeping along the cracks, tinted per corner so the seams stay thin."""
 m=base.Mesh();rng=random.Random(seed)
 def boulder(center,size,phase,columns=44,rows=20):
  chips=[]
  for k in range(11):
   a=k*2.4+phase;up=(-.15,.25,.62)[k%3];w=math.sqrt(1-up*up);chips.append(((w*math.sin(a),up,w*math.cos(a)),.62+.22*rng.random()))
  def point(i,j):
   a=i*math.tau/columns;b=-.5+(math.pi/2+.5)*j/rows;n=(math.cos(b)*math.sin(a),math.sin(b),math.cos(b)*math.cos(a))
   r=min([1.0]+[d/g.dot(n,c) for c,d in chips if g.dot(n,c)>.05])
   return (center[0]+n[0]*r*size[0],max(0,center[1]+n[1]*r*size[1]),center[2]+n[2]*r*size[2]),n
  grid=[[point(i,j) for i in range(columns+1)] for j in range(rows+1)]
  for j in range(rows):
   for i in range(columns):
    quad=[grid[j][i],grid[j][i+1],grid[j+1][i+1],grid[j+1][i]]
    out=tuple(sum(q[1][k] for q in quad) for k in range(3))
    g.face(m,'mossrock',[q[0] for q in quad],out)
 boulder((0,.34,0),(.54,.62,.46),.4);boulder((.30,.14,.22),(.26,.27,.24),2.1,30,14);boulder((-.34,.12,.14),(.22,.22,.22),4.0,30,14)
 def rusted(v):
  x,y,z=v[:3];t=max(0,1-abs(math.sin(x*6+y*4.5+z*3+1.3*math.sin(y*7)+.8*math.sin(z*11)))/reach)
  return (*v[:8],*(body*(1-t)+c*t for c in vein),1.0)
 m.parts['mossrock']=[rusted(v) for v in m.parts['mossrock']]
 return m


def coal_rock():return iron_rock((.04,.04,.055),.24,1.15,131)


def shoal():
 """Broken rings on the water and the backs of a few fish just under it."""
 m=base.Mesh()
 for r,width,gap in ((.24,.018,.9),(.46,.015,.6),(.72,.011,.45)):
  for i in range(28):
   if math.sin(i*1.7+r*9)>gap:continue
   a,b=i*math.tau/28,(i+1)*math.tau/28;p=lambda q,t:(q*math.cos(t),.0,q*math.sin(t))
   g.face(m,'shimmer',[p(r,a),p(r,b),p(r+width,b),p(r+width,a)],(0,1,0))
 for i in range(5):
  a=i*2.51+.4;r=.16+.10*i;c,s=math.cos(a+1.3),math.sin(a+1.3);x,z=r*math.cos(a),r*math.sin(a)
  g.tube(m,[(x-c*.15,-.035,z-s*.15),(x-c*.05,-.012,z-s*.05),(x+c*.06,-.008,z+s*.06),(x+c*.13,-.03,z+s*.13)],[.004,.026,.028,.008],'fishskin',7)
  g.face(m,'fishskin',[(x-c*.14,-.03,z-s*.14),(x-c*.21-s*.04,-.01,z-s*.21+c*.04),(x-c*.21+s*.04,-.01,z-s*.21-c*.04)],(0,1,0))
 return m


def _tinted(m):
 """Give the plain blocks a white tint so every surface shares one vertex layout."""
 for color,vertices in m.parts.items():m.parts[color]=[v if len(v)==12 else (*v,1.0,1.0,1.0,1.0) for v in vertices]
 return m


def models():return dict(BogRat=bog_rat(),CaveHound=cave_hound(),QuarryGhoul=quarry_ghoul(),BlightBoar=blight_boar(),SlateWight=slate_wight(),CoalRock=coal_rock(),VillageHearth=hearth(),Campfire=campfire(),FlyingArrow=arrow(),TanningRacks=tanning_racks(),IronRock=iron_rock(),FishShoal=shoal())


def emitter(name,at,burst=0,**fields):
 """A camera-facing particle emitter as a child of a prefab's root."""
 values=dict(space='billboard_3d',emit_shape='box',blend_mode='additive',texture='project://assets/vfx/ember.png',emitting=True,emit_on_start=burst>0,burst_count=burst,start_color=[1,1,1,1],end_color=[1,1,1,0],**fields)
 text=lambda v:repr(v) if isinstance(v,str) else str(v).lower()
 return f"\n[[entities]]\nname = '{name}'\nposition = {list(at)}\nscale = [1,1,1]\nparent = 0\n[entities.particles]\n"+''.join(f'{k} = {text(v)}\n' for k,v in values.items())


def lamp(name,at,color,intensity,radius):
 return f"\n[[entities]]\nname = '{name}'\nposition = {list(at)}\nscale = [1,1,1]\nparent = 0\n[entities.point_light]\ncolor = {color}\nintensity = {intensity}\nradius = {radius}\nshadow = false\n"


def effects():
 """Flame and sparks for a lit fire, and the rush of light that marks a new level."""
 import numpy as np
 from PIL import Image
 y,x=np.mgrid[-1:1:64j,-1:1:64j];soft=np.clip(1-np.hypot(x,y),0,1)**1.7;(base.ASSETS/'vfx').mkdir(exist_ok=True)
 Image.fromarray(np.dstack([np.full((64,64,3),255.),soft*255]).astype('uint8'),'RGBA').save(base.ASSETS/'vfx/ember.png',optimize=True)
 fire=(emitter('Campfire flame',(0,.16,0),rate=26.0,max_particles=32,lifetime_min=.35,lifetime_max=.75,velocity=[0,.75,0],velocity_jitter=[.10,.20,.10],spawn_jitter=[.12,.04,.12],start_size=.34,end_size=.06)
  .replace('start_color = [1, 1, 1, 1]','start_color = [1.0,0.46,0.12,0.62]').replace('end_color = [1, 1, 1, 0]','end_color = [0.85,0.10,0.02,0.0]')
  +emitter('Campfire sparks',(0,.3,0),rate=5.0,max_particles=12,lifetime_min=.7,lifetime_max=1.6,velocity=[0,1.1,0],velocity_jitter=[.35,.35,.35],spawn_jitter=[.10,.05,.10],start_size=.035,end_size=.01)
  .replace('start_color = [1, 1, 1, 1]','start_color = [1.0,0.62,0.22,1.0]').replace('end_color = [1, 1, 1, 0]','end_color = [1.0,0.25,0.05,0.0]')
  +lamp('Campfire light',(0,.62,0),[1.0,.50,.19],4.2,5.2))
 path=base.ASSETS/'prefabs/Campfire.prefab.toml';path.write_text(path.read_text(encoding='utf-8')+fire,encoding='utf-8')
 rise=("[scene]\nversion = 16\nkind = '3d'\nfeatures = ['meshes_3d','lighting_3d']\n[[entities]]\nname = 'LevelUp'\nposition = [0,0,0]\n"
  +emitter('LevelUp column',(0,.15,0),rate=95.0,emit_duration=1.8,max_particles=200,lifetime_min=1.3,lifetime_max=2.7,velocity=[0,1.2,0],velocity_jitter=[.12,.7,.12],spawn_jitter=[.55,.10,.55],start_size=.11,end_size=.02)
  .replace('start_color = [1, 1, 1, 1]','start_color = [1.0,0.40,0.09,1.0]').replace('end_color = [1, 1, 1, 0]','end_color = [0.9,0.16,0.02,0.0]')
  +emitter('LevelUp burst',(0,1.1,0),burst=50,rate=0.0,max_particles=60,lifetime_min=.5,lifetime_max=1.1,velocity=[0,1.2,0],velocity_jitter=[1.9,1.5,1.9],gravity_3d=[0,-3.2,0],spawn_jitter=[.12,.2,.12],start_size=.075,end_size=.02)
  .replace('start_color = [1, 1, 1, 1]','start_color = [1.0,0.52,0.16,1.0]').replace('end_color = [1, 1, 1, 0]','end_color = [0.95,0.22,0.03,0.0]')
  +lamp('LevelUp light',(0,1.5,0),[1.0,.68,.30],6.0,6.0))
 (base.ASSETS/'prefabs/LevelUp.prefab.toml').write_text(rise,encoding='utf-8')


def generate(assets=None):
 original=base.ASSETS
 try:
  base.ASSETS=Path(assets) if assets is not None else original
  for name,mesh in models().items():
   _tinted(mesh)
   if name in ('QuarryGhoul','SlateWight'):creature_rig.prefab(mesh,name)
   else:base.prefab(name,mesh)
  effects()
 finally:base.ASSETS=original


if __name__=='__main__':
 generate();print('Generated the gear tier creatures, stations and nodes.')
