"""One-time extraction of the drawn faces and hair from the project's own VRoid characters.

Run: py -3.13 tools/extract_anime_heads.py <folder with Ember.vrm, "Ash final.vrm" and Ash.vrm>
Writes tools/art/anime-heads, which import_modular_characters.py fits to the game rig.
Positions are metres relative to the head joint. Both files allow modification and redistribution.
"""
from __future__ import annotations
import heapq, io, json, struct, sys
from pathlib import Path
import numpy as np
from PIL import Image
from scipy.ndimage import uniform_filter
from scipy.sparse import coo_matrix
from scipy.sparse.csgraph import connected_components
from import_kaykit import worlds

OUT=Path(__file__).resolve().parent/'art/anime-heads'
TYPES={5121:'u1',5123:'u2',5125:'u4',5126:'f4'};COUNT={'SCALAR':1,'VEC2':2,'VEC3':3,'VEC4':4}
HAIR_TRIANGLES=6500

class Vrm:
    def __init__(self,path):
        data=Path(path).read_bytes();size=struct.unpack('<I',data[12:16])[0];self.doc=json.loads(data[20:20+size]);self.binary=data[28+size:]
        meta=self.doc['extensions']['VRMC_vrm']['meta']
        if meta.get('modification')!='allowModificationRedistribution':raise ValueError(f'{path}: its licence does not allow modified redistribution')
        world,_=worlds(self.doc);self.bones={name:value['node'] for name,value in self.doc['extensions']['VRMC_vrm']['humanoid']['humanBones'].items()}
        self.joint={name:np.array(world[node]).reshape(4,4,order='F')[:3,3] for name,node in self.bones.items()}
    def read(self,index):
        a=self.doc['accessors'][index];view=self.doc['bufferViews'][a['bufferView']];kind=np.dtype('<'+TYPES[a['componentType']]);n=COUNT[a['type']]
        return np.ndarray((a['count'],n),kind,self.binary,view.get('byteOffset',0)+a.get('byteOffset',0),(view.get('byteStride',n*kind.itemsize),kind.itemsize)).copy()
    def image(self,material):
        info=self.doc['materials'][material]['pbrMetallicRoughness']['baseColorTexture'];view=self.doc['bufferViews'][self.doc['images'][self.doc['textures'][info['index']]['source']]['bufferView']]
        return Image.open(io.BytesIO(self.binary[view.get('byteOffset',0):view.get('byteOffset',0)+view['byteLength']])).convert('RGBA')
    def parts(self):
        for node in self.doc['nodes']:
            if 'mesh' not in node:continue
            joints=np.array(self.doc['skins'][node['skin']]['joints'])
            for p in self.doc['meshes'][node['mesh']]['primitives']:
                a=p['attributes'];weights=self.read(a['WEIGHTS_0']).astype(float);bones=joints[self.read(a['JOINTS_0']).astype(int)]
                yield self.doc['materials'][p['material']]['name'],p['material'],{'P':self.read(a['POSITION']).astype(float)-self.joint['head'],'N':self.read(a['NORMAL']).astype(float),
                    'UV':self.read(a['TEXCOORD_0']).astype(float),'HEAD':np.where(bones==self.bones['head'],weights,0).sum(1),'NECK':np.where(bones==self.bones['neck'],weights,0).sum(1),'T':self.read(p['indices']).reshape(-1,3).astype(int)}

def keep(g,triangles):
    used,inverse=np.unique(g['T'][triangles],return_inverse=True);out={k:v[used] for k,v in g.items() if k!='T'};out['T']=inverse.reshape(-1,3);return out
def join(*groups):
    offset=np.cumsum([0]+[len(g['P']) for g in groups]);out={k:np.concatenate([g[k] for g in groups]) for k in groups[0] if k!='T'}
    out['T']=np.concatenate([g['T']+o for g,o in zip(groups,offset)]);return out
def strands(g):
    """One label per triangle; coincident seam vertices belong to the same lock."""
    _,weld=np.unique(np.round(g['P'],5),axis=0,return_inverse=True);t=weld.ravel()[g['T']];n=t.max()+1
    _,label=connected_components(coo_matrix((np.ones(len(t)*2),(t[:,[0,1]].ravel(),t[:,[1,2]].ravel())),shape=(n,n)),directed=False);return label[t[:,0]]
def simplify(g,target):
    """Half-edge quadric collapse, so every surviving vertex keeps its own UV and weight."""
    P,T=g['P'],[list(t) for t in g['T']];n=len(P);Q=np.zeros((n,4,4));faces=[set() for _ in range(n)];edges={}
    for i,(a,b,c) in enumerate(T):
        normal=np.cross(P[b]-P[a],P[c]-P[a]);size=np.linalg.norm(normal)
        if size>1e-14:plane=np.r_[normal/size,-normal@P[a]/size];q=np.outer(plane,plane)*size;Q[a]+=q;Q[b]+=q;Q[c]+=q
        for u,v in ((a,b),(b,c),(c,a)):faces[u].add(i);edges.setdefault((min(u,v),max(u,v)),[]).append(normal/max(size,1e-14))
    for (u,v),normals in edges.items():
        if len(normals)==1:
            along=P[v]-P[u];wall=np.cross(along,normals[0]);size=np.linalg.norm(wall)
            if size>1e-12:plane=np.r_[wall/size,-wall@P[u]/size];q=np.outer(plane,plane)*(along@along)*12;Q[u]+=q;Q[v]+=q
    heap=[];stamp=[0]*n;alive=[True]*len(T);count=len(T)
    def push(u,v):
        q=Q[u]+Q[v];best=min((float(np.r_[P[b],1]@q@np.r_[P[b],1]),a,b) for a,b in ((u,v),(v,u)))
        heapq.heappush(heap,(best[0]+1e-9*float(((P[u]-P[v])**2).sum()),best[1],best[2],stamp[u],stamp[v]))
    for u,v in edges:push(u,v)
    while count>target and heap:
        _,a,b,sa,sb=heapq.heappop(heap)
        if stamp[a]!=sa or stamp[b]!=sb:continue
        moved=[i for i in faces[a] if b not in T[i]];flip=False
        for i in moved:
            before=[P[x] for x in T[i]];after=[P[b] if x==a else P[x] for x in T[i]]
            if np.cross(before[1]-before[0],before[2]-before[0])@np.cross(after[1]-after[0],after[2]-after[0])<=0:flip=True;break
        if flip:continue
        for i in list(faces[a]):
            if b in T[i]:
                alive[i]=False;count-=1
                for x in T[i]:faces[x].discard(i)
            else:T[i][T[i].index(a)]=b;faces[b].add(i)
        faces[a]=set();Q[b]+=Q[a];stamp[a]=-1;stamp[b]+=1
        for x in {x for i in faces[b] for x in T[i]}-{b}:push(b,x)
    return keep({**g,'T':np.array(T)},np.array(alive))

def eyes_atlas(vrm,parts):
    """White, iris, glint, lash line and mouth share one cut-out sheet."""
    sheet=Image.new('RGBA',(1024,1024),(255,255,255,0));groups=[]
    for token,(x,y,w,h) in {'EyeWhite':(0,0,512,256),'EyeIris':(512,0,512,256),'EyeHighlight':(0,256,512,256),'FaceEyeline':(512,256,512,128),'FaceMouth':(0,512,256,256)}.items():
        name,material,g=next(p for p in parts if token in p[0]);image=vrm.image(material).resize((w,h),Image.Resampling.LANCZOS)
        if token=='EyeWhite':
            # Even a bright eye sits in shadow under these skies.
            pixels=np.asarray(image).astype(float);pixels[...,:3]*=[.86,.85,.88];image=Image.fromarray(pixels.astype('uint8'),'RGBA')
        sheet.paste(image,(x,y));g=keep(g,np.ones(len(g['T']),bool));uv=np.clip(g['UV'],.002,.998);g['UV']=(uv*[w,h]+[x,y])/1024;groups.append(g)
    return sheet,join(*groups)
def skin_atlas(vrm,parts):
    """Keep blush and lip colour, remove the base tone: the wardrobe supplies that."""
    sheet=Image.new('RGBA',(1024,512),(255,255,255,255));groups=[]
    for i,token in enumerate(('Face_00_SKIN','Body_00_SKIN')):
        name,material,g=next(p for p in parts if token in p[0]);image=vrm.image(material).resize((512,512),Image.Resampling.LANCZOS);pixels=np.asarray(image).astype(float)
        solid=pixels[...,3]>200;tone=np.median(pixels[...,:3][solid],axis=0);pixels[...,:3]=np.where(solid[...,None],np.clip(pixels[...,:3]/tone*242,0,255),242)
        if token.startswith('Body'):pixels[...,:3]=np.where((pixels[...,:3].mean(-1)<150)[...,None],242,pixels[...,:3])
        pixels[...,3]=255;sheet.paste(Image.fromarray(pixels.astype('uint8'),'RGBA'),(i*512,0))
        if token.startswith('Body'):
            near=(g['HEAD']+g['NECK']>.35)&(g['P'][:,1]>vrm.joint['neck'][1]-vrm.joint['head'][1]-.055);g=keep(g,near[g['T']].all(1))
        else:g=keep(g,np.ones(len(g['T']),bool))
        g['UV']=np.c_[(np.clip(g['UV'][:,0]%1.00001,.001,.999)+i)/2,g['UV'][:,1]];groups.append(g)
    return sheet,join(*groups)
def plain_hair(vrm,material):
    """Grey strands with painted streaks levelled, ready for any hair colour."""
    image=vrm.image(material);image.thumbnail((512,512),Image.Resampling.LANCZOS);pixels=np.asarray(image).astype(float);mask=pixels[...,3]/255;light=pixels[...,:3]@[.2126,.7152,.0722]
    level=uniform_filter(light*mask,19)/np.maximum(uniform_filter(mask,19),1e-3);tone=np.clip(light/np.maximum(level,4),.55,1.5);out=np.repeat((np.clip(tone*170,0,255))[...,None],4,-1);out[...,3]=pixels[...,3];return Image.fromarray(out.astype('uint8'),'RGBA')
def hair(vrm):
    name,material,g=next(p for p in vrm.parts() if 'Hair_00_HAIR' in p[0]);label=strands(g);drop=np.zeros(len(label),bool)
    for lock in np.unique(label):
        points=g['P'][g['T'][label==lock]].reshape(-1,3);centre=points.mean(0)
        if points[:,1].min()>.155 and abs(centre[0])>.02:drop[label==lock]=True
    return material,keep(g,~drop)

def main(folder):
    folder=Path(folder);OUT.mkdir(parents=True,exist_ok=True);arrays={}
    def store(name,g):
        for key in ('P','N','UV','HEAD','NECK','SPINE'):
            if key in g:arrays[f'{name}.{key}']=g[key].astype('float32')
        arrays[name+'.T']=g['T'].astype('uint16');print(name,len(g['P']),len(g['T']))
    sources={'female':Vrm(folder/'Ember.vrm'),'male':Vrm(folder/'Ash final.vrm'),'tousled':Vrm(folder/'Ash.vrm')}
    for body in ('female','male'):
        vrm=sources[body];parts=list(vrm.parts());sheet,g=skin_atlas(vrm,parts);sheet.convert('RGB').save(OUT/(body+'_skin.png'),optimize=True);store(body+'.skin',g)
        sheet,g=eyes_atlas(vrm,parts);sheet.save(OUT/(body+'_eyes.png'),optimize=True);store(body+'.eyes',g)
        name,material,g=next(p for p in parts if 'FaceBrow' in p[0]);image=vrm.image(material).resize((256,64),Image.Resampling.LANCZOS);pixels=np.asarray(image).copy();pixels[...,:3]=150;Image.fromarray(pixels,'RGBA').save(OUT/(body+'_brows.png'),optimize=True);store(body+'.brows',keep(g,np.ones(len(g['T']),bool)))
    styles={}
    for label,key in (('swept','female'),('shaggy','male'),('tousled','tousled')):
        material,g=hair(sources[key]);plain_hair(sources[key],material).save(OUT/(label+'.png'),optimize=True);styles[label]=simplify(g,HAIR_TRIANGLES)
    for label,g in styles.items():store('hair.'+label,g)
    np.savez_compressed(OUT/'heads.npz',**arrays)

if __name__=='__main__':main(sys.argv[1])
