import json, numpy as np, os
import os
D=os.environ.get('BQ_ASSETS', '../boyuk-qayidis-assets') + '/weapons/ak74m/gltf'
g=json.load(open(D+'/scene.gltf')); buf=open(D+'/scene.bin','rb').read()
def acc(i):
    a=g['accessors'][i]; bv=g['bufferViews'][a['bufferView']]
    n={'SCALAR':1,'VEC2':2,'VEC3':3,'VEC4':4}[a['type']]; dt={5126:np.float32,5125:np.uint32,5123:np.uint16}[a['componentType']]
    off=bv.get('byteOffset',0)+a.get('byteOffset',0); st=bv.get('byteStride',0)
    isz=np.dtype(dt).itemsize*n
    if st and st!=isz:
        raw=np.frombuffer(buf,np.uint8,a['count']*st,off).reshape(-1,st)[:,:isz].copy()
        return raw.view(dt).reshape(-1,n)
    return np.frombuffer(buf,dt,a['count']*n,off).reshape(-1,n) if n>1 else np.frombuffer(buf,dt,a['count'],off)
def qm(q):
    x,y,z,w=q; return np.array([[1-2*(y*y+z*z),2*(x*y-z*w),2*(x*z+y*w)],[2*(x*y+z*w),1-2*(x*x+z*z),2*(y*z-x*w)],[2*(x*z-y*w),2*(y*z+x*w),1-2*(x*x+y*y)]])
def mat(n):
    M=np.eye(4)
    if 'matrix' in n: return np.array(n['matrix']).reshape(4,4).T
    S=np.diag(n.get('scale',[1,1,1])+[1]); R=np.eye(4); R[:3,:3]=qm(n.get('rotation',[0,0,0,1])); T=np.eye(4); T[:3,3]=n.get('translation',[0,0,0])
    return T@R@S
parts={}
def walk(i,M,name=None):
    n=g['nodes'][i]; M=M@mat(n); nm=n.get('name')
    if 'mesh' in n:
        for p in g['meshes'][n['mesh']]['primitives']:
            v=acc(p['attributes']['POSITION']).astype(float); ix=acc(p['indices']).astype(int).reshape(-1,3)
            v=(M@np.c_[v,np.ones(len(v))].T).T[:,:3]
            parts.setdefault(nm.split('__')[0],[]).append((v,ix))
    for c in n.get('children',[]): walk(c,M)
walk(0,np.eye(4))
# glTF → Unity (glTFast): x mirrored
P={k:[(v*np.array([-1,1,1]),ix[:,::-1]) for v,ix in l] for k,l in parts.items()}
def B(keys):
    vs=np.vstack([v for k,l in P.items() if any(k.lower().startswith(q.lower()) for q in keys) for v,_ in l]); return vs.min(0),vs.max(0)
allmin,allmax=B([''])
size=allmax-allmin; L=size.max(); s=.943/L
P={k:[(v*s,ix) for v,ix in l] for k,l in P.items()}
def C(keys): a,b=B(keys); return (a+b)/2
gc=C(['Handle_']); bc=C(['Barrel_']); f=bc-gc; f[1]=0
ang=np.arctan2(f[0],f[2])  # rotate so f → +z
c,sn=np.cos(-ang),np.sin(-ang); Ry=np.array([[c,0,sn],[0,1,0],[-sn,0,c]])
P={k:[((v-gc)@Ry.T,ix) for v,ix in l] for k,l in P.items()}
gc=C(['Handle_']); P={k:[(v-gc,ix) for v,ix in l] for k,l in P.items()}
if __name__=='__main__':
    for k in sorted(P):
        a,b=B([k]); print(f'{k:24s} min {np.round(a,3)} max {np.round(b,3)}')
    bmin,bmax=B(['Barrel_']); print('muzzle z',bmax[2], 'fore',C(['Forend_']), 'sight', B(['SightBlock_']))
