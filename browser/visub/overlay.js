(()=>{'use strict';if(globalThis.__vniVisub)return;globalThis.__vniVisub=true;
 let host,id,ja,vi;function mount(){if(!host)return;const target=document.fullscreenElement||document.body||document.documentElement;if(host.parentNode!==target)target.append(host);}
 document.addEventListener('fullscreenchange',mount);
 chrome.runtime.onMessage.addListener(m=>{if(m?.to!=='overlay')return;
 if(m.type==='init'){host?.remove();id=m.id;host=document.createElement('div');host.style.cssText='position:fixed;left:5%;right:5%;bottom:12%;z-index:2147483647;pointer-events:none;text-align:center';const shadow=host.attachShadow({mode:'closed'});const box=document.createElement('div');box.style.cssText='display:inline-block;background:rgba(0,0,0,.82);color:white;font:600 24px/1.5 sans-serif;padding:8px 16px;border-radius:8px;white-space:pre-wrap';ja=document.createElement('div');ja.style.cssText='font-size:16px;color:#ddd';vi=document.createElement('div');box.append(ja,vi);shadow.append(box);mount();host.hidden=true;}
 if(id!==m.id||!host)return;if(m.type==='remove'){host.remove();host=null;id=null;}
 if(m.type==='caption'){ja.textContent=m.bilingual?m.ja:'';vi.textContent=m.vi||(!m.bilingual?'Đang chờ dịch…':'');host.hidden=false;mount();}
 });})();
