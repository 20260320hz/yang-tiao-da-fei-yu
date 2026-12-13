"""Offline atlas for the spatial spectator, two columns of 16 cues."""
from pathlib import Path
from PIL import Image,ImageDraw,ImageFont
image=Image.new("RGBA",(2048,2048))
draw=ImageDraw.Draw(image)
path="C:/Windows/Fonts/msyhbd.ttc"
title=ImageFont.truetype(path,49)
label=ImageFont.truetype(path,31)
lines=[
 ("开场","血条下方是剩余体力"),
 ("起飞","振翼离地，拉开高度差"),
 ("闪避","从空中避开了对手的来袭"),
 ("突进","冲撞命中，打破对手站位"),
 ("格挡","正面挡住一击，减轻伤害"),
 ("反击","抓住对手收招的空当"),
 ("命中","击中对手的支撑部位"),
 ("破翼","击中翼面，暂时削弱升力"),
 ("重击","蓄力一击命中对手"),
 ("近战","近身扫击命中"),
 ("远攻","远程攻击命中对手"),
 ("体力","体力见底，需要喘口气"),
 ("终局","击倒对手，拿下本场"),
 ("裁决","时间到，剩余生命比例领先"),
 ("平局","本场双方打成平手"),
 ("追击","击中对手，成功反超")
]
for col,(name,color) in enumerate([("青方","#74ebff"),("绯方","#ff93ae")]):
    for row,(tag,body) in enumerate(lines):
        x,y=col*1024,row*128
        draw.rounded_rectangle((x+5,y+4,x+1019,y+123),radius=24,fill="#071329eb",outline="#8696a4",width=2)
        draw.rounded_rectangle((x+9,y+8,x+196,y+119),radius=20,fill="#203451")
        draw.text((x+102,y+39),"双方" if row in (0,14) else name,font=label,anchor="mm",fill=color if row not in (0,14) else "#ffe09f")
        draw.text((x+102,y+85),tag,font=label,anchor="mm",fill="#f8d991")
        draw.text((x+602,y+60),body,font=title,anchor="mm",fill="#fff7e6")
image.save(Path(__file__).resolve().parents[1]/"Assets/Reef/Calls.png")
