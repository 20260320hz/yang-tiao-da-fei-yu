"""Original lofted celestial leviathan. Y up, nose -Z, dimensions in metres."""
from pathlib import Path
import numpy as np, struct
from scipy.interpolate import PchipInterpolator, CubicSpline
from numpy import sin, cos, pi, exp, sqrt
from PIL import Image
root=Path(__file__).resolve().parents[1]
out=root/'Assets/Reef'
groups={}
def unit(v):return v/np.maximum(1e-9,np.linalg.norm(v,axis=-1,keepdims=True))
def xyz(x,y,z):return np.stack(np.broadcast_arrays(x,y,z),-1)
def C(s):return np.array(list(bytes.fromhex(s)),float)/255
def mix(a,b,f):return np.array(a)+(np.array(b)-np.array(a))*np.array(f)[...,None]
def smooth(f):
    f=np.clip(f,0,1)
    return f*f*(3-2*f)
def grid(n,m):return np.meshgrid(np.linspace(0,1,n+1),np.linspace(0,1,m+1),indexing='ij')
def add(p,c,gl=0,mt=0):
    a,b=p.shape[:2]
    normal=unit(np.cross(np.gradient(p,axis=0),np.gradient(p,axis=1)))
    if np.max(abs(p[:,0]-p[:,-1]))<.00001:
        normal[:,0]=normal[:,-1]=unit(normal[:,0]+normal[:,-1])
    q=np.arange(a*b).reshape(a,b)[:-1,:-1,None]
    tri=(q+np.array([0,b,b+1,0,b+1,1])).reshape(-1)
    mat=xyz(gl+np.zeros((a,b)),mt,0)
    data=np.concatenate([p,normal,np.broadcast_to(c,p.shape),mat],-1)
    groups.setdefault(group,[]).append((data.reshape(-1,12),tri,(a,b)))
def arc(path,w,c,gl=0,mt=0,n=16,m=6,flat=1):
    u,v=grid(n,m); t=u[:,0]
    p=path(t) if callable(path) else CubicSpline(np.linspace(0,1,len(path)),path)(t)
    d=unit(np.gradient(p,axis=0))
    guide=np.eye(3)[np.argmin(np.max(abs(d),axis=0))]
    h=unit(np.cross(d,guide));k=unit(np.cross(d,h))
    radius=w(u) if callable(w) else w
    add(p[:,None]+(radius*cos(v*2*pi))[...,None]*h[:,None]+(radius*flat*sin(v*2*pi))[...,None]*k[:,None],c,gl,mt)
def ball(origin,size,c,gl=0,mt=0,n=12,axes=None):
    u,v=grid(n//2,n);a=(u-.5)*3.14;b=v*pi*2
    p=xyz(cos(a)*cos(b),sin(a),cos(a)*sin(b))*size
    add(np.array(origin)+(p if axes is None else p@axes),c,gl,mt)
def collect(g):
    data=[];idx=[];num=0
    for v,f,_ in groups[g]:
        data.append(v);idx.append(f+num);num+=len(v)
    return np.vstack(data).astype('f'),np.concatenate(idx).astype('i')
ivory,ink,gold,blue,cyan,white,shadow=[C(s) for s in 'e0edff 08112e edb163 10376b 41f6ff fff3cc 314f96'.split()]
def taper(t):return .04+.96*sin(t*pi)**.7
# Smooth elliptical stations connect the nose, skull, rib cage and caudal peduncle.
body=PchipInterpolator([-1.31,-1.27,-1.18,-1.04,-.84,-.52,-.15,.18,.72,1.25,1.76,2.35,2.91,3.23],
 [[.002,.002,-.07],[.147,.059,-.072],[.28,.125,-.064],[.409,.216,-.028],[.527,.312,.004],[.62,.394,.04],[.638,.446,.075],[.615,.454,.077],[.493,.405,.056],[.365,.32,.026],[.233,.212,.041],[.132,.135,.13],[.074,.078,.236],[.008,.008,.29]])
def surface(z,a,side=1,dr=0):
    w,h,y=np.moveaxis(body(z),-1,0)
    return xyz((w+dr)*cos(a)*side,y+(h+dr)*sin(a),z)
group='Mantle'
u,v=grid(102,56);z=-1.31+u*4.54;a=v*2*pi
p=surface(z,a);x,y,_=np.moveaxis(p,-1,0)
edge=sin(a)-.02-.092*sin(z*4)-.13*exp(-((z+.8)*6)**2)
whale=mix(C('4056a2'),C('111533'),smooth(.18+sin(a)+.16*cos(z*5)))
veins=sin(29*a+z*3+sin(9*a+z*5))*.5+.5
whale+=veins[...,None]*np.array([.027,.048,.086])
c=mix(mix(C('7499cf'),ivory,smooth(1+sin(a))),whale,smooth(.5+edge*27))
add(p,c,0,.18)
for s in [-1,1]:
    def line(t):
        z=-.92+3.77*t
        return surface(z,.028+.105*sin(z*4)+.13*exp(-((z+.8)*6)**2),s,.007)
    arc(line,lambda t:.019*taper(t),gold,.12,.9,46)
    for j in range(7):
        arc(lambda t:surface(-1.17+t*(2.52-.14*j)+.02*j,-.51-j*.148+.19*sin(pi*t),s,.008),lambda t:.005*taper(t),C('5e84af'),0,.04,42,4)
    # Sculpted jaw seam, swept brows and inlaid orbital plates.
    arc(lambda t:surface(-1.31+.61*t,-.31+.13*t+.053*cos(t*6),s,.009),lambda t:.009*(1-.94*t*t),ink,0,0,42)
    arc(lambda t:surface(-.98+1.82*t,.19+.22*sin(1.9*pi*t)+.07*t,s,.012),lambda t:.031*taper(t),gold,.1,.84,28)
    for j in range(3):
        arc(lambda t:surface(-.55+j*.21+1.76*t,.36+.17*j+.415*sin(pi*t)+.08*sin(2*pi*t),s,.006),lambda t:.008*taper(t),[cyan,gold,ivory][j],.68 if j==0 else .06,.6,32,5)
    for j in range(14):
        z=-.36+j*.183
        pos=surface(z,.31+.18*sin(j*.61),s,.005)
        ball(pos,[.011,.019,.034] if j%3==0 else [.007,.009,.013],gold if j%3==0 else cyan,1,0,6)
    # Swept back branching crown.
    for j in range(3):
        def horn(t):
            return xyz(s*(.31+.29*t+.12*j*t-.038*sin(2*pi*t)),.314+.16*j*t+.68*t-.095*sin(2*pi*t)-.18*j*t*t,-.39+j*.255+(.97+.36*j)*t)
        arc(horn,lambda t:(.098-.021*j)*(1-t)**.76+.001,gold if j!=1 else ivory,.06,.86,26,9)
        arc(lambda t:horn(t)+xyz(s*.066*(1-t),.014*(1-t),-.061*(1-t)),lambda t:.014*(1-t),ivory,.5,.4,16,5)
    for j in range(3):
        base=horn(.22+.13*j)
        arc([base,base+[s*.09,.13,.065],base+[s*.28,.28,.13]],lambda t:.034*(1-t)+.001,gold,.15,.8,12)
    # Long paired sensory whiskers and luminous tips.
    group='RibbonL' if s<0 else 'RibbonR'
    for j in range(2):
        def cord(t):return xyz(s*(.32+1.43*t+.16*sin(2*pi*t)), -.115-.32*sin(1.44*pi*t)-.23*t-j*.17*t,-1.095+.26*j-.34*sin(t*pi)+1.72*t*t)
        arc(cord,lambda t:.011-.008*t,gold if not j else cyan,.88,.6,36,5)
        ball(cord(1),[.021,.032,.058],white,2,0,8)
    group='Mantle'
    # Curved almond eye, inset iris, twin highlights, long dark lashes.
    center=surface(-.793,.11,s,.012)
    normal=unit(np.array([s*.829,.16,-.55]))
    tangent=unit(np.array([.55*s,0,.829]))
    up=unit(np.cross(tangent,normal))*s
    axes=np.array([tangent,up,normal])
    def E(x,y,z):return center+xyz(x,y+.13*x,z)@axes
    for j in range(2):
        arc(lambda t:E(-.15+.36*t,.082*sin(1.19*pi*t)+j*.027,.009-.035*(t-.48)**2),lambda t:(.021-.009*j)*taper(t),[ink,gold][j],.04,.5,22)
    group='Gaze'
    u,v=grid(28,14)
    x=(u-.5)*.29;y=(v-.5)*.151*sin(u*pi)**.79
    add(E(x,y,.006+.025*sin(u*pi)*sin(v*pi)),ink)
    u,v=grid(9,36);a=v*pi*2
    x=.058*u*cos(a)-.006;y=.067*u*sin(a)
    c=mix(C('061843'),cyan,smooth(.17+u*.68-y*8+.1*cos(a*17)))
    c=mix(ink,c,smooth((u-.51)*12)*smooth((1.07-u)*7))
    add(E(x,y,.046-.011*u*u),c,.65,0)
    for dx,dy,r in [(-.044,.033,.014),(-.022,.043,.006),(.009,-.032,.004)]:
        ball(E(dx,dy,.053),[r,r,.003],white,2,0,10,axes)
    group='Mantle'
    for j in range(4):
        a=.16+j*.23
        arc(lambda t:surface(-.24+.17*j+1.25*t,a+.72*t,s,.012),lambda t:.011*taper(t),gold,.11,.77,23,4)
    for j in range(4):
        t=j/4
        arc(lambda u:surface(-1.164+t*.38+u*.92,1.54-u*(.47+.23*j)+.1*sin(u*pi),s,.012),lambda u:.016*taper(u),gold,.08,.8,20)
# Narrow faceted diadem.
for j in range(3):
    ball([0,.253+j*.012,-.941-j*.031],[.095-.026*j,.114-.023*j,.065-.015*j],[gold,ink,cyan][j],(0,.12,2)[j],.6,8)
# 3D quills bent around a common shoulder. Secondary coverts bridge into body.
for side in [-1,1]:
    group='WingL' if side<0 else 'WingR'
    for j in range(20):
        k=j%12/11;cover=j>=12
        reach=(3.44-2.65*k**1.55)*(.51 if cover else 1)
        def fin(u,v):
            w=(.018+.31*sin(pi*u)**.72)*(1-u**4)*(.72 if cover else 1)
            span=(v-.5)*w
            x=.36+reach*(u+.038*sin(pi*u))-.19*span
            z=-.23+.108*(j%12)+(.95+1.05*k)*u**1.48+span+.24*sin(1.8*pi*u)*k
            y=.04+(.92-1.42*k)*u+.28*sin(pi*u*1.64)+(.12 if cover else 0)+span*(.65+.41*k)+.058*sin(v*pi)*sin(u*pi)
            return xyz(side*x,y,z)
        u,v=grid(24,8)
        val=smooth(.5*v+u*.65+.08*cos(29*v+u*4))
        color=mix([ink,blue,C('173054')][j%3],[cyan,ivory,C('879dff')][j%3],val)
        if cover:color=mix(ink,ivory,smooth(v*.75+u*.64))
        if j==0:color=mix(blue,ivory,smooth(u+.24*v))
        add(fin(u,v),color,.09+.37*u**3,.47)
        arc(lambda t:fin(t,0*t),lambda t:.016*(1-.96*t),gold if j%3==0 or cover else cyan,.42,.7,23,4)
        arc(lambda t:fin(t,t*.15+.38)+[0,.004,0],lambda t:.005*taper(t),white,.42,.6,18,4)
        if j%2==0:
            arc(lambda t:fin(.97+t*.03,t*.48)+xyz(side*.55*t,t*.19+.1*sin(pi*t),.52*t),lambda t:.007*(1-.91*t),gold,.85,.66,12,4)
    group='Train'
    for j in range(8):
        k=j/7
        def fluke(u,v):
            return xyz(side*(u*(1.25-.86*k)+.088*sin(pi*u)),.19+.32*sin(pi*u)+(.54-k)*u+.12*v*sin(pi*u),2.44+.066*j+(1.26+.37*k)*u+.33*(v-.5)*sin(pi*u)**.68)
        u,v=grid(16,5)
        add(fluke(u,v),mix(ink,cyan if j%2 else ivory,smooth(u*.65+v*.6)),.29,.2)
        arc(lambda t:fluke(t,t*0),lambda t:.012*(1-t),gold,.2,.9,16,4)
    for j in range(3):
        arc(lambda t:xyz(side*(.16+.68*t+.24*sin(t*pi*2)),.14+.51*t+.23*sin(t*7+j),1.74+3.4*t),lambda t:.014*(1-.92*t),cyan if j==1 else gold,.67,.52,46,4)
group='Pearl'
ball([0,0,0],[.109,.15,.109],C('134386'),.13,.55,32)
for j in range(9):
    a=j*2*pi/9
    def bud(u,v):
        b=a+.73*(v-.5)*sin(pi*u)**.8+1.83*u
        r=.14*(sin(pi*u)**.65)+.006
        return xyz(cos(b)*r,.33*(u-.5),sin(b)*r)
    u,v=grid(20,7)
    add(bud(u,v),mix(blue,ivory,smooth(v*.78+u*.67)),.12,.44)
    arc(lambda t:bud(t,t*0),.003,gold,.6,.76,24,5)
for j in range(3):
    arc(lambda t:xyz(.2*cos(t*2*pi+j)*cos(1.11*j),.2*sin(t*2*pi+j),.2*cos(t*2*pi+j)*sin(1.11*j)),.0019,gold,.82,.73,55,4)
ball([0,0,-.131],[.028,.065,.016],gold,.5,.7,8)
ball([0,0,-.143],[.019,.043,.01],cyan,1.65,0,8)
def export(mesh="Aster.meshbin",texture="Opal.png",names=None):
    x=y=row=0;img=np.zeros((512,1024,3))
    if names is None:names=list(groups)
    with open(root/'Tools'/mesh,'wb') as f:
        f.write(struct.pack('<i',len(names)))
        for g in names:
            d,i=collect(g)
            if not np.isfinite(d).all(): raise ValueError(g)
            print(g,len(d),len(i)//3)
            n=d[:,3:6];light=abs(n@unit([-.46,.84,-.26]))
            c=d[:,6:9]*(.44+.6*light[:,None]+d[:,9:10]*.68)
            c+=np.maximum(light[:,None]-.76,0)**3*22*d[:,10:11]*[1,.77,.4]
            uv=[];pos=0
            for patch,_,(h,w) in groups[g]:
                if x+w+2>1024:
                    y+=row;x=0;row=0
                row=max(row,h+2)
                tile=np.clip(c[pos:pos+w*h],0,1).reshape(h,w,3)
                img[y:y+h+2,x:x+w+2]=np.pad(tile,((1,1),(1,1),(0,0)),mode='edge')
                vv,uu=np.mgrid[0:h,0:w]
                uv.append(np.c_[(uu.ravel()+x+1.5)/1024,(vv.ravel()+y+1.5)/512])
                x+=w+2;pos+=w*h
            uv=np.vstack(uv)
            f.write(struct.pack('<B',len(g))+g.encode()+struct.pack('<ii',len(d),len(i)))
            f.write(np.c_[d[:,:6],uv].astype('<f').tobytes());f.write(i.tobytes())
        print('used',y+row)
        Image.fromarray(np.round(img[::-1]*255).astype('uint8')).save(out/texture)
if __name__=='__main__':export()
