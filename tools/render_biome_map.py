"""Render the authored biome plan; this is a source-data map, not a game capture."""
import argparse
import hashlib
import json
from pathlib import Path
from PIL import Image,ImageDraw

if __package__:
 from .world_biomes import sample
 from .generate_art import triangulated_ground_height
else:
 from world_biomes import sample
 from generate_art import triangulated_ground_height

COLORS={'sheltered_woodland':(65,91,61),'cultivated_village':(127,117,79),
 'pasture_woodland':(106,121,72),'exposed_pine_heath':(103,105,85),
 'fen_woodland':(64,97,85),'riparian_wetland':(52,107,103)}
TREES={'A':(184,200,161),'B':(156,181,153),'C':(181,198,95),'D':(180,91,111)}


def render(world,output):
 if not world.get('biomeRegions'):raise ValueError('Generate canonical biome metadata before rendering its map')
 bounds=world['bounds'];size=720;inset=28;extent=size-inset*2
 image=Image.new('RGB',(size,920),(25,29,28));draw=ImageDraw.Draw(image)
 habitats={r['id']:r['habitatId'] for r in world['biomeRegions'] if r['layer']=='habitat'}
 def point(x,z):return (inset+(x-bounds['minX'])/(bounds['maxX']-bounds['minX'])*extent,
                        inset+(z-bounds['minZ'])/(bounds['maxZ']-bounds['minZ'])*extent)
 # Two-metre source samples; nearest fill is intentional for an authoring map.
 for x in range(int(bounds['minX']),int(bounds['maxX']),2):
  for z in range(int(bounds['minZ']),int(bounds['maxZ']),2):
   biome=sample(world,x+1,z+1,triangulated_ground_height(x+1,z+1,world))
   weights=biome['regionWeights']
   color=tuple(round(sum(COLORS.get(habitats.get(key,''),(80,103,72))[i]*weight for key,weight in weights.items())) for i in range(3))
   wet=biome['wetlandWeight'];color=tuple(round(c*(1-wet)+w*wet) for c,w in zip(color,COLORS['riparian_wetland']))
   if biome['fantasyId']=='mirebound':
    weight=biome['fantasyWeight']*.65;color=tuple(round(c*(1-weight)+v*weight) for c,v in zip(color,(105,60,83)))
   draw.rectangle((*point(x,z),*point(min(x+2,bounds['maxX']),min(z+2,bounds['maxZ']))),fill=color)
 for path in world['paths']:
  if 'points' in path:draw.line([point(*p) for p in path['points']],fill=(174,155,112),width=2)
  else:draw.rectangle((*point(path['minX'],path['minZ']),*point(path['maxX'],path['maxZ'])),fill=(174,155,112))
 for water in world['water']:
  draw.rectangle((*point(water['minX'],water['minZ']),*point(water['maxX'],water['maxZ'])),fill=(42,65,83),outline=(107,145,154))
 for building in world['buildings']:
  draw.rectangle((*point(building['minX'],building['minZ']),*point(building['maxX'],building['maxZ'])),fill=(188,157,119),outline=(51,44,39))
 for prop in world.get('dressing',[]):
  if prop['model'] not in ('tree_single_A','tree_single_B'):continue
  biome=sample(world,prop['x'],prop['z'],triangulated_ground_height(prop['x'],prop['z'],world))
  x,z=point(prop['x'],prop['z']);draw.ellipse((x-1.5,z-1.5,x+1.5,z+1.5),fill=TREES.get(biome['treeFamily'],(170,180,140)))
 for region in world['regions']:
  b=region['bounds'];x0,y0=point(b['minX'],b['minZ']);x1,y1=point(b['maxX'],b['maxZ'])
  draw.rectangle((x0,y0,x1,y1),outline=(39,47,39),width=1)
  draw.text((x0+5,y0+5),region['name'],fill=(238,232,211),stroke_width=1,stroke_fill=(25,29,28))
 draw.text((28,742),'OATHMERE / Authored biome plan',fill=(233,218,182),font_size=22)
 climate=world['biomeClimate']
 draw.text((28,774),f"{climate['latitude']:g} degrees latitude | base elevation {climate['baseElevation']:g} m",fill=(192,198,186),font_size=15)
 for index,(name,color) in enumerate(COLORS.items()):
  x=28+(index%2)*345;y=806+(index//2)*24
  draw.rectangle((x,y,x+13,y+13),fill=color);draw.text((x+20,y),name.replace('_',' '),fill=(210,213,199),font_size=14)
 draw.text((28,889),'Dots: existing cuttable trees. Purple: failed Warden wards. Source data, not gameplay.',fill=(165,174,165),font_size=12)
 output=Path(output);output.parent.mkdir(parents=True,exist_ok=True);image.save(output)


if __name__=='__main__':
 parser=argparse.ArgumentParser(description=__doc__)
 parser.add_argument('--world',type=Path,default=Path(__file__).resolve().parents[1]/'game/assets/world/world.json')
 parser.add_argument('--output',type=Path,required=True)
 args=parser.parse_args();raw=args.world.read_bytes();render(json.loads(raw),args.output)
 print(json.dumps(dict(output=str(args.output),worldSha256=hashlib.sha256(raw).hexdigest(),notGameplay=True)))
