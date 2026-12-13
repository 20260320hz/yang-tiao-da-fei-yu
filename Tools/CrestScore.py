"""15 second score for the crest cut, also used in the spatial scene."""
import ThreadScore as S
from ThreadScore import chords, drum, tap, rupture, pulse, rush, bass, tick, snare, pluck, reverse
from pathlib import Path
from scipy.io.wavfile import write
import numpy as np
track=S.music[:360*S.spf]
for a,b,keys,vol in [(0,62,[26,45,52,57],.05),(51,61,[27,39,46,58],.054),(105,43,[50,57,64,69],.05),(142,51,[34,41,53,60],.066),(181,43,[27,39,46,57,62],.064),(219,45,[26,40,45,52],.052),(268,91,[38,45,52,57,64],.046)]:
    chords(a,keys,b,vol)
for a in [0,38,57,89,146,182,221]:
    rupture(a,.96 if a in [0,146,221] else .53)
for a,b in [(0,104),(146,217)]:
    for f in range(a,b,5):
        k=(f-a)//5
        if k%8 in (0,3,6):drum(f,.43)
        if k%8==2:snare(f,.145)
        tick(f+2,.049,.53*(-1)**k)
        pulse(f,[50,57,62,64,65,64,57,53][k%8],.078)
        if k%4==0:bass(f,26 if f<89 else 29,.58,.23)
for f in [38,57,89,146,182,206,221]:rush(f-9,15,.113)
for f in [111,121]:tap(f,.87,.42)
for f,k in [(112,74),(122,81),(132,76),(185,70),(206,69)]:
    pluck(f,k,.115)
reverse(221,74,23,.18)
for f in range(224,248):
    pluck(f,[74,76,81,86,93][f%5],.015,np.cos(f)*.8,.86)
tap(249,2.55,.31)
for f,k in [(267,62),(273,69),(280,76),(287,81),(292,86),(306,93),(318,81)]:pluck(f,k,.126,.28*np.sin(f),2.1)
bass(289,38,2.3,.18)
rush(266,46,.069)
for delay,gain in [(.096,.115),(.243,.072),(.366,.045)]:
    n=round(S.sr*delay);track[n:]+=gain*track[:-n,::-1]
for a,b in [(105,111),(250,266)]:
    piece=track[a*S.spf:b*S.spf]
    piece*=np.interp(np.linspace(0,1,len(piece)),[0,.034,.96,1],[1,0,0,1])[:,None]
track[-S.sr:]*=np.linspace(1,0,S.sr)[:,None]
write(Path(__file__).resolve().parents[1]/"Assets/Reef/TideScore.wav",S.sr,(np.tanh(track*1.64)*30400).astype('int16'))
