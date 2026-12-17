"""Offline illustrated labels for the tide garden. Indices match GardenControls.cs."""
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont
sheet=Image.new("RGBA",(2048,2048))
draw=ImageDraw.Draw(sheet)
def plate(x,y,w,text,accent,size):
    ink="#ffe0a0" if accent==1 else "#91f5df" if accent==0 else "#ffa6a2"
    draw.rounded_rectangle((x+5,y+6,x+w-6,y+121),radius=38,fill="#081931f4",outline=ink,width=3)
    draw.ellipse((x+25,y+58,x+37,y+70),fill=ink)
    draw.ellipse((x+w-37,y+58,x+w-25,y+70),fill=ink)
    face=ImageFont.truetype("C:/Windows/Fonts/msyhbd.ttc",size)
    assert draw.textlength(text,font=face)<w-84,text
    draw.text((x+w//2,y+60),text,anchor="mm",font=face,fill=ink)
buttons=["‹  返回","Ⅱ  暂停","跳过序幕","继续游戏","回到家园","重新居中","退出游戏","取消","确认退出","结束本场","立即试战","选择对手","单机天梯","精彩回放","回到结算","转动视角","重播","重新培育","确认重开","新手试战","回到引导","培养提示","收起提示","再战老对手"]
for i,label in enumerate(buttons):
    plate(i%4*512,i//4*128,512,label,2 if i in [6,8,9,18] else 1 if i in [3,10,12,13,19] else 0,57)
messages=[
"已暂停 · 看掌心，出现 Home 后捏合","退出体验？本次临时成长不会保存","退出游戏？保留最近的培养进度","中止本场？本场不计胜负",
"点一颗金色光种，或移动手指","高处练翼，低处练甲，平追蓄能","风暴来了！带它贴地站稳或飞跃","低重力   ·   趁现在去够高处的光种",
"顺着星线追光种，生长加速 5 秒","跃起捕食   ·   翼芽正在展开","迎风落地   ·   身体变得更结实","快速追逐   ·   尾部蓄能增强",
"蜕变完成  ·  左右移动手指看全身","跳进蓝环，与小鲸碰一碰","落雷锁定！交替引向两侧","点亮左右花，跳起碰高花",
"分食  ·  高低光种各一颗","回放   ·   关键一击","重新培育会替换当前伙伴，确定吗？","它正在模仿你，看看它学会了什么"]
for i,label in enumerate(messages):
    plate(i%2*1024,768+i//2*128,1024,label,1 if i>=9 else 0,49)
sheet.save(Path(__file__).resolve().parents[1]/"Assets/Reef/Garden.png")


# Half-size atlas for the roaming controls. Baked buttons use 512 x 128 cells.
sheet=Image.new("RGBA",(1024,512))
draw=ImageDraw.Draw(sheet)
for i,label in enumerate(["去海底","去天空","去溪谷","自由探索","叫它回来","去玩吧"]):
    plate(i%2*512,i//2*128,512,label,1 if i in (3,4) else 0,57)
plate(0,384,1024,"转身找伙伴  ·  点「叫它回来」集合",1,46)
sheet.save(Path(__file__).resolve().parents[1]/"Assets/Reef/Wild.png")


# Quiet encounter captions. A single draw-call per visible caption.
sheet=Image.new("RGBA",(1024,1024))
draw=ImageDraw.Draw(sheet)
for i,label in enumerate([
    "点一下伙伴  ·  它会跑来找你",
    "摸摸它的头，或再点它一下",
    "它歪着头，往你手心蹭了蹭",
    "它记住了你打招呼的节奏",
    "它在等你  ·  点点伙伴，和它碰爪",
    "它听见了，从远处跑了过来",
    "它学着你的样子，轻轻歪了歪头",
    "它又朝你靠近了一点"]):
    plate(0,128*i,1024,label,1 if i>1 else 0,47)
sheet.save(Path(__file__).resolve().parents[1]/"Assets/Reef/Bond.png")
