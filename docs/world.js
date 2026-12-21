import * as T from './lib/three.js'

const clamp=(v,min,max)=>Math.max(min,Math.min(max,v))
const pi=Math.PI, sin=Math.sin, cos=Math.cos
export function battlefield(canvas,map){
 const renderer=new T.WebGLRenderer({canvas,antialias:true,alpha:false,powerPreference:'high-performance'})
 const scene=new T.Scene(), cam=new T.OrthographicCamera(-1,1,1,-1,.1,480)
 scene.background=new T.Color(0xabc9a3)
 scene.add(new T.HemisphereLight(0xfff5da,0x8396ae,1.85))
 const sun=new T.DirectionalLight(0xffefd2,2.05)
 sun.position.set(-40,78,32)
 scene.add(sun)
 const lit=new T.MeshLambertMaterial({vertexColors:true,flatShading:true})
 const dummy=new T.Object3D(), rgb=new T.Color()
 let seed=926
 const rand=()=> (seed=Math.imul(1664525,seed)+1013904223>>>0)/4294967296
 function altitude(x,z){
  if(x<0||x>=192||z<0||z>=192)return 0
  x/=2;z/=2
  const n=9216+Math.floor(x)+97*Math.floor(z)
  x%=1;z%=1
  const a=map[n],b=map[n+1],c=map[n+97],d=map[n+98]
  return (x+z<=1?a+(b-a)*x+(c-a)*z:d+(c-d)*(1-x)+(b-d)*(1-z))/100
 }
 function shape(){
  const positions=[],colors=[],indices=[]
  const part=(geo,color,x,y,z,rx=0,ry=0,rz=0)=>{
   geo.rotateX(rx);geo.rotateY(ry);geo.rotateZ(rz);geo.translate(x,y,z)
   const off=positions.length/3
   positions.push(...geo.attributes.position.array)
   rgb.set(color)
   for(let i=0;i<geo.attributes.position.count;i++)colors.push(rgb.r,rgb.g,rgb.b)
   if(geo.index)for(const j of geo.index.array)indices.push(off+j)
   else for(let j=0;j<geo.attributes.position.count;j++)indices.push(off+j)
   geo.dispose()
  }
  return {
   box:(x,y,z,w,h,d,c,...angles)=>part(new T.BoxGeometry(w,h,d),c,x,y,z,...angles),
   cone:(x,y,z,b,t,h,c,n=8,...angles)=>part(new T.CylinderGeometry(t,b,h,n),c,x,y,z,...angles),
   finish(){
    const g=new T.BufferGeometry()
    g.setAttribute('position',new T.Float32BufferAttribute(positions,3))
    g.setAttribute('color',new T.Float32BufferAttribute(colors,3))
    g.setIndex(indices);g.computeVertexNormals()
    return g
   }
  }
 }
 function batch(g,max,mat=lit,grow=false){
  let m=new T.InstancedMesh(g,mat,max)
  m.frustumCulled=false;m.count=0;scene.add(m)
  return {
   get mesh(){return m},
   add(x,y,z,size=1,yaw=0,spin=0,stretch=1){
    if(m.count>=max){
     if(!grow)return
     max*=2
     const bigger=new T.InstancedMesh(g,mat,max)
     bigger.frustumCulled=false;bigger.count=m.count
     bigger.instanceMatrix.array.set(m.instanceMatrix.array)
     scene.remove(m);m.dispose();m=bigger;scene.add(m)
    }
    dummy.position.set(x,y,-z);dummy.rotation.set(spin,yaw,0);dummy.scale.set(size,size*stretch,size)
    dummy.updateMatrix();m.setMatrixAt(m.count++,dummy.matrix)
   },
   reset(){m.count=0},
   flush(){m.instanceMatrix.needsUpdate=true}
  }
 }
 const shadowMat=new T.MeshBasicMaterial({color:0x183128,transparent:true,opacity:.31,depthWrite:false})
 const shade=new T.CircleGeometry(1,10).rotateX(-pi/2)
 const shadows=batch(shade,4200,shadowMat)
 const dark=0x474441,wood=0x814a2c,blue=0x17539a,gold=0xffbb37
 const verts=[],tints=[]
 function tri(p,q,r,c,brightness){
  rgb.set(c).multiplyScalar(brightness)
  for(const [x,z] of [p,q,r]){verts.push(x,altitude(x,z),-z);tints.push(rgb.r,rgb.g,rgb.b)}
 }
 const details=shape()
 for(let j=0;j<96;j++)for(let i=0;i<96;i++){
  const x=i*2,z=j*2,k=map[j*96+i],h=altitude(x+1,z+1)
  const lush=sin(i*.48)+cos(j*.72)+sin(i*.71+j*.27)
  const c=[h>4?0xafbf5a: lush>1.2?0x91b654: lush<-.8?0x7baa50:0x85b052,0xe3bb7a,0xad8754,0x258ca2,0x226f85][k]
  const light=.93+rand()*.11
  tri([x,z],[x+2,z],[x,z+2],c,light)
  tri([x+2,z+2],[x,z+2],[x+2,z],c,light+.04)
  if(x<30||x>160||z<38||z>150)continue
  if(k===4){
   for(let l=0;l<5;l++)details.box(x+1,.1,-z-.2-l*.4,1.99,.2,.36,l%2?0xb97d44:0xcd9456)
   for(let s of [-1,1])if(map[j*96+i+s]!==4){
    details.box(x+1+s*.86,.48,-z-1,.19,1,.22,wood)
    details.box(x+1+s*.86,.73,-z-1,.13,.14,2,0x915025)
   }
  }else if(k===3){
   details.box(x+.3+rand(),.023,-z-rand()*2,.4+rand(),.03,.064,0x78cbc3)
   for(let s of [-1,1])if(map[(j+s)*96+i]<3)details.box(x+1,.03,-z-1-s*.92,2,.06,.17,0x9ee4cb)
  }else if(!k){
   for(let a=0;a<2;a++){
    let u=x+rand()*2,v=z+rand()*2
    details.cone(u,altitude(u,v)+.08,-v,.14,0,.28,rand()<.1?0xffe086:0x679337,3)
   }
  }
 }
 const terrain=new T.BufferGeometry()
 terrain.setAttribute('position',new T.Float32BufferAttribute(verts,3))
 terrain.setAttribute('color',new T.Float32BufferAttribute(tints,3))
 terrain.computeVertexNormals()
 const ground=new T.Mesh(terrain,lit)
 scene.add(ground,new T.Mesh(details.finish(),lit))
 const fir=shape()
 fir.cone(0,.65,0,.25,.19,1.3,wood,5)
 fir.cone(0,1.9,0,1.35,0,2.8,0x23684b,7)
 fir.cone(0,2.86,0,1.09,0,2.6,0x318555,7)
 fir.cone(0,3.8,0,.78,0,2.2,0x4c9d58,6)
 const trees=batch(fir.finish(),1400)
 const rock=batch(new T.DodecahedronGeometry(1),450,new T.MeshLambertMaterial({color:0x8a9585,flatShading:true}))
 for(let n=0;n<4500;n++){
  const x=24+rand()*146,z=23+rand()*140,h=altitude(x,z)
  if(Math.abs(x-97)<32+sin(z*.24)*5 && z>54 && z<142)continue
  if(map[Math.floor(z/2)*96+Math.floor(x/2)]||cos(x*.41)+sin(z*.34)<-.18)continue
  let size=.44+rand()*.95
  if(n%5===0)rock.add(x,h,z,size,rand()*6,0,.65)
  else trees.add(x,h,z,size,rand()*6)
  shadows.add(x+.54*size,h+.04,z+.26,size*1.38)
 }
 function banner(s,y,x=0,z=0){
  s.cone(x,y+1.3,z,.065,.05,3.2,wood,5)
  s.cone(x,y+3,z,.18,0,.42,gold,5)
  s.box(x+.89,y+2,z,1.78,1.16,.09,blue)
  s.box(x+.87,y+2.48,z,1.8,.14,.12,gold)
  s.box(x+.75,y+1.9,z,.45,.45,.13,gold,0,0,.78)
 }
 const keep=shape()
 keep.box(0,2,0,6,4,4.8,0xdac29e)
 keep.box(0,4,0,6.3,.38,5.2,0xffdd9a)
 keep.cone(0,5.4,0,4.35,1.35,2.6,0x27477a,4,0,pi/4)
 for(let s of [-1,1]){
  keep.box(0,1.4,s*2.4,1.7,2.8,.3,wood)
  keep.box(0,2.85,s*2.47,1.85,.22,.4,gold)
  for(let k of [-1,1]){
   let x=s*2.62,z=k*2
   keep.cone(x,2.4,z,1.1,.93,4.8,0xd6c7ae)
   keep.cone(x,4.87,z,1.16,1.16,.56,0xe7ce9b)
   keep.cone(x,6.41,z,1.38,0,2.73,0x205083)
   keep.cone(x,7.9,z,.18,0,.64,gold)
   keep.box(x,3.5,z+k*.99,.23,.8,.07,dark)
  }
 }
 banner(keep,6.56)
 batch(keep.finish(),1).add(97,0,71)
 shadows.add(98,.02,72,4.4)
 const engine=shape()
 for(let sign of [-1,1]){
  engine.box(sign,1,0,.42,2,1.1,wood)
  engine.box(sign,.4,0,.42,.56,4.6,wood)
  for(let end of [-1,1])engine.cone(sign*1.18,.62,end*1.75,.66,.66,.32,dark,10,0,0,pi/2)
 }
 engine.box(0,2.22,0,.42,.42,5.6,wood,-.47)
 engine.cone(0,3.63,2.36,.63,.92,.43,0x674329)
 batch(engine.finish(),1).add(96,0,24)
 function masonry(tower,damaged){
  const s=shape(),rows=(tower?11:6)-(damaged?3:0),height=rows*.6,depth=tower?2.65:2
  s.box(0,height/2,0,1.98,height,depth-.08,0x6f6861)
  for(let row=0;row<rows;row++){
   let n=row%2+1
   for(let i=0;i<n;i++)s.box(-1+(2*i+1)/n,row*.6+.29,0,2/n-.035,.56,depth,[0xc2b49d,0xafa695,0xd5c5a9][(row+i)%3])
  }
  s.box(0,height+.16,0,2,.32,depth+.23,0xeee0bd)
  for(let sign of [-1,1]){
   for(let x of [-.55,.5])if(!damaged||x<0)s.box(x,height+.68,sign*(depth*.5-.13),.6,.82,.53,0xded0b7)
   if(tower){
    s.box(0,height-1,sign*depth*.5,.21,1,.08,dark)
    if(!damaged){
     s.box(0,3.13,sign*depth*.51,1.17,2.93,.1,blue)
     s.box(0,3.3,sign*depth*.52,.63,.63,.15,gold,0,0,.78)
    }
   }
  }
  if(tower&&!damaged)banner(s,height)
  return s.finish()
 }
 const walls=[0,1,2,3].map(i=>batch(masonry(i>=2,i%2),650))
 const rubble=batch(new T.DodecahedronGeometry(.67),3000,new T.MeshLambertMaterial({color:0xb0a088}))
 const wallShadow=batch(shade,650,shadowMat)
 function miniature(i){
  const s=shape(),dye=i%2?0xc73124:0x0a57ad
  s.box(0,.25,0,.44,.5,.33,0x463028)
  s.cone(0,.64,0,.4,.29,.59,dye,6)
  s.cone(0,1,0,.235,.235,.31,0xe7a875,6)
  s.cone(0,1.22,0,.32,.17,.31,i>1?dye:0xbfcdda,6)
  s.cone(0,1.43,0,.13,0,.23,dye,5)
  s.box(.37,.99,0,.063,i<2?1.73:1.22,.072,wood)
  if(i<2){
   s.cone(.37,1.91,0,.112,0,.36,0xe4d9bb,4)
   s.box(-.24,.59,-.33,.52,.67,.1,gold)
   s.box(-.24,.59,-.4,.44,.58,.07,dye)
  }else s.box(-.24,.77,.25,.23,.85,.18,wood,.23)
  return s.finish()
 }
 const units=[0,1,2,3].map(i=>batch(miniature(i),i%2?5000:128,lit,true))
 const feet=batch(shade,5128,shadowMat,true)
 const spark=(color,max)=>batch(new T.IcosahedronGeometry(1),max,new T.MeshBasicMaterial({color}))
 const flames=spark(0xff681d,130),embers=spark(0xffda58,130),smoke=spark(0x756759,70),arrows=spark(0x412619,8192)
 const ghost=[0x43edbe,0xff4433].map(color=>batch(new T.BoxGeometry(1.95,.22,1.95),96,new T.MeshBasicMaterial({color,transparent:true,opacity:.83})))
 const ring=new T.Mesh(new T.RingGeometry(7.72,8,64),new T.MeshBasicMaterial({color:0xffc23e,side:T.DoubleSide,depthTest:false,transparent:true}))
 ring.rotation.x=-pi/2;ring.renderOrder=4;scene.add(ring)
 const dot=spark(0xffff9c,1)
 let cx=97,cz=89,yaw=.12,zoom=1,ratio,span
 function camera(){
  cx=clamp(cx,45,147);cz=clamp(cz,24,158);zoom=clamp(zoom,.58,4.8)
  span=Math.max(66,76/ratio)/zoom
  cam.left=-span*ratio/2;cam.right=-cam.left;cam.top=span/2;cam.bottom=-cam.top
  cam.position.set(cx+74*sin(yaw),105,-cz+74*cos(yaw))
  cam.lookAt(cx,0,-cz);cam.updateProjectionMatrix();cam.updateMatrixWorld()
 }
 function resize(){
  ratio=innerWidth/innerHeight
  renderer.setPixelRatio(Math.min(devicePixelRatio,1.75))
  renderer.setSize(innerWidth,innerHeight,false);camera()
 }
 resize();addEventListener('resize',resize)
 const ray=new T.Raycaster()
 function pick(x,y){
  ray.setFromCamera({x:2*x/innerWidth-1,y:1-2*y/innerHeight},cam)
  const hit=ray.intersectObject(ground)[0]
  if(!hit)return null
  const p=hit.point
  return [p.x,-p.z,Math.floor(p.x/2)+96*Math.floor(-p.z/2)]
 }
 let stamp=''
 function draw(a,alpha,aim,valid){
  const tick=a[9],now=tick+alpha
  let k=21
  for(const g of [...units,...ghost,feet,flames,embers,smoke,arrows,dot])g.reset()
  for(let n=0;n<a[16];n++){
   const c=a[k++],x=c%96*2+1,z=Math.floor(c/96)*2+1
   ghost[valid?0:1].add(x,altitude(x,z)+.25,z)
  }
  const nextStamp=a.slice(k,k+a[17]*3).join()
  if(stamp!==nextStamp){
   stamp=nextStamp
   for(const g of [...walls,rubble,wallShadow])g.reset()
   for(let n=k;n<k+3*a[17];n+=3){
    const c=a[n],x=c%96*2+1,z=Math.floor(c/96)*2+1,hp=a[n+1],max=a[n+2]
    if(hp){
     walls[(max===240?2:0)+(hp<max?1:0)].add(x,0,z)
     wallShadow.add(x+.62,.03,z+.42,max===240?2.16:1.57)
    }else for(let j=0;j<5;j++)rubble.add(x+cos(j*5)*.7,.08,z+sin(j*5)*.7,.56,j)
   }
   for(const g of [...walls,rubble,wallShadow])g.flush()
  }
  k+=3*a[17]
  for(let n=0;n<a[18];n++,k+=11){
   const i=a[k],type=a[k+1],dead=a[k+6]<=0,age=dead?(now-a[k+7])/25:0
   let x=(a[k+2]*(1-alpha)+a[k+4]*alpha)/100,z=(a[k+3]*(1-alpha)+a[k+5]*alpha)/100
   const vel=Math.hypot(a[k+8],a[k+9])*.01
   let h=altitude(x,z)+(map[Math.floor(z/2)*96+Math.floor(x/2)]===4?.2:0)
   if(dead){x+=a[k+8]*.006*age;z+=a[k+9]*.006*age;h+=vel*age*(1-age)}
   else {
    feet.add(x+.14,h+.055,z+.08,.54)
    if(a[k+4]!==a[k+2]||a[k+5]!==a[k+3])h+=.055*Math.abs(sin(i+now*.43))
   }
   units[type].add(x,h,z,dead?1-age*.55:1,type%2*pi,dead?age*(vel>1?14:1.57):a[k+10]>=0?.14*sin(now*.54+i):0)
  }
  for(let n=0;n<a[19];n++,k+=7){
   const t=(now-a[k+4])/(a[k+5]-a[k+4]),fire=a[k+6]<0
   const x=(a[k]*(1-t)+a[k+2]*t)/100,z=(a[k+1]*(1-t)+a[k+3]*t)/100
   const h=altitude(x,z)+1+t*(1-t)*(fire?62:10)
   if(fire){flames.add(x,h,z,.94);embers.add(x,h+.4,z,.7)}
   else arrows.add(x,h,z,.15,0,1.57,2.8)
  }
  if(now<a[11]){
   const t=(now-a[11]+75)/25
   for(let i=0;i<110;i++){
    const x=a[12]/100+cos(i*2.4)*(i%7),z=a[13]/100+sin(i*2.4)*(i%7),u=(t+.133*i)%1,h=altitude(x,z)
    ;(i%2?flames:embers).add(x,h+u*3,z,(1-u)*1.28,0,0,1.6)
    if(i%2===0)smoke.add(x+3*u,h+u*9,z,(1-u)*1.22)
   }
  }
  ring.visible=!!aim
  if(aim){const [x,z]=aim;ring.position.set(x,altitude(x,z)+.2,-z);dot.add(x,altitude(x,z)+.6,z,.48)}
  for(const g of [...units,...ghost,feet,flames,embers,smoke,arrows,dot])g.flush()
  renderer.render(scene,cam)
 }
 return {draw,pick,center(){cx=97;cz=89;yaw=.12;zoom=1;camera()},
  move(dx,dy,factor=1,angle=0){
   const s=span/innerHeight
   cx-=s*(cos(yaw)*dx+sin(yaw)*dy*1.22)
   cz+=s*(-sin(yaw)*dx+cos(yaw)*dy*1.22)
   zoom*=factor;yaw+=angle;camera()
  }}
}
