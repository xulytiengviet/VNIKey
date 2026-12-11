'use strict';
(function(root){
 function stamp(ms,sep=','){ms=Math.max(0,Math.floor(ms));const p=(x,n=2)=>String(x).padStart(n,'0');return p(Math.floor(ms/3600000))+':'+p(Math.floor(ms/60000)%60)+':'+p(Math.floor(ms/1000)%60)+sep+p(ms%1000,3);}
 function cue(rows,segment){const end=Math.max(1000,segment.elapsed);const start=Math.max(rows.at(-1)?.end||0,end-3500);return {ja:segment.ja,vi:'',start,end:Math.max(start+250,end)};}
 function exportText(rows,format,bilingual){const data=rows.filter(r=>r.vi||bilingual&&r.ja);const line=r=>(bilingual?[r.ja,r.vi]:[r.vi]).filter(Boolean).join('\n');if(format==='txt')return data.map(line).join('\n\n');return (format==='vtt'?'WEBVTT\n\n':'')+data.map((r,i)=>(format==='srt'?(i+1)+'\n':'')+stamp(r.start,format==='vtt'?'.':',')+' --> '+stamp(r.end,format==='vtt'?'.':',')+'\n'+line(r)).join('\n\n')+'\n';}
 function split(text,max=450){const enc=new TextEncoder();let out=[],part='',n=0;for(const ch of text){const size=enc.encode(ch).length;if(n+size>max&&part){out.push(part);part='';n=0;}part+=ch;n+=size;}if(part)out.push(part);return out;}
 const api={stamp,cue,exportText,split};if(typeof module==='object')module.exports=api;else root.Core=api;
})(globalThis);
