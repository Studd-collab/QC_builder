// Kører før appens egen kode. Appen spørger self.claude efter "db" og "downloads"; her svarer programmet,
// så data havner i datafilen, og filer gemmes med Windows' eget Gem-vindue. index.html er uændret.
(()=>{
if(window.top!==window)return;
const api=async(name,body,q)=>{
 const r=await fetch('/api/'+name+(q?'?'+encodeURIComponent(q):''),{method:'POST',body:body??null});
 const j=await r.json().catch(()=>({}));if(!r.ok)throw new Error(j.message||'Ukendt fejl');return j;
};
const COLS=['groups','analytes','runs','log','settings'];
let state=null,info={},dirty=false,busy=null,failed=false,frozen=false;

/* ---------- gemning ---------- */
function banner(msg){
 let b=document.getElementById('qc-fejl');const sync=document.getElementById('sync');
 if(sync)sync.style.visibility=msg?'hidden':''; // "Gemt på denne pc" passer ikke, mens gemning fejler
 if(!msg){b?.remove();return}
 if(!b){b=document.createElement('div');b.id='qc-fejl';b.setAttribute('role','alert');b.style.cssText='position:sticky;top:0;z-index:99;background:#A4262C;color:#fff;padding:10px 16px;font-weight:600';document.body.prepend(b)}
 b.textContent=msg;
}
// skriver hele datafilen; mange ændringer lige efter hinanden bliver til én gemning
function save(){
 if(frozen)return Promise.resolve();
 dirty=true;
 return busy||(busy=(async()=>{
  try{while(dirty&&!frozen){
   await new Promise(r=>setTimeout(r,20));dirty=false;
   await api('save',JSON.stringify({format:'qc-chart-builder',version:1,...state,gemt:new Date().toISOString()}));
  }failed=false;banner('')}
  catch(e){dirty=true;failed=true;banner('Ændringerne er IKKE gemt i datafilen. Programmet prøver igen. ('+e.message+')');setTimeout(save,3000)}
  finally{busy=null}
 })());
}
// venter på appens egen forsinkelse (0,5 s efter sidste tast) og gemmer resten
async function flush(){
 document.activeElement?.blur?.();
 await new Promise(r=>setTimeout(r,650));
 if(busy)await busy;if(dirty)await save();
 return !dirty&&!failed;
}

/* ---------- det, appen bruger ---------- */
const loaded=(async()=>{
 const r=await api('data');info=r;state=r.data||{};
 COLS.forEach(c=>state[c]=state[c]||{});
})();
loaded.then(()=>window.chrome.webview.postMessage('ready'),e=>banner('Datafilen kunne ikke læses: '+e.message));
const db={collection:c=>({
 doc:id=>({
  set:async body=>{(state[c]=state[c]||{})[id]=body;save()},
  delete:async()=>{if(state[c])delete state[c][id];save()}
 }),
 onSnapshot:cb=>{setTimeout(()=>cb({docs:Object.entries(state[c]||{}).map(([id,v])=>({id,data:()=>v})),metadata:{fromCache:false}}),0);return()=>{}}
})};
const downloads={save:async({filename,data})=>{
 const r=await api('export',await new Blob([data]).arrayBuffer(),filename);
 if(r.status!=='ok')throw Object.assign(new Error('Annulleret'),{code:'declined'});
}};
self.claude={use:async n=>{if(n==='db'){await loaded;return db}return n==='downloads'?downloads:null}};

/* ---------- lukning ---------- */
window.chrome.webview.addEventListener('message',async e=>{if(e.data==='flush')window.chrome.webview.postMessage('flushed:'+(await flush()?'ok':'fejl'))});

/* ---------- kortet "Datafil" under Indstillinger ---------- */
const esc=s=>String(s??'').replace(/[&<>"']/g,c=>'&#'+c.charCodeAt(0)+';');
function card(){
 const main=document.getElementById('main');if(!main||!info.file||!main.querySelector('#s-wb')||document.getElementById('qc-datafil'))return;
 const s=document.createElement('section');s.id='qc-datafil';s.className='card';s.style.cssText='padding:20px;display:flex;flex-direction:column;gap:12px;max-width:760px';
 s.innerHTML=`<h2>Datafil</h2>
 <p style="margin:0;user-select:text;overflow-wrap:anywhere"><b>${esc(info.file)}</b></p>
 <p class="hint">Alt gemmes automatisk i denne fil på pc'en. Programmet lægger selv en kopi pr. dag i mappen Sikkerhedskopier ved siden af. Gem også jævnligt en kopi et andet sted, fx på afdelingens drev.</p>
 <div class="btns"><button class="btn" type="button" data-qc="folder">Åbn mappen</button><button class="btn" type="button" data-qc="backup">Gem en sikkerhedskopi…</button><button class="btn" type="button" data-qc="import">Indlæs data fra fil…</button></div>
 <p class="hint">Bygget fra appens version ${esc(info.build)}</p>`;
 main.append(s);
}
document.addEventListener('DOMContentLoaded',()=>{new MutationObserver(card).observe(document.getElementById('main'),{childList:true});loaded.then(card)});
document.addEventListener('click',async e=>{
 const b=e.target.closest?.('[data-qc]');if(!b||b.disabled)return;b.disabled=true;
 try{
  if(b.dataset.qc==='folder')await api('folder');
  else if(!await flush())banner('Ændringerne er IKKE gemt i datafilen, så det kan ikke gøres nu.');
  else if(b.dataset.qc==='backup')await api('backup');
  else{frozen=true;if((await api('import')).status==='ok'){location.reload();return}frozen=false;if(dirty)save()}
 }catch(x){frozen=false;banner('Det lykkedes ikke: '+x.message)}
 finally{b.disabled=false}
});
})();
