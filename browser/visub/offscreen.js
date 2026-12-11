'use strict';
let live=null;
function emit(s,type,data={}){chrome.runtime.sendMessage({to:'panel',id:s.id,type,...data}).catch(()=>{});}
function cleanup(s){if(live!==s)return;live=null;clearInterval(s.watch);clearInterval(s.meter);clearTimeout(s.restart);if(s.rec){s.rec.onend=null;try{s.rec.abort();}catch{}}s.stream?.getTracks().forEach(t=>t.stop());s.ctx?.close().catch(()=>{});}
function fatal(s,reason){if(live!==s)return;cleanup(s);chrome.runtime.sendMessage({to:'worker',type:'fatal',id:s.id,reason}).catch(()=>{});}
function listen(s){
 if(live!==s)return;
 const SR=globalThis.SpeechRecognition||globalThis.webkitSpeechRecognition;if(!SR)throw Error('Chrome thiếu SpeechRecognition');
 const r=new SR();s.rec=r;r.lang=s.language;r.continuous=true;r.interimResults=true;r.maxAlternatives=1;
 const seen=new Set();
 r.onstart=()=>emit(s,'status',{text:'Đang nghe âm thanh tab'});
 r.onresult=e=>{if(live!==s)return;let interim='';for(let i=e.resultIndex;i<e.results.length;i++){const item=e.results[i],ja=item[0]?.transcript?.trim();if(!ja)continue;if(item.isFinal){if(seen.has(i))continue;seen.add(i);s.failures=0;emit(s,'segment',{ja,elapsed:Date.now()-s.started,seq:++s.seq});}else interim+=ja;}emit(s,'interim',{ja:interim});};
 r.onerror=e=>{if(live!==s)return;if(['not-allowed','service-not-allowed','audio-capture','language-not-supported'].includes(e.error)||e.error==='network'&&++s.failures>=4)fatal(s,'ASR: '+e.error);else emit(s,'status',{text:'ASR: '+e.error+'; thử kết nối lại'});};
 r.onend=()=>{if(live===s)s.restart=setTimeout(()=>{try{listen(s);}catch(e){fatal(s,e.message);}},Math.min(5000,350+500*s.failures));};
 // Never call start without the selected tab audio track.
 r.start(s.stream.getAudioTracks()[0]);
}
async function start(m){
 if(live)cleanup(live);const s={id:m.id,language:m.language,started:Date.now(),beat:Date.now(),seq:0,failures:0};live=s;
 try{
 s.stream=await navigator.mediaDevices.getUserMedia({audio:{mandatory:{chromeMediaSource:'tab',chromeMediaSourceId:m.streamId}},video:false});
 if(live!==s){s.stream.getTracks().forEach(t=>t.stop());throw Error('Đã hủy');}
 const track=s.stream.getAudioTracks()[0];if(!track||track.readyState!=='live')throw Error('Không có âm thanh tab');
 track.onended=()=>fatal(s,'Luồng âm thanh kết thúc');
 s.ctx=new AudioContext();const source=s.ctx.createMediaStreamSource(s.stream);source.connect(s.ctx.destination);
 const analyser=s.ctx.createAnalyser();analyser.fftSize=512;source.connect(analyser);
 const data=new Float32Array(512);s.meter=setInterval(()=>{analyser.getFloatTimeDomainData(data);emit(s,'audio',{level:Math.sqrt(data.reduce((a,v)=>a+v*v,0)/data.length)});},500);
 await s.ctx.resume();if(live!==s)throw Error('Đã hủy');if(s.ctx.state!=='running')throw Error('Không thể phát lại âm thanh tab');
 listen(s);s.watch=setInterval(()=>{if(Date.now()-s.beat>50000)fatal(s,'Bảng điều khiển đã đóng hoặc mất kết nối');},5000);return {ok:true};
 }catch(e){cleanup(s);return {ok:false,error:e.message};}
}
chrome.runtime.onMessage.addListener((m,s,r)=>{if(m?.to!=='off'||s.id!==chrome.runtime.id||s.tab)return;if(m.type==='start'){start(m).then(r);return true;}if(m.type==='stop'){if(live?.id===m.id)cleanup(live);r({ok:true});}if(m.type==='beat'){if(live?.id===m.id){live.beat=Date.now();r({ok:true});}else r({ok:false});}});
