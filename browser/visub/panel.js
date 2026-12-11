'use strict';
const $=id=>document.getElementById(id);
const send=(type,data={})=>chrome.runtime.sendMessage({to:'worker',type,...data});
let id=null,beat=null,rows=[],translator=null,ready=null,preparing=false,controller=null,work=null,pending=[],latest=null;
const DS_KEY='visub.deepseek.session';
let displayed=null;let transcriptLanguage='ja';let dsConfig=null;const translationCache=StudioCore.cache(128);
const source=()=>$('sourceLanguage').value,target=()=>$('targetLanguage').value;
window.visubTranscript=()=>rows.map(r=>r.ja).join('\n');window.visubTranscriptLanguage=()=>transcriptLanguage;
window.visubDeepSeekConfig=async()=> (await chrome.storage.session.get(DS_KEY))[DS_KEY]||null;
window.visubIsActive=()=>!!id||preparing;
function dsStatus(text){$('dsStatus').textContent=text;}
window.visubDeepSeekConfig().then(c=>{if(c){$('dsModel').value=c.model;dsStatus('Đã có key trong phiên');}}).catch(()=>{});
$('dsSave').onclick=async()=>{if(id||preparing)return;const key=$('dsKey').value.trim(),model=$('dsModel').value;if(!/^[\x21-\x7e]{8,256}$/.test(key)){dsStatus('Nhập API Key hợp lệ');return;}await chrome.storage.session.set({[DS_KEY]:{key,model}});$('dsKey').value='';dsConfig=null;ready=null;translationCache.clear();dsStatus('Đã lưu key trong phiên; bấm Chuẩn bị để thử kết nối.');controls();};
$('dsForget').onclick=async()=>{if(id||preparing)return;await chrome.storage.session.remove(DS_KEY);$('dsKey').value='';dsConfig=null;ready=null;translationCache.clear();dsStatus('Đã xóa key phiên');controls();};
function status(s){$('status').textContent=s;}
function trans(s){$('translation').textContent=s;}
function controls(){$('sourceLanguage').disabled=$('targetLanguage').disabled=!!id||preparing;$('dsSave').disabled=$('dsForget').disabled=$('dsKey').disabled=$('dsModel').disabled=!!id||preparing;$('start').disabled=!!id||preparing||ready!==$('provider').value;$('stop').disabled=!id;$('prepare').disabled=!!id||preparing;$('provider').disabled=!!id||preparing;}
async function bounded(fn,ms){const c=new AbortController();controller=c;let t;try{return await Promise.race([Promise.resolve().then(()=>fn(c.signal)),new Promise((_,reject)=>{t=setTimeout(()=>{c.abort();reject(Error('Quá thời gian chờ'));},ms);})]);}finally{clearTimeout(t);if(controller===c)controller=null;}}
async function translate(ja,mode,context=[]){if(mode==='none'||source()===target())return '';const cacheKey=JSON.stringify([mode,dsConfig?.model,source(),target(),ja,context]);const hit=translationCache.get(cacheKey);if(hit!==undefined)return hit;const value=await bounded(async signal=>{if(mode==='native')return translator.translate(ja,{signal});if(mode==='deepseek')return DeepSeek.request({...dsConfig,task:'subtitle',text:ja,context,source:source(),target:target(),signal});const result=[];for(const q of Core.split(ja)){const u=new URL('https://api.mymemory.translated.net/get');u.searchParams.set('q',q);u.searchParams.set('langpair',source()+'|'+target());const r=await fetch(u,{signal,credentials:'omit',cache:'no-store',referrerPolicy:'no-referrer'});if(!r.ok)throw Error('HTTP '+r.status);const j=await r.json();if(Number(j.responseStatus)!==200||j.quotaFinished||!j.responseData?.translatedText)throw Error('MyMemory: '+(j.responseDetails||'Không có bản dịch'));result.push(j.responseData.translatedText);}return result.join(' ');},15000);translationCache.set(cacheKey,value);return value;}
for(const name of ['sourceLanguage','targetLanguage'])$(name).onchange=()=>{ready=null;translationCache.clear();translator?.destroy?.();translator=null;controls();};
$('provider').onchange=()=>{ready=null;translator?.destroy?.();translator=null;trans('Bấm Chuẩn bị / thử dịch');controls();};
$('prepare').onclick=async()=>{if(preparing||id)return;preparing=true;ready=null;controls();const mode=$('provider').value;let timer,prep;
 try{
 if(source()===target()){trans('Cùng ngôn ngữ - chỉ phiên âm');}
 else if(mode==='native'){if(!globalThis.Translator)throw Error('Chrome không có Translator API. Chọn DeepSeek, MyMemory hoặc chỉ phiên âm.');
 translator?.destroy?.();translator=null;prep=new AbortController();const promise=Translator.create({sourceLanguage:source(),targetLanguage:target(),signal:prep.signal,monitor(m){m.addEventListener('downloadprogress',e=>trans('Đang tải: '+Math.round(e.loaded*100)+'%'));}});promise.then(t=>{if(prep.signal.aborted)t.destroy?.();},()=>{});
 translator=await Promise.race([promise,new Promise((_,reject)=>{timer=setTimeout(()=>{prep.abort();reject(Error('Tải bộ dịch quá 60 giây'));},60000);})]);}
 else if(mode==='deepseek'){if(!await chrome.permissions.request({origins:['https://api.deepseek.com/*']}))throw Error('Chưa cấp quyền DeepSeek');dsConfig=await window.visubDeepSeekConfig();if(!dsConfig?.key)throw Error('Hãy lưu API Key trong mục cấu hình DeepSeek');}
 else if(mode==='online'){if(!await chrome.permissions.request({origins:['https://api.mymemory.translated.net/*']}))throw Error('Chưa cấp quyền gửi lời thoại đến MyMemory');}
 if(mode!=='none'&&source()!==target()){const sample={ja:'こんにちは',vi:'Xin chào',en:'Hello'}[source()];const vi=await translate(sample,mode);if(!vi?.trim())throw Error('Bản dịch thử trống');trans('Thử dịch: '+sample+' → '+vi);}else trans('Chỉ phiên âm');
 ready=mode;
 }catch(e){trans('Chưa sẵn sàng: '+e.message);}finally{clearTimeout(timer);preparing=false;controls();}
};
function reset(reason){id=null;clearInterval(beat);beat=null;controller?.abort();pending=[];latest=null;displayed=null;work=null;$('level').value=0;$('interim').textContent='';status(reason);controls();}
$('start').onclick=async()=>{if(window.visubMicActive?.()||window.studioRecording?.()){status('Dừng micro trước khi nghe video');return;}if(id||ready!==$('provider').value)return;const token=crypto.randomUUID();id=token;rows=[];pending=[];latest=null;displayed=null;transcriptLanguage=source();translationCache.clear();$('history').replaceChildren();controls();status('Đang kết nối tab…');
 try{const [tab]=await chrome.tabs.query({active:true,currentWindow:true});if(id!==token)return;const r=await send('start',{id:token,tab:tab.id,language:StudioCore.pair(source(),target()).locale});if(id!==token){send('stop',{id:token}).catch(()=>{});return;}if(!r?.ok)throw Error(r?.error||'Không thể bắt đầu');status(r.layer?'Đã kết nối tab':'Trang chặn lớp phủ; xem tại bảng bên');beat=setInterval(async()=>{try{if(!(await send('beat',{id:token}))?.ok&&id===token)reset('Phiên kết thúc');}catch{if(id===token)reset('Mất kết nối');}},10000);}catch(e){if(id===token){send('stop',{id:token}).catch(()=>{});reset('Lỗi: '+e.message);}}};
$('stop').onclick=()=>{const token=id;reset('Đã dừng');if(token)send('stop',{id:token}).catch(()=>{});};
function caption(row){if(!id||!row)return;if(!row.vi&&displayed?.vi&&$('provider').value!=='none')return;if(displayed&&row.start<displayed.start)return;displayed=row;$('ja').textContent=row.ja;$('vi').textContent=row.vi||(($('provider').value==='none'||source()===target())?'Chỉ phiên âm':'Đang chờ dịch…');send('caption',{id,ja:row.ja,vi:row.vi,bilingual:$('bilingual').checked||($('provider').value==='none'||source()===target())}).catch(()=>{});}
async function drain(token){if(work===token)return;work=token;try{while(id===token&&pending.length){const {row,label}=pending.shift();try{const at=rows.indexOf(row);const context=at<0?[]:rows.slice(Math.max(0,at-3),at).map(r=>r.ja);const vi=await translate(row.ja,$('provider').value,context);if(id!==token)break;row.vi=vi.trim();label.textContent=row.vi||'Chỉ phiên âm';caption(row);}catch(e){if(id!==token)break;label.textContent='Chưa dịch: '+e.message;trans(label.textContent);if(latest===row&&!displayed?.vi)$('vi').textContent=label.textContent;}}}finally{if(work===token)work=null;}}
chrome.runtime.onMessage.addListener((m,s)=>{if(m?.to!=='panel'||s.id!==chrome.runtime.id||s.tab||!id||m.id!==id)return;
 if(m.type==='stopped')reset(m.reason);if(m.type==='status')status(m.text);if(m.type==='interim')$('interim').textContent=m.ja;if(m.type==='audio')$('level').value=Math.min(1,m.level*5);
 if(m.type==='segment'){const row=Core.cue(rows,m);rows.push(row);latest=row;const entry=document.createElement('p'),label=document.createElement('span');entry.append(document.createTextNode(row.ja+' — '),label);label.textContent='Đang chờ dịch';$('history').prepend(entry);if(rows.length>2000){rows.shift();$('history').lastElementChild?.remove();}caption(row);if(pending.length>=8){const old=pending.shift();old.label.textContent='Bỏ qua do hàng đợi quá tải';}pending.push({row,label});drain(id);}
});
$('bilingual').onchange=()=>{if(displayed)caption(displayed);else if(latest)caption(latest);};
for(const format of ['srt','vtt','txt'])$(format).onclick=()=>{const text=Core.exportText(rows,format,$('bilingual').checked||($('provider').value==='none'||source()===target()));if(!rows.some(r=>r.vi||$('bilingual').checked&&r.ja||($('provider').value==='none'||source()===target())&&r.ja)){status('Chưa có phụ đề để xuất');return;}const url=URL.createObjectURL(new Blob([text],{type:'text/plain;charset=utf-8'}));const a=document.createElement('a');a.href=url;a.download='VNIKey-ViSub.'+format;a.click();setTimeout(()=>URL.revokeObjectURL(url),3000);};
window.addEventListener('pagehide',()=>{if(id)send('stop',{id,reason:'Đã đóng bảng điều khiển'}).catch(()=>{});});
controls();
