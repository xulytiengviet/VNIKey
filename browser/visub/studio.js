'use strict';
(()=>{
 const $=id=>document.getElementById(id);let active=null,record=null,mediaURL=null,recorded=null,reading=false,readToken=0;
 const status=t=>$('studioStatus').textContent=t;
 const input=()=>$('studioInput').value.trim();const output=()=>$('studioOutput').value.trim();
 const source=()=>$('studioSource').value,target=()=>$('studioTarget').value;
 const setOutput=t=>{$('studioOutput').value=t;};
 function download(blob,name){const u=URL.createObjectURL(blob),a=document.createElement('a');a.href=u;a.download=name;a.click();setTimeout(()=>URL.revokeObjectURL(u),5000);}
 function busy(on){for(const b of document.querySelectorAll('[data-studio-job]'))b.disabled=on;$('studioCancel').disabled=!on;}
 async function online(label,fn,ms=60000){if(active||record)return;const c=new AbortController();active=c;busy(true);let timer;
  try{const config=await window.visubDeepSeekConfig();if(!config?.key)throw Error('Lưu API Key ở mục cấu hình DeepSeek');if(!confirm(label+'? Nội dung đã chọn sẽ gửi tới DeepSeek và có thể tính phí.'))return;
   if(!await chrome.permissions.request({origins:['https://api.deepseek.com/*']}))throw Error('Chưa cấp quyền API');if(c.signal.aborted)return;timer=setTimeout(()=>c.abort(),ms);status('Đang xử lý…');await fn(config,c.signal);if(!c.signal.aborted)status('Hoàn tất - xem lại kết quả');
  }catch(e){status(c.signal.aborted?'Đã hủy hoặc quá thời gian':'Lỗi: '+e.message);}finally{clearTimeout(timer);active=null;busy(false);}
 }
 $('studioCancel').onclick=()=>active?.abort();
 function textJob(task){const text=input(),a=source(),b=target();if(!text){status('Nhập văn bản trước');return;}
  return online('Gửi văn bản '+(task==='translate'?'để dịch':task==='summary'?'để tóm tắt':'để hỏi đáp'),async(config,signal)=>{
   if(task==='translate'){if(a===b){setOutput(text);return;}const parts=StudioCore.sections(text);if(parts.length>12)throw Error('Tối đa 12 đoạn; chia văn bản nhỏ hơn');let result=[];for(const part of parts){if(signal.aborted)throw Error('Canceled');result.push(await DeepSeek.request({...config,task:'translate',text:part,source:a,target:b,signal}));}setOutput(result.join(''));}
   else{if(text.length>4000)throw Error('Tóm tắt/hỏi đáp tối đa 4.000 ký tự mỗi lượt; chia nhỏ bản ghi');setOutput(await DeepSeek.request({...config,task,text,source:a,target:b,signal}));}
  },90000);}
 $('studioTranslate').onclick=()=>textJob('translate');$('studioSummary').onclick=()=>textJob('summary');$('studioAsk').onclick=()=>textJob('ask');
 $('studioFromVoice').onclick=()=>{$('studioInput').value=$('voicePreview').value;$('studioSource').value=$('voiceLanguage').value;};
 $('studioFromMeeting').onclick=()=>{$('studioInput').value=window.visubTranscript?.()||'';$('studioSource').value=$('sourceLanguage').value;};
 $('studioSwap').onclick=()=>{const a=source();$('studioSource').value=target();$('studioTarget').value=a;};
 $('studioWeb').onclick=async()=>{try{const [tab]=await chrome.tabs.query({active:true,currentWindow:true});const [r]=await chrome.scripting.executeScript({target:{tabId:tab.id},func:()=>String(window.getSelection()||'').slice(0,40001)});if(!r.result?.trim())throw Error('Hãy bôi đen văn bản trên trang');if(r.result.length>40000)throw Error('Đoạn chọn quá dài');$('studioInput').value=r.result;status('Đã lấy đoạn chọn; chưa gửi API');}catch(e){status('Không lấy được văn bản: '+e.message);}};
 $('studioOCR').onclick=()=>{const file=$('studioDoc').files[0];if(!file){status('Chọn ảnh/PDF trước');return;}online('Tải ảnh/PDF lên OCR',async(config,signal)=>{const t=StudioCore.chooseText(await MediaAPI.ocr(config.key,file,signal));if(t.length>40000)throw Error('Tài liệu vượt 40.000 ký tự; chia PDF nhỏ hơn');$('studioInput').value=t;setOutput('');},190000);};
 async function transcribe(blob,config,signal){
  if(blob.size>32*1024*1024)throw Error('File nguồn tối đa 32 MiB');const ctx=new AudioContext();let audio;
  try{audio=await ctx.decodeAudioData(await blob.arrayBuffer());}finally{await ctx.close();}
  if(signal.aborted)throw Error('Canceled');if(audio.duration>600)throw Error('File tối đa 10 phút mỗi lượt; chia file dài hơn');
  const results=[];for(let start=0;start<audio.duration;start+=60){if(signal.aborted)throw Error('Canceled');const count=Math.min(Math.ceil((audio.duration-start)*16000),960000),offline=new OfflineAudioContext(1,count,16000),node=offline.createBufferSource();node.buffer=audio;node.connect(offline.destination);node.start(0,start,Math.min(60,audio.duration-start));const rendered=await offline.startRendering();if(signal.aborted)throw Error('Canceled');const wav=new Blob([StudioCore.wav(rendered.getChannelData(0))],{type:'audio/wav'});results.push(await MediaAPI.asr(config.key,wav,signal));setOutput(results.join('\n'));status('Đã nhận dạng '+Math.min(Math.ceil(start+60),Math.ceil(audio.duration))+' giây');}
 }
 $('studioASR').onclick=()=>{const blob=$('studioAudio').files[0]||recorded;if(!blob){status('Chọn file hoặc ghi âm trước');return;}online('Gửi audio đã chọn để phiên âm', (cfg,s)=>transcribe(blob,cfg,s),600000);};
 $('studioRecord').onclick=async()=>{if(record||active||reading||window.visubIsActive?.()||window.visubMicActive?.()){status('Dừng phiên đang hoạt động trước');return;}const state={stream:null,r:null,parts:[],timer:null,closed:false};record=state;$('studioRecord').disabled=true;$('studioRecordStop').disabled=false;try{
  state.stream=await navigator.mediaDevices.getUserMedia({audio:true});if(state.closed){state.stream.getTracks().forEach(t=>t.stop());return;}
  const r=new MediaRecorder(state.stream);state.r=r;r.ondataavailable=e=>{if(e.data.size)state.parts.push(e.data);};r.onstop=()=>{clearTimeout(state.timer);state.stream.getTracks().forEach(t=>t.stop());if(!state.closed){recorded=new Blob(state.parts,{type:r.mimeType});status('Đã ghi âm cục bộ; chọn Phiên âm hoặc tải file');}record=null;$('studioRecord').disabled=false;$('studioRecordStop').disabled=true;};r.onerror=()=>{state.closed=true;stopRecord();status('Lỗi ghi âm');};r.start(1000);state.timer=setTimeout(stopRecord,120000);status('Đang ghi âm micro (tối đa 120 giây)');
 }catch(e){state.stream?.getTracks().forEach(t=>t.stop());record=null;$('studioRecord').disabled=false;$('studioRecordStop').disabled=true;status('Micro: '+e.message);}};
 function stopRecord(){const s=record;if(!s)return;clearTimeout(s.timer);if(s.r&&s.r.state!=='inactive'){s.r.stop();}else{s.closed=true;s.stream?.getTracks().forEach(t=>t.stop());record=null;$('studioRecord').disabled=false;$('studioRecordStop').disabled=true;}}
 $('studioRecordStop').onclick=stopRecord;$('studioRecordSave').onclick=()=>{if(recorded)download(recorded,recorded.type.includes('ogg')?'voice-memo.ogg':'voice-memo.webm');else status('Chưa có ghi âm');};
 window.studioRecording=()=>!!record||reading;
 function stopRead(){readToken++;reading=false;globalThis.speechSynthesis?.cancel();$('studioPlayer').pause();}
 $('studioRead').onclick=()=>{if(record||window.visubIsActive?.()||window.visubMicActive?.()){status('Dừng thu âm trước khi đọc');return;}const text=output()||input();if(!text||!globalThis.speechSynthesis){status('Không có văn bản hoặc TTS');return;}stopRead();const token=readToken;reading=true;const chunks=StudioCore.sections(text,240);let i=0;const lang=StudioCore.locales[output()?target():source()];const next=()=>{if(token!==readToken)return;if(i>=chunks.length){reading=false;status('Đã đọc xong');return;}const u=new SpeechSynthesisUtterance(chunks[i++]);u.lang=lang;const voice=speechSynthesis.getVoices().find(v=>v.lang===lang)||speechSynthesis.getVoices().find(v=>v.lang.split('-')[0]===lang.split('-')[0]);if(voice)u.voice=voice;u.onend=next;u.onerror=()=>{if(token===readToken){reading=false;status('TTS không khả dụng');}};speechSynthesis.speak(u);};next();};
 $('studioReadStop').onclick=stopRead;
 $('studioTTS').onclick=()=>{const text=output()||input();if(!text||text.length>10000){status('TTS cần 1–10.000 ký tự');return;}online('Gửi văn bản để tạo WAV',async(config,signal)=>{const b=await MediaAPI.tts(config.key,text,$('studioVoice').value,signal);if(signal.aborted)return;if(mediaURL)URL.revokeObjectURL(mediaURL);mediaURL=URL.createObjectURL(b);$('studioPlayer').src=mediaURL;$('studioWav').disabled=false;});};
 $('studioWav').onclick=()=>{if(mediaURL){const a=document.createElement('a');a.href=mediaURL;a.download='VNIKey-voiceover.wav';a.click();}};
 $('studioSave').onclick=()=>download(new Blob([output()||input()],{type:'text/plain;charset=utf-8'}),'VNIKey-transcript.txt');
 $('studioUseOutput').onclick=()=>{$('studioInput').value=output();$('studioSource').value=target();setOutput('');};
 window.addEventListener('pagehide',()=>{active?.abort();if(record){record.closed=true;stopRecord();}stopRead();if(mediaURL)URL.revokeObjectURL(mediaURL);});busy(false);
})();
