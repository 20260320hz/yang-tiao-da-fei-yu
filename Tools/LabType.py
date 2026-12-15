"""World-space type atlas and two loopable instrumental beds for Luma Reef."""
from PIL import Image,ImageFont,ImageDraw
from pathlib import Path
import sys
root=Path(__file__).resolve().parents[1]/'Assets/Reef'
items=[
('云羽','提高速度'),('晶甲','增强防护'),('星火','增强脉冲'),
('浮游者','预设  ·  初阶'),('守潮者','预设  ·  进阶'),('个人最佳','本地快照'),
('返回实验室','继续培养'),('再战一次','相同对手'),('唤醒新卵','保留最佳纪录'),
('回声舱','轻点一份样本'),('回声舱   /   02','选择第二份样本'),('回声舱   /   03','选择最后一份样本'),
('云羽 · 生长','翼展与机动'),('晶甲 · 生长','耐力与防护'),('星火 · 生长','能量与射程'),
('镜海    ·    试炼','轻点选择对手'),('镜海 · 自由战','青星下是你的伙伴'),('胜 利','再来一局，还能赢吗'),('惜 败','它不服，还想再来'),
('对手回响','融合上局特征'),('风帆型','游走 · 变向'),('晶脊型','格挡 · 冲撞'),('星尾型','远距 · 蓄力'),('风甲型','滑翔冲撞'),
('流星型','闪避蓄能'),('镜壳型','格挡反蓄能'),('外来回声','离线快照'),('三相型','复合共鸣'),
('风晶','云羽 + 晶甲'),('流焰','云羽 + 星火'),('星珀','晶甲 + 星火'),('平 局','势均力敌')]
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
# Keep the music generator independent from the label atlas.
if "--labels-only" not in sys.argv:
    from SeaScore import arrange, cues
    arrange(False)
    arrange(True)
    cues()
