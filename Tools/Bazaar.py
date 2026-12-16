"""Static labels for trade, sight gags and true-scale exhibit."""
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont
atlas=Image.new("RGBA",(2048,2048))
d=ImageDraw.Draw(atlas)
rows=[
"基因黑市","签下交易","撕掉合约","换个摊位","冲出云层","落回舞台","改个结局","微缩一下",
"星际黑市   /   赢或输都能赚一张票","可叠三张合约，撕掉不退票","已满三张，先撕一张再来","票用完啦，去陪它打一场",
"牛顿下班","永动陀螺","加班之王","借来的心脏","量子闪躲","最后一口",
"飞得高  ·  空中更难落脚","回体快  ·  防守恢复慢","残血连招快  ·  开局慢半拍","多十二点生命  ·  更重","更快闪避  ·  每次多花体力","残血近战更猛  ·  体力易空",
"连锁  ·  螺旋升天","连锁  ·  凌晨三点","连锁  ·  薛定谔的午觉","身上还没有合约","当前合约","已签下  ·  下一场开始生效",
"0 票","1 票","2 票","3 票","4 票以上","它决定自己改判",
"惨败","宇宙第一","战斗胜利","我很谦虚","今天平局","两位都是冠军",
"基因黑市  ·  两张新手票","回到档案","它偷走了结算牌","判决无效  ·  成绩不变",
"真身藏在云后  ·  点落回舞台","指尖大小  ·  点落回舞台恢复",
"月背擂台   /   低重力","深流擂台   /   当心水流","香蕉暴雨   /   留神脚下",
"月震！双脚离开地面","涡流来了，站位要变了","地面打滑，冲锋刹不住了",
"碰一个就开吃  ·  返回收起",
]
for i,s in enumerate(rows):
    x=(i%4)*512;y=i//4*84
    color=("#ffdf80" if i<8 or 24<=i<=26 or i in [37,39,41] else "#ffa994" if 18<=i<24 or i==36 else "#9af7ea")
    size=48 if i<8 else 37
    while d.textlength(s,font=(f:=ImageFont.truetype("C:/Windows/Fonts/msyhbd.ttc",size)))>475:size-=1
    d.rounded_rectangle((x+4,y+4,x+507,y+79),radius=18,fill="#10102bf9",outline=color,width=3)
    d.text((x+256,y+39),s,anchor="mm",font=f,fill=color)
atlas.save(Path(__file__).resolve().parents[1]/"Assets/Reef/Bazaar.png")
