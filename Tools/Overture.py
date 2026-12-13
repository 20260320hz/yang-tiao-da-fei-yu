"""Offline score for First Light. One rendered stereo bed and a typeset dialogue atlas."""
from pathlib import Path
import numpy as np
from PIL import Image,ImageDraw,ImageFont
from scipy.signal import butter,sosfilt
from scipy.io.wavfile import write
out=Path('Assets/Reef')
rate=32000
rng=np.random.default_rng(39)
bus=np.zeros((rate*33,2))
pi=np.pi
def send(start,x,pan=0):
    a=int(start*rate)
    x=x[:len(bus)-a]
    bus[a:a+len(x)] += x[:,None]*np.sqrt([[1-pan,1+pan]])
def wave(start,duration,hz,gain,shape='pad',pan=0,end=None):
    t=np.arange(int(duration*rate))/rate
    u=t/duration
    ph=2*pi*(hz*t+((end or hz)-hz)*duration*(u**2)/2)
    if shape=='bell':
        x=(np.sin(ph)+.33*np.sin(2.002*ph)+.11*np.sin(3.98*ph))*np.exp(-u*5)*np.minimum(1,t*90)
    elif shape=='pulse':
        x=np.sin(ph+1.2*np.sin(12*t))*np.exp(-u*6)*np.minimum(1,t*36)
    else:
        x=(np.sin(ph)+.54*np.sin(ph*1.005)+.25*np.sin(ph*2.001))*np.sin(u*pi)**1.6
    send(start,gain*x,pan)
def air(start,length,lo,hi,gain,pan=0,hit=False):
    t=np.arange(int(length*rate))/rate
    x=sosfilt(butter(3,[lo,hi],fs=rate,btype='bandpass',output='sos'),rng.standard_normal(len(t)))
    env=np.sin(pi*t/length)**2 if not hit else np.minimum(1,t*32)*np.exp(-4*t/length)
    send(start,gain*env*x/(np.std(x)+1e-6),pan)
for t,freqs in [(0,[73.42,110,146.83,220,329.63]),(3,[65.41,98,196,246.94,293.66]),(6.4,[55,82.41,130.81,196]),(9.8,[46.25,69.3,92.5,185]),(12.1,[55,110,164.81,220]),(19.7,[73.42,110,220,277.18]),(23.7,[98,146.83,246.94,293.66]),(27.8,[73.42,110,220,329.63])]:
    for i,f in enumerate(freqs):wave(t,5.25,f,.09/(1+.32*i),pan=(-1)**i*.32)
for t,f in [(1,440),(1.55,659.25),(2.35,880),(4.7,587.33),(5.3,493.88),(6.1,440),(20,440),(20.55,659.25),(21.35,880),(24.1,329.63),(25,440),(26,293.66),(27.6,220)]:
    wave(t,3.4,f,.113,'bell',.34*np.sin(t))
for t in [0,4,8,11,21,25,28]:
    air(t,4,310,3200,.009,.6*np.cos(t))
for t,pan in [(0.6,-.65),(3,.65),(5,-.3),(10,-.7),(12,.55)]:
    air(t,2.8,110,720,.045,pan)
for t in [7.4,9.7,12,14]:
    wave(t,2.6,145,.17,'pad',0,42)
    air(t,2.5,55,207,.062)
for t in [11,11.65,12.25,12.78,13.21,13.59,13.85,14.1]:
    wave(t,.71,113,.22,'pulse',0,43)
for t in [14.55,15.2,16.1]:
    air(t,2.15,36,176,.22,0,True);air(t,1.12,460,6700,.07,0,True)
    wave(t,1.3,92,.48,'pulse',0,26)
for i in range(37):
    wave(21.8+i*.095,1.7,[587,659,880,988,1175,1320][i%6],.032,'bell',np.sin(i*.53)*.7)
for t in [17.9,19.65,25.4,27.2,29,30.8]:
    wave(t,.52,83,.24,'pulse',0,45);wave(t+.22,.43,78,.14,'pulse',0,49)
for delay,weight in [(.135,.17),(.327,.13),(.56,.08)]:
    n=int(delay*rate);bus[n:]+=weight*bus[:-n,::-1]
bus[-rate:]*=np.linspace(1,0,rate)[:,None]
write(str(out/'FirstLight.wav'),rate,(np.tanh(bus*1.48)*29800).astype(np.int16))
atlas=Image.new('RGB',(1024,1024),'#07192d');d=ImageDraw.Draw(atlas)
labels=['余 光 海    /    第 一 次 心 跳','你还记得我吗？','到我身后来。','没关系。我记得你。','这一次，换你保护我了。','看向胚胎，轻捏一下','它听见了你的心跳。','再捏一下  ·  重看序章']
for i,label in enumerate(labels):
    y=i*128
    f=ImageFont.truetype('C:/Windows/Fonts/msyhbd.ttc',58 if i==0 else 65)
    c='#ffda91' if i in (0,5,7) else '#ecffff'
    d.text((512,y+56),label,anchor="mm",font=f,fill=c)
    for side in (-1,1):
        x=512+side*455
        d.polygon([(x-8,y+64),(x,y+48),(x+8,y+64),(x,y+80)],fill='#f9bc6d')
atlas.save(out/'Whispers.png')
