"""Afterimage — a short, wordless first-person and third-person cut. 24fps / 144bpm."""
import sys
if 'film' in sys.argv:sys.argv.append('dawn')  # shared renderer uses the HD preset
from Dawn import *

from functools import lru_cache
ASSETS=root/'Tools/Afterimage'
LOG=root/'Logs/Afterimage'
LOG.mkdir(exist_ok=True,parents=True)
frames=672
velvet=C('161525');leather=C('211e2d');hair=C('10121c')
skin=C('dca47c');red=C('f22419');gilt=C('bb8554')
def loft(stations,c,em=.0,rough=.08,pleats=0):
    u,v=grid(len(stations)-1,36)
    x,y,z,w,d=np.array(stations)[:,:,None].transpose(1,0,2)
    a=v*2*pi
    r=1+pleats*(.33+.67*u)*cos(10*a+.28*u)
    add(xyz(x+w*r*cos(a),y,z+d*r*sin(a)),c,em,rough)
def branch(points,radii,c=leather,em=0,mt=.04,n=10):
    k=np.linspace(0,1,len(points))
    arc(points,lambda u:np.interp(u,k,radii),c,em,mt,n,10)
def limb(a,b,r0,r1,c=leather):
    a=np.array(a);b=np.array(b);d=unit(b-a)
    branch([a-d*.002,a,mix(a,b,.45),b,b+d*.003],[r0*.5,r0,r0*.67+r1*.34,r1,.0002],c)
def hand():
    # Dorsal right hand facing the camera. Separate phalanges allow index flexion.
    A.group='Reach'
    loft([(0,-.31,-.06,.062,.062),(0,-.04,0,.042,.036),(0,-.02,0,.045,.035),(0,-.012,0,.033,.029),(0,.005,0,.027,.022),(0,.034,.005,.043,.022),(0,.075,.009,.045,.018),(0,.093,.011,.032,.012),(0,.095,.013,.001,.003)],leather,.08,.1)
    for j in [-1,0,1]:
        arc(lambda t:xyz(.033*cos(2*pi*t),-.008+j*.004+.002*sin(2*pi*t+j),.029*sin(2*pi*t)),.00165,red,.71,.35,46,6)
    arc([[.028,-.008,-.017],[.092,-.011,-.05],[.134,.02,-.06],[.24,.01,-.04]],.0011,red,.9,.22,30)
    for i in range(4):
        x=-.029+.020*i
        y=.084-.006*(i==3)+.003*(i==1)
        arc([[x*.55,.013,-.018],[x*.88,.049,-.015],[x,y,-.008]],.00094,gilt,.26,.2,9)
        ball([x,y,.009],[.011,.012,.014],leather,.04)
        if i==0:continue
        length=[.08,.085,.077,.064][i];a=np.array([x,y,.009])
        for j,theta in enumerate([.62+.18*i,1.45+.21*i,2.35+.17*i]):
            b=a+length*[.46,.32,.22][j]*unit(np.array([.025*i,cos(theta),sin(theta)]))
            r=.0107-.00086*j-.00029*i
            limb(a,b,r,r*.94);ball(b,[r*.94]*3,leather,.045)
            a=b
    branch([[-.021,.022,.002],[-.046,.044,.018],[-.053,.069,.04],[-.052,.082,.057]],[.018,.015,.012,.009],leather,.04)
    ball([-.052,.082,.057],[.009]*3,leather,.04)
    A.group='Tip'
    a=np.zeros(3)
    for j,b in enumerate([[-.004,.036,.004],[-.007,.060,.013],[-.008,.078,.025]]):
        r=.0102-.001*j
        limb(a,b,r,r*.96);ball(b,[r]*3,leather,.06)
        a=b
    for j in [0,1]:
        arc(lambda t:xyz(-.004+.0103*cos(2*pi*t),.031+.003*j-.003*sin(2*pi*t),.004+.0103*sin(2*pi*t)),.001,gilt,.37,.38,28)
def keeper():
    A.group='Keeper'
    for k in [-1,1]:
        x=.11*k
        ankle=[x*1.56,.1,-.14*k];knee=[x*1.38,.51,.066-.13*k];hip=[x*.77,.93,.0]
        branch([ankle,knee,hip],[.052,.078,.104],velvet)
        branch([[ankle[0],.04,ankle[2]],[ankle[0],.18,ankle[2]],[ankle[0],.31,ankle[2]]],[.067,.058,.078],hair)
        ball([ankle[0],.055,ankle[2]+.062],[.074,.068,.153],hair)
        arm=[[.178*k,1.415,.0],[.263*k,1.153,-.053],[.3*k,.94,.061]]
        branch(arm,[.092,.071,.052],velvet)
        branch([[.238*k,1.38,-.04],[.287*k,1.15,-.1],[.344*k,.94,.024]],[.006]*3,gilt,.29)
        ball([.31*k,.88,.076],[.044,.076,.044],hair)
        for j in range(4):
            p=np.array([k*.31+j*.002,.86,.046+.018*j]);limb(p,p+[.009*k,-.067,.02],.011,.009,hair)
        for j in [0,1]:
            arc(lambda t:xyz(.3*k+.055*cos(t*2*pi),.943+.014*j,.057+.055*sin(t*2*pi)),.005,red if k==1 else gilt,.52)
    loft([(0,.58,-.24,.377,.283),(0,.76,-.114,.286,.194),(0,.98,-.012,.193,.151),(0,1.12,0,.154,.122),(0,1.34,0,.211,.14),(0,1.415,.0,.224,.109),(0,1.47,.0,.123,.08),(0,1.52,.0,.091,.079)],velvet,.012,.12,.063)
    for k in [-1,1]:
        arc([[.035*k,1.46,-.09],[.07*k,1.34,-.142],[.047*k,1.1,-.124],[.091*k,.91,-.19],[.173*k,.59,-.477]],.004,gilt,.42)
        arc([[.045*k,1.442,-.09],[.183*k,1.404,-.085],[.219*k,1.36,-.068]],.006,gilt,.5)
    arc(lambda t:xyz(.056*cos(2*pi*t),1.31+.056*sin(2*pi*t),-.151),.004,gilt,.6)
    ball([0,1.31,-.15],[.013,.032,.018],cyan,1)
    ball([0,1.58,.016],[.074,.127,.07],skin)
    ball([0,1.667,.034],[.109,.142,.111],skin)
    ball([0,1.706,-.004],[.132,.143,.135],hair)
    rg=np.random.default_rng(17)
    for j in range(85):
        a=j*2.4
        p=np.array([.11*cos(a),1.728+rg.uniform(-.085,.077),.11*sin(a)])
        d=np.array([-.075+rg.uniform(-.049,.039),.057*cos(a)-.08+rg.uniform(-.055,.073),-.03])+[.053*cos(a),0,.024*sin(a)]
        branch([p*.68+[0,.565,0],p,p+d*.61+[.014,.016,0],p+d],[.024,.024,.011,.0001],ivory if j in [4,12] else hair,.031,n=8)
    for j in range(4):
        arc(lambda t:xyz(.122*cos(t*2*pi),1.46+j*.026+.034*sin(2*pi*t+j),.117*sin(t*2*pi)),.034,C("c91316"),.17,.08,46)
    for j in [0,1]:
        A.group='Scarf'+str(j)
        u,v=grid(52,7)
        w=(.14-.061*j)*(1-.54*u)
        add(xyz(-(1.08+.27*j)*u+.055*u*sin(12*v),w*(v-.5)+.093*sin(u*8+j)*u-.12*j*u,-.29*u+.12*sin(7*u)*u+.027*sin(v*pi)),mix(C('9e0914'),red,.45+.51*sin(v*pi)),.45,.1)
    A.group='Ripples'
    ring([0,0,0],.132,.0016,amber,1.1,82)
    A.group='Ledge'
    tower(0,0,-1.92,[(-1.3,.72),(-.21,2.29),(-.11,2.42),(0,2.42),(0,0)],velvet,0,.15,76)
    for r in [1.95,2.24,2.3,2.41]:torus(0,.004,-1.92,r,.008,gilt,.53)
    for i in range(36):
        a=2*pi*i/36
        arc(lambda t:xyz((2.+t*.22)*cos(a),.004,(2.+t*.22)*sin(a)-1.92),.004,amber,.41,.35,2,4)
hand();keeper()
for g in ['Keeper','Scarf0','Scarf1','Reach','Tip','Ripples','Ledge']:va[g]=vao(g)
# Cut points in absolute frames. The first pair of knocks returns from the other side.
cuts=[0,16,32,53,76,106,121,141,162,173,195,205,218,244,258,278,306,327,340,356,377,389,405,418,429,439,450,463,486,500,512,538,559,580,621,660,672]
def phaseAt(i):
    k=np.searchsorted(cuts,i,side='right')-1
    u=(i-cuts[k])/(cuts[k+1]-cuts[k])
    return cuts[k],u
def stage(i):
    a,u=phaseAt(i)
    q=smooth(u);s=i/24
    things=[]
    def obj(g,p=(0,0,0),sc=1,R=np.eye(3),b=0):
        things.append((g,T(p,R,sc),b))
    scn=SimpleNamespace(iris=.72 if 205<=i<258 or i>=559 else 2.0,whale=None,hide=True,egg=None,cam=None,fov_focus=None)
    def cameraAt(p,d,angle,roll=0,focus=None):
        scn.cam=np.array(p),np.array(d),angle,roll
        scn.fov_focus=focus
    def city(p,r=1,lit=True):
        obj('Citadel',p,r,rot(y=s*2))
        if lit:obj('Beacon',p,r,rot(y=s*7))
    def hero():
        obj('Keeper');obj('Ledge')
        for j in range(2):
            obj('Scarf'+str(j),[-.054,1.51,-.047],1,rot(z=-7+6*sin(s*3.7+j*2)),b=-s-j*.15)
    def face(t,near,far,zoom,roll):
        scn.hide=False;scn.whale=T()
        aim=A.surface(-.793,.11,1,.036)+[0,.006,-.016]
        cameraAt(aim+unit(np.array([.81,.12,-.62]))*near,aim+[far,0,0],zoom,roll,near-.019)
    def glove(pos,tilt,bend):
        arm=T(pos,rot(-38+tilt,-22,44))
        things.append(('Reach',arm,0))
        things.append(('Tip',arm@T([-.029,.084,.009],rot(bend)),0))
    t=3.7;night=.51;power=1;fog=.014
    if a==16:
        t=5.655+.48*q;face(t,.246+.174*q,0,31,-5+10*u);night=.6
    elif a in (53,76):
        # Tracking backward from the scarf reveals one figure above the city.
        if a==53:
            cameraAt([.56+1.61*u,1.76-.45*u,-1.82-2.68*u],[.56+.5*u,1.43+.28*u,.74],41,-4+3*u)
        else:
            cameraAt([2.1+2.25*q,3.12+3.7*u,-4.78-.31*u],[1.51,1.33-1.88*u,3],49,5+19*u)
        hero()
        city([2,-1.8,7.4],1.19)
        city([-5,-1.8,10],1)
        city([9,-2.3,12],1.3)
        obj('Rift',[4.25,4.28,17],1.07,rot(z=12*s))
        night=.64
    elif a==106:
        cameraAt([.33-.33*q,-1.5+1.5*q,-6.3],[0,0,0],64-7*q,28-27*q)
        obj('Chart')
        for j in range(12):
            angle=pi/2+j*pi/6
            obj('Out' if j<min(11,i-a+1) else 'Light',[3*cos(angle),3*sin(angle),0])
        night=1;fog=.003
    elif a==141:
        cameraAt([-1.52+4.41*u,-.28-.48*u,-1.14-2.2*u],[.29,.52,.48],50,16-29*u)
        obj('Ark',R=rot(-3,-17,6))
        obj('Rift',[1.46,2.16,5],1.37,rot(z=i*1.23));night=.75
    elif a==162:
        cameraAt([0,0,-7+3.1*u],[0,0,0],48-18*q,0)
        obj('Rift',R=rot(z=i*2));night=.96
    elif a==173:
        t=6.43+.91*u;face(t,.53-.27*q,.019*(1-q),37,4-18*u);night=.18
    elif a in (205,218,559,580):
        # First-person angle. The egg and hand occupy the same space on both visits.
        past=i<500
        dt=(i-205 if past else i-559)
        pos=np.array([-.042,.018,.54])
        hit=max(exp(-((i-j)/2.3)**2) for j in [229,239,570,580])
        reach=float(smooth(dt/21))
        if not past:reach*=1-.62*float(smooth((dt-24)/31))
        wrist=mix([.218,-.228,.19],[.082,-.091,.356],reach)+hit*np.array([-.008,.002,.013])
        glove(wrist,6-7*reach,-26+48*hit)
        cameraAt([.011*sin(s*3),-.009,.001],[.014,.011,.56],37 if past else 39,4-6*reach,.485)
        t=26.51+.03*dt if past else 26.55+.028*dt
        scn.egg=pos+[0,.002*sin(.45*i),.004*hit],.62
        if past:
            obj('Chart',[0,-.152,.59],.134,rot(90,0,s*7))
        night=.18 if past else 1-.81*cut(i,596,616)
        power=1+.62*hit
        if not past:
            for j in (595,605):
                if j<=i<j+15:
                    obj('Ripples',pos+[0,0,-.123],.09+1.64*ramp(i,j,j+15))
    elif a in (278,306):
        t=2+.042*(i-278);scn.hide=False
        scn.whale=T([-.56+.94*u,1.01+.22*sin(u*pi),.33],rot(9,-66+43*u,21-32*q))
        if a==278:
            cameraAt([4.64-2.87*u,.18+.99*q,3.48-7.23*u],[0,1.41-.52*u,.48],44,-20+29*u);night=.025
        else:
            hero()
            scn.whale=T([4.15-1.23*u,3.54-.39*u,6.4],rot(-6,-42+32*u,17-19*u),1.65)
            cameraAt([-.39+.51*u,1.48+.07*u,-1.63],[1.37,1.98,2.35],48,5-6*q)
            night=.39
    elif a==340:
        t=8.64+1.52*u;scn.hide=False
        cameraAt([-.22+1.6*q,-.57,-6.54+1.63*u],[.65,1.39,2.2],50,8-14*u)
        obj('Ark',[-2.14+2.16*u,.159,2],.41,rot(y=-13))
    elif a==356:
        scn.hide=False;night=.16;t=9+.86*u
        scn.whale=T([-1.01+.26*u,1.81+.84*u,4.67+.9*u],rot(24,-111,-22+18*q),1.24)
        cameraAt([0,1.45,0],[.05,1.69,1.1],54,-6+10*q)
        scn.iris=.25
        glove([.14-.032*q,1.31+.18*q,.322+.078*u],-4-9*q,-13)
        obj('Rift',[2.98,3.08,6.97],1.04,rot(z=16*s))
    elif a in (389,405,418,429,439):
        scn.hide=False
        t=float(np.interp(i,[389,405,418,429,439,450],[10.28,12.18,13.5,14.54,15.52,16.65]))
        if a==389:cameraAt([.74,-.35,-3.9+.7*u],[.24,.46,.62],42,-27+23*q)
        if a==405:cameraAt([1.5,-1.18,-1.99-.31*u],[.76,.79,1.98],51,9-31*q)
        if a==418:cameraAt([5.27-1.52*u,1.4+.4*u,-3.51],[.68,.66,1.42],41,8-7*u)
        if a==429:cameraAt([.12+u*.22,1.54,-2.67-2.34*q],[.17,.51,1.4],45+10*q,12-13*q)
        if a==439:cameraAt([-3.28,3.17+1.24*u,-4.15],[.41,.47,1.69],52,-12-9*u)
        night=.11;power=1.37
    elif a==463:
        cameraAt([.86,.93,-7.62-.76*u],[-.32,1.04,0],34,2)
        arkpos=[-1.81+3.53*u,.54+.85*q,.7]
        obj('Ark',arkpos,.28,rot(y=-14,z=8));city([4.54,-3.1,4],.87,False)
        night=.034
    elif a==486:
        t=20.2+1.23*u;face(t,.67-.15*u,.028,27,-11)
        night=.49
    elif a==512:
        t=21.65+3.5*q;scn.hide=False
        cameraAt([-.42-.58*u,1.07+1.12*q,-2.49-3.55*q],[0,1.82,.6],40,-6+7*u)
        scn.whale=T([.54,2.05,1.65],rot(12,-35,-6-19*u),.74)
        hero();night=.52+.46*q
    scn.color=night,power,fog,1.
    scn.draw=lambda draw:[draw(*item) for item in things]
    return render(t,scene=scn)
def review(times,provider):
    sheet=Image.new('RGB',(960,216*((len(times)+1)//2)))
    for i,k in enumerate(times):
        im=provider(int(k))
        sheet.paste(im.resize((480,216)),((i%2)*480,(i//2)*216))
    sheet.save(LOG/'check.jpg',quality=96)
# Type and match cuts. Stills are held cels, never animated by stretching their pixels.
black=(8,9,15);paper=(249,239,216);carmine=(190,29,28);verm=(247,48,31)
def rim(im,x,y,r,c,wd=2):
    ImageDraw.Draw(im).ellipse((int((x-r*.45)*W),int((y-r)*H),int((x+r*.45)*W),int((y+r)*H)),outline=c,width=wd)
@lru_cache(None)
def facefont(sz,name):
    return ImageFont.truetype('C:/Windows/Fonts/'+name,int(sz*H))
def letter(im,txt,pt,sz,ink=paper,name='STZHONGS.TTF',spacing=.02):
    f=facefont(sz,name);d=ImageDraw.Draw(im)
    shift=(sz+spacing)*H
    for j,g in enumerate(txt):
        x=W*pt[0]+(j-(len(txt)-1)/2)*shift
        b=d.textbbox((0,0),g,font=f)
        d.text((round(x-.5*(b[2]+b[0])),round(H*pt[1]-.5*(b[3]+b[1]))),g,font=f,fill=ink)
def blank(c):return Image.new('RGB',(W,H),c)
@lru_cache(None)
def still(key):
    return Image.open(ASSETS/(key+'.png')).convert('RGB').resize((W,H),Image.Resampling.LANCZOS)
def pathline(im,pts,c=verm,w=.0024):
    ImageDraw.Draw(im).line([(int(x*W),int(y*H)) for x,y in pts],fill=c,width=max(1,int(w*H)))
def linepulse(im,u,y=.5,cut=False):
    x=np.linspace(0,1,700)
    f=np.zeros_like(x)+y
    if not cut:
        f+=.025*sin(x*9+5*u)
        f+=.093*exp(-abs((x-.51)*35))*sin((x-.51)*285)*sin(pi*u)
        pathline(im,zip(x,f))
    else:
        f+=.27*sin(4*x-1.92)*u+.056*sin(16*x+3*u)
        j=int(350-102*u)
        pathline(im,zip(x[:j],f[:j]))
        pathline(im,zip(x[-j:],f[-j:]))
@lru_cache(maxsize=12)
def grade(mode):
    v=np.arange(256)
    if mode=='ink':stops=[black,(9,13,24),(25,29,54),(97,121,154),paper]
    elif mode=='red':stops=[(9,4,11),(38,9,20),(176,20,23),(251,66,36),paper]
    else:stops=[(27,17,28),(95,44,39),(203,121,70),paper,(255,251,229)]
    return np.stack([np.interp(v,[0,57,110,188,255],channel) for channel in zip(*stops)],1).astype('uint8')
def makefilm(i):
    a,u=phaseAt(i)
    if a in [0,538]:
        im=blank(black)
        linepulse(im,u)
        if a==0:
            if i>3:letter(im,'叩',(.458,.393),.061)
            if i>11:letter(im,'叩',(.539,.607),.061)
    elif a==32:im=still('Look').copy()
    elif a==121:
        im=blank(carmine)
        rim(im,.5,.5,.422,(245,87,52))
        for j in range(12):
            h=j*pi/6;r=.355
            x,y=.5+.45*r*sin(h),.5-r*cos(h)
            if j==11:rim(im,x,y,.015,paper,5)
            else:
                for sg in (-1,1):pathline(im,[(x-.006,y-.014*sg),(x+.006,y+.014*sg)],black,.004)
        letter(im,'失联',(.5,.475),.176,black,spacing=.031)
        letter(im,'十一城',(.5,.668),.048,paper,spacing=.035)
    elif a==195:
        im=blank(paper)
        letter(im,'那年',(.5,.51),.09,black,spacing=.13)
        pathline(im,[(.5,.402),(.5,.615)],carmine,.004)
    elif a in (244,258):im=still('Before').copy()
    elif a==327:
        im=blank(black);linepulse(im,.34,.658)
        letter(im,'末班船',(.5,.475),.112,paper,spacing=.117)
    elif a==377:im=still('Reach').copy()
    elif a==450:
        im=blank(black);linepulse(im,u,cut=True)
    elif a==500:
        im=still('Before').copy() if i<506 else still('Reach').copy()
    elif a==621:
        im=blank(black)
        pathline(im,[(0,.53),(.303+.041*u,.53)],carmine)
        pathline(im,[(.696-.041*u,.53),(1,.53)],carmine)
        letter(im,'孵了个离谱',(.5,.492),.156,paper,spacing=.056)
        if i>628:letter(im,'回声',(.5,.676),.034,verm,spacing=.063)
    elif a==660:im=blank(black)
    else:
        im=stage(i)
        if a in (53,76):
            # Editorial type kept off the brightest part of the skyline.
            if 62<=i<101:
                d=ImageDraw.Draw(im)
                d.rectangle((.812*W,.0,.865*W,H*.448),fill=black)
                for j,txt in enumerate('第十二城'):
                    letter(im,txt,(.839,.096+.085*j),.064)
                d.rectangle((.812*W,H*.448,.865*W,H*.459),fill=carmine)
        if a==106 or a==162 or a==439 and i>445:
            im=Image.fromarray(grade('red')[np.asarray(im.convert('L'))])
        if a==205 or a==218:
            im=Image.blend(im,Image.fromarray(grade('memory')[np.asarray(im.convert('L'))]),.61)
        if a==463 and i<477:
            im=Image.blend(im,Image.fromarray(grade('memory')[np.asarray(im.convert('L'))]),.54)
        if a in (16,173,486):
            im=Image.blend(im,Image.fromarray(grade('ink')[np.asarray(im.convert('L'))]),.23)
        if a==512:
            im=Image.blend(im,blank(black),cut(i,534,538))
        if a==559:
            im=Image.blend(blank(black),im,cut(i,559,565))
    return im
if __name__=='__main__':
    if 'film' not in sys.argv:
        review(sys.argv[1:],makefilm)
    else:
        proc=subprocess.Popen(['ffmpeg','-y','-loglevel','error','-f','rawvideo','-pix_fmt','rgb24','-s',f'{W}x{H}','-r','24','-i','-','-an','-c:v','libx264','-crf','15','-preset','fast','-pix_fmt','yuv420p',str(LOG/'frames.mp4')],stdin=subprocess.PIPE)
        for i in range(frames):
            im=makefilm(i)
            proc.stdin.write(im.tobytes())
            if i%120==0:print(i,flush=True)
        proc.stdin.close();sys.exit(proc.wait())
