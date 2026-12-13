"""Reconstruct a 24 fps Editor capture's mix from its actual gameplay events."""
from pathlib import Path
import numpy as np
from scipy.io.wavfile import read,write
from scipy.signal import resample_poly

import sys
folder=Path('Logs/OrganPreview' if '--organs' in sys.argv else 'Logs/Prologue')
events=[(int(f)*2000,n) for f,n in (line.split() for line in (folder/'cues.txt').read_text(encoding='utf-8-sig').splitlines())]
mix=np.zeros((events[-1][0],2))
def sample(name):
    sr,a=read(Path('Assets/Reef')/(name+'.wav'))
    w=a.astype(float)/32768
    if sr!=48000:w=resample_poly(w,48000,sr)
    if w.ndim==1:w=np.repeat(w[:,None],2,axis=1)
    return w
def layer(i,name,g):
    w=sample(name)
    mix[i:i+len(w)]+=w[:len(mix)-i]*g
if '--organs' not in sys.argv:layer(0,'TideScore',.84)
parts=[(i,n) for i,n in events if n in ['Hatch','Fight','Result','end']]
nursery=sample("Nursery");cursor=0
for (a,n),(b,_) in zip(parts,parts[1:]):
    if n=='Fight':
        segment=np.resize(sample('Current'),(b-a,2))
    else:
        segment=nursery[(np.arange(b-a)+cursor)%len(nursery)]
        cursor=(cursor+b-a)%len(nursery)
    tail=min(8400,len(segment))
    if tail:segment[-tail:]*=np.linspace(1,0,tail)[:,None]
    mix[a:b]+=segment*.74
for i,n in events:
    if n in ('CatchLow','CatchAir','CatchRun','Squall','Passing','Attune'):
        layer(i,n,.39)
    if n in ['heart','cast','hit','win','loss','Hatch','Change']:
        layer(i,{'Hatch':'wake','Change':'feed'}.get(n,n),.65)
write(folder/'track.wav',48000,(np.clip(mix,-1,1)*31900).astype('int16'))
