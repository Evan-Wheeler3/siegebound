const prefix='siegebound-twin-bridges-'
const cacheName=prefix+revision
const root=self.registration.scope
const urls=new Set(assets.map(name=>new URL(name,root).href))
self.addEventListener('install',event=>{
 event.waitUntil(caches.open(cacheName).then(cache=>cache.addAll([...urls].map(url=>new Request(url,{cache:'reload'})))).then(()=>self.skipWaiting()))
})
self.addEventListener('activate',event=>{
 event.waitUntil((async()=>{
  for(const old of await caches.keys())if(old.startsWith(prefix)&&old!==cacheName)await caches.delete(old)
  await self.clients.claim()
 })())
})
self.addEventListener('fetch',event=>{
 const request=event.request
 if(request.method!=='GET')return
 const url=new URL(request.url)
 url.search=''
 const key=url.href===root?root+'index.html':url.href
 if(!urls.has(key))return
 event.respondWith(caches.open(cacheName).then(async cache=>(await cache.match(key))||fetch(request)))
})
self.addEventListener('message',event=>{
 if(event.data==='game-revision')event.ports[0].postMessage(revision)
})
