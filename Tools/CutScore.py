"""Mix spatial flybys, a four-part string swell and near-field calls for the filmed cut."""
import numpy as np
from scipy.io.wavfile import read,write
from scipy.signal import butter,sosfilt,resample_poly
from pathlib import Path
rate,bed=read('Assets/Reef/FirstLight.wav')
mix=np.zeros_like(bed,dtype=float)
rnd=np.random.default_rng(457)
def lay(start,x,pan):
    a=int(start*rate)
    gain=np.stack([np.sqrt(.5-.5*pan),np.sqrt(.5+.5*pan)],axis=-1)
    mix[a:a+len(x)]+=x[:,None]*gain
def strings(a,b,notes,g):
    t=np.arange(int(rate*b))/rate
    for k,f in enumerate(notes):
        for j in range(4):
            hz=f*(1+(j-1.5)*.003)
            phase=t*hz*2*np.pi+.083*np.sin(2*np.pi*(4.5+j*.31)*t)+rnd.uniform(0,6.28)
            sig=sum(np.sin(h*phase)*(h**-1.18) for h in range(1,11))
            lay(a,g*sig*np.sin(t*np.pi/b)**1.46,(-.68+.45*j))
for a,b,notes,g in [(0,5.8,[146.83,220,293.66,440],.019),(3.2,5,[130.81,196,246.94,392],.013),(7.4,4.8,[110,164.81,220,329.63],.017),(10.5,4.12,[92.5,138.59,185,220,277.18],.024),(12.4,2.83,[110,164.81,220,329.63],.021),(20.6,5.77,[146.83,220,293.66,440],.012),(23.7,5.5,[98,146.83,196,293.66,493.88],.014),(27.53,5.28,[73.42,146.83,220,293.66,329.63],.014)]: strings(a,b,notes,g)
for a,b,g,d in [(.36,2.95,.077,1),(3.04,1.38,.039,-1),(7.22,1.14,.089,-1),(9.57,1.24,.071,1),(12.1,1.3,.071,-1),(13.39,1.24,.11,1),(14.2,.67,.2,-1),(16.2,1,.071,-1),(20.7,3.5,.024,1)]:
    t=np.arange(int(rate*b))/rate
    x=sosfilt(butter(3,[74,633],fs=rate,btype='bandpass',output='sos'),rnd.normal(size=len(t)))
    lay(a,x/x.std()*g*np.sin(np.pi*t/b)**3,d*np.tanh(7*(t/b-.5)))
for a,f,b in [(1.67,311,2.5),(5.2,411,1.7),(17.36,330,2.35),(25.1,493,1.64)]:
    t=np.arange(int(rate*b))/rate
    phi=np.cumsum(f*2*np.pi/rate*(.76+.25*np.sin(4*t/b)+.007*np.sin(26*t)))
    lay(a,.073*(np.sin(phi)+.2*np.sin(2*phi))*(np.sin(t*np.pi/b)**2),.25)
for delay,g in [(.11,.19),(.23,.14),(.38,.13),(.57,.13),(.85,.087)]:
    n=int(delay*rate);mix[n:]+=g*mix[:-n,::-1]
r,answer=read('Assets/Reef/wake.wav')
ans=resample_poly(answer.astype(float)/32768,rate,r,axis=0)
if ans.ndim==1:ans=ans[:,None]
idx=int(rate*27.7)
mix+=bed/32768.
mix[-rate:]*=np.linspace(1,0,rate)[:,None]
write('Assets/Reef/TideScore.wav',rate,(np.tanh(mix*1.18)*30500).astype('int16'))
mix[idx:idx+len(ans)]+=ans*.76
write('Logs/Cut.wav',rate,(np.tanh(mix*1.18)*30500).astype('int16'))
