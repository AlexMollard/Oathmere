"""Items, recipes, skills, enemies and gathering nodes: the whole progression as data.

`compose` runs first in world generation so every later placement step sees the new
stations, ore and fish; `grade` runs last and sorts the finished trees into tiers.
The server reads all of it from world.json, so adding a tier means adding rows here.
"""
MAX_LEVEL=50
FIRST_ENEMY=203
FIRST_NODE=24          # resources 1-23 are the original willows and copper outcrops
HEARTH,TANNERY=605,606
HANDS=0
STATION_SCENERY=7020

ICON='project://assets/ui/items/'
OLD_ICONS=dict(log='willow_logs',ore='copper_ore',coin='coins')


def item(id,name,description,value,weight=.5,**extra):
 slot=extra.pop('slot','');damage=extra.pop('damage',0);tool=extra.pop('tool','');stackable=extra.pop('stackable',False)
 return dict(id=id,name=name,description=description,icon=ICON+OLD_ICONS.get(id,id)+'.png',stackable=stackable,
  equipmentSlot=slot,attackDamage=damage,tool=tool,value=value,weight=weight,**extra)


def items():
 out=[
  item('log','Logs','Soft green timber for fuel, repairs and village craftwork.',2,1.5),
  item('ore','Copper ore','Green-stained rock with a seam of copper through it. Smelt it at a furnace.',3,2.0),
  item('coin','Coins','Bronze trade coins used throughout the settlements of Oathmere.',1,0.0,stackable=True),
  item('bronze_axe','Worn axe','A notched old axe. It fells softwood, and it will do in a fight.',10,1.0,slot='weapon',damage=4,tool='axe',tier=0),
  item('bronze_pickaxe','Worn pickaxe','A blunt old pick. Good enough for copper.',12,1.2,slot='weapon',damage=3,tool='pickaxe',tier=0),
  item('bronze_sword','Worn sword','A chipped blade that has outlived its last owner.',15,1.3,slot='weapon',damage=6,tier=0),
  item('reed_rod','Reed rod','A cut reed, a twist of line and a bone hook.',4,.4,slot='weapon',damage=1,tool='rod',tier=0,attackStyle='sword'),
  item('bread','Fresh bread','A crusty loaf from the Copper Kettle. Eat to restore 25 health.',2,heal=25),
  item('tempered_sword','Tempered sword','Copper folded and quenched until it holds a keener edge.',40,1.4,slot='weapon',damage=14,requiredCombatLevel=2,tier=1),
  item('warden_blade','Warden blade','A blade forged to keep the mire at bay. The runes still answer.',100,1.6,slot='weapon',damage=18,requiredCombatLevel=5,tier=1),
  item('rat_hide','Bog rat hide','A coarse, greasy pelt. Cure it at the tanning racks.',2,.6),
  item('hound_hide','Cave hound hide','Thick grey hide, scarred by its own pack.',6,.9),
  item('leather','Cured leather','Supple dark leather, ready to cut and stitch.',5,.4),
  item('hound_leather','Hound leather','Heavy grey leather that turns a poor blade.',12,.6),
  item('boar_hide','Blight boar hide','Bristled hide thick with old scars and older rot.',12,1.4),
  item('boar_leather','Boar leather','Dark, stiff leather that takes a blow without tearing.',24,.8),
  item('ghoul_tooth','Ghoul tooth','A long yellow tooth. It has been chewing stone.',5,.1),
  item('wight_bone','Wight knuckle','A finger joint, blackened and still faintly cold.',12,.1),
  item('iron_ore','Iron ore','Rust-red rock, far heavier than it looks.',8,2.4),
  item('oak_log','Oak logs','Dense old timber. It burns slow and hot enough for iron.',6,2.0),
  item('coal','Coal','Black rock from under the Slate Hills. It burns hot enough to turn iron into steel.',10,1.2),
  item('elm_log','Elm logs','Heavy, cross-grained timber that will not split under a hammer.',12,2.2),
  item('raw_minnow','Raw minnow','Small, silver and cold. Cook it at a hearth.',1,.2),
  item('minnow','Cooked minnow','Crisp skin, a few bones. Eat to restore 20 health.',3,.2,heal=20),
  item('raw_perch','Raw perch','A barred green fish from the deeper water.',4,.5),
  item('perch','Cooked perch','Firm white flesh. Eat to restore 40 health.',9,.4,heal=40),
  item('fish_stew','Fen stew','Perch and minnow boiled down until the bones give. Eat to restore 50 health.',14,.7,heal=50),
  item('raw_pike','Raw pike','Long, cold and all teeth. It was watching the bank.',10,.9),
  item('pike','Cooked pike','Dense white meat, picked clean of needles. Eat to restore 60 health.',18,.7,heal=60),
  item('raw_boar','Raw boar','Dark meat from the clean side of the animal.',9,1.0),
  item('roast_boar','Roast boar','Charred outside, safe inside. Eat to restore 65 health.',17,.8,heal=65),
  item('pike_pie','Pike pie','Pike under a heavy crust. Eat to restore 80 health.',28,.9,heal=80),
  item('bound_rod','Bound rod','Oak wrapped in leather, with gut line. It holds a fish that fights.',14,.6,slot='weapon',damage=1,tool='rod',tier=1,attackStyle='sword'),
  item('elm_rod','Elm rod','A long, whippy rod with an iron hook. Nothing in the pools can snap it.',40,.7,slot='weapon',damage=1,tool='rod',tier=2,attackStyle='sword'),
  item('knife','Knife','A short whittling blade. Use it on logs.',3,.3,tool='knife'),
  item('needle','Needle and thread','Bone needle, waxed thread. Use it on cured leather.',2,.1,tool='needle'),
  item('tinderbox','Tinderbox','Flint, steel and dry moss. Use it on logs.',3,.3,tool='tinderbox'),
  item('arrow_shaft','Arrow shafts','Straight, light and pointless.',1,.02,stackable=True),
  *[item(metal+'_arrowhead',name+' arrowheads','Small, barbed and filed sharp. They want shafts.',value,.02,stackable=True)
   for metal,name,value in (('copper','Copper',1),('iron','Iron',2),('steel','Steel',4))],
  *[item(metal+'_arrow',name+' arrows',text,value,.04,stackable=True,damage=damage,ammo=True,tier=tier)
   for metal,name,tier,value,damage,text in (('copper','Copper',1,2,4,'They fly true for thirty paces.'),('iron','Iron',2,4,8,'Heavy enough to go through hide.'),('steel','Steel',3,8,13,'They go in quietly and do not come out.'))],
  *[item(wood+'_bow',name+' bow',text,value,1.1,slot='weapon',damage=damage,tier=tier,attackStyle='bow',attackTicks=40,**(dict(requiredCombatLevel=level) if level else {}))
   for wood,name,tier,level,value,damage,text in (('softwood','Softwood',1,0,12,8,'Green timber and a leather string. It draws copper arrows.'),('oak','Oak',2,10,34,19,'A stiff pull. It draws up to iron arrows.'),('elm','Elm',3,20,76,29,'Tall as its owner. It draws up to steel arrows.'))],
 ]
 # Three weapon families trade reach of swing for weight of blow; damage per second stays level.
 for metal,name,tier,level,value,sword,mace,dagger,shield,(helm,body,legs,gauntlets,boots) in (
  ('copper','Copper',1,0,6,10,14,7,6,(4,8,6,3,3)),
  ('iron','Iron',2,10,18,22,30,15,8,(6,11,8,4,4)),
  ('steel','Steel',3,20,40,34,46,23,10,(8,14,10,5,5))):
  need=dict(requiredCombatLevel=level) if level else {}
  gear=dict(tier=tier,**need)
  wear=dict(copper='Dull green in the seams.',iron='Black from the forge, brown at the rivets.',steel='Blued by the quench, bright along every edge.')[metal]
  out+=[
   item(metal+'_bar',name+' bar','A bar of '+metal+', still rough from the mould. Forge it at an anvil.',value,.5),
   item(metal+'_sword',name+' sword','A plain, balanced '+metal+' blade.' if metal!='copper' else 'A plain, balanced copper blade. Equip one before facing the Mire Warden.',value*4,1.4,slot='weapon',damage=sword,**gear),
   item(metal+'_mace',name+' mace','Slow to swing, and hard to stay standing under.',value*4,2.6,slot='weapon',damage=mace,attackTicks=44,attackStyle='axe',**gear),
   item(metal+'_dagger',name+' dagger','Short, light and quick. It strikes before most things can turn.',value*3,.6,slot='weapon',damage=dagger,attackTicks=22,attackStyle='sword',**gear),
   # Tools carry no combat requirement: a miner may hold a better pick than they can fight with.
   item(metal+'_axe',name+' axe','Bites deeper than '+dict(copper='the worn axe you started with.',iron='copper, and keeps its edge in oak.',steel='iron, and does not stop for a knot.')[metal],value*3,1.3,slot='weapon',damage=round(sword*.6),tool='axe',tier=tier),
   item(metal+'_pickaxe',name+' pickaxe','A true point on a long haft. '+dict(copper='Strong enough to break iron ore.',iron='Strong enough to cut coal.',steel='Coal comes away in slabs.')[metal],value*3,1.5,slot='weapon',damage=round(sword*.5),tool='pickaxe',tier=tier),
   item(metal+'_shield',name+' shield','Boards of '+dict(copper='pine',iron='oak',steel='elm')[metal]+' rimmed with '+metal+'.',value*4,3.0,slot='offhand',block=shield,**gear),
   item(metal+'_helm',name+' helm','A closed '+metal+' helm with a narrow slit. '+wear,value*3,1.8,slot='head',block=helm,**gear),
   item(metal+'_body',name+' cuirass','Hammered '+metal+' plates over a padded coat. '+wear,value*6,5.0,slot='body',block=body,**gear),
   item(metal+'_legs',name+' tassets','Lapped '+metal+' plates that hang to the knee. '+wear,value*5,3.2,slot='legs',block=legs,**gear),
   item(metal+'_gauntlets',name+' gauntlets','Articulated '+metal+' over leather. '+wear,value*2,1.0,slot='hands',block=gauntlets,**gear),
   item(metal+'_boots',name+' sabatons','Heavy boots shod in '+metal+'. '+wear,value*2,1.6,slot='feet',block=boots,**gear)]
 for prefix,name,tier,level,value,blocks,damages,wear in (
  ('ranger','Ranger',1,0,6,(3,5,4,2,2),(0,1,0,1,0),'Weathered leather, soft enough to move quietly in.'),
  ('hound','Houndhide',2,10,16,(4,8,6,3,3),(1,2,0,1,0),'Grey hide worn fur-side out. It smells of the caves.'),
  ('boar','Boarhide',3,20,36,(6,10,8,4,4),(1,3,1,1,1),'Dark bristled hide, boiled hard and laced close.')):
  need=dict(requiredCombatLevel=level) if level else {}
  for piece,label,slot,block,damage,price in zip(('hood','body','legs','gloves','boots'),('hood','coat','leggings','gloves','boots'),
   ('head','body','legs','hands','feet'),blocks,damages,(1.3,2.3,1.7,1,1)):
   out.append(item(prefix+'_'+piece,name+' '+label,wear,round(value*price),1.0 if piece!='body' else 2.0,slot=slot,damage=damage,block=block,tier=tier,**need))
 out+=[item('copper_charm','Copper ward','A stamped copper disc on a leather cord. Villagers wear them against the mire.',16,.1,slot='trinket',block=2,damage=1,tier=1),
  item('iron_charm','Ghoul-tooth ward','Three teeth bound in iron wire. The dead seem slower to reach for you.',45,.2,slot='trinket',block=3,damage=2,requiredCombatLevel=10,tier=2),
  item('steel_charm','Grave ward','Wight knuckles set in a steel ring. They click when something is near.',100,.2,slot='trinket',block=3,damage=3,requiredCombatLevel=20,tier=3)]
 return out


def recipes():
 out=[]
 # Target HANDS is done anywhere from the bag, with a carried tool that is not used up.
 def add(id,name,target,skill,level,inputs,xp,seconds=2,count=1,output=None,default=False,stage=0,tool=None,fire=0):
  out.append(dict(id=id,command='interact' if default else 'work',target=target,name=name,requiredSkill=skill,requiredLevel=level,
   requiredAdventureStage=stage,inputs=inputs,xp=xp,seconds=seconds,**(dict(tool=tool) if tool else {}),
   **(dict(fireSeconds=fire) if fire else dict(output=dict(item=output or id,count=count)))))
 smith,cook,leather,fletch='smithing','cooking','leatherworking','fletching'
 add('copper_bar','Smelt copper bar',601,smith,1,dict(ore=2,log=1),20,default=True)
 add('copper_sword','Forge copper sword',602,smith,1,dict(copper_bar=2),30,default=True)
 add('tempered_sword','Forge tempered sword',602,smith,2,dict(copper_bar=2,coin=5),45)
 add('warden_blade','Forge warden blade',602,smith,5,dict(copper_bar=3,coin=20),75)
 add('artisan_contract','Fulfil artisan order',604,smith,3,dict(copper_bar=2,log=2),80,seconds=1,count=20,output='coin',stage=4)
 add('iron_bar','Smelt iron bar',601,smith,10,dict(iron_ore=2,oak_log=1),40)
 add('steel_bar','Smelt steel bar',601,smith,20,dict(iron_ore=2,coal=2),65)
 for metal,wood,hide,xp,levels in (('copper','log','leather',15,(1,1,2,2,3,3,4,5,6,7,8)),('iron','oak_log','hound_leather',30,(10,10,11,11,12,13,14,15,16,17,18)),('steel','elm_log','boar_leather',50,(20,20,21,21,22,23,24,25,26,27,28))):
  bar=metal+'_bar'
  forge=[('dagger','dagger',{bar:1}),('sword','sword',{bar:2}),('axe','axe',{bar:1,wood:1}),('pickaxe','pickaxe',{bar:2,wood:1}),('mace','mace',{bar:2,wood:1}),
   ('gauntlets','gauntlets',{bar:1}),('boots','sabatons',{bar:2}),('shield','shield',{bar:2,wood:2}),('helm','helm',{bar:2}),('legs','tassets',{bar:3}),('body','cuirass',{bar:4})]
  for (suffix,label,inputs),level in zip(forge,levels):
   if metal+'_'+suffix=='copper_sword':continue
   add(metal+'_'+suffix,'Forge '+metal+' '+label,602,smith,level,inputs,xp*(inputs[bar]+(1 if len(inputs)>1 else 0)))
 add('copper_charm','Stamp copper ward',602,smith,4,dict(copper_bar=1,leather=1),30)
 add('iron_charm','Bind ghoul-tooth ward',602,smith,14,dict(iron_bar=1,ghoul_tooth=3),75)
 add('steel_charm','Set grave ward',602,smith,24,dict(steel_bar=1,wight_bone=3),130)
 add('minnow','Cook minnow',HEARTH,cook,1,dict(raw_minnow=1),12,seconds=1,default=True)
 add('perch','Cook perch',HEARTH,cook,10,dict(raw_perch=1),18,seconds=1)
 add('fish_stew','Boil fen stew',HEARTH,cook,15,dict(raw_perch=1,raw_minnow=2),30)
 add('pike','Cook pike',HEARTH,cook,20,dict(raw_pike=1),26,seconds=1)
 add('roast_boar','Roast boar',HEARTH,cook,22,dict(raw_boar=1),28,seconds=1)
 add('pike_pie','Bake pike pie',HEARTH,cook,25,dict(raw_pike=1,bread=1),40)
 add('leather','Cure bog rat hide',TANNERY,leather,1,dict(rat_hide=1),12,default=True)
 add('hound_leather','Cure cave hound hide',TANNERY,leather,10,dict(hound_hide=1),20)
 add('boar_leather','Cure blight boar hide',TANNERY,leather,20,dict(boar_hide=1),30)
 add('arrow_shaft','Whittle arrow shafts',HANDS,fletch,1,dict(log=1),8,count=15,tool='knife')
 add('oak_shafts','Whittle oak shafts',HANDS,fletch,8,dict(oak_log=1),14,count=25,output='arrow_shaft',tool='knife')
 add('elm_shafts','Whittle elm shafts',HANDS,fletch,18,dict(elm_log=1),22,count=40,output='arrow_shaft',tool='knife')
 for metal,level,xp in (('copper',2,15),('iron',12,30),('steel',22,50)):
  add(metal+'_arrowhead','Forge '+metal+' arrowheads',602,smith,level,{metal+'_bar':1},xp,count=15)
  add(metal+'_arrow','Fletch '+metal+' arrows',HANDS,fletch,level,{'arrow_shaft':15,metal+'_arrowhead':15},xp,count=15,tool='knife')
 for wood,log,hide,level,xp in (('softwood','log','leather',4,35),('oak','oak_log','hound_leather',10,70),('elm','elm_log','boar_leather',20,130)):
  add(wood+'_bow','Carve '+('a ' if wood=='softwood' else 'an ')+wood+' bow',HANDS,fletch,level,{log:2,hide:1},xp,seconds=3,tool='knife')
 add('bound_rod','Bind an oak rod',HANDS,fletch,12,dict(oak_log=1,leather=2),40,tool='knife')
 add('elm_rod','Bind an elm rod',HANDS,fletch,21,dict(elm_log=1,hound_leather=2),90,tool='knife')
 for id,log,level,xp,burn in (('light_softwood','log',1,15,60),('light_oak','oak_log',10,24,90),('light_elm','elm_log',20,36,120)):
  add(id,'Light a fire',HANDS,'firemaking',level,{log:1},xp,tool='tinderbox',fire=burn)
 for prefix,name,material,xp,first in (('ranger','ranger','leather',15,1),('hound','houndhide','hound_leather',28,10),('boar','boarhide','boar_leather',45,20)):
  for offset,(piece,label,count) in zip((0,1,2,4,6),(('gloves','gloves',1),('boots','boots',1),('hood','hood',2),('legs','leggings',3),('body','coat',4))):
   add(prefix+'_'+piece,'Stitch '+name+' '+label,HANDS,leather,first+offset,{material:count},xp*count,tool='needle')
 return out


GATHERING=[dict(kind='tree',tier=1,item='log',level=1,toolTier=0,xp=10,ticks=50),dict(kind='tree',tier=2,item='oak_log',level=10,toolTier=1,xp=14,ticks=70),dict(kind='tree',tier=3,item='elm_log',level=20,toolTier=2,xp=18,ticks=90),
 dict(kind='ore',tier=1,item='ore',level=1,toolTier=0,xp=10,ticks=50),dict(kind='ore',tier=2,item='iron_ore',level=10,toolTier=1,xp=14,ticks=70),dict(kind='ore',tier=3,item='coal',level=20,toolTier=2,xp=18,ticks=90),
 dict(kind='fish',tier=1,item='raw_minnow',level=1,toolTier=0,xp=10,ticks=50),dict(kind='fish',tier=2,item='raw_perch',level=10,toolTier=0,xp=14,ticks=70),dict(kind='fish',tier=3,item='raw_pike',level=20,toolTier=1,xp=18,ticks=90)]


def progression():
 names={i['id']:i['name'] for i in items()}
 def crafted(id):
  out=[]
  for r in recipes():
   if r['requiredSkill']!=id:continue
   needs=', '.join(f'{n} {names[i].lower()}' for i,n in r['inputs'].items());made=r.get('output')
   if 'fireSeconds' in r:label,item,detail='Burn '+names[[*r['inputs']][0]].lower(),[*r['inputs']][0],f'A cooking fire for {r["fireSeconds"]} seconds'
   elif r['id']=='artisan_contract':label,item,detail='Artisan orders','coin',needs+' for 20 coins'
   else:label,item,detail=names[made['item']]+(f' x{made["count"]}' if made['count']>1 else ''),made['item'],needs
   out.append((r['requiredLevel'],label,item,detail))
  return out
 def skill(id,name,perk,*unlocks):
  return dict(id=id,name=name,perk=perk,unlocks=[dict(level=l,label=t,item=i,detail=d) for l,t,i,d in sorted([*unlocks,*crafted(id)],key=lambda u:u[0])])
 return dict(maxLevel=MAX_LEVEL,xpThresholds=[25*(l-1)*l for l in range(1,MAX_LEVEL+1)],combatBonusEveryLevels=2,skills=[
  skill('woodcutting','Woodcutting','You chop 2% faster',(1,'Softwood','log','Any axe'),(10,'Oak','oak_log','Copper axe or better'),(20,'Elm','elm_log','Iron axe or better')),
  skill('mining','Mining','You mine 2% faster',(1,'Copper ore','ore','Any pickaxe'),(10,'Iron ore','iron_ore','Copper pickaxe or better'),(20,'Coal','coal','Iron pickaxe or better')),
  skill('fishing','Fishing','You fish 2% faster',(1,'Minnow','raw_minnow','Willow Mere, any rod'),(10,'Perch','raw_perch','Fenwater, any rod'),(20,'Pike','raw_pike','Rook Pool, bound rod or better')),
  skill('cooking','Cooking',''),skill('smithing','Smithing',''),skill('leatherworking','Leatherworking',''),
  skill('fletching','Fletching',''),skill('firemaking','Firemaking','Your fires burn 2% longer'),
  skill('combat','Combat','Every second level adds 1 damage',
   (1,'Copper weapons','copper_sword','Swords, maces and daggers'),(1,'Copper armour','copper_body','Heavy, turns blades'),(1,'Ranger leathers','ranger_body','Light, lets you strike harder'),(1,'Softwood bow','softwood_bow','Draws copper arrows'),
   (2,'Tempered sword','tempered_sword','A keener edge'),(5,'Warden blade','warden_blade','The runes still answer'),
   (10,'Iron weapons','iron_sword','Swords, maces and daggers'),(10,'Iron armour','iron_body','Heavy, turns blades'),(10,'Houndhide leathers','hound_body','Light, lets you strike harder'),(10,'Oak bow','oak_bow','Draws up to iron arrows'),(10,'Ghoul-tooth ward','iron_charm','Worn as a trinket'),
   (20,'Steel weapons','steel_sword','Swords, maces and daggers'),(20,'Steel armour','steel_body','Heavy, turns blades'),(20,'Boarhide leathers','boar_body','Light, lets you strike harder'),(20,'Elm bow','elm_bow','Draws up to steel arrows'),(20,'Grave ward','steel_charm','Worn as a trinket'))])


PREFABS=dict(slime='MeadowSlime',rat='BogRat',ghoul='QuarryGhoul',hound='CaveHound',boar='BlightBoar',wight='SlateWight')


def enemy(id,name,kind,x,z,hp,damage,windup,attack,coins,xp,respawn,**drops):
 return dict(id=id,name=name,kind=kind,prefab=PREFABS[kind],x=x,z=z,hp=hp,damage=damage,windupTicks=windup,attackTicks=attack,coins=coins,xp=xp,respawnSeconds=respawn,
  drops=[dict(item=i,count=c,percent=p) for i,(c,p) in drops.items()])


def enemies():
 rows=[]
 def place(points,*stats,**drops):
  for x,z in points:rows.append(enemy(FIRST_ENEMY+len(rows),stats[0],stats[1],x,z,*stats[2:],**drops))
 place([(24.5,-12),(24,-21)],'Mire slime','slime',30,8,6,20,2,30,15)
 place([(-20,-18),(-25.5,-17.5),(-16,-20),(-23.5,-22.5)],'Bog rat','rat',24,6,7,24,1,24,12,rat_hide=(1,100))
 place([(95,-12),(98.5,-16.5),(91.5,-16.5)],'Quarry ghoul','ghoul',70,16,12,40,6,80,20,ghoul_tooth=(1,60),iron_ore=(1,35))
 place([(66,-10),(61,-14),(70.5,-15)],'Cave hound','hound',55,9,7,24,3,60,18,hound_hide=(1,100))
 place([(-68,-90),(-72.5,-86),(-62.5,-87.5),(-73.5,-92.5),(-68.5,-80)],'Blight boar','boar',105,19,10,32,5,105,20,boar_hide=(1,100),raw_boar=(1,60))
 place([(84,-98),(78,-98),(84,-104),(90,-98)],'Slate wight','wight',140,26,12,36,10,140,25,wight_bone=(1,55),coal=(1,40))
 return rows


COPPER=((25.5,9),(26.5,24.5),(28.5,9),(21.5,24.5))
IRON=((87,14),(91,13),(84.5,10.5),(91.5,17),(81.5,12.5),(89.5,20))
MINNOW=((-19,11),(-24,16),(-14,20.5))
PERCH=((-81,1),(-95,5),(-86,-5))
# Tier three nodes come after every earlier id, so older saves can gain them.
COAL=((94,-88),(90.5,-85),(92,-91.5),(96,-91.5),(86.5,-87),(100,-90.5))
PIKE=((-85,-81),(-91,-85),(-95,-78))
BRIAR_PERCH=((-81,80),(-90,73),(-95,82))


# Cleared for the copper seams above; the server lets saves that remember it load.
RETIRED=[16912]

def compose(world):
 world['retiredResources']=RETIRED
 world['items']=items();world['recipes']=recipes();world['progression']=progression();world['gathering']=GATHERING;world['enemies']=enemies()
 world['slime'].update(name='Mire slime',damage=8,windupTicks=6,attackTicks=20,coins=2,xp=30,drops=[])
 world['warden'].update(damage=12,windupTicks=9,attackTicks=20,coins=15,xp=100,drops=[])
 texts={601:'Smelt ore into bars. Copper takes any logs, iron needs oak, steel needs coal.',602:'Forge bars into weapons, tools and armour.',
  603:'Buy fresh bread for 2 coins. Eat a loaf to restore 25 health.',604:'Village protectors can deliver 3 logs and 2 copper ore for 10 coins and 40 XP.'}
 world['stations']=[dict(s,description=texts[s['id']]) for s in world['stations'] if s['id'] in texts]+[
  dict(id=HEARTH,kind='hearth',name='Village hearth',x=-12,z=-10,prefab='VillageHearth',description='Cook your catch over the open fire.'),
  dict(id=TANNERY,kind='tannery',name='Tanning racks',x=-14,z=5,prefab='TanningRacks',description='Cure hides here, then stitch the leather with a needle.')]
 world['shop']['stock']=[dict(item='knife',price=2),dict(item='needle',price=2),dict(item='tinderbox',price=2),dict(item='reed_rod',price=4),dict(item='ranger_hood',price=8),dict(item='ranger_body',price=14),dict(item='ranger_legs',price=10),
  dict(item='ranger_gloves',price=6),dict(item='ranger_boots',price=6)]
 nodes=[]
 def node(points,kind,revision=4,**extra):
  for x,z in points:nodes.append(dict(id=FIRST_NODE+len(nodes),kind=kind,x=x,z=z,introducedResourceRevision=revision,**extra))
 node(COPPER,'ore',capacity=4,respawnSeconds=15,collisionRadius=.5)
 node(IRON,'ore',tier=2,prefab='IronRock',name='Iron seam',examine='Rust bleeds from the cracks in this rock.',capacity=4,respawnSeconds=25,collisionRadius=.5)
 node(MINNOW,'fish',prefab='FishShoal',name='Minnow shoal',examine='Small shapes turn together under the dark water.',capacity=6,respawnSeconds=20,collisionRadius=.5)
 perch=dict(prefab='FishShoal',name='Perch run',examine='Something larger moves between the weeds.',capacity=5,respawnSeconds=30,collisionRadius=.5)
 node(PERCH,'fish',tier=2,**perch)
 node(COAL,'ore',5,tier=3,prefab='CoalRock',name='Coal seam',examine='Black, layered and wet. Someone cut here before the roof came down.',capacity=4,respawnSeconds=30,collisionRadius=.5)
 node(PIKE,'fish',5,tier=3,prefab='FishShoal',name='Pike water',examine='The small fish have all left this part of the pool.',capacity=4,respawnSeconds=35,collisionRadius=.5)
 node(BRIAR_PERCH,'fish',5,tier=2,**perch)
 world['resources']=[r for r in world['resources'] if not FIRST_NODE<=r['id']<FIRST_NODE+len(nodes)+20]
 originals=[i for i,r in enumerate(world['resources']) if not r.get('harvestTree')]
 world['resources'][originals[-1]+1:originals[-1]+1]=nodes
 world['resourceRevision']=5;at={(n['x'],n['z']):n['id'] for n in nodes}
 pins=[('Village hearth',-12,-11.6,'Cook fish here.',HEARTH),('Tanning racks',-14,6.6,'Cure hides and stitch leather.',TANNERY),
  ('Willow Mere shoals',-19,9.2,'Fish for minnow with a reed rod.',at[MINNOW[0]]),('Fenwater perch',-79.2,1,'Fish for perch from Fishing level 10.',at[PERCH[0]]),
  ('Iron seams',87,12.6,'Mine iron from Mining level 10 with a copper pickaxe.',at[IRON[0]]),
  ('Coal seams',94,-86.4,'Cut coal from Mining level 20 with an iron pickaxe.',at[COAL[0]]),('Rook Pool pike',-83.2,-81,'Fish for pike from Fishing level 20 with a bound rod.',at[PIKE[0]]),
  ('Briar Mere perch',-79.2,80,'Perch from Fishing level 10.',at[BRIAR_PERCH[0]])]
 first={}
 for e in world['enemies']:first.setdefault(e['kind'],e)
 pins+=[(name,first[kind]['x'],first[kind]['z']+2,text,first[kind]['id']) for kind,name,text in (('rat','Bog rats','Weak, and worth skinning for their hides.'),
  ('ghoul','Quarry ghouls','Slow and heavy-handed. Come in iron, or close to it.'),('hound','Cave hounds','Fast. Their hide makes good leather.'),
  ('boar','Blight boars','Heavy, sick and angry. Worth it for the hide.'),('wight','Slate wights','The crew the hill kept. Come in steel, or close to it.'))]
 world['landmarks']=[p for p in world['landmarks'] if not p.get('progression')]+[dict(name=n,x=x,z=z,description=d,target=t,countryside=True,progression=True) for n,x,z,d,t in pins]
 return world


def grade(world):
 """Oak, wherever it already grows, is the second timber; Rookwood is elm."""
 for r in world['resources']:
  if r['kind']!='tree':continue
  name=r.get('name','')
  if name=='Broadleaf tree' and -120<=r['x']<-40 and 40<=r['z']<120:r['name']='Downland oak'
  if name=='Broadleaf tree' and -120<=r['x']<-40 and -120<=r['z']<-40:r.update(name='Rookwood elm',tier=3)
  if 'oak' in r.get('name','').lower():r['tier']=2
 return world


def station_records():
 """The two outdoor stations stand in the way like any other village object."""
 return [dict(id=STATION_SCENERY,kind='prop',name='Village hearth',examine='A blackened pot hangs over a fire that is never let out.',x=-12,z=-10,radius=.75,
   minX=-12.6,maxX=-11.4,minZ=-10.6,maxZ=-9.4,blocksMovement=True,interactionTarget=HEARTH),
  dict(id=STATION_SCENERY+1,kind='prop',name='Tanning racks',examine='Hides stretched on dark frames. The barrels do not bear smelling.',x=-14,z=5,radius=1.1,
   minX=-15,maxX=-13,minZ=4.55,maxZ=5.45,blocksMovement=True,interactionTarget=TANNERY)]
