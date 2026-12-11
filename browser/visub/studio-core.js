'use strict';
(function(root){
 const languages=Object.freeze({vi:'Tiếng Việt',en:'English',ja:'日本語'});
 const locales=Object.freeze({vi:'vi-VN',en:'en-US',ja:'ja-JP'});
 function pair(source,target){if(!Object.hasOwn(languages,source)||!Object.hasOwn(languages,target))throw Error('Ngôn ngữ không hợp lệ');return {source,target,locale:locales[source]};}
 function wav(samples,rate=16000){if(!Number.isInteger(rate)||rate<8000||rate>48000||samples.length>rate*120)throw Error('Audio vượt giới hạn');const b=new ArrayBuffer(44+samples.length*2),d=new DataView(b);const tag=(at,s)=>{for(let i=0;i<s.length;i++)d.setUint8(at+i,s.charCodeAt(i));};tag(0,'RIFF');d.setUint32(4,b.byteLength-8,true);tag(8,'WAVE');tag(12,'fmt ');d.setUint32(16,16,true);d.setUint16(20,1,true);d.setUint16(22,1,true);d.setUint32(24,rate,true);d.setUint32(28,rate*2,true);d.setUint16(32,2,true);d.setUint16(34,16,true);tag(36,'data');d.setUint32(40,samples.length*2,true);for(let i=0;i<samples.length;i++){const v=Math.max(-1,Math.min(1,Number.isFinite(samples[i])?samples[i]:0));d.setInt16(44+i*2,v<0?v*32768:v*32767,true);}return b;}
 function sections(text,max=3500){if(max<2)throw Error('Chunk limit');const out=[];let p='';for(const c of text){if(p.length+c.length>max){out.push(p);p='';}p+=c;}if(p)out.push(p);return out;}
 function chooseText(pages){if(!Array.isArray(pages)||!pages.length)throw Error('OCR không trả trang');if(pages.some(p=>p.finish_reason!=='stop'||typeof p.text!=='string'))throw Error('OCR chưa đầy đủ; chia file nhỏ hơn');return pages.map(p=>'[Trang '+(p.index+1)+']\n'+p.text).join('\n\n');}
 function cache(limit=128){const m=new Map();return {get(k){if(!m.has(k))return;const v=m.get(k);m.delete(k);m.set(k,v);return v;},set(k,v){m.delete(k);m.set(k,v);if(m.size>limit)m.delete(m.keys().next().value);},clear(){m.clear();},get size(){return m.size;}};}
 const api={languages,locales,pair,wav,sections,chooseText,cache};if(typeof module==='object')module.exports=api;else root.StudioCore=api;
})(globalThis);
