"""Procedural arena stone, sand, gilding and soft contact shadow maps."""
import numpy as np
from PIL import Image
from pathlib import Path
out = Path(__file__).resolve().parents[1]/'Assets/Reef'
rng = np.random.default_rng(8794)
def color(h):
    return np.frombuffer(bytes.fromhex(h),np.uint8).astype(np.float32)
def noise(n,size):
    return np.asarray(Image.fromarray(rng.standard_normal((n,n)).astype('f')).resize((size,size),Image.Resampling.BICUBIC))
N=1024
y,x=np.mgrid[-1:1:N*1j,-1:1:N*1j].astype('f')
r=np.hypot(x,y)
a=np.arctan2(y,x)
grit=noise(12,N)*4+noise(64,N)*4+noise(250,N)*5+noise(N,N)*9
sand=color("c3956b")+(1-r[:,:,None])*color('2b251d')+grit[:,:,None]
def ink(mask,h,f=1):
    sand[mask]+=f*(color(h)-sand[mask])
ink(r>.846,'544351',.89)
ink(r>.962,'29314b',.89)
ink((r>.873)&(r<.943),'344257',.84)
for z,w in [(.115,.004),(.175,.003),(.41,.002),(.44,.002),(.795,.003),(.81,.002),(.848,.006),(.872,.003),(.947,.003),(.96,.005)]:
    ink(abs(r-z)<w,'6d4339' if z<.83 else 'ffcf79',.58 if z<.83 else .96)
ink((r>.873)&(r<.953)&(np.cos(32*a)>.992),'171f35')
ink((r>.88)&(r<.94)&(np.abs(r-.911)<.019*(1+np.cos(32*a))),'f6bf65',.96)
ink((r>.877)&(r<.949)&(np.abs(r-.91)<.009*(1+np.cos(32*a))),'663d3b')
ink((r>.19)&(r<.70)&(np.abs(r-.195-.36*np.maximum(np.cos(8*a),0)**10)<.005),'784032',.37)
ink((r>.195)&(r<.59)&(r<.195+.36*np.maximum(np.cos(8*a),0)**10)&(np.sin(8*a)>0),'9c5932',.37)
ink(r<.073+.115*np.abs(np.cos(4*a))**10,'8f573f',.55)
ink((r>.56)&(r<.795)&(np.cos(8*a)>.999),'703c2d',.36)
ink((r>.715)&(r<.786)&(np.cos(32*a)>.958)&(np.abs(r-.752)<.42*(np.cos(32*a)-.958)),'fff0b2',.8)
sand+=grit[:,:,None]*.44
sand*=np.clip(1.1-.17*r-.11*y,.62,1.08)[:,:,None]
Image.fromarray(sand.clip(0,255).astype('uint8')).save(out/'SunCourt.png')
# Each row holds the ambient, midtone and lit faces of one building material.
stone=np.zeros((256,256,3),'f')
for k,line in enumerate([
 '231f33 57455a 97726a','302438 815d60 cb906e','754124 d6944f fff1aa','0d2942 037b92 53e4df',
 '461b36 ad3547 ff835c','603748 b67e64 f8c999','90625a d9af87 fff0cd','131221 282039 5a4053',
 'ffe1a1 fff1cc ffffff','211a32 3a3d56 767089','3a2d40 86615d f5b27b','723b26 bd5741 fa895b',
 '2c2533 503842 926053','312b47 76657e b59589','71304d d25056 fca36e','085166 1aaca8 5bebcf']):
    c=list(map(color,line.split()))
    for j in range(3):
        stone[k*16:k*16+16,:,j]=np.interp(np.arange(256),[0,142,255],[c[0][j],c[1][j],c[2][j]])
Image.fromarray(stone[::-1].astype('uint8')).save(out/'CourtStone.png')
shadow=np.zeros((128,128,4),'uint8')
shadow[:,:,:3]=[34,14,27]
shadow[:,:,3]=np.uint8(224*np.maximum(0,1-r[::8,::8]**2)**2)
Image.fromarray(shadow).save(out/'PawShade.png')
