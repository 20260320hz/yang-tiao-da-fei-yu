"""Instrumental score for Thread. Synthesis and percussion only, no speech or samples."""
import numpy as np
from scipy.signal import butter,sosfilt
from scipy.io.wavfile import write
from pathlib import Path
p=Path(__file__).resolve().parents[1]/'Logs/Afterimage';p.mkdir(parents=True,exist_ok=True)
sr=48000;spf=2000
music=np.zeros((672*spf,2),'f')
rng=np.random.default_rng(37)
pi=np.pi
def time(d):return np.arange(round(sr*d))/sr
def send(frame,wave,gain,pan=0):
    i=round(frame*spf)
    buf=music[i:i+len(wave)]
    pan=np.asarray(pan)
    buf+=((wave*gain)[:,None]*np.sqrt(.5*np.stack([1-pan,1+pan],-1)))[:len(buf)]
def bp(x,a,b):return sosfilt(butter(3,[a,b],fs=sr,output="sos",btype="bandpass"),x)
def noise(t,l,h):
    a=bp(rng.normal(size=len(t)),l,h)
    return a/np.std(a)
def env(t,attack,decay):return np.minimum(1,t/attack)*np.exp(-t*decay)
def key(n):return 440*2**((n-69)/12)
def tap(f,rate=1,g=.37):
    t=time(.54)
    x=sum(amp*np.sin(2*pi*h*rate*t)*env(t,.001,dc) for h,amp,dc in [(194,1,27),(504,.68,41),(1351,.44,56),(2250,.28,108)])
    send(f,x+.31*env(t,.0005,71)*noise(t,1000,6500),g)
def pluck(f,n,g=.12,pan=.1,d=1.85):
    t=time(d)
    wave=sum(np.sin(2*pi*key(n)*k*t)*a*np.exp(-t*dc/d) for k,a,dc in [(1,1,4.6),(1.002,.4,4.6),(2.01,.46,7),(3.016,.12,10),(5.02,.09,14)])
    send(f,wave*np.minimum(1,t*345),g,pan)
def chords(f,notes,frames,g):
    t=time(frames/24);u=t*24/frames
    for i,n in enumerate(notes):
        phi=2*pi*t*key(n)
        voice=np.sin(phi+.21*np.sin(18.6*t))+.41*np.sin(phi*2.002)+.26*np.sin(phi*3.006)+.6*np.sin(phi*.994)
        send(f,voice*np.sin(pi*u)**1.25,g*(1-i*.064),(-1)**i*.54)
def bass(f,n,d,g):
    t=time(d);phase=2*pi*key(n)*t+.41*np.sin(14*t)
    wave=np.tanh(1.56*np.sin(phase)+.67*np.sin(phase*2.01)+.33*np.sin(phase*3.005))
    send(f,wave*env(t,.012,1.56/d)*np.minimum(1,(d-t)*24),g)
def rush(f,n,g,pan=.68,fr=75,to=1350):
    t=time(n/24);u=t*24/n
    x=noise(t,fr,to)+.22*noise(t,2600,7850)
    send(f,x*np.sin(pi*u)**2.7,g,pan*np.cos(u*pi))
def drum(f,g,decay=.49):
    t=time(decay*2)
    x=np.sin(2*pi*(44*t+2.9*(1-np.exp(-35*t))))+.22*np.sin(2*pi*93*t)
    send(f,x*env(t,.001,4/decay)+noise(t,510,2700)*env(t,.0005,125)*.37,g)
def tick(f,g,pan):
    t=time(.11);send(f,(.72*noise(t,5400,11340)+.4*np.sin(2*pi*t*7100))*env(t,.00045,79),g,pan)
def snare(f,g):
    t=time(.49)
    send(f,(.6*noise(t,720,8400)+.76*np.sin(2*pi*t*191)*np.exp(-t*16))*env(t,.0008,22),g)
    for i in [0,.214,.38]:send(f+i,noise(t,1590,4250)*env(t,.001,68),g*.33,.28*(-1 if i else 1))
def rupture(f,g):
    drum(f,.68*g,1.36)
    t=time(2.3)
    send(f,(noise(t,53,396)+noise(t,1300,9500)*.27)*env(t,.007,3.48),g*.23)
    for n in [28,35,40]:bass(f,n,1.18,.189*g)
def pulse(f,n,g):
    t=time(.37);w=key(n)*2*pi*t
    send(f,(np.sin(w)+.5*np.cos(2*w)+.26*np.sin(3*w+.39*np.sin(49*t)))*env(t,.007,16),g,.26*np.cos(f))
def reverse(f,n,d,g):
    t=time(d/24);u=t/(d/24)
    send(f-d,(np.sin(t*2*pi*key(n))+.52*np.sin(t*2*pi*key(n)*2.01))*u**2*np.minimum(1,(1-u)*31),g)
if __name__=="__main__":
    # A two-note knock appears twice outside the shell, twice from inside.
    for f in [4,12,229,239,570,580]:tap(f,.94,.41)
    for f in [595,605]:
        tap(f,1.57,.26);pluck(f,81 if f==595 else 88,.135,.055,2.48)
    for f,n,d,g in [(13,[26,33,50,51],56,.062),(40,[34,41,53,60],61,.049),(92,[27,39,46,57],49,.046),(135,[26,33,50,57],57,.047),(205,[50,57,64,69],41,.031),(238,[34,53,57,72],45,.047),(272,[26,50,57,65,69],59,.065),(338,[27,39,46,58],55,.067),(370,[24,36,43,55,62],42,.071),(400,[21,33,45,52,58,64],42,.071),(459,[38,45,53,64],51,.044),(499,[34,41,53,60],44,.044),(585,[26,45,50,64,69],82,.043)]:
        chords(f,n,d,g)
    for f,n in [(16,26),(53,34),(76,29),(106,27),(141,26),(163,33),(278,26),(306,34),(340,27),(356,27),(377,24),(405,33),(429,26),(621,26)]:
        bass(f,n,.72,.25)
    for f,g in [(16,1),(53,.64),(76,.79),(121,.64),(141,.77),(173,.67),(278,.95),(340,.74),(389,.76),(429,1.05),(512,.53),(621,.51)]:
        rupture(f,g)
    for start,stop in [(16,195),(278,327),(340,446)]:
        for f in range(start,stop,5):
            j=(f-start)//5
            if j%8 in [0,3,6]:drum(f,.34)
            if j%8 in [2,6]:snare(f,.135)
            tick(f+2.45,.053 if j%2 else .037,(-1)**j*.46)
            if 380<f<429 or 87<f<121:tick(f+1.28,.032,(-1)**j*.55)
            root=26 if f<75 or 143<=f<340 else 27 if f<140 or 340<=f<380 else 33
            pulse(f,root+[12,19,24,19,12,25,24,15][j%8],.142 if j%2==0 else .09)
    for j in range(11):
        tick(106+j,.071,.66*np.sin(3*j))
        pluck(106+j,87-2*j,.058,.48*np.cos(j),.167)
    for f,d,g in [(12,9,.065),(28,9,.084),(43,18,.094),(68,14,.086),(97,14,.126),(135,12,.128),(158,12,.123),(171,7,.083),(201,39,.026),(269,17,.127),(295,15,.129),(317,11,.106),(349,14,.129),(370,13,.071),(385,8,.091),(399,12,.11),(415,15,.127),(420,15,.181),(461,26,.051),(482,16,.063),(507,11,.091),(515,23,.059),(552,24,.018)]:
        rush(f,d,g)
    for f in (32,121,162,195,244,327,377,450,500,538,621):
        tick(f,.084,-.3);tick(f+.71,.056,.46)
    for f in (32,244,278,463,516,621):
        for dt,n in [(0,74),(7,81),(17,76)]:pluck(f+dt,n,.09,(-1)**dt*.48)
    for f,k,d in [(121,70,17),(195,76,23),(278,65,21),(377,81,17),(429,70,33),(538,76,17)]:
        reverse(f,k,d,.15)
    for i in range(25):pluck(512+i*.92,[69,76,81,88,86][i%5],.018,.8*np.cos(i*38),1.4)
    for f in [450,538]:
        tap(f,2.37,.117)
    for lag,g in [(.09,.095),(.214,.12),(.38,.078),(.56,.041)]:
        n=int(sr*lag);music[n:]+=g*music[:-n,::-1]
    # Deliberate holes in the rhythm, with very short fades to avoid digital clicks.
    for a,b in [(195,203),(327,337),(450,462),(538,555)]:
        r=music[a*spf:b*spf]
        r*=np.interp(np.linspace(0,1,len(r)),[0,.021,.94,1],[1,.001,.001,1])[:,None]
    music[-sr:]*=np.linspace(1,0,sr)[:,None]
    write(p/'thread.wav',sr,(np.tanh(music*1.74)*30900).astype('int16'))
