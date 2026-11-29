"""Fixed countryside composition; coordinates are authored, never scattered."""
import math


def compose(world):
 routes=[
  ('Greywatch pilgrim road',3,[(0,-24),(-2,-44),(-7,-58),(-12,-72),(-16,-88),(-6,-99),(8,-102)]),
  ('King road',3,[(0,24),(1,41),(7,55),(19,64),(30,76),(34,91),(31,106)]),
  ('Fen causeway',3,[(-27,8),(-42,8),(-61,-5),(-70,-14),(-85,-17),(-101,-15)]),
  ('Rookwood trail',2.8,[(-101,-15),(-105,-30),(-106,-47),(-102,-60),(-94,-68),(-79,-69),(-68,-65)]),
  ('Quarry cart road',3.5,[(19,-3.5),(29,-2),(43,1),(61,-2),(77,-5),(93,-2),(104,7)]),
  ('Slate winding ascent',3,[(93,-2),(102,-16),(105,-33),(102,-49),(91,-59),(76,-62),(65,-70),(65,-84),(72,-92),(85,-92)]),
  ('Briar drovers lane',3,[(1,41),(-10,48),(-28,52),(-48,51),(-64,57),(-73,69),(-74,87),(-82,100),(-94,102)]),
  ('Blackmere shore track',2.8,[(7,55),(27,54),(45,50),(63,54),(82,54),(98,61),(103,75),(101,91),(96,101)])]
 world['paths']=[p for p in world['paths'] if not p['name'].startswith('Countryside ')]
 for name,width,points in routes:
  world['paths'].append(dict(name='Countryside '+name,surface='earth',width=width,points=[list(p) for p in points]))
 world['groundCover']=[dict(name=n,x=x,z=z,radius=r,strength=s) for n,x,z,r,s in [
  ('Rookwood working clearing',-99,-62,15,.62),('Copper Scar scree',78,-74,24,.86),
  ('Eastmere quarry apron',87,7,22,.82),('Greywatch worn ground',-2,-89,15,.62),
  ('Briar charcoal clearing',-66,83,15,.57),('Blackmere landing',98,96,12,.65)]]
 # Crescents frame a clearing and leave a broad, readable walking aisle.
 groves=[(-113,-60),(-113,-68),(-108,-73),(-100,-73),(-93,-60),(-93,-54),(-101,-52),
         (-78,-103),(-85,-105),(-94,-104),(-100,-97),(-106,-94),
         (-78,68),(-84,65),(-90,64),(-96,66),(-102,71),(-63,90),(-57,85),(-59,76),
         (50,66),(56,70),(63,73),(68,69),(68,61),(110,92),(111,100),(108,109),(97,112),
         (-49,-79),(-50,-87),(-45,-101),(28,-98),(32,-106),(40,-106),
         (103,-103),(110,-97),(113,-88),(111,-59),(108,-51)]
 for i,(x,z) in enumerate(groves):
  world['dressing'].append(dict(id=8300+i,name='Old woodland oak',model='tree_single_A' if i%2 else 'tree_single_B',x=x,z=z,scale=4.6+(i%4)*.12,yaw=(i*71)%360,radius=.55,kind='tree',vignette=True))
 scenes=[
  ('Rookwood timber','resource_lumber',-99,-57,2.3,8,'Stacked timber waits for the cart back to Willowmere.'),
  ('Logger barrel','barrel',-97,-57,3.5,0,'A weathered water barrel beside the logging clearing.'),
  ('Logger cart','wheelbarrow',-96,-62,3.1,-18,'A timber cart rests beside the open trail.'),
  ('Logger stump','tree_single_A_cut',-102,-57,1.8,13,'An old cut stump marks the edge of the working clearing.'),
  ('Logger supplies','sack',-98,-58.5,4.0,37,'Work supplies wrapped against the wet woodland air.'),
  ('Copper Scar shoring','resource_lumber',71,-74,2.3,72,'Timber props for the exposed copper cutting.'),
  ('Miner cart','wheelbarrow',78,-69,3.1,28,'An ore cart stands on the clear quarry apron.'),
  ('Miner supplies','sack',80,-68,4.5,-12,'Miner supplies beside the copper outcrops.'),
  ('Quarry water barrel','barrel',69,-76,3.7,0,'A water barrel for the quarry workers.'),
  ('Eastmere shoring','resource_lumber',89,15,2.7,65,'Cut timber shores up the quarry worksite.'),
  ('Eastmere cart','wheelbarrow',89,12,3.2,12,'A heavy cart waits to take copper to the village forge.'),
  ('Eastmere sacks','sack',91,14,5,20,'Coarse sacks hold the quarry workers supplies.'),
  ('Eastmere water barrel','barrel',90,17,3.6,0,'A weathered barrel above the quarry road.'),
  ('Greywatch offering','sack',-3,-91,3.5,15,'A traveller has left a small offering below the worn stones.'),
  ('Briar cut timber','resource_lumber',-66,81,2.5,-15,'Cut oak rests in the shelter of the downs.'),
  ('Briar stump','tree_single_A_cut',-64,83,1.8,12,'A dark stump at the edge of the clearing.'),
  ('Briar supplies','sack',-66,85,4,20,'A bundle left by the woodland workers.'),
  ('Blackmere barrel','barrel',97,96,3.5,0,'A landing barrel stained by years of mere water.'),
  ('Blackmere timber','resource_lumber',94,97,2.2,30,'Old jetty timbers lie above the dark bank.'),
  ('Blackmere supplies','sack',96,98,4.5,13,'A tarred bundle above the reed beds.')]
 for i,(name,model,x,z,scale,yaw,description) in enumerate(scenes):
  radius={'resource_lumber':.38,'barrel':.145,'wheelbarrow':.27,'sack':.095,'tree_single_A_cut':.12}[model]*scale
  world['dressing'].append(dict(id=8400+i,name=name,model=model,x=x,z=z,scale=scale,yaw=yaw,radius=radius,kind='prop',description=description,vignette=True))
 return world


def atlas_paths(world,output,size=2048):
 """A single clipped map image mirrors the exact ground route segments."""
 from PIL import Image,ImageDraw
 image=Image.new('RGBA',(size,size));draw=ImageDraw.Draw(image);b=world['bounds']
 sx=size/(b['maxX']-b['minX']);sz=size/(b['maxZ']-b['minZ'])
 def point(x,z):return ((x-b['minX'])*sx,(b['maxZ']-z)*sz)
 for route in world['paths']:
  color=(112,97,66,255)
  if 'points' in route:
   points=[point(*p) for p in route['points']];width=route['width']*min(sx,sz);r=width/2
   draw.line(points,fill=color,width=max(1,round(width)),joint='curve')
   for x,y in points:draw.ellipse((x-r,y-r,x+r,y+r),fill=color)
  else:
   x0,y0=point(route['minX'],route['maxZ']);x1,y1=point(route['maxX'],route['minZ'])
   draw.rectangle((x0,y0,x1,y1),fill=color)
 output.parent.mkdir(parents=True,exist_ok=True)
 image.save(output,optimize=True)
