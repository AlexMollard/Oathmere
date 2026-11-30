"""Inventory canonical image assets and static references, without claiming runtime residency."""
import argparse
import hashlib
import json
import re
import tomllib
from collections import defaultdict
from pathlib import Path
from urllib.parse import unquote, urlsplit
from PIL import Image

IMAGE_SUFFIXES={'.png','.jpg','.jpeg'}
CACHE_DIRECTORIES={'.aether','.cache','.temp','.git','build','builds','out','logs','__pycache__','cache','baked','node_modules'}


def family(path):
 path=Path(path).as_posix()
 for prefix,label in [('assets/ui/items/','item-icons'),('assets/ui/','ui'),
                      ('assets/vendor/polyhaven/','world-surfaces-polyhaven'),
                      ('assets/vendor/kaykit/environment/','environment-kaykit'),
                      ('assets/vendor/kaykit/characters/','characters-kaykit'),
                      ('assets/vendor/quaternius_nature/','environment-quaternius'),
                      ('assets/vendor/quaternius/','characters-quaternius')]:
  if path.startswith(prefix):return label
 if path=='assets/textures/world-paths.png':return 'world-map'
 if path.startswith('assets/textures/'):return 'world-textures'
 return 'unknown'


def mip_bytes(width,height):
 total=0
 while True:
  total+=width*height*4
  if width==height==1:return total
  width=max(1,width//2);height=max(1,height//2)


def audit(project):
 project=Path(project).resolve();assets=(project/'assets').resolve();references=[];diagnostics=[]
 def canonical(path):return path.relative_to(project).as_posix()
 def files(folder,suffix):
  if not folder.exists():return []
  return sorted((p for p in folder.rglob('*') if p.is_file() and p.suffix.lower() in suffix
                 and not CACHE_DIRECTORIES.intersection(p.relative_to(project).parts)),key=canonical)
 def reference(source,uri,role,evidence,detail=''):
  record={'source':canonical(source),'uri':uri,'role':role,'evidence':evidence,'detail':detail}
  if not isinstance(uri,str):record.update(status='invalid-reference');references.append(record);return
  if uri.startswith('data:'):record.update(status='embedded');references.append(record);return
  if uri.startswith('project://'):target=project/unquote(uri[len('project://'):])
  elif urlsplit(uri).scheme or uri.startswith('//'):
   record.update(status='external-reference');references.append(record);return
  else:target=source.parent/unquote(uri)
  target=target.resolve()
  if not target.is_relative_to(assets):record.update(status='outside-root')
  else:
   record['path']=canonical(target)
   record['status']='missing' if not target.is_file() else 'referenced' if target.suffix.lower() in IMAGE_SUFFIXES else 'non-inventory-format'
  references.append(record)
 def malformed(path,error):diagnostics.append({'source':canonical(path),'error':type(error).__name__+': '+str(error)})
 for source in files(assets,{'.gltf'}):
  try:
   document=json.loads(source.read_text(encoding='utf-8'));images=document.get('images',[]);textures=document.get('textures',[]);roles=defaultdict(set)
   for material_index,material in enumerate(document.get('materials',[])):
    pbr=material.get('pbrMetallicRoughness',{})
    for node,field,role in [(pbr,'baseColorTexture','albedo'),(pbr,'metallicRoughnessTexture','metallic-roughness'),
                            (material,'normalTexture','normal'),(material,'occlusionTexture','occlusion'),(material,'emissiveTexture','emissive')]:
     if field not in node:continue
     texture_index=node[field].get('index')
     if not isinstance(texture_index,int) or isinstance(texture_index,bool) or not 0<=texture_index<len(textures):raise ValueError('Invalid texture index')
     image_index=textures[texture_index].get('source')
     if not isinstance(image_index,int) or isinstance(image_index,bool) or not 0<=image_index<len(images):raise ValueError('Invalid image index')
     roles[image_index].add((role,'material '+str(material_index)))
   for index,image in enumerate(images):
    if 'uri' not in image:
     references.append({'source':canonical(source),'role':'unknown','evidence':'gltf-image','detail':'image '+str(index),'status':'embedded-buffer-view'});continue
    for role,detail in sorted(roles[index] or {('unknown','image '+str(index)+' has no classified material role')}):reference(source,image['uri'],role,'gltf-material' if roles[index] else 'gltf-image',detail)
  except (ValueError,TypeError,KeyError,AttributeError) as error:malformed(source,error)
 for source in files(project,{'.toml'}):
  if not (source.is_relative_to(assets) or source.is_relative_to(project/'scenes')):continue
  try:
   document=tomllib.loads(source.read_text(encoding='utf-8'))
   def visit(value):
    if isinstance(value,dict):
     material=value.get('material')
     if isinstance(material,dict):
      for key,role in [('albedo','albedo'),('normal','normal'),('normal_map','normal'),('metallic_roughness','metallic-roughness'),('occlusion','occlusion')]:
       if key in material:reference(source,material[key],role,'scene-prefab-material',key)
     for child in value.values():visit(child)
    elif isinstance(value,list):
     for child in value:visit(child)
   visit(document)
  except (ValueError,TypeError,KeyError) as error:malformed(source,error)
 catalog=assets/'world/world.json'
 if catalog.is_file():
  try:
   for item in json.loads(catalog.read_text(encoding='utf-8')).get('items',[]):
    if 'icon' in item:reference(catalog,item['icon'],'ui-icon','item-catalog',str(item.get('id','')))
  except (ValueError,TypeError,KeyError,AttributeError) as error:malformed(catalog,error)
 for source in files(project/'scripts',{'.cs'}):
  text=source.read_text(encoding='utf-8')
  for match in re.finditer(r'SetImageTexture\s*\([^;]*?"(project://[^"\r\n]+)"',text):
   evidence='hud-skin-literal' if source.name=='OathmereHudTheme.cs' else 'ui-texture-literal'
   reference(source,match.group(1),'ui',evidence,'line '+str(text.count('\n',0,match.start())+1))
 modular=assets/'vendor/quaternius/import-manifest.json'
 if modular.is_file():
  try:
   document=json.loads(modular.read_text(encoding='utf-8'))
   for part in document.get('parts',[]):
    if part.get('albedo'):reference(modular,part['albedo'],'albedo','avatar-manifest-part',str(part.get('name','')))
   for name,choices in document.get('colorways',{}).items():
    for index,uri in enumerate(choices):reference(modular,uri,'albedo','avatar-manifest-colorway',name+' '+str(index))
  except (ValueError,TypeError,KeyError,AttributeError) as error:malformed(modular,error)
 inventory=[]
 for source in files(assets,IMAGE_SUFFIXES):
  if not source.resolve().is_relative_to(assets):diagnostics.append({'source':canonical(source),'error':'Image resolves outside asset root'});continue
  relative=canonical(source)
  try:
   with Image.open(source) as image:width,height=image.size;mode=image.mode
   evidence=[r for r in references if r.get('path')==relative and r['status']=='referenced']
   inventory.append({'path':relative,'family':family(relative),'width':width,'height':height,'mode':mode,
                     'sha256':hashlib.sha256(source.read_bytes()).hexdigest(),'encodedBytes':source.stat().st_size,
                     'decodedRgba8Bytes':width*height*4,'fullMipRgba8Bytes':mip_bytes(width,height),
                     'referenceStatus':'reference-only' if evidence else 'unreferenced',
                     'roles':sorted({r['role'] for r in evidence}) or ['unknown'],'referenceCount':len(evidence)})
  except (OSError,ValueError) as error:malformed(source,error)
 references.sort(key=lambda r:(r['source'],str(r.get('uri','')),r['role'],r['evidence'],r['detail']))
 diagnostics.sort(key=lambda r:(r['source'],r['error']))
 invalid=[r for r in references if r['status'] in ('missing','outside-root','invalid-reference')]
 return {'schemaVersion':1,'status':'failed' if invalid or diagnostics else 'passed',
         'scope':'Canonical PNG/JPG assets and static source references; runtime use and GPU residency are not observed.',
         'budgetInterpretation':'RGBA8 estimates before compression; fullMip includes level zero and every halved level to 1x1. Not a measured GPU allocation.',
         'totals':{'images':len(inventory),'encodedBytes':sum(i['encodedBytes'] for i in inventory),'decodedRgba8Bytes':sum(i['decodedRgba8Bytes'] for i in inventory),'fullMipRgba8Bytes':sum(i['fullMipRgba8Bytes'] for i in inventory)},
         'images':inventory,'references':references,'diagnostics':diagnostics}


def main():
 parser=argparse.ArgumentParser(description=__doc__)
 parser.add_argument('--project',type=Path,default=Path(__file__).resolve().parents[1]/'game')
 parser.add_argument('--output',type=Path,required=True)
 args=parser.parse_args();report=audit(args.project);args.output.parent.mkdir(parents=True,exist_ok=True)
 args.output.write_text(json.dumps(report,indent=2,sort_keys=True)+'\n',encoding='utf-8')
 print(json.dumps({'status':report['status'],'images':report['totals']['images'],'output':str(args.output)},sort_keys=True))
 return 0 if report['status']=='passed' else 1


if __name__=='__main__':raise SystemExit(main())
