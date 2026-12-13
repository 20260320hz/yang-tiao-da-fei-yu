"""Original instrumental loops and six short interaction signals for the reef."""
from pathlib import Path
import numpy as np
from scipy.io.wavfile import write
from scipy.signal import butter, sosfilt

out = Path(__file__).resolve().parents[1]/'Assets/Reef'
rate = 24000
rng = np.random.default_rng(1903)
pi = np.pi

def clock(seconds):
    return np.arange(round(seconds*rate))/rate

def note(m):
    return 440*2**((m-69)/12)

def shape(t, rise=.009, release=.15):
    return np.minimum(1,t/rise)*np.minimum(1,(t[-1]-t)/release)

def play(m, length, voice):
    t=clock(length)
    w=2*pi*note(m)*t
    if voice=='glass':
        return (np.sin(w+.9*np.exp(-19*t)*np.sin(2*w))+.3*np.sin(2.006*w)*np.exp(-4*t)+.16*np.sin(w*4.19)*np.exp(-11*t))*np.exp(-4.5*t/length)*shape(t,.003)
    if voice=='bow':
        s=0
        for i in [1,2,3,4,5]:
            phase=w*i+.024*i*np.sin(t*29)
            s+=(np.sin(phase)+.61*np.sin(phase*1.003)+.56*np.sin(phase*.9976))/(i**1.46)
        return s*shape(t,.26*length,.45*length)*(.53+.1*np.sin(t*3.55))
    if voice=='pluck':
        return (np.sin(w)+.27*np.sin(2*w)+.18*np.sin(3*w+.64*np.sin(w*.99)))*np.exp(-4*t/length)*shape(t,.004,.035)
    breath=sosfilt(butter(2,1600,fs=rate,output='sos'),rng.normal(size=t.size))
    phase=w+.081*np.sin(t*29)+.055*np.sin(t*19)+.24*np.sin(t*6.1)
    return (np.sin(phase)+.13*np.sin(phase*2)+.12*breath)*shape(t,.175,.33)*(1+.07*np.sin(t*4))

def drum(deep):
    t=clock(.82 if deep else .34)
    hiss=sosfilt(butter(2,1400 if deep else 3100,fs=rate,output='sos'),rng.normal(size=t.size))
    slide=2*pi*((49 if deep else 126)*t+2.9*(1-np.exp(-38*t)))
    return shape(t,.001,.065)*(np.sin(slide)*np.exp(-8.6*t)+.76*hiss*np.exp(-27*t))

def save(name,data,goal,loop=False):
    if loop:
        # Delay taps wrap in sample space so all sustained tails survive the seam.
        for seconds,amount in [(.135,.19),(.323,.138),(.563,.103),(.88,.053)]:
            data+=np.roll(data[:,::-1],round(rate*seconds),axis=0)*amount
    data-=np.mean(data,axis=0)
    data*=goal/np.sqrt(np.mean(data**2)+1e-10)
    data=.92*np.tanh(1.11*data)
    write(out/(name+'.wav'),rate,np.rint(data*32760).astype('int16'))
    print(name,'sec',len(data)/rate,'peak',round(np.max(np.abs(data)),3),'rms',round(np.sqrt(np.mean(data**2)),3))

def arrange(fight):
    beat=5/12 if fight else 5/6
    bars=24 if fight else 36
    song=np.zeros((round(rate*beat*4*bars),2))
    def mix(b,w,amp,side=0):
        at=round(b*beat*rate)%len(song)
        a=w[:,None]*amp*np.sqrt([.5-.43*side,.5+.43*side])
        n=min(len(w),len(song)-at)
        song[at:at+n]+=a[:n]
        if n<len(a):song[:len(a)-n]+=a[n:]
    def key(b,m,d,v,voice='glass',pan=0):
        mix(b,play(m,beat*d,voice),v,pan)
    # D minor, open add9 chords, climbing bass and a suspended refrain.
    pool=[(38,53,57,64,65),(34,53,57,60,65),(41,53,57,60,67),(36,52,55,62,67),
          (31,50,53,58,65),(33,52,55,60,64),(34,50,57,62,65),(36,50,55,60,64)]
    forms=[0,1,2,3,4,6,0,5,1,3,0,2,4,5,6,7,2,1,4,5,0,6,5,5] if fight else [
        0,1,2,3,4,6,0,5,1,3,0,2,4,6,5,5,0,2,3,6,4,5,0,7,1,2,4,6,0,5,6,7,4,6,7,5]
    for i,idx in enumerate(forms):
        c=pool[idx];b=i*4
        for j,p in enumerate(c[:4]):
            key(b+j*.023,p,5.5 if fight else 5.7,.26 if j==0 else .14,'bow',[-.06,-.56,.39,.7][j])
        if fight:
            quiet=12<=i<14
            for j,offset in enumerate([0,.75,1.5,2,2.5,3,3.5]):
                if quiet and j>0:continue
                key(b+offset,c[0]+[12,19,12,24,19,12,24][j],.83,.22 if j%3==0 else .136,'pluck',(-1)**j*.46)
            for j in ([0] if quiet else [0,1.5,2.75] if i%2==0 else [0,1,2.5,3.5]):
                mix(b+j,drum(True),.65 if j==0 else .39)
            if not quiet:
                for j in ([1,3,3.75] if i%4==3 else [1,3]):mix(b+j,drum(False),.18,.47 if j==1 else -.26)
                key(b+.5,c[4]+12,2.1,.098,'glass',.39)
                key(b+2,c[2]+12,1.86,.11,'bow',-.3)
            if i in [3,7,15,22]:
                for j in range(6):mix(b+2.5+.25*j,drum(False),.08+.025*j,.5*(-1)**j)
        else:
            if i%9 not in [6,7]:
                for j,offset in enumerate(([0,1.5,2.25] if i%3==0 else [.5,1.25,3] if i%3==1 else [0,2.5])):
                    key(b+offset,c[(j+i)%4+1]+(12 if j!=0 else 0),2.85,.145 if j==0 else .097,'glass',.51*np.sin(i*4+j*2))
            if 8<=i<16 or 24<=i<30:
                for j in [0,1.5,2.75]:
                    key(b+j,c[0]+12,1.16,.209,'pluck',-.26)
            if i in [3,11,19,27,34]:
                for j,off in enumerate([0,.23,.46,.69,1.15]):key(b+off,c[1+j%4]+12,2.2,.084,'glass',-.8+.35*j)
    if not fight:
        for start,pitches in [(16,[69,72,74,76,74]),(36,[72,69,67,65,64]),(66,[62,65,67,69,72]),(99,[70,69,65,64,62]),(123,[65,67,69,72,69])]:
            for j,off in enumerate([0,1.5,2,4,5.5]):
                key(start+off,pitches[j],[1.6,.73,2.26,1.66,2.4][j],.114,'air',.17*np.sin(start))
    save('Current' if fight else 'Nursery',song,.096 if fight else .065,True)

def cues():
    for i,name in enumerate(['CatchLow','CatchAir','CatchRun']):
        t=clock(.42);f=[357,672,489][i]
        p=2*pi*f*(t-.065*(1-np.exp(-11*t)))
        bubble=(np.sin(p)+.2*np.sin(1.51*p))*np.exp(-13*t)*shape(t,.003,.1)
        save(name,bubble,.065)
    t=clock(2.42)
    song=2*pi*np.cumsum(253+65*np.sin(t*2.4)+14*np.sin(t*5.34)+2*np.sin(t*28))/rate
    voice=(np.sin(song)+.31*np.sin(song*2)+.15*np.sin(song*3))*shape(t,.48,1.25)
    save('Passing',voice,.088)
    t=clock(1.65)
    air=sosfilt(butter(3,[60,1430],btype='bandpass',fs=rate,output='sos'),rng.normal(size=t.size))
    save('Squall',(air*np.exp(-2*t)+.41*np.sin(2*pi*(78*t+4*(1-np.exp(-15*t))))*np.exp(-4*t))*shape(t,.009,.41),.131)
    t=clock(1.94)
    bells=sum(np.roll(play(n,1.94,'glass'),i*3200) for i,n in enumerate([74,81,86,88]))
    save('Attune',bells*shape(t,.005,.54),.114)

if __name__=='__main__':
    arrange(False);arrange(True);cues()
