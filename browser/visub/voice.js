'use strict';
(()=>{
 const $=id=>document.getElementById(id);
 let rec=null,generation=0,busy=false,abort=null,voiceBase='',finals=[];
 function status(text){$('voiceStatus').textContent=text;}
 function preview(){$('voicePreview').value=$('vniMode').checked?VNIKeyCore.convertDraft($('voiceDraft').value):$('voiceDraft').value.normalize('NFC');}
 function controls(){$('micStart').disabled=!!rec||busy;$('micStop').disabled=!rec;$('voicePolish').disabled=!!rec||busy;$('voiceDraft').readOnly=!!rec||busy;$('vniMode').disabled=!!rec||busy;$('voiceLanguage').disabled=!!rec||busy;}
 $('voiceDraft').oninput=preview;$('vniMode').onchange=preview;
 function stop(){generation++;const r=rec;rec=null;if(r){r.onend=null;try{r.abort();}catch{}}$('voiceInterim').textContent='';controls();}
 $('micStart').onclick=()=>{
  if(rec||busy)return;
  if(window.visubIsActive?.()||window.studioRecording?.()){status('Dừng phiên nghe video trước khi mở micro.');return;}
  const SR=globalThis.SpeechRecognition||globalThis.webkitSpeechRecognition;if(!SR){status('Trình duyệt không hỗ trợ nhận dạng giọng nói.');return;}
  const r=new SR(),token=++generation;rec=r;voiceBase=$('voiceDraft').value;finals=[];$('vniMode').checked=false;$('voiceResult').value='';
  r.lang=StudioCore.locales[$('voiceLanguage').value];r.continuous=true;r.interimResults=true;r.maxAlternatives=1;
  r.onstart=()=>{if(token===generation)status('Đang nghe micro');};
  r.onresult=e=>{if(token!==generation)return;let interim=[];for(let i=e.resultIndex;i<e.results.length;i++){const item=e.results[i],text=item[0]?.transcript?.trim();if(!text)continue;if(item.isFinal)finals[i]=text;else interim.push(text);}
   $('voiceDraft').value=[voiceBase,...finals.filter(Boolean)].filter(Boolean).join(' ').slice(0,4000);$('voiceInterim').textContent=interim.join(' ');preview();};
  r.onerror=e=>{if(token!==generation)return;stop();status('Micro/ASR: '+e.error);};
  r.onend=()=>{if(token!==generation)return;rec=null;$('voiceInterim').textContent='';controls();status('Phiên kết thúc; có thể bắt đầu lại.');};
  try{r.start();status('Đang xin quyền micro…');controls();}catch(e){stop();status(e.message);}
 };
 $('micStop').onclick=()=>{if(rec){try{rec.stop();status('Đang hoàn tất lời nói…');}catch{stop();}}};
 window.visubMicActive=()=>!!rec;
 $('voicePolish').onclick=async()=>{
  if(rec||busy||!$('voicePreview').value.trim())return;
  const input=$('voicePreview').value;busy=true;controls();try{if(!await chrome.permissions.request({origins:['https://api.deepseek.com/*']})){status('Chưa cấp quyền DeepSeek');return;}
  const config=await window.visubDeepSeekConfig();if(!config?.key){status('Nhập và lưu API Key tại mục DeepSeek phía trên.');return;}
  const c=new AbortController();abort=c;const timer=setTimeout(()=>c.abort(),15000);
  try{status('Đang chỉnh bằng DeepSeek…');const text=await DeepSeek.request({...config,task:'polish',text:input,source:$('voiceLanguage').value,target:$('voiceLanguage').value,signal:c.signal});if($('voicePreview').value!==input){status('Bản nháp đã thay đổi, không ghi đè.');return;}$('voiceResult').value=text;status('Đã có gợi ý; xem lại trước khi sao chép.');}catch(e){status('Không chỉnh được: '+e.message);}finally{clearTimeout(timer);abort=null;}
  }catch(e){status('Không chỉnh được: '+e.message);}finally{busy=false;controls();}
 };
 $('voiceCopy').onclick=async()=>{try{await navigator.clipboard.writeText($('voiceResult').value||$('voicePreview').value);status('Đã sao chép');}catch{status('Hãy chọn văn bản và sao chép thủ công.');}};
 $('voiceUse').onclick=()=>{if(!rec&&!busy&&$('voiceResult').value){$('voiceDraft').value=$('voiceResult').value;$('vniMode').checked=false;$('voiceResult').value='';preview();}};
 $('voiceDraft').addEventListener('input',()=>{$('voiceResult').value='';});
 window.addEventListener('pagehide',()=>{stop();abort?.abort();});controls();preview();
})();
