"""Director's cut, real 3D camera, rendered from the same Aster geometry used in Unity."""
from Aster import *
from PIL import ImageDraw,ImageFont,ImageFilter
import moderngl as gl,sys,subprocess
ctx=gl.create_standalone_context()
W,H=(1920,864) if 'dawn' in sys.argv else (2560,1152) if 'render' in sys.argv else (1600,720) if 'orbit' in sys.argv else (880,396)
def shader(v,f):return ctx.program(vertex_shader='#version 330\n'+v,fragment_shader='#version 330\n'+f)
screen='''in vec2 xy;out vec2 uv;
void main(){uv=.5+.5*xy;gl_Position=vec4(xy,0,1);}'''
common='''uniform vec3 eye; uniform mat3 basis; uniform float focal,t,flash,eclipse;
uniform sampler2D dome;uniform float night,lights,airdepth;
vec3 sky(vec3 d){
    d=normalize(d);
    vec2 q=vec2(.273+atan(d.x,d.z)*.15915494+.14*smoothstep(19.,26.,t),.505-asin(d.y)*.31831);
    vec3 c=textureLod(dome,q,0.).rgb;float seam=min(fract(q.x),1.-fract(q.x));c=mix(textureLod(dome,vec2(.001,q.y),0.).rgb*.5+textureLod(dome,vec2(.999,q.y),0.).rgb*.5,c,smoothstep(.0,.05,seam));
    c=pow(c,vec3(2.1));
    c*=mix(vec3(.82,.86,.94),vec3(.79,.096,.22),eclipse);
    c+=vec3(2.1,.72,.26)*pow(max(0.,dot(d,normalize(vec3(-.27,.014,1)))),190.)*(1.-eclipse);
    return mix(c,vec3(.018,.037,.085)*dot(c,vec3(.22,.51,.27))+c*vec3(.008,.02,.061),night);
}
vec4 project(vec3 world){
    vec3 p=(world-eye)*basis;
    return vec4(p.xy*focal*vec2(.45,1.),p.z*1.001-.04,p.z);
}'''
sky=shader(screen,common+'''in vec2 uv;out vec4 o;
void main(){ vec3 ray=basis*vec3((uv-.5)*2.*vec2(2.222222,1.),focal);o=vec4(sky(ray),65.); }''')
model=shader(common+'''in vec3 pos,nor,col,mt;uniform mat4 model;uniform float bend;
out vec3 P,N,C;out vec2 M;
void main(){
vec3 v=pos;
if(bend<0.){
 float w=-v.x;
 v.y+=.14*w*sin(8.*w+7.*bend);
 v.z+=.119*w*sin(5.*w+5.*bend);
}
float s=max(0.,v.z-.36);
v.x+=max(0.,bend)*s*.14*sin(3.*t-s*1.34);
v.y+=max(0.,bend)*s*.126*cos(t*2.6-s*1.54)+max(0.,bend)*pow(abs(v.x),1.7)*.051*sin(t*3.-abs(v.x)*1.8);
P=(model*vec4(v,1.)).xyz;N=mat3(model)*nor;C=col;M=mt.xy;
gl_Position=project(P);}''',common+'''in vec3 P,N,C;in vec2 M;out vec4 o;
uniform float loss;
float hash(vec3 p){p=fract(p*.1031);p+=dot(p,p.yzx+33.33);return fract((p.x+p.y)*p.z);}
void main(){
vec3 n=normalize(N),v=normalize(eye-P);if(dot(n,v)<0.)n=-n;
vec3 l=normalize(vec3(-.49,.58,.76));float d=dot(n,l);
float fres=pow(1.-clamp(dot(n,v),0.,1.),3.);
vec3 tint=mix(vec3(1.45,.87,.52),vec3(1.85,.22,.08),eclipse);
vec3 base=pow(C,vec3(2.12));
float highlight=pow(max(dot(n,normalize(l+v)),0.),44.);
vec3 spec=sky(reflect(-v,n));
float metal=M.y;
vec3 lit=(.21+.15*n.y)*vec3(.32,.6,1.3)+tint*(.18*max(d,0.)+.73*smoothstep(-.1,.15,d)) + vec3(.31,.44,.55)*max(0.,dot(n,normalize(vec3(1,.45,-.38))));
vec3 light=base*(lit+M.x*1.45)+(.04+.38*metal)*spec*(.5+1.7*base);
light+=tint*(highlight*(.35+metal)+fres*(.075+.69*max(0.,d)));
light+=vec3(.15,.65,1.)*fres*.47;
light+=flash*(.02+.56*max(0.,dot(n,normalize(vec3(.4,.2,1.)))))*vec3(1.8,1.1,.61);
float dis=hash(floor(P*43.));if(dis<loss)discard;
if(loss>0.)light+=vec3(.99,.48,.19)*smoothstep(0.,.6,loss);
float distance=length(eye-P);
if(M.y>1.5){
 float id=M.y;
 vec2 q=vec2((P.x+P.z)*27.,P.y*51.);
 float windows=step(.49,hash(vec3(floor(q),.01)))*step(.43,fract(q.x))*step(.5,fract(q.y))*step(.75,1.-abs(n.y));
 vec3 face=base*(.06+max(0.,d)*.44)+spec*.11;
 light=face+windows*vec3(1.4,.68,.18)*lights;
} else if(airdepth>0.){
 light*=mix(vec3(1.),vec3(.27,.4,.64),night*.8);
 light+=base*M.x*lights*.72;
}
if(airdepth>0.){
 float fog=1.-exp(-airdepth*distance);
 light=mix(light,mix(vec3(.19,.28,.47),vec3(.012,.033,.072),night),fog);
 o=vec4(light,distance);return;
}
if(M.y<.01 && M.x<.01)light*=.14; o=vec4(mix(light,vec3(.17,.24,.42),1.-exp(-.012*distance)),distance);
}''')
dust=shader(common+'''in vec3 pos,col;in float size;
out vec3 v;out float dep;
void main(){gl_Position=project(pos);gl_PointSize=clamp(size*focal/gl_Position.w,1.,190.);
v=col;dep=gl_Position.w;}''','''in vec3 v;in float dep;out vec4 o;
void main(){vec2 p=gl_PointCoord-.5;float r=dot(p,p);if(r>.247)discard;
o=vec4(v*(exp(-r*27.)*.22+exp(-r*280.)*1.45),0.);}''')
# Physically separated foreground, focal plane and distant clouds. Log response and halation.
lens=shader(screen,'''in vec2 uv;out vec4 o;uniform sampler2D src;uniform float focus,flash,time,fade,iris;
vec3 tonemap(vec3 x){return (x*(2.51*x+.03))/(x*(2.43*x+.59)+.14);}
void main(){
vec2 px=1./vec2(textureSize(src,0)); vec2 xy=(uv-.5)*2.; vec4 mid=textureLod(src,uv,0.);
float coc=clamp(abs(1./max(.2,mid.w)-1./focus)*iris,0.,3.8);
vec3 c=textureLod(src,uv,coc).rgb;
vec3 glow=vec3(0.);
for(int j=2;j<=6;j++){
 vec3 b=textureLod(src,uv,float(j)).rgb;
 glow+=b*smoothstep(.12,.95,max(b.r,max(b.g,b.b)))*.145;
}
c=c+glow*.47;
c*=1.-.26*dot(xy,xy);c+=vec3(.001,.005,.016);
c=pow(tonemap(c*.8),vec3(.49));
float grain=fract(sin(dot(gl_FragCoord.xy+time,vec2(12.9898,78.233)))*43758.5);
o=vec4((c+.026*(grain-.5))*fade,1.);
}''')
quad=ctx.buffer(np.array([[-1,-1],[3,-1],[-1,3]],'f').tobytes())
def screenvao(p):return ctx.vertex_array(p,[(quad,'2f','xy')])
sv=screenvao(sky);lv=screenvao(lens)
def vao(g):
    d,i=collect(g)
    return ctx.vertex_array(model,[(ctx.buffer(d),'3f 3f 3f 3f','pos','nor','col','mt')],ctx.buffer(i))
def tex(name):
    im=Image.open(out/name).convert('RGB')
    obj=ctx.texture(im.size,3,im.tobytes());obj.build_mipmaps();obj.repeat_y=False
    return obj
env=tex('Solstice.png')
src=ctx.texture((W,H),4,dtype='f2');src.repeat_x=src.repeat_y=False
main=ctx.framebuffer([src],ctx.depth_renderbuffer((W,H)))
final=ctx.simple_framebuffer((W,H),components=3)
db=ctx.buffer(reserve=32768*28,dynamic=True)
dv=ctx.vertex_array(dust,[(db,'3f 3f 1f','pos','col','size')])
def rot(x=0,y=0,z=0):
    x,y,z=np.radians([x,y,z]);a,b,c=cos([x,y,z]);d,e,f=sin([x,y,z])
    return np.array([[b,0,e],[0,1,0],[-e,0,b]])@np.array([[1,0,0],[0,a,-d],[0,d,a]])@np.array([[c,-f,0],[f,c,0],[0,0,1]])
def T(p=(0,0,0),R=np.eye(3),s=1):
    x=np.eye(4);x[:3,3]=p;x[:3,:3]=R*s;return x
def pt(m,v):return m[:3,:3]@v+m[:3,3]
def camera(eye,target,angle,roll=0):
    f=unit(target-eye);r=unit(np.cross([0,1,0],f))
    return np.array([r,np.cross(f,r),f]).T@rot(z=roll),1/np.tan(np.radians(angle)*.5)
def setp(p,**kw):
    for k,v in kw.items():
        if k not in p:continue
        if isinstance(v,np.ndarray) and v.ndim==2:p[k].write(v.T.astype('f').tobytes())
        elif np.ndim(v):p[k].value=tuple(v)
        else:p[k].value=float(v)
def ring(center,r,w,col,gl,n=80,tilt=0):
    arc(lambda t:np.array(center)+xyz(r*cos(2*pi*t),r*sin(2*pi*t),0)@rot(x=tilt).T,w,col,gl,.73,n,5)
def make():
    import Aster as A
    A.group='Rift'
    ball([0,0,.52],[2.54,2.54,.59],C('040115'),0,0,48)
    for j in range(4):ring([0,0,0],2.46+j*.085,.042/(j+1),C('ff6036'),3)
    for j in range(54):
        a=j*2*pi/54
        arc(lambda t:xyz((2.5+1.9*t)*cos(a+t*.8),(2.5+1.9*t)*sin(a+t*.8),-.03-.2*t),lambda t:.018*(1-t),C('fa381c'),2,.8,15,4)
    A.group='Veil'
    for j in range(3):ring([0,0,0],1.72+.113*j,.012 if j else .025,gold,2)
    for j in range(12):
        a=j*2*pi/12
        ring([1.09*cos(a),1.09*sin(a),.0],.69,.009,cyan,1,48)
    A.group='Spear'
    arc([[0,0,0],[0,0,1]],.068,white,5,0,3,10)
    for j in range(7):
        arc(lambda t:xyz(.124*sin(13*t+j),.124*cos(13*t+j),t),.012,C('ff452e'),5,0,22,5)
make()
va={g:vao(g) for g in groups}
rng=np.random.default_rng(38)
fire=rng.uniform(-1,1,(1900,3))*[12,6.5,13]
phase=rng.uniform(0,6.28,len(fire))
ang=rng.uniform(0,6.28,3200);sp=rng.uniform(.04,1,3200)
def cut(t,a,b):return float(smooth((t-a)/(b-a)))
def ramp(t,a,b):return np.clip((t-a)/(b-a),0,1)
def render(t,orbit=None,scene=None):
    S=lambda a,b:cut(t,a,b)
    R=lambda a,b:ramp(t,a,b)
    turn=S(7.5,11.8)-S(16.75,19.35)
    pop=S(14.43,14.6)*(1-S(14.62,15.54))+.45*S(15.78,15.89)*(1-S(15.92,16.45))
    loss=S(21.41,24.56)
    rise=S(23.8,26.34)
    pressure=S(7.5,11.8)*(1-S(16.1,17.95))
    m=T([-.8*turn,.1*sin(t*1.9)+turn*.2-.19*loss,.41*turn-.52*pop],rot(4*sin(t*1.5)+20*turn,-110*turn-6*sin(t)-18*(1-S(0,5)),6*sin(t*1.43)-30*sin(pi*R(7.6,11.8))+pop*13))
    peb=np.array([0,.03*sin(2*t)-.16,-.68])
    gate=np.array([4.3,3.5,7.1])
    ward=np.array([.53,.55,1.55])
    # Moving camera stations measured in local metres. Match eyelines across the cut.
    def track(a,b,s):
        nonlocal eye
        eye=pt(m,mix(a,b,s))
    eye=np.zeros(3)
    roll=0;target=m[:3,3];angle=37
    if t<3.4:
        s=R(0,3.4);track([9.6,-2.9,11.8],[4.53,-.39,-3.42],s)
        target=pt(m,[0,.13,1.12-.97*s]);roll=-13+18*s;angle=38-6*s
    elif t<7.6:
        s=R(3.4,7.6);track([2.42,.44,-3.67],[1.15,.04,-1.48],1-(1-s)**1.6)
        target=pt(m,mix([0,.034,-.74],[.476,.073,-.8],s));angle=39-14*s;roll=5-9*s
    elif t<10.25:
        s=R(7.6,10.25);eye=mix([-3.8,1.85,-3.01],[-1.48,-.25,-3.6],s);target=mix([-.28,.1,.38],[1.7,1.5,3.2],s);angle=46;roll=12*s
    elif t<12.68:
        s=R(10.25,12.68);track([2.8,-.6,-2.86],[1.28,-.1,-1.98],s);target=pt(m,[.38,.04,-.62]);angle=34;roll=10-27*s
    elif t<16.96:
        s=R(12.68,16.96);eye=mix([3.6,-.19,-5.23],[-2.26,.84,-6.22],s)+pop*np.array([.04*sin(64*t),.054*cos(75*t),-.33])
        target=np.array([.21,.8,1.35]);angle=43+pop*6;roll=-10+16*s
    elif t<21.3:
        s=R(16.96,21.3);eye=mix([3.25,.61,-3.94],[.31,.05,-2.73],s);target=pt(m,[0,.055,-.67]);angle=36;roll=8-8*s
    elif t<25.42:
        s=R(21.3,25.42);eye=mix([-.74,.43,-3.36],[-3.28,1.5,-5.66],s);angle=42
        target=mix(pt(m,[0,.15,-.21]),peb,s);roll=-10*s
    else:
        s=R(25.42,33);eye=peb+np.array([.81*cos(s*2.3),.21-.32*s,-.85-.52*s]);target=peb;angle=34+9*s;roll=-5+7*s
    if orbit is not None:
        a=orbit*2*pi
        m=T([0,-.1,0],rot(-3,0,0))
        eye=np.array([8.65*sin(a),1.13+1.86*sin(2*a),.98-8.65*cos(a)])
        target=np.array([0,.15,1.13]);angle=31;roll=0
    night=airdepth=0;lights=1;fade=S(0,.65)*(1-S(32.15,33))
    if scene is not None:
        if scene.cam is not None: eye,target,angle,roll=scene.cam
        if scene.whale is not None: m=scene.whale
        if scene.hide:loss=1
        if scene.egg is not None:peb,rise=scene.egg
        night,lights,airdepth,fade=scene.color
    basis,focal=camera(eye,target,angle,roll)
    for sh in [sky,model,dust]:setp(sh,eye=eye,basis=basis,focal=focal,t=t,flash=pop,eclipse=pressure,night=night,lights=lights,airdepth=airdepth)
    main.use();main.clear();env.use(0);ctx.enable_only(0);sv.render()
    ctx.enable_only(gl.DEPTH_TEST)
    def draw(g,matrix,bend=0,decay=0):
        setp(model,model=matrix,bend=bend,loss=decay)
        va[g].render()
    if scene is not None:scene.draw(draw)
    if loss<1:
        lift=13*sin(2*t)+9*sin(t*3.1)-23*loss
        blink=max(max(0,cos(1.41*(t-5.74)))**220,S(20.5,21.4))
        for g in ['Mantle','WingL','WingR','RibbonL','RibbonR','Train','Gaze']:
            b=m
            if g in ('WingL','WingR'):b=m@T(R=rot(z=lift*(-1 if g=='WingL' else 1)))
            if g=='Gaze':b=m@T([0,.055*blink,0],s=[1,1-.99*blink,1])
            draw(g,b,1,loss)
    if pressure>.01:draw('Rift',T(gate,rot(z=t*19),pressure))
    w=S(11.5,13.18)*(1-S(16.03,16.98))
    if w>.01:draw('Veil',T(ward,rot(z=-18*t),w))
    ray=S(13.66,14.47)*(1-S(15.98,16.36))
    if ray>.01:
        d=unit(ward-gate);right=unit(np.cross([0,1,0],d))
        draw('Spear',T(gate,np.array([right,np.cross(d,right),d]).T@rot(z=t*329),[1,1,ray*np.linalg.norm(ward-gate)]))
    if rise>.01:draw('Pearl',T(peb,rot(9*sin(t),18*sin(t*1.42),9*sin(1.61*t)),rise*(1+.17*sin(pi*R(27.7,30.25))+.05*max(0,sin(3.49*(t-25)))**9)))
    points=[]
    def cloud(pos,color,r):
        points.append(np.c_[pos,np.broadcast_to(color,pos.shape),np.broadcast_to(r,len(pos))])
    cloud(fire+xyz(.38*sin(phase+t),.42*cos(phase*.5+t),.33*sin(t*.51+phase)),np.array([1.65,.78,.32])*(.46+.42*cos(phase+t*1.62))[:,None],W*.034*(.7+.46*cos(phase)))
    if 14.41<t<17.58:
        r=(t-14.41)*sp*4.2
        cloud(ward+xyz(r*cos(ang),r*sin(ang),r*.66*cos(ang*54)),np.array([6.,2.48,.7])*(1-S(15.7,17.58)),W*.033)
    if 20.6<t<26.45:
        f=S(20.6,22.6);g=S(22.7,26.45)
        a=ang+t*.85+sp*4*g;r=(.33+2.9*sp)*(.33+.8*f)
        p=xyz(r*cos(a),r*sin(a)*.52,r*sin(ang*15.1))
        cloud(mix(p,peb,g),mix([.33,2.45,3.78],[3.75,1.49,.22],sp)*f*(1-g),W*.022)
    if 27.7<t<30.86:
        s=sin(pi*R(27.7,30.86));r=.16+.37*sp*s
        cloud(peb+xyz(r*cos(ang+t),r*sin(ang+t),.5*r*cos(ang*43)),np.array([1.88,.88,.26])*s,W*.006)
    ctx.enable_only(gl.DEPTH_TEST|gl.BLEND|gl.PROGRAM_POINT_SIZE)
    ctx.blend_func=gl.ONE,gl.ONE
    data=np.vstack(points).astype('f');db.write(data);dv.render(gl.POINTS,vertices=len(data))
    ctx.enable_only(0);src.build_mipmaps(0,7);src.use(0);final.use()
    setp(lens,focus=getattr(scene,"fov_focus",None) or np.linalg.norm(eye-target),time=t,fade=fade,iris=getattr(scene,"iris",4.5))
    lv.render()
    return Image.frombytes('RGB',(W,H),final.read(components=3,alignment=1)).transpose(Image.Transpose.FLIP_TOP_BOTTOM)
def subtitle(im,t):
    for a,b,line in [(4.2,7.32,'你还记得我吗？'),(9.65,12.15,'到我身后来。'),(17.79,20.38,'没关系。我记得你。'),(21.26,25.18,'这一次，换你保护我了。'),(28.21,32.29,'余 光 海    ·    第 一 次 心 跳')]:
        if a<t<b:
            f=ImageFont.truetype('C:/Windows/Fonts/simsun.ttc',int(H*.048))
            c=(255,243,210) if a>26 else (255,254,245)
            op=cut(t,a,a+.36)*(1-cut(t,b-.31,b))
            mask=Image.new('L',(W,160));d=ImageDraw.Draw(mask)
            d.text((W//2,73),line,font=f,anchor='mm',fill=round(255*op),stroke_width=1)
            im.paste((1,8,24),(0,H-194,W,H-34),mask.filter(ImageFilter.MaxFilter(13)).filter(ImageFilter.GaussianBlur(6)))
            im.paste(c,(0,H-194,W,H-34),mask)
    return im
if __name__=='__main__':
    if 'orbit' in sys.argv:
        proc=subprocess.Popen(['ffmpeg','-y','-loglevel','error','-f','rawvideo','-pix_fmt','rgb24','-s',f'{W}x{H}','-r','30','-i','-','-c:v','libx264','-crf','15','-preset','fast','-pix_fmt','yuv420p','-movflags','+faststart','Logs/Orbit.mp4'],stdin=subprocess.PIPE)
        for i in range(300):
            proc.stdin.write(render(2.4+.81*sin(4*pi*i/300),i/300).tobytes())
        proc.stdin.close();sys.exit(proc.wait())
    elif 'render' not in sys.argv:
        for i,k in enumerate(sys.argv[1:]):render(float(k)).save(root/f'Logs/shot{i}.jpg',quality=95)
    else:
        proc=subprocess.Popen(['ffmpeg','-y','-loglevel','error','-f','rawvideo','-pix_fmt','rgb24','-s',f'{W}x{H}','-r','30','-i','-','-vf','scale=1920:864:flags=lanczos','-vcodec','libx264','-crf','15','-preset','fast','-pix_fmt','yuv420p','Logs/Cut.mp4'],stdin=subprocess.PIPE)
        for i in range(990):
            proc.stdin.write(subtitle(render(i/30),i/30).tobytes())
            if i%150==0:print(i,flush=True)
        proc.stdin.close();sys.exit(proc.wait())
