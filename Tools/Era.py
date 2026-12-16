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
buttons=["就养它","接着长大","变小一岁","长回来","化成星灰","看真身","回到身边","接太阳"]
for i,words in enumerate(buttons):
    card(i%4*512,i//4*128,512,words,rose if i==4 else gold if i in [0,5,6] else mint,56)

captions=[
    "点奇物立刻破壳  ·  喂金果慢慢养",
    "日食开花了，它在偷看你",
    "它长出了爪子，先拿草地试了试",
    "香蕉穿上了球鞋，谁也追不上",
    "水母宣布，今晚接管地心引力",
    "它背着一片森林，正在路过你",
    "小飞毯甩了甩尾巴，拒绝载客",
    "一轮小太阳，扑棱着飞起来了",
    "摸摸这台电视，看看它在播什么",
    "三个头，六只手，谁都想当老大",
    "骨灰级选手  ·  它还想再打一场",
    "就这么定了  ·  保留现在的样子",
    "身体变小了，本领一点没忘",
    "继续长大  ·  点金果试试别的养法",
    "它回来了  ·  你刚刚养出过一把灰",
    "可以这样去打擂，也能试试「变小一岁」",
    "试试换个地方喂它，下一次会长成什么",
    "吃掉奇物  ·  下一次蜕变会记住它",
    "抬手把它抛上天  ·  也可以点它",
    "左右挥手带它跳  ·  点它收回来",
    "还差两次，就能拐走一颗小太阳",
    "最后一下  ·  小太阳戴好墨镜了",
    "三日同天  ·  你们把天空掏空了",
    "这颗蛋拒绝破壳，决定直接上班",
    "小太阳被你拐走了  ·  回去看看",
    "它在你指尖  ·  轻轻往上抛",
    "它想和你玩  ·  伸手接，或点一下球",
    "接住了！它要把球顶回来"]
for i,words in enumerate(captions):
    card(i%2*1024,256+i//2*128,1024,words,gold if i<=14 else mint,46)
sheet.save(Path(__file__).resolve().parents[1]/"Assets/Reef/Era.png")
sheet=Image.new("RGBA",(1024,512))
draw=ImageDraw.Draw(sheet)
card(0,0,512,"全场起跳",gold,56)
for i,words in enumerate(["它们在学你  ·  再挥一次手","全场准备  ·  再来一次！","地心引力  ·  今天请假"]):
    card(0,128*(i+1),1024,words,(mint,gold,rose)[i],46)
sheet.save(Path(__file__).resolve().parents[1]/"Assets/Reef/Thunder.png")
sheet=Image.new("RGBA",(1024,1024))
draw=ImageDraw.Draw(sheet)
card(0,0,512,"击个掌",gold,56)
card(512,0,512,"抱一下",rose,56)
words=["这一场的掌声  ·  它分你一半","它冲向你，比刚才冲刺还快","它等的就是你这一下",
       "它在你手心里，偷偷缓了口气","没赢  ·  但你伸手了","蹭够了  ·  它想再试一次",
       "平局  ·  这一抱算你们赢"]
for i,line in enumerate(words):
    card(0,128*(i+1),1024,line,(gold if i<3 else rose),46)
sheet.save(Path(__file__).resolve().parents[1]/"Assets/Reef/Homecoming.png")
sheet=Image.new("RGBA",(1024,2048))
draw=ImageDraw.Draw(sheet)
for i,line in enumerate([
    "再吃一件不同的奇物  ·  马上混搭",
    "开了两只花眼  ·  一起偷看你",
    "长出猫爪  ·  它想接管你的沙发",
    "长出香蕉角  ·  天然回旋镖",
    "水母灯笼  ·  今晚它值夜班",
    "后背长树了  ·  自带两座公园",
    "飞毯双翼  ·  地板开始羡慕它",
    "小太阳成双  ·  今天没有阴面",
    "两台小电视  ·  左右不同频道",
    "又长两只拳头  ·  谁在偷偷练功",
    "连吃同一种  ·  下次试试混搭"
]):
    card(0,i*128,1024,line,gold if i==0 else mint,46)
sheet.save(Path(__file__).resolve().parents[1]/"Assets/Reef/Mixed.png")
