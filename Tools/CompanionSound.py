"""Render short, non-verbal calls for close encounters. No recorded samples."""
import math as m
import struct
import wave
from pathlib import Path

OUT=Path(__file__).resolve().parents[1]/"Assets/Reef"
RATE=24000


def write(name,notes):
    y=[0.]*(int(RATE*max(t+d for t,d,*_ in notes))+1)
    tau=m.tau
    for t,d,f,end,bend,level,rumble in notes:
        p=0.
        for i in range(int(RATE*d)):
            x=i/(RATE*d)
            phase=tau*23*i/RATE
            pitch=f+(end-f)*x+(bend+4*m.sin(phase*.27))*m.sin(x*m.pi)
            p+=tau*pitch/RATE
            env=m.sin(x*m.pi)**.85*(1-.46*x)
            tone=m.sin(p)+.21*m.sin(p*2+.1)+.08*m.sin(p*3)
            y[int(t*RATE)+i]+=env*level*tone*(1+rumble*m.sin(phase))
    with wave.open(str(OUT/(name+".wav")),"wb") as dest:
        dest.setparams((1,2,RATE,0,"NONE",""))
        dest.writeframes(b"".join(struct.pack("<h",round(24500*m.tanh(a))) for a in y))


write("Hello",[(0,.17,436,633,54,.51,.12),(.14,.26,626,517,121,.52,.04)])
write("Purr",[(0,.70,127,114,26,.66,.72),(.11,.56,265,218,34,.33,.38),
              (.33,.26,485,397,38,.11,.10)])
write("Trill",[(0,.14,544,701,27,.43,.09),(.18,.08,683,721,40,.35,.09),
               (.264,.35,652,498,184,.48,.05)])
