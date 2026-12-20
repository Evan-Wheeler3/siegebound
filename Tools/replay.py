"""Pipe Bench.dll trace into this script to generate raw RGB frames at 25 Hz."""
import math, random, struct, sys
from PIL import Image, ImageDraw, ImageFont
random.seed(22)
base=Image.new('RGB',(1280,720),'#819e51')
d=ImageDraw.Draw(base)
land=sys.stdin.buffer.read(96*96)
height=struct.unpack('9409f',sys.stdin.buffer.read(97*97*4))
def elevation(u,v):
    if not (0<=u<192 and 0<=v<192): return 0
    x,z=u*.5,v*.5
    i=int(z)*97+int(x)
    x-=int(x)
    z-=int(z)
    a,b,c,e=height[i],height[i+1],height[i+97],height[i+98]
    return a+(b-a)*x+(c-a)*z if x+z<=1 else e+(c-e)*(1-x)+(b-e)*(1-z)
def project(x,z,y=0):
    return 640+18*(x-96)+5*(z-96),370-11*(z-96)+3*(x-96)-14*(y+elevation(x,z))

# Shade each slope from the same mesh vertices used by the game.
for z in range(152,40,-2):
    for x in range(30,160,2):
        for triangle in (((x,z),(x,z+2),(x+2,z)),((x+2,z+2),(x+2,z),(x,z+2))):
            a,b,c=[elevation(*p) for p in triangle]
            if not a+b+c: continue
            sign=1 if triangle[0]==(x,z) else -1
            light=sign*((c-a)*.8+(b-a)*.35)
            tint=int(light*74+a*5)
            d.polygon([project(*p) for p in triangle],(max(42,129+tint),min(245,158+int(.81*tint)),81+int(.5*tint)))

for _ in range(9500):
    x=random.randrange(1280)
    y=random.randrange(720)
    d.line((x,y,x+4,y+1),random.choice(['#91ac5a','#74944b','#88a453']))
# Short tufts and scree along the two visible crests.
for _ in range(520):
    u,v=random.uniform(48,143),random.uniform(65,97)
    h=elevation(u,v)
    if h<2: continue
    x,y=project(u,v)
    if random.random()<.18:
        d.polygon([(x-4,y),(x,y-4),(x+5,y),(x+1,y+2)],'#696f4a')
        d.polygon([(x-4,y),(x,y-4),(x+2,y-2)],'#e0cf95')
    else:
        d.line((x-2,y-3,x,y,x+2,y-2),'#dcd972' if h>4 else '#577536')
def slab(x,z,w,l,h,color):
    d.polygon([project(x+dx*w,z+dz*l,h) for dx,dz in ((-1,-1),(1,-1),(1,1),(-1,1))],color)
for j in reversed(range(96)):
    for i in range(96):
        k=land[j*96+i]
        if not k: continue
        u,v=2*i+1,2*j+1
        slab(u,v,1,1,0,['','#c8a36b','#918049','#237c89','#684530'][k])
        if k==4:
            for m in range(5):
                slab(u,v-.8+m*.4,.99,.17,0,random.choice(['#c58e52','#a57545','#d3a160']))
        else:
            for m in range(7):
                x,y=project(u+random.uniform(-1,1),v+random.uniform(-1,1))
                d.line((x,y,x+random.randint(3,10),y+1),random.choice(['#84d8c7','#499eab']) if k>=3 else '#ac9157')
for u in (80.3,89.7,108.3,113.7):
    for v in ((100,102,104,106) if u<100 else (104,106,108,110)):
        x,y=project(u,v)
        d.rectangle((x-3,y-10,x+3,y),'#56361f')
        d.ellipse((x-3,y-12,x+3,y-7),'#e6bf82')

def fortress(hp,frame):
    for i in range(25,72):
        x,y=project(2*i+1,97)
        if not hp[i]:
            if abs(i-48)>3:
                for j in range(16):
                    a=x+(j*13)%37-19
                    b=y+(j*7)%18-9
                    d.polygon([(a-4,b),(a,b-6),(a+6,b-2),(a+3,b+2)],'#b0a58c' if j%2 else '#665f57')
            continue
        tower=abs(i-48)%12==4
        ruined=hp[i]<(240 if tower else 120)
        w=25 if tower else 18
        rows=(10 if tower else 6)-(3 if ruined else 0)
        height=rows*10
        d.polygon([(x-w,y+5),(x+w,y+11),(x+w+height//2,y+3),(x+20,y-17)],'#4b583c')
        d.polygon([(x+w,y+11),(x+w+12,y-13),(x+w+12,y-13-height),(x+w,y+11-height)],'#585b5e')
        for row in range(rows):
            b=y+6-10*row
            for j in range(-1,3):
                a=max(-w,-w+18*j+(row%2)*9)
                e=min(w,-w+18*(j+1)+(row%2)*9)
                if e<=a: continue
                col=['#afa592','#c2b69e','#a29b8d','#b8b09e'][(i+j+row*3)%4]
                if ruined and row>=rows-2: col='#706662'
                d.polygon([(x+a,b+a//6),(x+e,b+e//6),(x+e,b+e//6-10),(x+a,b+a//6-10)],col,outline='#807b72')
        top=y-height
        d.polygon([(x-w-2,top+3),(x+w+2,top+11),(x+w+14,top-13),(x-w+10,top-21)],'#e4d7b5')
        for a in range(-w,w,15):
            if ruined and a>0: continue
            b=top+a//6
            d.rectangle((x+a,b-8,x+a+10,b+5),'#c4b89d')
            d.rectangle((x+a,b-10,x+a+10,b-7),'#f6e6bc')
        if tower:
            for a in (-14,12):
                d.rectangle((x+a,top+23,x+a+3,top+40),'#353439')
            if not ruined:
                d.polygon([(x-10,top+9),(x+10,top+12),(x+10,top+56),(x,top+67),(x-10,top+53)],'#193e68',outline='#e4bb63')
                d.polygon([(x,top+25),(x+5,top+36),(x,top+47),(x-5,top+36)],'#ffda79')
                d.line((x+4,top-10,x+4,top-65),'#47301e',3)
                wave=int(4*math.sin(frame*.14+i))
                d.polygon([(x+5,top-64),(x+47,top-59+wave),(x+33,top-49+wave),(x+47,top-39+wave),(x+5,top-42)],'#1d5984',outline='#ffcc6d')
font=lambda size: ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf',size)
title,body=font(24),font(16)
def read(fmt):
    return struct.unpack(fmt,sys.stdin.buffer.read(struct.calcsize(fmt)))
# Cache quarter-pixel offsets so slow movement doesn't pop between whole pixels.
sprites={}
for i in range(2):
    for sx in range(4):
        for sy in range(4):
            unit=Image.new('RGBA',(24,34))
            d=ImageDraw.Draw(unit)
            x,y=10,29
            cloth,light=('#ae3126','#fb7243') if i%2 else ('#144674','#4fb3d4')
            d.rectangle((x-4,y-8,x+4,y-1),'#35282a')
            d.polygon([(x-6,y-3),(x-4,y-13),(x+4,y-13),(x+6,y-3)],cloth)
            d.line((x-5,y-4,x-4,y-12,x+4,y-12),light,2)
            d.line((x+5,y-4,x+7,y-23),'#49301e',2)
            d.polygon([(x+5,y-21),(x+8,y-27),(x+9,y-21)],'#fce8bc')
            d.ellipse((x-4,y-18,x+4,y-10),'#4b4542')
            d.pieslice((x-4,y-18,x+4,y-10),180,360,'#dedbcc')
            d.line((x-2,y-18,x+2,y-19),light,2)
            scaled=unit.resize((80,112),Image.Resampling.BICUBIC)
            canvas=Image.new('RGBA',(88,128))
            canvas.paste(scaled,(3+sx,8+sy))
            sprites[i,sx,sy]=canvas.resize((22,32),Image.Resampling.LANCZOS)
for frame in range(300):
    im=base.copy()
    d=ImageDraw.Draw(im)
    hp=sys.stdin.buffer.read(96)
    alive,count=read('ii')
    shots=[read('fffi') for _ in range(count)]
    units=[]
    for i in range(2500):
        u,v,dx,dz,dead=read('ffffi')
        age=(frame+1-dead)/25 if dead else 0
        if age>=1: continue
        x,y=project(u+age*dx*.6,v+age*dz*.6)
        if -15<x<1295 and -30<y<1000:
            d.ellipse((x-6,y-2,x+7,y+2),'#475635')
            units.append((v<96,3*u-11*v,i,x,y,age*(1-age)*math.hypot(dx,dz)*20))
    drawn=False
    for front,depth,i,x,y,h in sorted(units):
        if front and not drawn:
            fortress(hp,frame)
            drawn=True
        y-=h
        px,py=round(x*4),round(y*4)
        sprite=sprites[i%2,px%4,py%4]
        im.paste(sprite,(px//4-9,py//4-26),sprite)
    if not drawn: fortress(hp,frame)
    for u,v,h,t in shots:
        x,y=project(u,v,h)
        if t<0:
            d.ellipse((x-14,y-14,x+14,y+14),'#ff6813')
            d.ellipse((x-9,y-9,x+9,y+9),'#fff988')
        else: d.line((x,y,x+2,y-6),'#fff4bd')
    age=(frame-(187 if frame>=187 else 77))/25
    if 0<=age<3:
        for j in range(240):
            t=(age+j*.133)%1
            x,y=project(85+math.sin(j)*j*.025,97+math.cos(j)*j*.024)
            y-=int(t*95)
            r=int((1-t)*20*(1-age/3))+1
            d.ellipse((x-r,y-r,x+r,y+r),'#625857' if t>.52 else '#ff7c19' if t>.22 else '#fff69c')
    d.rectangle((0,0,1280,62),'#122326')
    d.text((25,15),'S I E G E B O U N D',font=title,fill='#f5d999')
    d.text((370,21),'RIVER GATE    /    2,500 DEPLOYED    /    SIMULATION REPLAY',font=body,fill='#dce8dd')
    d.text((1100,21),f'{alive:,} ALIVE',font=body,fill='white')
    sys.stdout.buffer.write(im.tobytes())
