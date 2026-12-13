"""Bake a seamless equirectangular aurora and a radial reef floor. No runtime shaders."""
from PIL import Image,ImageDraw
import numpy as np
from pathlib import Path
out=Path('Assets/Reef')
rng=np.random.default_rng(428)
w,h=2048,1024
def field(x,y,n=8,m=8):
    lattice=rng.normal(size=(m,n)).astype('f')
    x=x*n;y=y*m
    i=np.floor(x).astype('i');j=np.floor(y).astype('i')
    a=x-i;b=y-j
    a=a*a*(3-2*a);b=b*b*(3-2*b)
    return (lattice[j%m,i%n]*(1-a)+lattice[j%m,(i+1)%n]*a)*(1-b)+(lattice[(j+1)%m,i%n]*(1-a)+lattice[(j+1)%m,(i+1)%n]*a)*b
def tint(mask,r,g,b):return mask[...,None]*np.array([r,g,b])
def save(rgb):return Image.fromarray(np.clip(rgb,0,255).astype('uint8'))
v,u=np.mgrid[:h,:w].astype('f');u/=w;v/=h
a=2*np.pi*u
warp=field(u,v,9,6)
fog=sum(field(u,v,14*2**k,7*2**k)*.56**k for k in range(6))
veil=.34+.061*np.sin(3*a)+.05*np.cos(5*a)+.019*warp
cloud=np.exp(-((v-veil)/.098)**2)*np.maximum(0,1+.37*fog)
day=np.exp(-((v-.51)/.185)**2)
hue=.5+.5*np.cos(2*a+1)
rgb=tint(day,27,71,117)+[4,8,32]+tint(cloud*hue,15,67,66)+tint(cloud*(1-hue),57,12,74)
lane=.11*np.sin(2*a)+.028*np.cos(7*a)+.013*warp
rays=field(u+.015*warp,v,640,3)
for k in range(3):
    dy=v-(.265+lane+.03*k+.02*np.sin(4*a+k))
    glow=np.exp(-np.abs(dy)*np.where(dy<0,14,280))*(.72+.19*rays)*np.clip(2*hue,.12,1)
    rgb+=tint(glow,9,54,37)
rgb+=tint(np.exp(-np.abs(v-.5)*32),67,88,92)
sky=save(rgb)
d=ImageDraw.Draw(sky)
for k in range(5200):
    x,y=int(rng.integers(w)),int(rng.integers(430))
    c=tuple(map(int,rng.choice([[164,213,255],[106,140,184],[245,206,157]])))
    if k<90:
        d.line((x-1,y,x+1,y),fill=c);d.line((x,y-2,x,y+2),fill=c)
    else:d.point((x,y),fill=c)
sky.save(out/'Abyss.png')
del rgb,cloud,warp,fog
v,u=np.mgrid[:1024,:1024].astype('f')/1024
r=np.hypot(u-.5,v-.5)
a=np.arctan2(v-.5,u-.5)
ripple=sum(field(u,v,20*2**k,20*2**k)*.47**k for k in range(4))
caustic=np.exp(-abs(ripple)*5)
base=tint(np.clip(1-1.8*r,0,1),6,26,40)+[5,16,34]+tint(caustic,6,22,26)
for rr in (.056,.062,.158,.16,.203,.214,.255,.293,.388):
    base+=tint(np.exp(-np.abs(r-rr)*680)*(.72+.26*np.cos(20*a)),28,113,121)
base+=tint(np.exp(-np.abs(np.sin(a*12))*35)*np.minimum(r*5,1),19,50,62)
save(base).save(out/'Tide.png')
