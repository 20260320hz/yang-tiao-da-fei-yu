"""The Twelve Lights. Original city, vessel and orrery meshes for Dawn."""
import Aster as A
from Cinema import *
from DawnLines import duration,dialog,base
from types import SimpleNamespace
import math
steel=C('457297'); stone=C('4d6089');amber=C('ffc165');cream=C('fff6d8')
def tower(x,y,z,shape,c,em=0,rough=2,n=8,phase=0):
    y0=np.array([k[0] for k in shape])[:,None]
    radius=np.array([k[1] for k in shape])[:,None]
    theta=phase+np.linspace(0,2*pi,n+1)[None,:]
    add(xyz(x+cos(theta)*radius,y+y0,z+sin(theta)*radius),c,em,rough)
def torus(x,y,z,r,w,c=gold,gl=1,n=90):
    u,v=grid(n,5);a=u*pi*2;b=v*pi*2
    add(xyz(x+(r+w*cos(b))*cos(a),y+w*sin(b),z+(r+w*cos(b))*sin(a)),c,gl,.35)
def build():
    rg=np.random.default_rng(433)
    A.group='Citadel'
    # A city carried by a fluted bell and nested gimbals.
    for j in range(5):
        r=3.22-.47*j
        h=.07+j*.19
        tower(0,h,0,[(-.19,r*.91),(-.11,r),(-.02,r),(.035,r*.97),(.035,0)],steel,0,2,72)
        torus(0,h-.037,0,r+.008,.017,amber,.94)
        torus(0,h-.105,0,r,.008,cyan,.56)
    tower(0,0,0,[(-3.25,.012),(-1.5,.44),(-.8,1.22),(-.44,2.47),(-.22,2.68),(-.07,3.08)],stone,0,2,48)
    for i in range(48):
        a=2*pi*i/48
        f=lambda u:xyz((.25+2.76*u**2)*cos(a),-.12-1.92*(1-u)**1.52,(.25+2.76*u**2)*sin(a))
        arc(f,.023,gold,.39,.67,12,4)
        x,z=3.01*cos(a),3.01*sin(a)
        tower(x,-.15,z,[(-rg.uniform(.23,1.54),0),(-.19,.049),(0,.11)],blue,0,.7,5)
    for j,r in enumerate([3.41,3.57,3.84,4.25]):
        torus(0,-.22+j*.13,0,r,.011+.019*(j%2),gold,.63,130)
    for j in range(240):
        a=rg.uniform(0,6.283);r=rg.uniform(.35,2.98)
        x,z=cos(a)*r,sin(a)*r
        h=.23*(3.15-r)+.055
        w=rg.uniform(.044,.142)
        b=rg.uniform(.06,.59)*(1.21-.24*r)
        if j%9==1:b*=2.26
        tower(x,h,z,[(-.28,w),(b*.75,w),(b,w*.8),(b+.042,w*.51),(b+.12,0)],stone if j%3 else steel,0,2,5,a)
        if j%3==0:torus(x,h+b*.76,z,w,.011,amber,1,8)
    for j in range(12):
        a=j*pi/6
        x,z=cos(a)*2.32,sin(a)*2.32
        tower(x,.18,z,[(0,.26),(.62,.16),(.81,.14),(1.29,.05),(1.68,0)],steel,0,2,6)
        ball([x,1.5,z],[.045,.14,.045],gold,2,.5,8)
        arc(lambda t:xyz(cos(a)*(.2+2.1*t),1.31+.72*(1-t)**3-.28*sin(pi*t),sin(a)*(.2+2.1*t)),.014,amber,.85,.44)
        arc(lambda t:xyz(cos(a)*(2.31+2*t),1.17*(1-t)**2+.16,sin(a)*(2.31+2*t)),.018,ivory,.23,.5)
    tower(0,0,0,[(.48,.62),(1.03,.53),(1.19,.34),(2.1,.24),(2.26,.47),(2.43,.31),(2.83,.045)],stone,0,2,16)
    for r,y in [(.95,1.28),(.75,1.39),(.79,2.39),(.62,2.53),(.31,2.62),(.7,-1.44),(.4,-1.9)]:
        torus(0,y,0,r,.022,amber,1.32,48)
    A.group='Beacon'
    ball([0,2.95,0],[.143,.21,.143],cream,6,.1,24)
    for j in range(3):ring([0,2.95,0],.85+.145*j,.012,amber,2,84,57*j)
    tower(0,2.96,0,[(0,.025),(.83,.008),(1.24,0)],cream,2,.5,8)
    # Courier ark: hull, suspended occupied gallery, sails, rigging, twin engines.
    A.group='Ark'
    u,v=grid(46,22)
    a=2*pi*v;w=sin(u*pi)**.61
    add(xyz((u-.5)*3.7,.14*cos(a)*w+.24*(2*u-1)**4,.39*w*sin(a)),stone,0,2)
    u,v=grid(40,10)
    add(xyz((u-.5)*2.72,.17+.111*cos(v*2*pi),(.288-.079*(2*u-1)**2)*sin(2*pi*v)),C('232044'),.01,.35)
    for j in [-1,1]:
        for y in [.165,.273]:
            arc(lambda t:xyz((t-.5)*2.7,y,j*(.289-.079*(2*t-1)**2)),.009,gold,.42,.6,22,4)
        arc(lambda t:xyz((t-.5)*3.7,.12+.21*(2*t-1)**4,j*.36*sin(pi*t)**.62),.024,gold,1,.75,36)
        for i in range(21):
            x=(i-10)*.12
            ball([x,.216,j*(.291-.043*x*x)],[.031,.041,.023],amber,1.25,.3,8)
        for k in range(3):
            u,v=grid(16,7)
            add(xyz(-.22-.26*k-1.14*u+(.15+.13*k)*sin(pi*u)*v,.04+.12*k+.21*u+.28*sin(u*pi)*v,j*(.3+.73*u)),steel,.16,.32)
        ball([-1.34,.06,.25*j],[.31,.089,.089],cyan,1.6,.5,12)
    for k in range(3):
        x=(k-1)*.77;h=[1.02,1.62,1.26][k]
        arc([[x,.15,0],[x+.11,h+.22,0]],.018,gold,.35,.5,4)
        u,v=grid(16,8)
        add(xyz(x+.11*u-.74*v*(1-u**1.4)+.087*sin(pi*u),.31+(h-.14)*u+.05*v*sin(pi*u),.24*sin(v*pi)*sin(pi*u)),ivory,.22,.15)
        arc([[x-.85,.14,0],[x+.11,h+.16,0],[x+.73,.17,0]],.008,gold,.14,.7,16,4)
    A.group='Chart'
    for r in [1.18,1.27,2.24,2.29,3.61,3.69,4.21]:
        ring([0,0,0],r,.005,gold,.22,126)
    for j in range(144):
        a=2*pi*j/144
        arc(lambda t:xyz(cos(a)*(3.71+t*(.21 if j%12==0 else .074)),sin(a)*(3.71+t*(.21 if j%12==0 else .074)),0),.008,amber,.32,.4,2,4)
    A.group='Light'
    ball([0,0,0],[.086,.086,.086],cream,8,.01,10)
    ring([0,0,0],.208,.011,amber,1.7,26)
    ring([0,0,0],.254,.007,cyan,1.3,24)
    A.group='Out'
    ring([0,0,0],.173,.009,C('ff4931'),1.23,22)
    for j in [-1,1]:
        arc([[-.09,.09*j,0],[.09,-.09*j,0]],.013,C('ff502c'),1.4,.2,2,4)
    for g in ['Citadel','Beacon','Ark','Chart','Light','Out']:va[g]=vao(g)
build()
def shot(sec):
    s=sec
    f=lambda a,b:ramp(s,a,b)
    e=lambda a,b:cut(s,a,b)
    fade=e(.22,4.82)*(1-e(88.4,90.65))
    scene=SimpleNamespace(cam=None,hide=True,whale=None,egg=None)
    items=[]
    def put(g,m):items.append((g,m))
    def city(p,r=1,lit=True):
        m=T(p,rot(y=s*1.22),r);put('Citadel',m)
        if lit:put('Beacon',m)
    def cam(a,b,theta,roll=0):
        scene.cam=(np.array(a),np.array(b),theta,roll)
    def setcam(a,b,d,v,u,angle,roll=0):
        cam(mix(a,b,u),mix(d,v,u),angle,roll)
    def ark(p,r=1,y=0):put('Ark',T(p,rot(0,y,3*sin(s)),r))
    t=3+.61*sin(s);night=1;power=1;air=.021
    if s<4.55:
        k=f(0,4.55)
        setcam([-1.3,.21,-1.14],[1.2,.78,-3.1],[.2,.13,0],[.9,.28,0],k,32,-3)
        ark([0,0,0])
        city([-3,-1,12],1.05)
        power=.54
    elif s<9.1:
        k=f(4.55,9.1)
        setcam([-.7,-.8,-4.09],[2.7,.95,-6.8],[0,1.68,0],[0,1.49,.0],k,42,4*(1-k))
        city([-.4,-2.47,0],1,False)
        put('Rift',T([.26,2.44,6.85],rot(z=3*s),.79))
        night=.94;power=.1;air=.011
    elif s<14.68:
        k=f(9.1,14.68)
        setcam([-8,4.5,-5.6],[1.5,4.9,-12.3],[0,.42,0],[0,.42,2],k,43,-7+10*k)
        for j in range(12):
            x,y,z=[(0,0,0),(-9,-1,3),(9,-1.3,3),(1,-1,11),(-5,.7,14),(10,-1,15),(-14,.6,14),(18,.54,15),(0,1,23),(-15,0,24),(15,-1,24),(-21,-1,12)][j]
            city([x,y,z],1 if j==0 else .73)
        power=.65;air=.035
        ark([-4+6*k,1,-3],.27,-30)
    elif s<21.94:
        t=.7+(s-14.68)*.51;scene.hide=False
        k=f(14.68,21.94)
        scene.whale=T([-.41+.51*k,1.19+.3*sin(k*pi),-.3],rot(4,-77+46*k,12*cos(k*5)),.74)
        if s<18.0:
            q=f(14.68,18)
            setcam([4.59,.67,3.3],[4.87,1.93,-1.6],[0,1.45,.09],[0,1.26,-.29],q,35,-8+12*q)
        else:
            q=f(18,21.94)
            setcam([2.8,2.72,-6.5],[-3.2,1.5,-10.7],[0,1.16,-.1],[0,.52,-.1],q,34+7*q,4-4*q)
        city([0,-2.48,0]);city([9,-3,8],.9);city([-9,-2.65,6],.86)
        night=1-.84*e(18.08,21.4)
        power=.77+.56*max(0,sin(s*5.55))**5;air=.012
    elif s<24.45:
        q=f(21.94,24.45)
        setcam([-3.6,1.7,-7],[-2.1,1.56,-4.3],[0,1,0],[.51,1.27,0],q,39,10*q)
        city([-1,-.9,0],1,s<23.47)
        put('Rift',T([3,2.1,4.3],rot(z=40*s),.39+1.04*q))
        power=1-e(23.1,23.46)
        night=.55+.44*q;air=.007
    elif s<29.2:
        q=f(24.45,29.2)
        setcam([1.46,-2.39,-7.2],[0,0,-8.4],[0,0,0],[0,0,0],q,62-11*q,-6+6*q)
        put('Chart',T())
        for j in range(12):
            a=pi/2+j*2*pi/12
            p=[3.01*cos(a),3.01*sin(a),0]
            off=j<11 and s>=24.68+j*.247
            put('Out' if off else 'Light',T(p,s=1 if j!=11 else 1.2+.21*sin(s*6)))
        put('Rift',T([0,0,.1],rot(z=50*s),.28+.21*q))
        night=1;air=.004
    elif s<35.32:
        q=f(29.2,35.32)
        if s<32.18:
            u=f(29.2,32.18)
            setcam([-4,2,-4],[1,.38,-2.81],[0,.37,0],[.41,.4,0],u,36,8-17*u)
        else:
            u=f(32.18,35.32)
            setcam([3.65,-.21,-1],[6,-.65,-5.5],[.26,.43,.1],[-.6,.56,1.65],u,44,6*u)
        ark([.1,.1*sin(s*3),0],.87,-8)
        put('Rift',T([-2,2,5],rot(z=17*s),.74+.79*q))
        night=.82;power=.86;air=.014
    elif s<39:
        t=3.5+f(35.32,39)*3.95;scene.hide=False;night=.68;air=.012
        fade*=1-e(38.42,39)
    elif s<52.42:
        k=f(39,52.42)
        t=27.1;night=.06+.79*e(45.4,51.5)
        scene.egg=(np.array([0,.008*sin(s*2),0]),1.)
        if s<43:
            u=f(39,43);setcam([-.69,1.81,-1.46],[.02,.64,-.86],[0,0,0],[0,0,0],u,33)
        elif s<46.71:
            u=f(43,46.71);setcam([-.02,.05,-.86],[-.53,.19,-.61],[0,0,-.127],[0,0,-.127],u,28,-11+11*u)
        else:
            u=f(46.71,52.42);setcam([.9,.21,-1.16],[.01,.014,-.86],[0,0,0],[0,0,0],u,34)
        for j in range(3):
            a=.128+.091*j
            put('Chart',T([0,-.28-.033*j,0],rot(x=90,z=s*3),a))
        fade*=e(39,39.75)
        for k0 in (51.07,51.52):
            if k0<=s<k0+.7:put('Light',T([0,0,-.24],s=.08+1.14*f(k0,k0+.7)))
    elif s<56.87:
        t=27.2+f(52.42,56.87)*3.28
        scene.egg=(np.array([0,0,0]),1)
        k=f(52.42,56.87)
        setcam([.25,.32,-.58],[-.1,-.06,-1.12],[0,0,0],[0,0,0],k,31,5*k)
        night=.84-.71*e(55.38,56.74);power=.45+1.73*e(55.4,56.6)
        fade*=1-e(56.49,56.86)
    elif s<69.14:
        t=float(np.interp(s,[56.87,60.63,63.07,66.6,67.26,69.14],[7.69,10.26,11.92,13.76,14.52,16.82]))
        scene.hide=False;night=.25+.31*e(57,61)-.56*e(66.6,67.5);air=.013
        fade*=e(56.87,57.16)
        if s<60.63:
            ark([2.41,.6,1.6],.36,-23)
        if s>=63.07:
            ark([1.01+.71*f(63,69),-.1,-.02],.24,-18)
    elif s<73.01:
        k=f(69.14,73.01);night=.55*(1-k)
        setcam([-1.98,.19,-2.16],[.6,.41,-5.1],[0,.45,.15],[.53,.64,.56],k,41,-7+12*k)
        ark([-.37+1.17*k,.48*k,.24],.78,-13)
        for j in [-1,1]:
            for i in range(9):put('Light',T([j*1.81,-.32,-2+1.3*i],s=.45))
        power=1.3
    elif s<76.84:
        k=f(73.01,76.84)
        setcam([.5,.51,-6.42],[.97,1.23,-8.27],[-.67,.98,-.2],[-.52,1.13,.18],k,33)
        ark([-1.56+2.19*k,.45+.81*k,0],.36,-26)
        city([3.21,-2,4.54],.89)
        night=0;power=.89
    elif s<84.36:
        t=float(np.interp(s,[76.84,80.35,84.36],[17.12,21.27,25.41]));scene.hide=False
        night=.04+.95*e(80.25,84.2);power=1-e(81,84)
    else:
        t=25.43+f(84.36,91)*6.2;night=.96-.28*e(86.7,88.41);power=.76+.51*e(86,88)
    scene.color=night,power,air,fade
    scene.draw=lambda draw:[draw(g,m) for g,m in items]
    return render(t,scene=scene)
from functools import lru_cache
@lru_cache(None)
def font(size):
    return ImageFont.truetype('C:/Windows/Fonts/simsun.ttc',max(10,int(H*size)))
@lru_cache(None)
def sign(line,fs):
    m=Image.new('L',(W,H//7));d=ImageDraw.Draw(m)
    d.text((W//2,H//14),line,fill=255,font=font(fs),anchor='mm',stroke_width=1 if W>900 else 0)
    return m,m.filter(ImageFilter.MaxFilter(9)).filter(ImageFilter.GaussianBlur(4))
def typeset(im,s):
    def write(line,a,b,y,sz=.048,tone=(255,248,227)):
        if not a<s<b:return
        m,dark=sign(line,sz);k=cut(s,a,a+.22)*(1-cut(s,b-.24,b))
        for mask,c in [(dark,(2,6,14)),(m,tone)]:
            im.paste(c,(0,int(y*H-H//14),W,int(y*H-H//14)+H//7),mask if k>.999 else mask.point(lambda v:v*k))
    for a,b,role,line in dialog:
        write(line,a-.115,b,.90,.048 if len(line)<16 else .043,(204,241,254) if role=='radio' else (255,248,227))
    for a,b,txt in [(5.45,8.51,'太 阳 熄 灭 后    ·    第 四 百 年'),(10.14,13.67,'余   光   海'),(24.95,27.07,'浮 城 通 讯'),(27.63,29.17,'仅 余 一 城'),(39.68,42.65,'二 十 年 前'),(57.16,59.74,'第 十 二 城    ·    现 在'),(60.8,65.9,'鲸 心 正 在 燃 尽'),(84.98,87.31,'星 鲸 重 生    ·    胚 胎 期')]:
        write(txt,a,b,.084 if a<84 else .82,.033,(255,213,149))
    write('轻敲两下，唤醒你的星鲸。',87.63,90.71,.82,.047)
    return im
if __name__=='__main__':
    base.mkdir(exist_ok=True,parents=True)
    if 'dawn' in sys.argv:
        proc=subprocess.Popen(['ffmpeg','-y','-loglevel','error','-f','rawvideo','-pix_fmt','rgb24','-s',f'{W}x{H}','-r','24','-i','-','-c:v','libx264','-crf','16','-preset','fast','-pix_fmt','yuv420p','Logs/Dawn/dawn-silent.mp4'],stdin=subprocess.PIPE)
        for i in range(duration*24):
            proc.stdin.write(typeset(shot(i/24),i/24).tobytes())
            if i%240==0:print(i/24,flush=True)
        proc.stdin.close();sys.exit(proc.wait())
    else:
        stamps=[float(v) for v in sys.argv[1:]]
        sheet=Image.new('RGB',(960,216*((len(stamps)+1)//2)))
        for i,t in enumerate(stamps):
            im=typeset(shot(t),t)
            sheet.paste(im.resize((480,216)),(480*(i%2),216*(i//2)))
        sheet.save(base/'review.jpg',quality=95)
