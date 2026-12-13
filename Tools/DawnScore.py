"""Original time-synced cue, radio and dialogue mix. No network access."""
import numpy as np
from scipy.io.wavfile import read,write
from scipy.signal import butter,sosfilt,resample_poly
import subprocess
from DawnLines import base,dialog,duration
sr=32000;R=np.random.default_rng(2067);pi=np.pi
def arr():return np.zeros((duration*sr,2),'f')
score=arr();fx=arr();voice=arr()
def seq(d):return np.arange(round(d*sr))/sr
def filt(x,l,h):return sosfilt(butter(2,[l,h],fs=sr,btype='bandpass',output='sos'),x)
def hz(note):return 440*2**((note-69)/12)
def send(bus,a,x,g=1,p=0):
    i=round(a*sr);dst=bus[i:i+len(x)]
    if len(dst):
        p=np.asarray(p)
        dst+=x[:len(dst),None]*np.sqrt(np.stack([.5-.5*p,.5+.5*p],axis=-1))*g
def note(start,key,length,vol,pan=0,kind='string'):
    t=seq(length);u=t/length;freq=hz(key)
    phase=2*pi*freq*t
    if kind=='string':
        wave=0
        for offset in [-.003,.001,.005]:
            a=phase*(1+offset)+R.uniform(0,6.28)+.12*np.sin(2*pi*R.uniform(4,5.1)*t)
            wave+=np.sin(a)+.45*np.sin(2*a)+.18*np.sin(3*a)+.13*np.sin(5*a)
        x=wave*.66*np.sin(pi*u)**1.3
    elif kind=='brass':
        a=phase*(1+.003*np.exp(-5*u))+.13*np.sin(18*t)
        x=(np.sin(a)+.58*np.sin(2*a)+.48*np.sin(3*a)+.31*np.sin(4*a)+.22*np.sin(6*a))*np.minimum(1,t*7)*np.exp(-2.2*u)*(1-u)**.41
    elif kind=='ost':
        x=(np.sin(phase)+.43*np.sin(phase*2.007)+.21*np.sin(phase*3.016))*np.minimum(1,t*55)*np.exp(-5*u)
    elif kind=='chime':
        x=(np.sin(phase)+.21*np.sin(phase*2.003)+.12*np.sin(phase*3.01)+.06*np.sin(phase*4.91))*np.minimum(1,t*160)*np.exp(-5*u)
    send(score,start,x,vol,pan)
def rush(start,length,lo,hi,g,pan=0,decay=False):
    t=seq(length);u=t/length
    noise=filt(R.normal(size=len(t)),lo,hi)
    env=np.minimum(1,t*53)*np.exp(-u*6) if decay else np.sin(pi*u)**2
    send(fx,start,env*noise/(np.std(noise)+.00001),g,pan if np.isscalar(pan) else pan[0]*np.cos(pi*u))
def boom(a,g):
    t=seq(2.1);x=np.sin(2*pi*(39*t+7*(1-np.exp(-t*13))))+.38*np.sin(2*pi*75*t)
    send(fx,a,x*np.minimum(1,t*145)*np.exp(-3.3*t),g)
    rush(a,1.35,47,280,g*.49,0,True);rush(a,.28,500,3400,g*.21,0,True)
def knock(a,factor=.95,g=.3):
    t=seq(.49);p=t*factor*2*pi
    wave=np.sin(p*221)*np.exp(-31*t)+.7*np.sin(p*530)*np.exp(-43*t)+.35*np.sin(p*1285)*np.exp(-78*t)
    send(fx,a,wave*np.minimum(1,t*550),g,-.085)
    rush(a,.19,350,3040,.09,0,True)
def motif(a,k=0,amp=.08):
    for dt,n in [(0,69),(.55,76),(1.48,74)]:
        note(a+dt,n+k,3.35,amp,.28 if dt==0 else -.22,'chime')
# Harmonic arc built around an unresolved falling minor second, then an open fifth.
for a,b,keys,amp in [
(0,7,[26,33,50,51],.036),(4,7,[26,38,45,53],.054),(8.6,7.8,[22,41,50,57],.043),
(13.8,5.7,[24,43,48,55,64],.043),(16.9,5.2,[26,45,50,57,65,69],.051),
(21,5.3,[25,37,44,57],.058),(24.1,5.9,[22,34,41,52],.052),
(28.6,5.7,[21,33,45,50,58],.051),(32.3,5.9,[26,38,45,51],.043),
(38.8,7.1,[38,45,53,57,64],.032),(44,6.84,[34,41,50,57],.026),
(52.1,4.95,[33,45,52,62],.029),(56.34,5.84,[22,34,41,52,58],.059),
(60,5,[24,36,43,50,55,63],.054),(63.42,4.47,[21,33,45,52,58,64,70],.066),
(68.78,5.4,[26,38,45,50,57,65],.048),(72.48,5.57,[22,34,41,53,62,69],.041),
(76.53,5.88,[24,43,48,55,62],.032),(81.54,7.9,[26,45,50,57,64],.03)]:
    for i,n in enumerate(keys):note(a,n,b,amp*(1 if i<3 else .54),(-1)**i*.39)
for a,n,g in [(4.56,26,.18),(9.14,34,.127),(21.94,25,.22),(24.46,34,.155),(29.22,33,.16),(32.23,33,.184),(56.94,22,.17),(60.68,36,.15),(63.2,33,.184),(66.21,45,.19),(69.12,38,.124)]:
    note(a,n,3,g,-.32,'brass');note(a+.046,n+12,2.3,g*.63,.37,'brass')
for a,b,step,keys in [(1.65,14.4,.56,[38,45,50,45,38,51,50,45]),(21.95,35.22,.268,[38,45,51,50,38,46,45,41]),(56.9,66.99,.222,[34,41,46,53,36,43,50,55])]:
    for i,t in enumerate(np.arange(a,b,step)):
        g=.076*(.5+.67*(t-a)/(b-a))
        note(t,keys[i%8],step*2,g*(1.56 if i%4==0 else .82),.32*(-1)**i,'ost')
        if i%4==0 and a>20:boom(t,.12+.095*(t-a)/(b-a))
for a,g in [(4.53,.3),(9.08,.23),(14.64,.18),(18.05,.18),(21.94,.52),(23.49,.3),(24.5,.27),(29.22,.27),(35.34,.15),(56.92,.35),(63.1,.2),(67.21,.62),(69.12,.13),(80.81,.12)]:
    boom(a,g)
for a,b in [(0,8.1),(6,9.2),(14,8),(22,9),(28,7),(56,10),(69,10),(79,8)]:
    rush(a,b,108,1290,.023,[.72])
for a,b,g in [(3.4,1.78,.077),(8.21,1.38,.085),(13.8,1.69,.092),(17,1.64,.07),(21.1,1.28,.19),(23.65,1.28,.089),(28.35,1.63,.098),(31.59,1.23,.077),(34.32,1.3,.089),(56.18,1.55,.186),(59.89,1.38,.13),(62.3,1.23,.104),(65.54,2.9,.19),(68.95,1.95,.072),(72.2,1.54,.05),(80.48,3.86,.054)]:
    rush(a,b,58,551,g,[.72]);rush(a,b,541,4800,g*.29,[-.71])
for i in range(11):
    a=24.68+i*.247
    note(a,84-i,.41,.061,.46*np.cos(i*pi/6),'chime')
    rush(a,.14,320,5600,.041,0,True)
for a in [22.14,23.34,29.26,30.46,57.08,58.33,59.58]:
    t=seq(.85);x=np.sin(2*pi*(392*t+59*t**2))*np.sin(t*pi/.85)**2
    send(fx,a,x,.043,-.41)
for a,b in [(18.2,21.52),(35.58,38.86),(78.1,80.59),(85.7,89.4)]:
    for k in np.arange(a,b,1.32):
        for d in [0,.22]:
            t=seq(.46);send(fx,k+d,np.sin(2*pi*(80*t-46*t*t))*np.minimum(1,t*55)*np.exp(-9*t),.158)
for a in [14.74,39.38,72.93,81.65]:motif(a)
for a in [51.07,51.52,55.72,56.18,87.43,87.88]:
    knock(a,.79 if a<54 else 1.63,.35 if a<54 else .28)
    if a>54:
        note(a+.016,81,1.35,.089,0,'chime')
        note(a+.024,88,.88,.052,.31,'chime')
for i in range(35):note(80.68+.094*i,[69,74,76,81,86,88][i%6],1.48,.021,.57*np.sin(i*.74),'chime')
# Near voice, narrow-band distress channel, and child's voice, all generated locally.
for i,(a,b,role,line) in enumerate(dialog):
    rate,data=read(base/f'line{i}.wav')
    pitch={'whale':.947,'radio':.979,'child':1.184}[role]
    stretch=np.clip(len(data)/rate/(b-a-.11),.93,1.21) if role!='radio' else max(1.005,len(data)/rate/(b-a-.07))
    cmd=['ffmpeg','-loglevel','error','-i',str(base/f'line{i}.wav'),'-af',f'asetrate={int(rate*pitch)},aresample={sr},atempo={stretch/pitch}','-f','f32le','-']
    x=np.frombuffer(subprocess.check_output(cmd),dtype='f')
    if role=='radio':
        x=filt(x,295,3350);x=np.tanh(3.6*x)
        x+=R.normal(size=len(x))*.011
        rush(a-.12,.16,412,6200,.036,0,True);rush(a+len(x)/sr,.11,753,5200,.022,0,True)
    else:x=filt(x,96,9400)
    x=x*.138/max(.0001,np.mean(x*x)**.5)
    x=.76*np.tanh(x*1.56)
    send(voice,a,x,1,0)
    for lag,amp in [(.047,.074),(.105,.082),(.19,.067),(.262,.055),(.42,.041),(.63,.034),(.88,.024)]:
        if role=='radio' and lag>.1:continue
        if role=='whale' and lag>.29:continue
        if role=='child' and lag>.4:continue
        send(voice,a+lag,x,amp*.74*np.sqrt(lag+.66),R.uniform(-.72,.72))
    print(i,round(len(x)/sr,2),round(b-a,2))
    lo=round(sr*(a-.25));hi=round(sr*(b+.19))
    duck=np.minimum(1,np.minimum(np.arange(hi-lo)/(.25*sr),np.arange(hi-lo)[::-1]/(.22*sr)))
    score[lo:hi]*=(1-.39*duck[:,None])
    fx[lo:hi]*=(1-.29*duck[:,None])
for d,g in [(.119,.17),(.26,.115),(.49,.088),(.73,.062)]:
    n=int(d*sr);score[n:]+=g*score[:-n,::-1]
for bus in [score,fx]:
    i,j=int(67.73*sr),int(68.95*sr)
    bus[i:j]*=np.interp(np.linspace(0,1,j-i),[0,.12,.83,1],[1,.014,.014,1])[:,None]
mix=np.tanh((score*1.05+fx*.89+voice*1.51)*1.42)
mix[-sr*2:]*=np.linspace(1,0,sr*2)[:,None]
write(base/'dawn.wav',sr,(mix*30100).astype('int16'))
