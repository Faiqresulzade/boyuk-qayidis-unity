import numpy as np, sys, importlib
from PIL import Image
import render as r, vm_hands as hands
def look(eye, at, up=(0,1,0)):
    eye=np.array(eye,float); z=np.array(at,float)-eye; z/=np.linalg.norm(z); x=np.cross(np.array(up,float),z); x/=np.linalg.norm(x); y=np.cross(z,x)
    Rm=np.array([x,y,z]); return lambda v: (v-eye)@Rm.T
def shot(T, path, W=900, H=700, fov=40):
    tris=[];cols=[]
    for k,l in r.P.items():
        for v,ix in l:
            vv=T(v)
            for a,b,c in ix: tris.append((vv[a],vv[b],vv[c])); cols.append(((.16,.16,.17),))
    m=hands.build(); V=T(np.array(m.v))
    for s,col in ((0,(.45,.43,.37)),(1,(.45,.5,.3))):
        for a,b,c in m.t[s]: tris.append((V[a],V[b],V[c])); cols.append(col)
    r.render(tris,cols,W=W,H=H,fov=fov,path=path)
if __name__=='__main__':
    ims=[]
    for i,(eye,at) in enumerate([((-.45,.1,.2),(0,.05,.15)),((.45,.1,.15),(0,.05,.15)),((-.1,-.35,.2),(0,.05,.15)),((-.2,.3,-.35),(0,.05,.2))]):
        shot(look(eye,at),f'v{i}.jpg'); ims.append(Image.open(f'v{i}.jpg'))
    g=Image.new('RGB',(1800,1400)); [g.paste(im,((i%2)*900,(i//2)*700)) for i,im in enumerate(ims)]; g.save('views.jpg')
