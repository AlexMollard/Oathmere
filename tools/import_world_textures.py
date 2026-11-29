"""Rebuild small CC0 weathering textures offline. --download acquires pinned sources.

Requires Pillow. Originals, API provenance and license are outside packable game/.
Runtime PNGs contain subdued color variation without baked lighting or normal maps.
"""
import argparse
import hashlib
import json
from pathlib import Path
import urllib.request
from PIL import Image, ImageEnhance, ImageStat

ROOT=Path(__file__).resolve().parents[1]
SOURCES={
 'dirt':('cb37e24797597b1dd1ae3819fa80f076',(.58,.51,.40),2),
 'mossy_rock':('a57fbbf55269eb64f8d40708fe3af26c',(.47,.51,.37),3),
 'weathered_brown_planks':('e2fbdf7ed402e272e33e3f7ba707cf69',(.53,.45,.34),1.8),
 'medieval_blocks_03':('05e4e5292463b7edbde4b4a16bce1b3d',(.59,.60,.54),2),
 'rough_plaster_03':('4c711d88787062d59a0d9a5243a0392f',(.71,.68,.59),1.5),
}

# Preserve source originals; copy the roof and the separately pinned grass edit.
ORIGINALS={
 'grass_ground':('299047258586c762735b7284d3c662c3',4),
 'roof_09':('b9ab9e6b8ae7c83e19efaea6442511e7',2),
}
GRASS_DERIVATIVE_SHA256='5f9ca25c23d4bc5d4d4afbcfc00d973640212f16942f58237e5e083f4ecdb5d1'

def fetch(url):
 request=urllib.request.Request(url,headers={'User-Agent':'Oathmere CC0 offline asset importer'})
 with urllib.request.urlopen(request,timeout=60) as response:return response.read()

def generate(source,output):
 output.mkdir(parents=True,exist_ok=True);records=[]
 for name,(md5,target,metres) in SOURCES.items():
  path=source/f'{name}_diff_1k.jpg';data=path.read_bytes()
  if hashlib.md5(data).hexdigest()!=md5:raise ValueError('Source hash mismatch: '+name)
  image=Image.open(path).convert('RGB').resize((512,512),Image.Resampling.LANCZOS)
  image=ImageEnhance.Color(image).enhance(.45)
  mean=ImageStat.Stat(image).mean
  channels=[image.getchannel(i).point(lambda value,i=i:round(max(0,min(255,target[i]*255+(value-mean[i])*.65)))) for i in range(3)]
  runtime=output/f'{name}.png';Image.merge('RGB',channels).save(runtime,optimize=False,compress_level=9)
  records.append(dict(asset=name,page='https://polyhaven.com/a/'+name,license='CC0-1.0',
                      download='https://dl.polyhaven.org/file/ph-assets/Textures/jpg/1k/'+name+'/'+path.name,
                      sourceSha256=hashlib.sha256(data).hexdigest(),sourceMd5=md5,
                      runtime=runtime.name,runtimeSha256=hashlib.sha256(runtime.read_bytes()).hexdigest(),
                      dimensions=[512,512],repeatMetres=metres))
 for name,(md5,metres) in ORIGINALS.items():
  path=source/f'{name}_diff_1k.jpg';data=path.read_bytes()
  if hashlib.md5(data).hexdigest()!=md5:raise ValueError('Source hash mismatch: '+name)
  derivative=name=='grass_ground'
  runtime=output/(name+('.png' if derivative else '.jpg'))
  runtime_data=(source.parent/'derived/grass_ground.png').read_bytes() if derivative else data
  if derivative and hashlib.sha256(runtime_data).hexdigest()!=GRASS_DERIVATIVE_SHA256:raise ValueError('Derived grass hash mismatch')
  runtime.write_bytes(runtime_data)
  with Image.open(runtime) as image:dimensions=list(image.size)
  records.append(dict(asset=name,page='https://polyhaven.com/a/'+name,license='CC0-1.0',
                      download='https://dl.polyhaven.org/file/ph-assets/Textures/jpg/1k/'+name+'/'+path.name,
                      sourceSha256=hashlib.sha256(data).hexdigest(),sourceMd5=md5,
                      runtime=runtime.name,runtimeSha256=hashlib.sha256(runtime_data).hexdigest(),
                      dimensions=dimensions,repeatMetres=metres,
                      processing='Hash-pinned painterly derivative; see derived/README.md' if derivative else 'Unmodified original diffuse'))
 manifest={'license':'https://polyhaven.com/license','pipeline':'Existing five: 512px RGB, 45% chroma, 65% local contrast, normalized means. Grass: reviewed painterly derivative. Roof: unmodified 1k original diffuse. Shared material tint at runtime.',
           'pillowVersion':Image.__version__,'assets':records}
 (source.parent/'import-manifest.json').write_text(json.dumps(manifest,indent=2)+'\n',encoding='utf-8')
 return manifest

def main():
 parser=argparse.ArgumentParser(description=__doc__);parser.add_argument('--download',action='store_true');args=parser.parse_args()
 source=ROOT/'third_party/polyhaven/source';source.mkdir(parents=True,exist_ok=True)
 if args.download:
  for name in (*SOURCES,*ORIGINALS):
   api=fetch('https://api.polyhaven.com/files/'+name)
   record=json.loads(api)['Diffuse']['1k']['jpg']
   (source/f'{name}-api.json').write_bytes(api)
   (source/f'{name}_diff_1k.jpg').write_bytes(fetch(record['url']))
  (source.parent/'LICENSE.html').write_bytes(fetch('https://polyhaven.com/license'))
 result=generate(source,ROOT/'game/assets/vendor/polyhaven')
 print('Imported',len(result['assets']),'CC0 weathering textures; pinned original hashes verified.')

if __name__=='__main__':main()
