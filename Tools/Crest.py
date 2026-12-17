"""Crest: render the review film and game identity from source."""
import sys, subprocess, io
from pathlib import Path
import numpy as np
import math
from PIL import Image,ImageDraw,ImageFont
base=Path(__file__).resolve().parents[1]
out=base/'Logs/Crest'
out.mkdir(exist_ok=True,parents=True)
def vector(width):
    # Original title plate. Letterforms are typeset on a sloping, extruded baseline.
    im=Image.new('RGBA',(1840,900));d=ImageDraw.Draw(im)
    deep='#101d52';gold='#78ebff';ice='#9ff5ff';red='#4065c4'
    def star(x,y,n,r,hue):
        pts=[(x+math.cos(i*math.pi/n)*r*(1 if i%2==0 else .41),y+math.sin(i*math.pi/n)*r*(1 if i%2==0 else .41)) for i in range(n*2)]
        d.polygon(pts,fill=hue,outline=deep,width=7)
    for j,(x,y,r) in enumerate([(117,388,86),(530,216,39),(1328,156,74),(1620,582,91),(402,709,58),(1795,206,32)]):
        star(x,y,4,r,[gold,ice,red][j%3])
    # A little spouting whale looks out from the title.
    d.polygon([(1165,173),(1260,55),(1274,137),(1362,138),(1268,221),(1139,241)],fill='#5079de',outline=deep,width=17)
    d.ellipse((773,65,1204,329),fill='#497bdf',outline=deep,width=16)
    d.pieslice((790,98,1191,315),0,180,fill='#d1fbff')
    for x,y in [(885,178),(1030,159)]:
        d.ellipse((x-35,y-45,x+35,y+45),fill=deep)
        d.ellipse((x-26,y-33,x-1,y-8),fill='white')
    d.arc((937,180,982,225),5,175,fill=deep,width=10)
    for x,y in [(834,51),(904,27),(966,37)]:
        d.ellipse((x-17,y-18,x+17,y+18),fill=ice,outline=deep,width=5)
    for i,char in enumerate('养条大肥鱼'):
        slab=Image.new("RGBA",(580,610));ink=ImageDraw.Draw(slab)
        font=ImageFont.truetype('C:/Windows/Fonts/msyhbd.ttc',[363,298,311,371,366][i])
        for off,sw,tint in [(44,31,deep),(23,31,deep),(0,31,deep),(29,13,'#233c88'),(17,12,red),(0,9,deep),(0,5,gold if i>2 else '#f5fff3')]:
            ink.text((290,267+off),char,anchor='mm',font=font,fill=tint,stroke_width=sw,stroke_fill=tint)
        slab=slab.rotate([11,-7,5,9,-8][i],resample=Image.Resampling.BICUBIC)
        im.alpha_composite(slab,([273,574,855,1160,1500][i]-290,[474,447,452,404,374][i]-267))
    d.rounded_rectangle((559,700,1333,817),58,fill=deep,outline=ice,width=7)
    d.text((947,752),'C H U B B Y   F I S H',anchor='mm',fill=ice,font=ImageFont.truetype('C:/Windows/Fonts/arialbd.ttf',48))
    star(1603,254,4,75,'#fffce7')
    buf=io.BytesIO();im.resize((width,round(width*900/1840)),Image.Resampling.LANCZOS).save(buf,'PNG')
    return buf.getvalue()
def atlas():
    # An 8:1 strip on an existing world-space mesh. Rows 0-3 are one continuous logo.
    img=Image.new("RGBA",(2048,2048))
    logo=Image.open(io.BytesIO(vector(1760)))
    img.paste(logo,((2048-logo.width)//2,(1024-logo.height)//2))
    d=ImageDraw.Draw(img)
    for j,text in enumerate(["碰一碰，唤醒小鱼","唤醒小鱼","它记住你了","看向它，捏合召回"]):
        y=1152+256*j
        font=ImageFont.truetype("C:/Windows/Fonts/msyhbd.ttc",79)
        d.rounded_rectangle((441,y-88,1607,y+88),radius=88,fill=(5,11,30,216),outline='#88b3cd',width=3)
        if j==0:
            d.text((1024,y-38),text,font=ImageFont.truetype("C:/Windows/Fonts/msyhbd.ttc",71),anchor="mm",fill="#fff7d9")
            d.text((1024,y+41),"也可低头对准此处，等进度充满",font=ImageFont.truetype("C:/Windows/Fonts/msyhbd.ttc",51),anchor="mm",fill="#bfefff")
        else:
            d.text((1024,y-4),text,font=font,anchor="mm",fill="#fff7d9")
        for x in [537,1511]:d.polygon([(x-11,y),(x,y-23),(x+11,y),(x,y+23)],fill="#ffcb71")
    img.save(base/'Assets/Reef/Whispers.png')
    (out/'Hatch.png').write_bytes(vector(2400))
if __name__=='__main__':
    atlas()
    if 'keeper' in sys.argv:
        from Thread import A
        A.export('Keeper.meshbin','Keeper.png',['Keeper','Scarf0','Scarf1','Ledge'])
    if 'film' not in sys.argv:sys.exit()
    from Thread import makefilm,W,H
    # No returns to any camera setup. Fractional frame numbers resample 3D transforms.
    shots=[(0,38,53,76),(38,57,121,141),(57,89,141,162),(89,111,173,195),(111,146,244,278),
           (146,182,278,306),(182,206,356,377),(206,221,377,389),(221,249,429,439),(249,266,450,463)]
    markimg=Image.open(io.BytesIO(vector(1032)))
    rng=np.random.default_rng(32)
    stars=rng.uniform([0,0,0],[6.283,1,1],(360,3))
    Y,X=np.mgrid[-1:1:H*1j,-1:1:W*1j]
    glow=np.exp(-3.1*(X**2*1.63+Y**2))
    bg=Image.fromarray((np.array([3,6,15])+glow[:,:,None]*[9,20,39]).astype('uint8'))
    def shot(i):
        for start,stop,x,y in shots:
            if start<=i<stop:return makefilm(x+(i-start)*(y-x)/(stop-start))
        im=bg.copy();d=ImageDraw.Draw(im)
        u=min(1,(i-266)/26);v=(i-266)/94
        for a,z,p in stars:
            r=z**.46*(1-(1-u)**2)*1110+v*52
            x=W*.5+np.cos(a)*r;y=H*.5+np.sin(a)*r*.63
            length=(1-u)**3*85*z+1
            br=(.4+p*.6)*(.6+.4*np.cos(a*6+6*v))*(1-.82*u)
            d.line((x,y,x+np.cos(a)*length,y+np.sin(a)*length*.63),fill=tuple(int(b*br) for b in [252,214,148]),width=1+int(p*2))
        if i>=279:
            full=im.copy()
            full.paste(markimg,((W-markimg.width)//2,(H-markimg.height)//2),markimg)
            im=Image.blend(im,full,min(1,(i-279)/12))
        if i>352:im=Image.blend(im,Image.new("RGB",(W,H),(4,9,18)),(i-352)/8)
        return im
    proc=subprocess.Popen(['ffmpeg','-y','-loglevel','error','-f','rawvideo','-pix_fmt','rgb24','-s',f'{W}x{H}','-r','24','-i','-','-i',str(base/'Assets/Reef/TideScore.wav'),'-c:v','libx264','-crf','15','-preset','fast','-pix_fmt','yuv420p','-c:a','aac','-b:a','256k','-movflags','+faststart',str(out/'Crest.mp4')],stdin=subprocess.PIPE)
    for i in range(360):
        proc.stdin.write(shot(i).tobytes())
    proc.stdin.close()
    sys.exit(proc.wait())
