const $=id=>document.getElementById(id)
const icon=d=>'<svg aria-hidden="true" viewBox="0 0 24 24"><path d="'+d+'"/></svg>'
const paths=[
 'M12 2v20M2 12h20M9 5l3-3 3 3M19 9l3 3-3 3M15 19l-3 3-3-3M5 15l-3-3 3-3',
 'M2 6h20v14H2zM2 11h20M2 15h20M8 6v5m8-5v5m-4 0v4m-4 0v5m8-5v5',
 'M5 21l2-11-3-3V3h4v3h2V3h4v3h2V3h4v4l-3 3 2 11zM7 10h10m-5 3v3',
 'M4 4l8-2 8 2v8q-1 6-8 10-7-4-8-10zM12 5v13M8 10h8',
 'M4 3q-4 9 0 18 16-9 0-18zM4 3v18M2 12h20m-4-4 4 4-4 4',
 'M14 3a6 6 0 0 0-6 8L2 17l5 5 6-6a6 6 0 0 0 8-7l-5 4-4-5 4-4z',
 'M6 21v-8h7l-2 8M7 9a3 3 0 1 0 0-6 3 3 0 0 0 0 6M14 7h8m-3-3 3 3-3 3',
 'M2 7h20l-5 5h-4v5l5 3H5l5-3v-5H6zM6 4h10'
]
function modal(title,text,actions){
 $('curtain').hidden=false
 $('title').textContent=title
 $('info').textContent=text
 $('actions').replaceChildren()
 for(const [label,fn] of actions){
  const button=document.createElement('button')
  button.textContent=label
  if(!$('actions').childElementCount)button.className='primary'
  button.onclick=fn
  $('actions').append(button)
 }
}
async function boot(){
 const [{dotnet},{battlefield}]=await Promise.all([import('./_framework/dotnet.js'),import('./world.js')])
 const runtime=await dotnet.create()
 const {Field:F}=await runtime.getAssemblyExports('Field.dll')
 const canvas=$('field'),world=battlefield(canvas,F.Map())
 const slot='siegebound.river.v1'
 let storage=true, saved='',best=0
 try{saved=localStorage.getItem(slot)||'';best=Number(localStorage.getItem(slot+'.best'))||0}
 catch{storage=false}
 if(!F.Reset(saved)){F.Reset('');saved=''}
 let state=F.Read(),mode=0,speed=1,paused=false,mark=null,valid=true,dirty=true,lag=0,last=performance.now(),noticeUntil=0
 const undo=[],pointers=new Map()
 let audio,muted=false
 function tone(from,to,length,volume=.05){
  if(!audio||muted)return
  const t=audio.currentTime,osc=audio.createOscillator(),gain=audio.createGain()
  osc.type='triangle';osc.frequency.value=from;osc.frequency.exponentialRampToValueAtTime(to,t+length)
  gain.gain.value=volume;gain.gain.exponentialRampToValueAtTime(.0001,t+length)
  osc.connect(gain);gain.connect(audio.destination);osc.start();osc.stop(t+length)
 }
 document.addEventListener('pointerdown',()=>{
  try{audio??=new AudioContext();if(audio.state==='suspended')audio.resume()}catch{}
 },{passive:true})
 function save(remember=false){
  if(remember && saved){undo.push(saved);if(undo.length>20)undo.shift()}
  saved=F.Save()
  if(!storage)return
  try{
   if(saved)localStorage.setItem(slot,saved)
   else localStorage.removeItem(slot)
   localStorage.setItem(slot+'.best',String(best))
  }catch{storage=false;notify('Storage unavailable. This run only lasts in the current tab.')}
 }
 function notify(text,ms=3200){$('notice').textContent=text;noticeUntil=performance.now()+ms}
 function button(parent,id,html,fn){
  const b=document.createElement('button')
  b.id=id;b.innerHTML=html;b.onclick=fn;$(parent).append(b);return b
 }
 function tool(n){
  pointers.clear()
  F.Cancel();mode=n;mark=null;refresh()
  notify(['Drag to pan · Pinch to zoom and rotate','Drag across empty ground. Release to build.','Tap clear ground to place an arrow tower.','','','Tap damaged stonework or rubble.','','Tap the field to aim. The blast can hit allies.'][n])
 }
 const labels=['Pan','Wall','Tower','Refill','+ Bow','Repair','','Forge']
 const costs=[0,25,150,50,35,0,0,150]
 for(let i=0;i<8;i++){
  if(i===6)continue
  button('planning','tool'+i,icon(paths[i])+'<span>'+labels[i]+'</span><em>'+(costs[i]||'')+'</em>',()=>{
   if(i===3||i===4){
    mode=0;F.Cancel()
    if(F.Recruit(i)){save(true);tone(330,520,.13)}
    refresh();notify(F.Message())
   }else if(i===7){
    if(F.Forge()){save(true);tone(300,700,.23)}
    notify(F.Message());refresh()
   }else tool(mode===i?0:i)
  })
 }
 button('planning','barracks',icon(paths[2])+'<span>Barracks</span><em>+10 · 200</em>',()=>{
  mode=0;F.Cancel()
  if(F.Expand()){save(true);tone(230,550,.25)}
  refresh();notify(F.Message())
 })
 for(const i of [3,4]){
  const b=button('assault','send'+i,labels[i]+' <em>'+costs[i]+'</em>',()=>{
   if(F.Recruit(i))tone(330,520,.13)
   refresh();notify(F.Message(),1400)
  })
  $('assault').insertBefore(b,$('aim'))
 }
 const begin=button('planning','begin','Begin wave',()=>{
  save();undo.length=0;F.Begin();speed=1;paused=false;lag=0;tool(0)
  tone(140,260,.7,.18);notify(state[3]+' marching out · Refill replaces fallen infantry for 50 gold.')
 })
 begin.className='primary'
 $('home').innerHTML=icon('M3 9V3h6m6 0h6v6m0 6v6h-6m-6 0H3v-6M8 12a4 4 0 1 0 8 0 4 4 0 1 0-8 0')
 $('menu').innerHTML=icon('M3 5h18M3 12h18M3 19h18')
 $('home').onclick=()=>{world.center();dirty=true}
 $('help').onclick=()=>modal('Defend the gold keep','Build on flat ground south of the river. Drag walls and tap to place towers. Refill replaces all missing infantry for 50 gold, with a 15-second cooldown during battle. Barracks adds 10 slots for 200 gold this run. Bows cost 35 each. They deploy automatically each wave. Survivors keep their health. Recruit during battle to send reinforcements from the keep. Forge strengthens attacks. When the wave starts, red troops can breach walls. Aim ahead of them and allow 1.2 seconds for the shot. Drag to pan, pinch to zoom, twist to turn. The menu includes undo and restart.',[['Got it',close]])
 $('menu').onclick=menu
 function close(){$('curtain').hidden=true;last=performance.now();dirty=true}
 function restart(){
  F.Reset('');undo.length=0;lag=0;speed=1;paused=false;world.center();save();tool(0);close()
  notify('Place defenses, then begin the wave.')
 }
 function menu(){
  const actions=[['Resume',close]]
  if(!state[0]&&storage)actions.push(['Update game',()=>location.assign('./refresh.html')])
  if(!state[0]&&undo.length)actions.push(['Undo order',()=>{F.Reset(undo.pop());save();tool(0);close();notify('Last order undone.') }])
  actions.push([muted?'Sound on':'Sound off',()=>{muted=!muted;menu()}],['Restart',()=>modal('Abandon this run?','Your current castle and army will be lost.',[['Keep playing',close],['New run',restart]])])
  modal('Twin Bridges · Endless','Best wave held · '+best+'    /    Kills · '+state[8]+'    /    Forge · '+state[6]+(storage?'    /    Saves before each wave':'    /    Storage disabled'),actions)
 }
 $('pause').onclick=()=>{paused=!paused;refresh()}
 $('speed').onclick=()=>{speed=speed===4?1:speed*2;refresh()}
 $('aim').onclick=()=>tool(mode===7?0:7)
 $('fire').onclick=()=>{
  if(mark&&F.Fire(...mark.slice(0,2))){tone(210,45,.45,.22);tool(0);notify('Stone away!',950)}
  else notify('Choose a point within range.')
 }
 function refresh(){
  state=F.Read();dirty=true
  const s=state
  $('planning').hidden=!!s[0];$('assault').hidden=!s[0]
  const waiting=s[3]-F.Deployed()
  $('phase').textContent=s[0]?(waiting>0?waiting+' queued':'Assault'):'Planning'
  $('wave').textContent='Wave '+s[1];$('cash').textContent=s[2].toLocaleString()
  $('friends').textContent=s[3];$('reds').textContent=s[0]?s[4]:s[5]
  $('threat').textContent=s[0]?'Enemies':'Incoming'
  for(let i=0;i<6;i++)$('tool'+i).classList.toggle('active',mode===i)
  const guards=s[3]-s[14],capacity=F.Capacity(),wait=F.Cooldown()
  $('tool3').querySelector('span').textContent='Refill '+guards+'/'+capacity
  $('tool3').disabled=guards>=capacity||s[2]<50
  $('barracks').disabled=s[2]<200
  $('send3').disabled=guards>=capacity||wait>0||s[2]<50
  const refill='Refill '+guards+'/'+capacity+' · '+(wait?wait+'s':'50')
  if($('send3').textContent!==refill)$('send3').textContent=refill
  $('tool4').querySelector('span').textContent='+ Bow ('+s[14]+')'
  $('tool7').lastChild.textContent=s[7]
  $('speed').textContent=speed+'×';$('pause').textContent=paused?'Resume':'Pause'
  $('aim').textContent=mode===7?'Cancel aim':'Aim catapult'
  $('aim').classList.toggle('active',mode===7)
  $('fire').disabled=!mark||s[10]>s[9]||!s[4]
  $('fire').textContent=s[10]>s[9]?'Reload '+((s[10]-s[9])/25).toFixed(1)+'s':'Fire'
 }
 let origin=null,multi=false
 function preview(e,commit){
  const p=world.pick(e.clientX,e.clientY)
  if(!p||e.clientY<$('hud').querySelector('header').getBoundingClientRect().bottom||e.clientY>$('planning').parentElement.getBoundingClientRect().top){
   F.Cancel();refresh();origin=null;return
  }
  if(mode===7){mark=p;refresh();return}
  if(!mode||state[0])return
  origin??=p[2]
  valid=F.Plan(mode,origin,p[2],commit);refresh()
  if(commit){
   if(valid){save(true);tone(176,88,.14,.18)}
   notify(F.Message())
  }else if(state[16])notify(valid?labels[mode]+' · '+state[15]+' gold':F.Message(),1800)
 }
 canvas.onpointerdown=e=>{
  if(e.button!==0)return
  canvas.setPointerCapture(e.pointerId)
  pointers.set(e.pointerId,[e.clientX,e.clientY])
  if(pointers.size===1){multi=false;origin=null;preview(e,false)}
  else {multi=true;F.Cancel();refresh()}
 }
 function gesture(){
  let [[x,y],[u,v]]=[...pointers.values()]
  return [(x+u)*.5,(y+v)*.5,Math.max(3,Math.hypot(x-u,y-v)),Math.atan2(y-v,x-u)]
 }
 canvas.onpointermove=e=>{
  const prev=pointers.get(e.pointerId)
  if(!prev)return
  const old=pointers.size===2?gesture():null
  pointers.set(e.pointerId,[e.clientX,e.clientY])
  if(old){
   const g=gesture();world.move(g[0]-old[0],g[1]-old[1],g[2]/old[2],g[3]-old[3])
  }else if(!multi){
   if(!mode)world.move(e.clientX-prev[0],e.clientY-prev[1])
   else preview(e,false)
  }
  dirty=true
 }
 canvas.onpointerup=e=>{
  if(!pointers.delete(e.pointerId)||multi)return
  if(mode)preview(e,true)
 }
 canvas.onpointercancel=()=>{pointers.clear();F.Cancel();refresh()}
 canvas.oncontextmenu=e=>e.preventDefault()
 canvas.onwheel=e=>{e.preventDefault();world.move(0,0,Math.exp(-e.deltaY*.001));dirty=true}
 addEventListener('resize',()=>dirty=true)
 document.addEventListener('visibilitychange',()=>{
  if(document.hidden&&state[0]===1){paused=true;refresh()}
  last=performance.now()
 })
 function frame(t){
  const active=state[0]===1&&!paused&&$('curtain').hidden&&!document.hidden
  if(active){
   lag=Math.min(160,lag+Math.max(0,t-last)*speed)
   if(lag>=40){
    const ticks=Math.floor(lag/40);lag-=ticks*40
    const burn=state[11],kills=state[8]
    F.Tick(ticks);refresh()
    if(state[11]!==burn)tone(142,25,.85,.44)
    else if(kills!==state[8])tone(425,150,.09)
    if(state[0]!==1){
     best=Math.max(best,state[1]-1);save();mode=0;mark=null;refresh()
     if(state[0]===2)modal('The keep has fallen','Waves held · '+(state[1]-1)+'    /    Kills · '+state[8]+'    /    Best · '+best,[['New run',restart]])
     else {tone(330,880,.8,.15);notify(F.Message()+' · Repair and reinforce.',6500)}
    }
   }
  }
  if(t>noticeUntil&&$('notice').textContent)notify('',0)
  if(dirty||active){world.draw(state,state[0]===1?lag/40:1,mark,valid);dirty=false}
  last=t;requestAnimationFrame(frame)
 }
 if(!saved)save()
 $('hud').hidden=false;refresh();close()
 notify(!storage?'Storage unavailable. Progress lasts for this tab.':saved&&state[1]>1?'Castle restored.':'Begin wave to march out. Refill replaces lost infantry.',5000)
 requestAnimationFrame(frame)
}
boot().catch(e=>{console.error(e);modal('Could not load the field',String(e.message),[['Retry',()=>location.reload()]])})
if('serviceWorker' in navigator)navigator.serviceWorker.register('./offline.js',{updateViaCache:'none'}).catch(e=>console.warn('Offline storage unavailable',e))
