"""Hand-authored shallow village shoulders around complete, level working pads.

These are landforms, not scattered displacement noise. Existing buildings, lanes,
bank willows and baked masonry retain their zero-height foundations; the empty
ground between them rises into readable grassy shoulders and lower cut lanes.
"""
import math

# Name, centre X/Z, elliptical radii X/Z, height in metres. Compact cubic falloffs
# meet the original flat-boundary edge with zero first and second derivative.
RISES=(
 ('Arrival pasture shoulder',-16,-23,15,12,1.15),
 ('Willow upland shoulder',-29,-17,10,15,.90),
 ('Quarry-side village rise',27,-10,11,16,1.30),
 ('Cottage garden rise',15,25,16,11,1.10),
 ('Western croft rise',-17,26,15,11,1.10),
)
# Share authored masonry placement with the mesh generator. Level foundations
# must not depend on whether an old generated scenery export happens to exist.
BOUNDARY_WALLS=((-8,-14,-3,-14),(3,-14,8,-14),(-8,-14,-8,-10),(8,-14,8,-10),
                (-7,18,-3,18),(-7,18,-7,23),(3,23,7,23),(-34,28,-29,28),(29,-31,34,-31))
QUARRY_BOULDERS=((21,20,1.2),(24,23,1.6),(29,23,1.3),(32,18,1.4),(32,13,1))
TRAIL_SIGNS=((3,-11,'Willowmere green lies north. The willow bank is west; the quarry and meadows are east.'),
             (14,6.8,'The northern spur leads to copper. The southern lane leads to the meadow.'),
             (-9,6.2,'Willow Mere. Keep to the bank walk; the old jetty is unsafe.'))
RIGID_FOUNDATIONS=(
 dict(minX=-4,maxX=-1,minZ=-1,maxZ=2),  # full well, posts and canopy
 dict(minX=2.3,maxX=6.6,minZ=-.75,maxZ=3),  # market, awning and containers
 dict(minX=27.95,maxX=35.05,minZ=-26.05,maxZ=-23.95),  # old Warden wall footing stays level
)


def _smooth(value):
 value=max(0,min(1,value));return value*value*(3-2*value)


def _rect_distance(x,z,box,pad=0):
 return math.hypot(max(box['minX']-pad-x,0,x-box['maxX']-pad),max(box['minZ']-pad-z,0,z-box['maxZ']-pad))


def _segment_distance(x,z,a,b):
 dx,dz=b[0]-a[0],b[1]-a[1];length=dx*dx+dz*dz
 t=max(0,min(1,((x-a[0])*dx+(z-a[1])*dz)/length)) if length else 0
 return math.hypot(x-a[0]-t*dx,z-a[1]-t*dz)


def height(x,z,world):
 """Additional authored height; never alter countryside heights or water planes."""
 if abs(x)>=40 or abs(z)>=40:return 0
 raw=sum(h*max(0,1-((x-cx)/rx)**2-((z-cz)/rz)**2)**3 for _,cx,cz,rx,rz,h in RISES)
 if raw==0:return 0
 distance=math.inf
 # A full building footprint plus a one-metre footing is level, not merely its
 # centre. The outward doorway approach stays on the same floor for three metres.
 for building in world.get('buildings',[]):
  if not (building['minX']<40 and building['maxX']>-40 and building['minZ']<40 and building['maxZ']>-40):continue
  distance=min(distance,_rect_distance(x,z,building,1))
  cx=(building['minX']+building['maxX'])/2;cz=(building['minZ']+building['maxZ'])/2
  dx,dz={'north':(0,1),'south':(0,-1),'east':(1,0),'west':(-1,0)}[building.get('facing','north')]
  half=(building['maxX']-building['minX'])/2 if dx else (building['maxZ']-building['minZ'])/2
  along=(x-cx)*dx+(z-cz)*dz;across=-(x-cx)*dz+(z-cz)*dx
  distance=min(distance,math.hypot(max(half-1-along,0,along-half-3.5),max(abs(across)-2,0)))
 for station in world.get('stations',[]):distance=min(distance,max(0,math.hypot(x-station['x'],z-station['z'])-3))
 # Keep complete old stone/earth lanes level. Broad aprons make these deliberate
 # shallow cut lanes, not trenches with steep seams at the painted road edge.
 for path in world.get('paths',[]):
  if 'points' in path:
   edge=min((_segment_distance(x,z,a,b) for a,b in zip(path['points'],path['points'][1:])),default=math.inf)-path['width']/2-.5
  else:edge=_rect_distance(x,z,path,.5)
  distance=min(distance,max(0,edge))
 # The existing inward pond bank, jetty, water plane and full willow roots are
 # authored around Y=0. Leave a real three-metre bank, then a smooth transition.
 for water in world.get('water',[]):distance=min(distance,_rect_distance(x,z,water,3))
 for resource in world.get('resources',[]):
  # Added village trees are placed only where the ground is already level; they must not regrade the old terrain.
  if resource.get('visual')=='village_oak' and not resource.get('villageTree'):distance=min(distance,max(0,math.hypot(x-resource['x'],z-resource['z'])-1.5))
 for rect in RIGID_FOUNDATIONS:distance=min(distance,_rect_distance(x,z,rect))
 for ax,az,bx,bz in BOUNDARY_WALLS:
  rect=dict(minX=min(ax,bx),maxX=max(ax,bx),minZ=min(az,bz),maxZ=max(az,bz))
  distance=min(distance,_rect_distance(x,z,rect,1.05))
 for cx,cz,scale in QUARRY_BOULDERS:distance=min(distance,max(0,math.hypot(x-cx,z-cz)-scale*.95-.55))
 for cx,cz,_ in TRAIL_SIGNS:distance=min(distance,max(0,math.hypot(x-cx,z-cz)-.85))
 return raw*_smooth(distance/5)


def ground_patch(target,patch,elevation):
 """Translate a complete authored decor group rigidly; preserve normals and UVs."""
 for material,vertices in patch.parts.items():
  target.parts.setdefault(material,[]).extend((v[0],v[1]+elevation,*v[2:]) for v in vertices)
