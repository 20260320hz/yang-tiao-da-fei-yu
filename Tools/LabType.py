"""World-space type atlas and two loopable instrumental beds for Luma Reef."""
from PIL import Image,ImageFont,ImageDraw
from pathlib import Path
import numpy as np
from scipy.io.wavfile import write
root=Path(__file__).resolve().parents[1]/'Assets/Reef'
items=[
('云羽','提高速度'),('晶甲','增强防护'),('星火','增强脉冲'),
('浮游者','预设  ·  初阶'),('守潮者','预设  ·  进阶'),('个人最佳','本地快照'),
('返回实验室','继续培养'),('再战一次','相同对手'),('唤醒新卵','保留最佳纪录'),
('回声舱   /   01','捏合一份样本'),('回声舱   /   02','选择第二份样本'),('回声舱   /   03','选择最后一份样本'),
('生长  ✦  云羽','行动加快'),('生长  ✦  晶甲','获得护盾'),('生长  ✦  星火','脉冲增强'),
('镜海    ·    试炼','捏合选择对手'),('自动对战','青色是你的伙伴'),('胜 利','已记录本场战绩'),('惜 败','试试新的培育方向'),
('远行归来','再选一份样本'),('破盾','脉冲命中'),('引潮','蓄力中'),('回响','回应成功'),('本地最佳','连胜纪录'),
('选择对手','镜海试炼'),('挑战纪录','本机最佳快照'),('外来回声','离线快照'),('继续培养','再吸收一份样本'),
('极 限','基因已饱和'),('本地战绩','本场连胜'),('影 子','上一轮的回声'),('星 海','第一章')]
img=Image.new('RGBA',(2048,2048))
d=ImageDraw.Draw(img)
for i,(name,sub) in enumerate(items):
    x=i%4*512+256;y=i//4*256+128
    c=['#8aefef','#ffda94','#ffa1a6'][i%3] if i<3 or 12<=i<=14 else '#fce3ab'
    d.rounded_rectangle((x-244,y-110,x+244,y+104),radius=35,fill=(3,13,33,221),outline=(119,172,204,182),width=3)
    d.line((x-98,y-109,x+98,y-109),fill=c,width=5)
    for j,(text,size,col,off) in enumerate([(name,55,c,-35),(sub,39,'#e2f5ff',40)]):
        font=ImageFont.truetype('C:/Windows/Fonts/msyhbd.ttc',size)
        d.text((x,y+off),text.replace('✦','·'),font=font,anchor='mm',fill=col)
img.save(root/'LabType.png')
# Seamless 16 s loops. Each note wraps its tail into the first bar.
sr=24000
for duel in [0,1]:
    data=np.zeros(16*sr)
    def note(at,m,vol,length=2.3,drum=False):
        t=np.arange(int(length*sr))/sr
        phase=2*np.pi*440*2**((m-69)/12)*t
        w=(np.sin(phase)+.31*np.sin(phase*2.005)+.17*np.sin(phase*3)) if not drum else np.sin(2*np.pi*(55*t+2*(1-np.exp(-41*t))))
        data[(round(at*sr)+np.arange(len(t)))%len(data)]+=w*vol*np.minimum(1,t*150)*np.exp(-5*t/length)*np.minimum(1,(length-t)*12)
    for j,rootNote in enumerate([38,34,41,36]):
        for k in [0,7,14,24]:note(j*4,rootNote+k,.044,5.2)
        for i,k in enumerate([24,31,38,43,45,38,31,26]):
            note(j*4+i*.5,rootNote+k,.056 if duel else .039,1.48 if duel else 3.1)
            if duel:
                note(j*4+i*.5,32,.23,.43,True)
                note(j*4+i*.5+.24,rootNote,.14,.4)
    write(root/('Current.wav' if duel else 'Nursery.wav'),sr,(np.tanh(data)*31200).astype('int16'))
