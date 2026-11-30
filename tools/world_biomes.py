"""Offline climate guidance and authored Oathmere habitats; never a terrain generator."""
import math
import re

DEFAULT_CLIMATE=dict(latitude=48,baseElevation=350,moisture=.69,continentality=.35,
                     rainShadow=0,coast='inland',waterLevel=0)
# These local contrasts concern drainage, cultivation, wind and soil. They do
# not pretend that a few metres of quarry height create a new climatic zone.
HABITATS={
 'Rookwood':('sheltered_woodland','C',.04,.78,(.93,1.00,.88),'Sheltered woodland retains moisture above the fen.'),
 'Greywatch Reach':('exposed_pine_heath','A',-.025,.46,(.94,.96,.91),'Wind, thin soils and the old watch road expose the ridge.'),
 'Slate Hills':('exposed_pine_heath','B',-.035,.35,(1.02,.97,.88),'Quarry scree and wind expose mineral soil; this is not a desert.'),
 'Willowfen':('fen_woodland','C',.04,.83,(.88,.96,.86),'Low ground drains towards Fenwater; only low shores become wetland.'),
 'Willowmere':('cultivated_village','C',0,.48,(1.00,.98,.91),'Foot traffic and cultivation maintain an open temperate settlement.'),
 'Eastmere Quarry':('exposed_pine_heath','B',-.03,.38,(1.03,.98,.90),'Worked mineral ground and exposure reduce growth without changing latitude.'),
 'Briar Downs':('pasture_woodland','C',0,.74,(1.00,1.00,.89),'Managed pasture borders the woodland supplying the village.'),
 "Old King's Road":('exposed_pine_heath','A',-.015,.54,(.97,.98,.91),'The open trade road crosses an exposed grassy rise.'),
 'Blackmere':('fen_woodland','C',.05,.85,(.87,.95,.86),'Low reed beds and the ferry landing border Blackmere Pool.'),
}


def _finite(value,name):
 value=float(value)
 if not math.isfinite(value):raise ValueError(name+' must be finite')
 return value


def _clamp(value,low=0,high=1):return max(low,min(high,value))


def _smooth(value):
 value=_clamp(value);return value*value*(3-2*value)


def _wetland_id(latitude,temperature):
 if latitude>=58 or temperature<5:return 'polar_wetland'
 if latitude>=36 or temperature<17:return 'temperate_wetland'
 return 'subtropical_wetland' if latitude>=24 else 'tropical_wetland'


def _style(biome):
 if biome in ('ice_cap','tundra','polar_desert'):return 'none',0 if biome=='ice_cap' else .03 if biome=='polar_desert' else .12,(.98,1.00,1.04)
 if biome in ('desert','extreme_desert','cold_desert','steppe','tropical_scrub','subtropical_scrub'):
  return 'none',.05 if 'desert' in biome else .35,(1.08,.98,.82)
 if biome=='boreal_forest':return 'A',.58,(.89,.96,.92)
 return 'C',.74,(.96,1.00,.91)


def classify(latitude,elevation,moisture,continentality=.35,rain_shadow=0,coast='inland',wetland=False):
 """Approximate authoring bands, not forecasts; elevation is absolute metres.

 Moisture and continentality are authored 0..1 inputs. A rain-shadow value
 describes an actual upstream mountain barrier, not the height of a local hill.
 """
 latitude=abs(_clamp(_finite(latitude,'latitude'),-90,90))
 elevation=_clamp(_finite(elevation,'elevation'),-500,10000)
 moisture=_clamp(_finite(moisture,'moisture'))
 continentality=_clamp(_finite(continentality,'continentality'))
 rain_shadow=_clamp(_finite(rain_shadow,'rain shadow'))
 if coast not in ('west','east','inland'):raise ValueError('coast must be west, east or inland')
 coastal=.10 if coast=='west' and latitude>=40 else -.06 if coast=='west' and 18<=latitude<=35 else .05 if coast=='east' else 0
 moisture=_clamp(moisture+coastal-.18*continentality-.55*rain_shadow)
 temperature=_clamp(32-.45*latitude-.32*max(0,latitude-50)-.0065*elevation,-60,45)
 if latitude>=78 or temperature<=-15:biome='ice_cap'
 elif latitude>=65 and moisture<.14:biome='polar_desert'
 elif moisture<.16:biome='cold_desert' if temperature<17 else 'extreme_desert' if moisture<.06 else 'desert'
 elif latitude>=68 or temperature<=-5:biome='tundra'
 elif latitude>=58 or temperature<5:biome='boreal_forest' if moisture>=.28 else 'steppe'
 elif coast=='west' and 30<=latitude<=42 and moisture<.55:biome='mediterranean'
 elif latitude<24 and temperature>=18:
  biome='tropical_wet_forest' if moisture>=.73 else 'tropical_dry_forest' if moisture>=.48 else 'tropical_woodland' if moisture>=.30 else 'tropical_scrub'
 elif latitude<36 and temperature>=17:
  biome='subtropical_forest' if moisture>=.68 else 'subtropical_woodland' if moisture>=.42 else 'subtropical_scrub'
 else:biome='temperate_wet_forest' if moisture>=.80 else 'temperate_woodland' if moisture>=.43 else 'steppe'
 base=biome
 if wetland and biome!='ice_cap':biome=_wetland_id(latitude,temperature)
 tree,density,tint=_style(base)
 return dict(biomeId=biome,baseBiomeId=base,habitatId=biome,fantasyId=None,temperature=temperature,
             moisture=moisture,treeFamily=tree,terrainTint=list(tint),grassDensity=density)


def _slug(text):return re.sub('[^a-z0-9]+','_',text.lower()).strip('_')


def _climate(world):
 climate={**DEFAULT_CLIMATE,**{k:world[k] for k in ('latitude','baseElevation') if k in world},**world.get('biomeClimate',{})}
 for key in ('latitude','baseElevation','moisture','continentality','rainShadow','waterLevel'):climate[key]=_finite(climate[key],key)
 return climate


def compose(world):
 """Own only biomeClimate and oathmere:* biomeRegions. Preserve all game records."""
 climate=_climate(world)
 classify(climate['latitude'],climate['baseElevation'],climate['moisture'],climate['continentality'],climate['rainShadow'],climate['coast'])
 _finite(climate['waterLevel'],'water level')
 records=[]
 for region in world.get('regions',[]):
  habitat,tree,offset,density,tint,cause=HABITATS.get(region['name'],('woodland','C',0,.74,(.96,1,.91),'The regional climate supports local woodland.'))
  records.append(dict(id='oathmere:'+_slug(region['name']),name=region['name'],layer='habitat',
                      bounds=dict(region['bounds']),blendMetres=10,habitatId=habitat,treeFamily=tree,
                      moistureOffset=offset,grassDensity=density,terrainTint=list(tint),cause=cause))
 if not records:
  records.append(dict(id='oathmere:local_climate',name='Local climate',layer='habitat',bounds=dict(world['bounds']),
                      blendMetres=10,habitatId='woodland',treeFamily='C',moistureOffset=0,
                      grassDensity=.74,terrainTint=[.96,1,.91],cause='The shared regional climate.'))
 for water in world.get('water',[]):
  bounds={k:water[k]+(-8 if k.startswith('min') else 8) for k in ('minX','maxX','minZ','maxZ')}
  records.append(dict(id='oathmere:shore_'+str(water['id']),name=water.get('name','Water')+' riparian margin',
                      layer='hydrology',bounds=bounds,waterId=water['id'],shoreMetres=8,waterTableReach=1.5,blendMetres=2,
                      cause='Proximity to the existing water body and a reachable local water table.'))
 warden=world.get('warden',dict(x=31.5,z=-26.5));cx,cz=warden['x']-2.5,warden['z']-2.5
 records.extend((
  dict(id='oathmere:mirebound',name='The failed Warden clearing',layer='fantasy',fantasyId='mirebound',
       polygon=[[cx+8*math.cos(i*math.tau/8),cz+8*math.sin(i*math.tau/8)] for i in range(8)],
       blendMetres=3,terrainTint=[.88,.92,.84],grassDensity=.88,treeFamily='D',
       cause='The broken wards around the existing Mire Warden leave a subdued supernatural stain.'),
  dict(id='oathmere:warded_grove',name='Western ward shelter',layer='fantasy',fantasyId='warded_grove',
       bounds=dict(minX=12,maxX=20,minZ=-34,maxZ=-26),blendMetres=2,terrainTint=[.95,1.03,.95],grassDensity=1.04,
       cause='The surviving western ward stone shelters a small, visibly greener margin.'),
  dict(id='oathmere:oathscar',name='Greywatch memorial ground',layer='fantasy',fantasyId='oathscar',
       bounds=dict(minX=-24,maxX=-10,minZ=-100,maxZ=-87),blendMetres=3,terrainTint=[.91,.92,.94],grassDensity=.82,
       cause='The existing memorial and remembered oaths leave a cool, sparse mark in the grass.'),
 ))
 world['biomeClimate']=climate
 world['biomeRegions']=[r for r in world.get('biomeRegions',[]) if not r.get('id','').startswith('oathmere:')]+sorted(records,key=lambda r:r['id'])
 return world


def _segment_distance(x,z,a,b):
 ax,az=(_finite(v,'polygon coordinate') for v in a);bx,bz=(_finite(v,'polygon coordinate') for v in b)
 dx,dz=bx-ax,bz-az;length=dx*dx+dz*dz
 t=_clamp(((x-ax)*dx+(z-az)*dz)/length) if length else 0
 return math.hypot(x-ax-t*dx,z-az-t*dz)


def _signed_distance(region,x,z):
 if 'polygon' in region:
  polygon=region['polygon']
  if len(polygon)<3:raise ValueError('A biome polygon needs at least three vertices')
  inside=False
  for a,b in zip(polygon,polygon[1:]+polygon[:1]):
   if (a[1]>z)!=(b[1]>z) and x<(b[0]-a[0])*(z-a[1])/(b[1]-a[1])+a[0]:inside=not inside
  distance=min(_segment_distance(x,z,a,b) for a,b in zip(polygon,polygon[1:]+polygon[:1]))
  return distance if inside else -distance
 b=region['bounds'];x0,x1,z0,z1=(_finite(b[k],'region bound') for k in ('minX','maxX','minZ','maxZ'))
 if x0>=x1 or z0>=z1:raise ValueError('Biome bounds must have positive area')
 if x0<=x<=x1 and z0<=z<=z1:return min(x-x0,x1-x,z-z0,z1-z)
 return -math.hypot(max(x0-x,0,x-x1),max(z0-z,0,z-z1))


def sample(world,x,z,elevation):
 """Query metadata at caller-supplied rendered ground Y; never sample another height map."""
 x=_finite(x,'x');z=_finite(z,'z');elevation=_finite(elevation,'elevation')
 climate=_climate(world);regions=world.get('biomeRegions',[])
 weighted=[]
 for region in regions:
  if region.get('layer')!='habitat':continue
  blend=max(.001,_finite(region.get('blendMetres',10),'blend metres'))
  weight=_smooth(.5+_signed_distance(region,x,z)/(2*blend))
  if weight>0:weighted.append((region,weight))
 total=sum(w for _,w in weighted)
 weighted=sorted(((r,w/total) for r,w in weighted),key=lambda item:item[0]['id']) if total else []
 raw_moisture=climate['moisture']+sum(r.get('moistureOffset',0)*w for r,w in weighted)
 result=classify(climate['latitude'],climate['baseElevation']+elevation,raw_moisture,climate['continentality'],climate['rainShadow'],climate['coast'])
 result.update(latitude=climate['latitude'],elevation=climate['baseElevation']+elevation,
               regionWeights={r['id']:w for r,w in weighted} if weighted else {'climate':1})
 dominant=max(weighted,key=lambda item:(item[1],item[0]['id']))[0] if weighted else None
 if dominant:result['habitatId']=dominant['habitatId']
 tint=[sum(r['terrainTint'][i]*w for r,w in weighted) for i in range(3)] if weighted else result['terrainTint']
 density=sum(r['grassDensity']*w for r,w in weighted) if weighted else result['grassDensity']
 if result['treeFamily']=='none':density=min(density,result['grassDensity'])
 tree_weights={}
 for region,weight in weighted:
  tree=region['treeFamily'] if result['treeFamily']!='none' else 'none'
  if result['baseBiomeId']=='boreal_forest' and tree=='C':tree='A'
  tree_weights[tree]=tree_weights.get(tree,0)+weight
 if not tree_weights:tree_weights={result['treeFamily']:1}
 wet=0
 waters={w['id']:w for w in world.get('water',[]) if 'id' in w}
 for region in regions:
  if region.get('layer')!='hydrology' or region.get('waterId') not in waters:continue
  signed=_signed_distance(region,x,z)
  if signed<0 or result['baseBiomeId']=='ice_cap':continue
  water=waters[region['waterId']]
  distance=math.hypot(max(water['minX']-x,0,x-water['maxX']),max(water['minZ']-z,0,z-water['maxZ']))
  reach=max(.001,_finite(region['waterTableReach'],'water-table reach'))
  shoreline=max(.001,_finite(region['shoreMetres'],'shore metres'))
  level=_finite(water.get('waterLevel',climate['waterLevel']),'water level')
  boundary=_smooth(signed/max(.001,_finite(region.get('blendMetres',2),'blend metres')))
  wet=max(wet,boundary*(1-_smooth(distance/shoreline))*(1-_smooth(max(0,elevation-level)/reach)))
 result['climateMoisture']=result['moisture'];result['moisture']+=(1-result['moisture'])*wet*.65
 if wet>=.5 and result['baseBiomeId']!='ice_cap':
  result['biomeId']=_wetland_id(abs(climate['latitude']),result['temperature']);result['habitatId']='riparian_wetland'
 tint=[v+(target-v)*wet for v,target in zip(tint,(.84,.95,.86))];density+=(.90-density)*wet
 fantasy=[]
 for region in regions:
  if region.get('layer')!='fantasy':continue
  blend=max(.001,_finite(region.get('blendMetres',3),'blend metres'))
  weight=_smooth(_signed_distance(region,x,z)/blend)
  if weight>0:fantasy.append((region,weight))
 fw=0
 if fantasy:
  selected,fw=max(fantasy,key=lambda item:(item[1],item[0]['id']))
  result['fantasyId']=selected['fantasyId']
  tint=[v*(1+(factor-1)*fw) for v,factor in zip(tint,selected['terrainTint'])]
  density*=1+(selected['grassDensity']-1)*fw
  if selected.get('treeFamily')=='D' and result['treeFamily']!='none':
   tree_weights={k:v*(1-fw) for k,v in tree_weights.items()};tree_weights['D']=fw
 result.update(terrainTint=[_clamp(v,.5,1.25) for v in tint],grassDensity=_clamp(density),wetlandWeight=wet,
               fantasyWeight=fw,treeWeights=tree_weights,treeFamily=max(tree_weights,key=lambda k:(tree_weights[k],k)))
 return result
