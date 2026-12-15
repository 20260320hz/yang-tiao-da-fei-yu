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

# Only the first clean rush per fighter. The final five require the actual
# finishing conditions. Default calls stay available for both sides.
quotes=[
    "蛋壳还没开，先把对面撞开了",
    "花开了，带冲击波的那种",
    "猫猫过弯，拒绝刹车",
    "香蕉一个急停，对面替它刹车",
    "水母撞上来了，软硬兼施",
    "对面被一座岛撞了",
    "飞毯送货上门，签收一下",
    "小太阳落地，砸了个正着",
    "插播一条紧急撞击",
    "三个头全票通过，撞！",
    "都成灰了，还在往前冲",
    "一滴血没掉，直接拿下",
    "就剩一丝血，赢了！",
    "两次以上腾空，拿下本场",
    "至少三次闪避，赢在脚下",
    "挡下三次以上，守出了胜利"
]
assert len(quotes)==16
image=Image.new("RGBA",(2048,2048))
draw=ImageDraw.Draw(image)
for side,(name,color,dark) in enumerate([("青方","#99fff3","#125e68"),("绯方","#ffb6ba","#84374f")]):
    for row,words in enumerate(quotes):
        x,y=side*1024,row*128
        win=row>=11
        ink="#ffdf8d" if win else color
        draw.rounded_rectangle((x+4,y+5,x+1019,y+122),radius=29,fill="#081831f4",outline=ink,width=3)
        draw.rounded_rectangle((x+9,y+10,x+188,y+117),radius=24,fill=dark)
        draw.polygon([(x+151,y+12),(x+226,y+12),(x+171,y+116),(x+131,y+116)],fill=dark)
        draw.text((x+97,y+38),name,font=label,anchor="mm",fill="#ffffff")
        draw.text((x+97,y+84),"获胜" if win else "冲撞",font=label,anchor="mm",fill="#ffe4a5")
        assert draw.textlength(words,font=title)<=763
        draw.text((x+608,y+60),words,font=title,anchor="mm",fill="#fff4d7")
image.save(Path(__file__).resolve().parents[1]/"Assets/Reef/Chants.png")
