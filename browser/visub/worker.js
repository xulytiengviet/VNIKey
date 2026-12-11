'use strict';
const KEY='visub', OFF='offscreen.html';
let queue=Promise.resolve();
const serial=f=>{const p=queue.then(f,f);queue=p.catch(()=>{});return p;};
const get=async()=> (await chrome.storage.session.get(KEY))[KEY];
const send=(type,data={})=>chrome.runtime.sendMessage({to:'off',type,...data});
const has=async()=> (await chrome.runtime.getContexts({contextTypes:['OFFSCREEN_DOCUMENT'],documentUrls:[chrome.runtime.getURL(OFF)]})).length>0;
async function overlay(s,type,data={}){try{await chrome.tabs.sendMessage(s.tab,{to:'overlay',type,id:s.id,...data});return true;}catch{return false;}}
async function stop(id,reason='Đã dừng'){
 const s=await get();if(!s||id&&id!==s.id)return;
 await chrome.storage.session.remove(KEY);
 try{if(await has()){try{await send('stop',{id:s.id});}finally{await chrome.offscreen.closeDocument();}}}catch{}
 await overlay(s,'remove');
 await chrome.action.setBadgeText({tabId:s.tab,text:''}).catch(()=>{});
 chrome.runtime.sendMessage({to:'panel',type:'stopped',id:s.id,reason}).catch(()=>{});
}
async function start(m){
 if(!['vi-VN','en-US','ja-JP'].includes(m.language))throw Error('Ngôn ngữ không hợp lệ');await stop();const tab=await chrome.tabs.get(m.tab);if(!tab.active)throw Error('Hãy chọn tab video trước.');
 const s={id:m.id,tab:tab.id};await chrome.storage.session.set({[KEY]:s});
 try{
 const streamId=await chrome.tabCapture.getMediaStreamId({targetTabId:tab.id});
 if(!await has())await chrome.offscreen.createDocument({url:OFF,reasons:['USER_MEDIA'],justification:'Thu âm tab đã chọn và phát lại âm thanh'});
 let layer=false;try{await chrome.scripting.executeScript({target:{tabId:tab.id},files:['overlay.js']});layer=await overlay(s,'init');}catch{}
 const r=await send('start',{id:s.id,streamId,language:m.language});if(!r?.ok)throw Error(r?.error||'Không mở được ASR');
 await chrome.action.setBadgeText({tabId:tab.id,text:'ON'});return {ok:true,layer};
 }catch(e){await stop(s.id,e.message);throw e;}
}
chrome.action.onClicked.addListener(tab=>chrome.sidePanel.open({tabId:tab.id}).catch(console.error));
chrome.runtime.onMessage.addListener((m,s,r)=>{
 if(m?.to!=='worker'||s.id!==chrome.runtime.id||s.tab)return;
 (async()=>{if(m.type==='start')return serial(()=>start(m));
 if(m.type==='stop'||m.type==='fatal'){await serial(()=>stop(m.id,m.reason));return {ok:true};}
 const state=await get();if(!state||m.id!==state.id)return {ok:false};
 if(m.type==='beat')return send('beat',{id:m.id});
 if(m.type==='caption')return {ok:await overlay(state,'caption',{ja:m.ja,vi:m.vi,bilingual:m.bilingual})};
 return {ok:false};})().then(r,e=>r({ok:false,error:String(e.message||e)}));return true;
});
chrome.tabs.onRemoved.addListener(tab=>serial(async()=>{const s=await get();if(s?.tab===tab)await stop(s.id,'Tab đã đóng');}));
chrome.tabs.onUpdated.addListener((tab,info)=>{if(info.status==='loading')serial(async()=>{const s=await get();if(s?.tab===tab)await stop(s.id,'Trang đã tải lại');});});
