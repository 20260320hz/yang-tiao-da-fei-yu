# Original type plates and sound effects for the spatial diorama. Run in project root.
from PIL import Image,ImageDraw,ImageFont
from pathlib import Path
from math import sin,pi,exp
import wave,struct
out=Path("Assets/Reef")
atlas=Image.new("RGB",(2048,2048),"#091a32")
d=ImageDraw.Draw(atlas)
def text(x,y,s,size,col):
    f=ImageFont.truetype("C:/Windows/Fonts/msyhbd.ttc",size)
    box=f.getbbox(s)
    d.text((x-(box[0]+box[2])/2,y-(box[1]+box[3])/2),s,font=f,fill=col)
cols=["#76f4e9","#ffc367","#fc92bb","#c5acff"]
headers=[
 ("余光海  /  LUMA REEF","它为你留下一颗心。捏一下，唤醒它"),
 ("培育  01 / 03","捏选一份样本，喂给小家伙"),
 ("培育  02 / 03","再选一次，改变它的成长方向"),
 ("培育  03 / 03","最后一次融合，决定伙伴的能力"),
 ("对战室  /  选择对手","挑战投影，或与本机记录交手"),
 ("对战中  /  你的伙伴在左侧","敌人蓄力时，捏下方按钮反击"),
 ("敌方正在蓄力","现在捏下方任一按钮！"),
 ("胜利  /  它守护了你","试试另一种培养方式，或再次挑战"),
 ("惜败  /  再试一次","敌人蓄力时使用技能，效果更强"),
 ("继承  /  悬浮","行动更快，长出轻盈的鳍翼"),
 ("继承  /  包覆","生命增加，长出护甲"),
 ("继承  /  脉冲","力量提升，亮起脉冲星环"),
 ("共鸣  /  已释放","伙伴将自动完成这场对战"),
 ("护盾展开","抵挡伤害，并反弹一击"),
 ("星潮爆发","脉冲击中了对手"),
 ("它挡住了最后一道光","只剩一颗微弱的心跳")]
for i,(title,desc) in enumerate(headers):
    x=i%2*1024;y=i//2*150
    c=cols[[1,0,0,0,3,0,2,1,3,0,1,2,0,1,2,1][i]]
    d.rounded_rectangle((x+6,y+5,x+1018,y+145),46,fill="#09253c",outline=c,width=4)
    for u in (x+55,x+969):
        d.polygon([(u,y+58),(u+10,y+75),(u,y+92),(u-10,y+75)],fill=c)
    text(x+512,y+45,title,51,c)
    text(x+512,y+107,desc,39,"#f4fbff")
cards=[
 ("浮游藻","偏向悬浮  ·  加速",0),("琥珀壳","偏向包覆  ·  生命",1),("绯红星","偏向脉冲  ·  力量",2),
 ("训练幼体","预设对手  /  轻松",0),("守潮者","预设对手  /  困难",2),("最佳伙伴","本机记录  /  挑战",1),
 ("唤起护盾","仅一次  ·  反击",1),("释放脉冲","仅一次  ·  反击",2),("疾风突进","仅一次  ·  反击",0),
 ("再战一局","保留当前伙伴",0),("重新培育","回到实验室",1),("共鸣用尽","等待战斗结算",3),
 ("浮游型","攻速提升",0),("琥珀型","生命强化",1),("星焰型","力量强化",2),
 ("已封存","本机最佳记录",1),("孵化中","轻轻靠近它",0),("外来伙伴","本地导入",1),
 ("守潮者","预设强敌",3),("出战","轻捏确认",0)]
for i,(title,desc,k) in enumerate(cards):
    x=i%4*512;y=1200+i//4*160;c=cols[k]
    d.rounded_rectangle((x+6,y+5,x+505,y+154),36,fill=["#07494f","#543417","#552445","#342754"][k],outline=c,width=5)
    text(x+275,y+55,title,58,"#ffffff")
    text(x+275,y+119,desc,34,c)
    u=x+58;v=y+64
    d.polygon([(u,v-30),(u+22,v),(u,v+30),(u-22,v)],outline=c,width=6)
    d.ellipse((u-5,v-5,u+5,v+5),fill=c)
for i,word in enumerate(["得分","最佳","本机","胜场"]+list("0123456789")):
    text(64+128*i,2024,word,39,"#ffe085" if i<4 else "#ecffff")
atlas.save(out/"Console.png")
for key,notes in dict(wake=[293,440,587,880],feed=[550,825],hit=[122,74],cast=[392,493,587,784],win=[330,494,659,988],loss=[392,330,247],heart=[87,72]).items():
    with wave.open(str(out/(key+".wav")),"wb") as f:
        f.setparams((1,2,22050,0,"NONE","NONE"))
        dt=.065 if key in ("hit","feed") else .15
        buf=bytearray()
        for i in range(int(22050*(len(notes)*dt+.5))):
            value=0
            for j,n in enumerate(notes):
                t=i/22050-j*dt
                if t>=0:value+=(sin(t*n*2*pi)+.2*sin(t*n*4*pi))*min(t*160,1)*exp(-t*(13 if key=="hit" else 7))
            buf.extend(struct.pack("<h",int(value*7400)))
        f.writeframes(buf)
