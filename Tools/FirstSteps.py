"""One small atlas of non-interactive world prompts for the first encounter."""
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont
im=Image.new('RGBA',(1024,2048))
draw=ImageDraw.Draw(im)
rows=['指尖轻碰蛋壳，或看着蛋捏一下','拿在手里，左右逗逗它','大肥鱼，接住！','左右挥手换食物，向前推就喂它','够不到？看着食物捏一下','看，它吞下去了！','挥手或碰一下它，帮它解围','挥手再喂，碰双鳍去挑战','救到了！它记住你了','挥手能换食物，推一下喂给它']
for i,line in enumerate(rows):
    y=i*128
    color='#ffdf92' if i in (2,5,6) else '#9fffea'
    font=ImageFont.truetype('C:/Windows/Fonts/msyhbd.ttc',53)
    w=int(draw.textlength(line,font=font)/2)+54
    draw.rounded_rectangle((512-w,y+7,512+w,y+120),radius=53,fill='#101631ef',outline='#38566c',width=2)
    draw.ellipse((530-w,y+59,540-w,y+69),fill=color)
    draw.ellipse((484+w,y+59,494+w,y+69),fill=color)
    draw.text((512,y+61),line,font=font,fill=color,anchor='mm')
draw.rounded_rectangle((5,1290,507,1401),radius=28,fill='#0b243bf5',outline='#8ef3da',width=4)
draw.text((256,1343),'☰   工具栏',font=ImageFont.truetype('C:/Windows/Fonts/msyhbd.ttc',58),fill='#bbffed',anchor='mm')
im.save(Path(__file__).resolve().parents[1]/'Assets/Reef/FirstSteps.png')
