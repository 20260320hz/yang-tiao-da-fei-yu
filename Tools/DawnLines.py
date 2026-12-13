"""Timing for the offline film review. Seconds, out, speaker, spoken Chinese."""
from pathlib import Path
dialog=[
 (0.85,4.20,'child','妈妈，今天还会天亮吗？'),
 (5,8.7,'whale','四百年前，太阳熄灭了。'),
 (9.15,14.3,'whale','人类最后的十二座城，漂在这片云海上。'),
 (14.72,17.5,'whale','每座城，都有一头星鲸。'),
 (17.86,21.8,'whale','我们用自己的心跳，点亮黎明。'),
 (22.18,25.15,'radio','黑潮突破防线！沿岸各城，请回答！'),
 (25.62,28.9,'radio','十一座城，全都失去联络了！'),
 (29.32,32.14,'radio','第十二城，最后一艘撤离船迷航！'),
 (32.34,34.82,'radio','船上还有三百个孩子！'),
 (35.4,38.7,'whale','育鲸师，你还记得吗？'),
 (39.0,42.62,'whale','二十年前，你从海里捡起了我。'),
 (43,46.36,'whale','他们都说，这颗卵已经死了。'),
 (46.76,50.8,'whale','可你每天，都会在壳上轻轻敲两下。'),
 (52.53,55.6,'whale','第七天，我也敲了两下。'),
 (57,60.3,'radio','等等！再亮下去，你的心脏会停的！'),
 (60.82,62.72,'whale','你教过我的。'),
 (63.1,66.39,'whale','听见有人敲门，就要回答。'),
 (69.3,72.42,'radio','找到航道了！撤离船已脱险！'),
 (73.2,76.1,'child','妈妈，你看，天亮了！'),
 (77.22,80.87,'whale','这一次，你还能认出我吗？')]
duration=91
base=Path(__file__).resolve().parents[1]/'Logs'/'Dawn'
if __name__=='__main__':
    import os,sys
    import numpy as np
    import sherpa_onnx as sh
    from scipy.io.wavfile import write
    base.mkdir(exist_ok=True,parents=True)
    os.chdir(base.parent/'VoiceKit'/'kokoro-int8-multi-lang-v1_1')
    k=sh.OfflineTtsKokoroModelConfig(model='model.int8.onnx',voices='voices.bin',tokens='tokens.txt',data_dir='espeak-ng-data',lexicon='lexicon-zh.txt',lang='zh')
    cfg=sh.OfflineTtsConfig(model=sh.OfflineTtsModelConfig(kokoro=k,num_threads=4))
    m=sh.OfflineTts(cfg)
    print(m.num_speakers,flush=True)
    for i,(a,b,role,line) in enumerate(dialog):
        sid,rate={'whale':(30,.94),'child':(49,.97),'radio':(59,1.07)}[role]
        wav=m.generate(line,sid=sid,speed=rate)
        data=np.asarray(wav.samples)
        nz=np.where(abs(data)>.004)[0];data=data[max(0,nz[0]-1000):nz[-1]+1400]
        print(i,role,round(len(data)/wav.sample_rate,2),round(b-a,2),flush=True)
        write(base/f'line{i}.wav',wav.sample_rate,data.astype('f'))
