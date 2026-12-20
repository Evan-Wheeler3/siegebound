"""Pipe Bench.dll trace into this script to generate raw RGB frames at 25 Hz."""
import math, random, struct, sys
from PIL import Image, ImageDraw, ImageFont
random.seed(22)
base=Image.new('RGB',(1280,720),'#819e51')
d=ImageDraw.Draw(base)
def project(x,z,y=0):
    return int(640+18*(x-96)+5*(z-96)),int(370-11*(z-96)+3*(x-96)-14*y)
for _ in range(25000):
    x=random.randrange(1280)
    y=random.randrange(720)
    d.line((x,y,x+4,y+1),random.choice(['#91ac5a','#74944b','#88a453']))
for i in range(2,190,2):
    if 77<=i<=115: continue
    x,y=project(i,97)
    d.polygon([(x-22,y),(x+13,y+7),(x+23,y-14),(x+23,y-51),(x-22,y-34)],'#565052')
    d.polygon([(x-22,y-34),(x+13,y-27),(x+23,y-51),(x-12,y-57)],'#cec6af')
    d.rectangle((x-9,y-62,x+6,y-41),'#9c998c')
font=lambda size: ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf',size)
title,body=font(24),font(16)
def read(fmt):
    return struct.unpack(fmt,sys.stdin.buffer.read(struct.calcsize(fmt)))
for frame in range(225):
    im=base.copy()
    d=ImageDraw.Draw(im)
    alive,count=read('ii')
    shots=[read('fffi') for _ in range(count)]
    units=[]
    for i in range(2500):
        u,v,dx,dz,dead=read('ffffi')
        age=(frame+1-dead)/25 if dead else 0
        if age>=1: continue
        x,y=project(u+age*dx*.6,v+age*dz*.6)
        if -15<x<1295 and -30<y<1000:
            units.append((y,x,i,int(age*(1-age)*math.hypot(dx,dz)*20)))
    for y,x,i,h in sorted(units):
        d.ellipse((x-7,y-3,x+9,y+3),'#526338')
        y-=h
        cloth,light=('#ae3126','#fb7243') if i%2 else ('#144674','#4fb3d4')
        d.rectangle((x-4,y-8,x+4,y-1),'#35282a')
        d.polygon([(x-6,y-3),(x-4,y-13),(x+4,y-13),(x+6,y-3)],cloth)
        d.line((x-5,y-4,x-4,y-12,x+4,y-12),light,2)
        d.line((x+5,y-4,x+7,y-23),'#49301e',2)
        d.polygon([(x+5,y-21),(x+8,y-27),(x+9,y-21)],'#fce8bc')
        d.ellipse((x-4,y-18,x+4,y-10),'#4b4542')
        d.pieslice((x-4,y-18,x+4,y-10),180,360,'#dedbcc')
        d.line((x-2,y-18,x+2,y-19),light,2)
    for u,v,h,t in shots:
        x,y=project(u,v,h)
        if t<0:
            d.ellipse((x-14,y-14,x+14,y+14),'#ff6813')
            d.ellipse((x-9,y-9,x+9,y+9),'#fff988')
        else: d.line((x,y,x+2,y-6),'#fff4bd')
    age=(frame-77)/25
    if 0<=age<3:
        for j in range(240):
            t=(age+j*.133)%1
            x,y=project(96+math.sin(j)*j*.025,103+math.cos(j)*j*.024)
            y-=int(t*95)
            r=int((1-t)*20*(1-age/3))+1
            d.ellipse((x-r,y-r,x+r,y+r),'#625857' if t>.52 else '#ff7c19' if t>.22 else '#fff69c')
    d.rectangle((0,0,1280,62),'#122326')
    d.text((25,15),'S I E G E B O U N D',font=title,fill='#f5d999')
    d.text((370,21),'HEADLESS SIMULATION REPLAY    /    2,500 DEPLOYED',font=body,fill='#dce8dd')
    d.text((1100,21),f'{alive:,} ALIVE',font=body,fill='white')
    sys.stdout.buffer.write(im.tobytes())
