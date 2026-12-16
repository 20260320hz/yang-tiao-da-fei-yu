"""Regenerate the offline PICO field guide with the same font as Era.py."""
from pathlib import Path
from PIL import Image,ImageDraw,ImageFont
sheet=Image.new("RGBA",(2048,2048))
draw=ImageDraw.Draw(sheet)
gold="#ffda72";sea="#8efce6";rose="#ffab9c";white="#fff7de"
def row(i,words,color=white):
    x=i%4*512;y=i//4*88
    size=47 if i<8 else 42 if i<22 else 35
    while True:
        font=ImageFont.truetype("C:/Windows/Fonts/msyhbd.ttc",size)
        if draw.textlength(words,font=font)<473:break
        size-=1
    assert size>=24,words
    if i<72 or i>=82:
        draw.rounded_rectangle((x+4,y+4,x+507,y+83),radius=20,fill="#081731f9",outline=color,width=3 if i<8 else 1)
    draw.text((x+256,y+41),words,anchor="mm",font=font,fill=color)
def rows(start,items,color=white):
    for n,label in enumerate(items):row(start+n,label,color)
rows(0,["物种档案","领取基因","失控一次","恢复原样","回去看看","融合战利品","查看战报","万物投喂"],gold)
rows(8,["进化论的漏网之鱼","血条只剩标点","还没出生就夺冠","骨灰级玩家","输得很有连续性","拼装界的祖师爷","今天先让它赢","未经批准的生命","逆风翻盘专业户","摸鱼批准官","应援团团长","和平大使","全宇宙第一名","待鉴定生物"],gold)
rows(22,["三连败。研究员先去进化了","差一口气，愣是把它赢了","蛋壳里寄来一张领奖照片","灰都扬了，还在申请出场","两连败。它已经记住这笔账","身上有至少三位对手的零件","刚输了。现在特别适合抱抱","请勿拿它当生物课教材","上次没赢，这回亲自讨了回来","你摸得越多，它越喜欢贴贴","三次挥手，全场给它当伴舞","打成了平手，先下班了","在它自己的宇宙里无人能敌","还没开打，故事由你来写"],rose)
rows(36,["怕生  ·  躲着看你，留好距离","黏人  ·  往你身边蹭，谨慎出击","记仇  ·  蓄势跺脚，爱冲锋","戏精  ·  转圈谢幕，抢先出手","稳重  ·  蹲守，偏爱拉开距离","好战  ·  小步扑击，追着对手跑"],sea)
rows(42,["原生态  ·  试试让它失控","眼球公转  ·  防守快，脚步慢","风火轮  ·  跑得快，容易冲过头","脑内开会  ·  出手快，回体慢","盆景暴走  ·  耐打，但笨重","幽灵拆分  ·  回体快，身板脆"],rose)
for n,name in enumerate(["赢一场，带走对方的基因","眼花  ·  更快防守","猫爪  ·  横扫更疼","蕉角  ·  奔跑提速","触手  ·  格挡减伤","树冠  ·  增加生命","鳐鳍  ·  长翼，回体加快","日翼  ·  长翼，更快再飞","电视  ·  加快出招","拳套  ·  冲撞更疼"]):
    row(48+n,("可得  " if n else "")+name,gold)
    row(58+n,"未融合战利品" if not n else "主基因  "+name,sea)
rows(68,["胜          负          平          ","再打一场可再次失控","战利品已长在身上","本局物种志   /   可截图留念"],white)
rows(72,list("0123456789"),gold)
draw.rectangle((0,1496,511,1583),fill=(0,0,0,0))
draw.rounded_rectangle((4,1500,507,1579),radius=22,fill="#081731ff",outline=sea,width=2)
for col,label in enumerate("胜负平"):
    draw.rectangle((63+168*col,1504,161+168*col,1574),fill=(0,0,0,0))
    draw.text((34+168*col,1537),label,font=ImageFont.truetype("C:/Windows/Fonts/msyhbd.ttc",37),anchor="mm",fill=sea)
for number in range(10):
    x=number%4*512;y=(72+number)//4*88
    draw.rectangle((x+224,y+2,x+288,y+86),fill="#081731ff")
    draw.text((x+256,y+41),str(number),anchor="mm",font=ImageFont.truetype("C:/Windows/Fonts/msyhbd.ttc",46),fill=gold)
sheet.save(Path(__file__).resolve().parents[1]/"Assets/Reef/Journal.png")
