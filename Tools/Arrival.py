"""Bake original encounter prompts onto the same 2:1 strip grid as the garden UI."""
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont

texts = [
    "跟上迷路的小鲸，陪它游一段", "它信任你了，继续跟着它走",
    "落雷将至！带它离开红圈", "躲开了！再避开下一道落雷",
    "带它从三朵紫花上跑过", "碰亮剩下的花，点亮整座花园",
    "旅途太远了，分给小鲸两颗光种", "再追到一颗，就够它回家了",
    "鲸影  ·  闪避能留下残影", "踏雷  ·  闪避恢复能量",
    "花火  ·  带额外能量开战", "守望  ·  开场自动防守",
    "小鲸游远了，下次靠近陪它", "雷雨过去了，下次试试横向跑",
    "花苞睡了，下次贴地带它跑", "它先走了，下次让它吃两颗光种",
    "小鲸认出了它  ·  再练振翼", "又一次踏过雷雨  ·  长尾练习",
    "花园为它盛开  ·  蓄能练习", "老朋友吃饱了  ·  护甲练习",
    "关键一幕  ·  青方振翼避开冲击", "关键一幕  ·  对手振翼避开冲击",
    "关键一幕  ·  青方挡下正面冲击", "关键一幕  ·  对手挡下正面冲击",
    "关键一幕  ·  青方追上比分", "关键一幕  ·  对手追上比分",
    "关键一幕  ·  青方近身突袭", "关键一幕  ·  对手近身突袭",
    "对手多次格挡，下次试着绕侧", "对手常冲撞，下次会侧向拉开",
    "对手常闪避，下次会贴身横扫", "对手常横扫，下次会拉开再冲"
]
assert len(texts)==32
sheet=Image.new("RGBA",(2048,2048))
draw=ImageDraw.Draw(sheet)
for j,caption in enumerate(texts):
    x,y=j%2*1024,j//2*128
    color="#ffb89b" if j in (2,3) else "#ffe7a3" if 8<=j<12 or 16<=j<20 else "#aafaf0"
    draw.rounded_rectangle((x+5,y+6,x+1018,y+121),radius=38,fill="#07162bf7",outline=color,width=3)
    for o in (39,985):
        draw.polygon([(x+o,y+48),(x+o+9,y+64),(x+o,y+80),(x+o-9,y+64)],fill=color)
    for size in range(53,39,-1):
        font=ImageFont.truetype("C:/Windows/Fonts/msyhbd.ttc",size)
        if draw.textlength(caption,font=font)<900:break
    assert draw.textlength(caption,font=font)<900
    draw.text((x+512,y+61),caption,font=font,anchor="mm",fill=color)
sheet.save(Path(__file__).resolve().parents[1]/"Assets/Reef/Arrival.png")
