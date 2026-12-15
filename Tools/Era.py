"""Atlas for the short, reversible growth loop. Run alongside Garden.py."""
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont

sheet=Image.new("RGBA",(2048,2048))
draw=ImageDraw.Draw(sheet)

def card(x,y,width,label,ink,sz):
    face=ImageFont.truetype("C:/Windows/Fonts/msyhbd.ttc",sz)
    while draw.textlength(label,font=face)>width-79:
        sz-=1
        face=ImageFont.truetype("C:/Windows/Fonts/msyhbd.ttc",sz)
    assert sz>=39,label
    draw.rounded_rectangle((x+6,y+6,x+width-6,y+121),radius=39,fill="#0a1a31f6",outline=ink,width=3)
    for xx in (29,width-29):
        draw.polygon([(x+xx,y+56),(x+xx+6,y+64),(x+xx,y+72),(x+xx-6,y+64)],fill=ink)
    draw.text((x+width//2,y+60),label,anchor="mm",font=face,fill=ink)

mint="#91f5df"
gold="#ffe2ac"
rose="#ffaba4"
buttons=["就养它","接着长大","变小一岁","长回来","化成星灰","看真身","回到身边","再来一颗"]
for i,words in enumerate(buttons):
    card(i%4*512,i//4*128,512,words,rose if i==4 else gold if i in [0,5,6] else mint,56)

captions=[
    "蛋也能上场  ·  点金果让它长大",
    "开花了！它坚持说自己是猛兽",
    "它长出了爪子，先拿草地试了试",
    "它变成了香蕉，还很有攻击性",
    "水母的第一件事，是给自己打伞",
    "小小一座珊瑚礁，正朝你跑来",
    "小飞毯甩了甩尾巴，拒绝载客",
    "长出了飞羽  ·  准备好散落一地的毛",
    "它学会了机械飞升，暂不支持关机",
    "三个头，六只手，谁都想当老大",
    "骨灰级选手  ·  它还想再打一场",
    "就这么定了  ·  保留现在的样子",
    "身体变小了，本领一点没忘",
    "继续长大  ·  点金果试试别的养法",
    "它回来了  ·  你刚刚养出过一把灰",
    "可以这样去打擂，也能试试「变小一岁」",
    "试试换个地方喂它，下一次会长成什么",
    "它还在等你  ·  再试一次金果",
    "小不点在你手边  ·  摸摸看",
    "它长大了  ·  转头看看它的身量",
    "海底的光种，会长出不同的生命",
    "它正踩着云  ·  换种高度喂它",
    "去溪谷追金果，试着把它引向两边",
    "这颗蛋拒绝破壳，决定直接上班",
    "它甩了甩灰，重新站了起来",
    "它把小爪搭上了你的指尖",
    "它想和你玩  ·  伸手接，或点一下球",
    "接住了！它要把球顶回来"]
for i,words in enumerate(captions):
    card(i%2*1024,256+i//2*128,1024,words,gold if i<=14 else mint,46)
sheet.save(Path(__file__).resolve().parents[1]/"Assets/Reef/Era.png")
