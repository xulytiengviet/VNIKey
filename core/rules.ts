// TypeScript is the source of truth for the VNI rule table and reference engine.
import { mkdirSync, writeFileSync } from "node:fs";
import { strict as assert } from "node:assert";
const lower = ["aáàảãạ","ăắằẳẵặ","âấầẩẫậ","eéèẻẽẹ","êếềểễệ","iíìỉĩị","oóòỏõọ","ôốồổỗộ","ơớờởỡợ","uúùủũụ","ưứừửữự","yýỳỷỹỵ"];
export const rows = [...lower,...lower.map(s=>s.toUpperCase())];
export const shapes = {"6":"aâeêoô","7":"oơuư","8":"aă"};
function row(c: string) { return rows.find(s=>s.includes(c)); }
function base(c: string) { return row(c)?.[0].toLowerCase() ?? c.toLowerCase(); }
function tone(c: string) { return row(c)?.indexOf(c) ?? 0; }
function mark(c: string,t: number) { return row(c)?.[t] ?? c; }
export const grammar = "^(?:(?:ngh|ng|gh|gi|ch|kh|nh|ph|th|tr|qu|[bcdghklmnpqrstvxđ])?[aeiouy]{1,3}(?:ch|ng|nh|[cmnpt])?|[dđ])$";
function eligible(word: string) { return new RegExp(grammar).test(word.normalize("NFD").replace(/[\u0300-\u036f]/g,"").toLowerCase()); }
function target(a: string[]) {
  const v = a.map((c,i)=>row(c)?i:-1).filter(i=>i>=0);
  if(v.length>1 && v[0]===1 && v[1]===2 && ((base(a[0])==="q"&&base(a[1])==="u")||(base(a[0])==="g"&&base(a[1])==="i"))) v.shift();
  if(!v.length || v.length>3 || v.some((n,i)=>i>0&&n!==v[i-1]+1)) return -1;
  for(const s of ["êơ","âăô","ư"]) { const k=v.find(i=>s.includes(base(a[i]))); if(k!==undefined) return k; }
  return v.length===3?v[1]:v.length===2&&v[1]<a.length-1?v[1]:v[0];
}
function shape(c: string, pairs: string) {
  const b=base(c), i=pairs.indexOf(b);
  if(i<0||i%2!==0) return c;
  const n=pairs[i+1]; return mark(c===c.toUpperCase()?n.toUpperCase():n,tone(c));
}
// Conservative spelling list: exact complete words only, never a language model.
export const corrections: [string,string][] = [["nghành","ngành"],["nghỉa","nghĩa"],["khuyếch","khuếch"],["xữ","xử"]];
export function correct(word: string): string {
  const lower = word.toLowerCase();
  const hit = corrections.find(([a])=>a===lower);
  if (!hit) return word;
  if (word===word.toUpperCase()) return hit[1].toUpperCase();
  if (word===lower) return hit[1];
  if (word===word[0].toUpperCase()+lower.slice(1)) return hit[1][0].toUpperCase()+hit[1].slice(1);
  return word;
}
export function normalizeWord(word: string): string {
  const a=[...word.normalize("NFC")];
  // A horn entered before the next vowel extends to ươ.
  for(let i=1;i<a.length;i++) if(base(a[i-1])==="ư"&&base(a[i])==="o") a[i]=shape(a[i],shapes["7"]);
  const t=a.map(tone).find(n=>n>0)??0, at=target(a);
  if(t&&at>=0&&eligible(a.join(""))){for(let i=0;i<a.length;i++) a[i]=mark(a[i],0);a[at]=mark(a[at],t);}
  return a.join("");
}
export function apply(word: string,key: string): string | null {
  if(!word || word.length>32 || !/^[0-9]$/.test(key) || !eligible(word)) return null;
  const a=[...word.normalize("NFC")]; const old=a.map(tone).find(t=>t>0)??0;
  if(key==="9") { if(a[0]==="d"||a[0]==="D") a[0]=a[0]==="d"?"đ":"Đ"; }
  else if(key==="0"||"12345".includes(key)) {
    const i=target(a); if(i<0&&key!=="0") return null;
    for(let j=0;j<a.length;j++) a[j]=mark(a[j],0);
    if(i>=0) a[i]=mark(a[i],Number(key));
  } else {
    const pairs=shapes[key as keyof typeof shapes];
    for(let i=a.length-1;i>=0;i--) {
      if(key==="7"&&i===1&&base(a[0])==="q"&&base(a[i])==="u"&&a.length>2&&row(a[2])) continue;
      const n=shape(a[i],pairs); if(n===a[i]) continue;
      if(key==="7"&&base(a[i])==="o"&&i>0&&base(a[i-1])==="u"&&!(i===2&&base(a[0])==="q")) a[i-1]=shape(a[i-1],pairs);
      a[i]=n; break;
    }
    if(old) { const i=target(a); if(i>=0) { for(let j=0;j<a.length;j++) a[j]=mark(a[j],0); a[i]=mark(a[i],old); } }
  }
  const out=a.join("").normalize("NFC"); return out===word?null:out;
}
export function convertDraft(input: string): string {
  let out="", word="", previous="", last="", literal=false;
  for(const c of input){
    if(/^[0-9]$/.test(c)){
      if(!literal&&last===c&&previous){out+=previous+c;word=previous=last="";literal=true;continue;}
      const next=literal?null:apply(word,c);
      if(next!==null){previous=word;last=c;word=next;continue;}
      out+=word+c;word=previous=last="";literal=true;
    }else if(/^\p{L}$/u.test(c)){
      if(literal)out+=c;else if(word.length>=32){out+=word+c;word="";literal=true;}else word=normalizeWord(word+c);
      previous=last="";
    }else{out+=correct(word)+c;word=previous=last="";literal=false;}
  }
  return out+word;
}
export const sequences: [string,string][] = [["ho2an","hoàn"],["ti1e6ng","tiếng"],["du7ong2","dường"],["d9u7ong2","đường"],["tinh1","tính"],["da6u1","dấu"],["tie6ng1","tiếng"],["Vie6t5","Việt"],["Ban5 oi7 the61 nao2 roi62","Bạn ơi thế nào rồi"],["nghanh2 ","ngành "],["nghia3 ","nghĩa "],["Windows11","Windows11"],["a11","a1"],["chu74","chữ"],["co74","cỡ"]];
for(const [s,e] of sequences) assert.equal(convertDraft(s),e,s);
export const cases: [string,string,string|null][] = [
 ["a","1","á"],["a","2","à"],["a","3","ả"],["a","4","ã"],["a","5","ạ"],
 ["tieng","6","tiêng"],["tiêng","1","tiếng"],["Viet","6","Viêt"],["Viêt","5","Việt"],
 ["duong","9","đuong"],["đuong","7","đương"],["đương","2","đường"],
 ["thang","8","thăng"],["thăng","1","thắng"],["qua","1","quá"],["gia","3","giả"],
 ["hoa","2","hòa"],["hoan","2","hoàn"],["nguoi","7","ngươi"],["ngươi","2","người"],
 ["quoc","6","quôc"],["quôc","1","quốc"],["D","9","Đ"],["A","8","Ă"],["Ă","5","Ặ"],
 ["tiếng","0","tiêng"],["abc","9",null],["xyz","6",null],["","1",null],
 ["á","1",null],["a","9",null],["b","1",null],["quơ","7",null],["quy","3","quỷ"],["hello","1",null],["test","1",null],["word","1",null],["Excel","1",null],["Windows","1",null],["Python","1",null],["đ","1",null],["tie","6","tiê"],["Vie","6","Viê"],["chu","7","chư"],["chư","4","chữ"],["co","7","cơ"],["cơ","4","cỡ"],["CHU","7","CHƯ"],["CHƯ","4","CHỮ"],["CO","7","CƠ"],["CƠ","4","CỠ"],["Ban","5","Bạn"],["oi","7","ơi"],["the","6","thê"],["thê","1","thế"],["nao","2","nào"],["roi","6","rôi"],["rôi","2","rồi"]
];
for(const [w,k,e] of cases) assert.equal(apply(w,k),e,w+"+"+k);
if(process.argv.includes("--generate")) {
  mkdirSync("app/Generated",{recursive:true});
  const q=(s:string|null)=>s===null?"null":JSON.stringify(s);
  writeFileSync("app/Generated/Rules.g.cs","// Generated from core/rules.ts; do not edit.\nnamespace VNIKey { internal static class Rules { internal const string Grammar = "+q(grammar)+"; internal static readonly string[] Rows = {"+rows.map(q).join(",")+"}; internal static readonly string[] Shapes = {"+[shapes["6"],shapes["7"],shapes["8"]].map(q).join(",")+"}; internal static readonly string[,] Corrections = {"+corrections.map(c=>"{"+c.map(q).join(",")+"}").join(",")+"}; internal static readonly string[,] Sequences = {"+sequences.map(c=>"{"+c.map(q).join(",")+"}").join(",")+"}; internal static readonly string[,] Cases = {"+cases.map(c=>"{"+c.map(q).join(",")+"}").join(",")+"}; } }\n");
  // Shared brand icon: pure bright yellow (#FFFF00) V on blood red (#8B0000).
  // Multiple native sizes for Windows taskbar, notification area, and high DPI.
  const sizes=[16,24,32,48];
  const entries=sizes.map(n=>{
    const xor=n*n*4, stride=Math.ceil(n/32)*4, mask=n*stride;
    const dib=Buffer.alloc(40+xor+mask);
    dib.writeUInt32LE(40,0); dib.writeInt32LE(n,4); dib.writeInt32LE(n*2,8);
    dib.writeUInt16LE(1,12); dib.writeUInt16LE(32,14); dib.writeUInt32LE(xor,20);
    const seg=(x:number,y:number,ax:number,ay:number,bx:number,by:number)=>{
      const dx=bx-ax,dy=by-ay;
      const t=Math.max(0,Math.min(1,((x-ax)*dx+(y-ay)*dy)/(dx*dx+dy*dy)));
      return (x-ax-t*dx)**2+(y-ay-t*dy)**2;
    };
    for(let y=0;y<n;y++) for(let x=0;x<n;x++){
      const px=(x+0.5)/n,py=(y+0.5)/n;
      const v=Math.min(seg(px,py,.24,.22,.5,.78),seg(px,py,.5,.78,.76,.22))<=.085**2;
      const p=40+((n-1-y)*n+x)*4;
      dib[p]=0;dib[p+1]=v?255:0;dib[p+2]=v?255:139;dib[p+3]=255;
    }
    // Verify both exact brand colors in every icon frame.
    assert.equal(dib.readUInt32LE(40),0xff8b0000);
    assert.ok(Array.from({length:n*n},(_,i)=>dib.readUInt32LE(40+i*4)).includes(0xffffff00));
    return {n,dib};
  });
  const header=Buffer.alloc(6+16*entries.length);
  header.writeUInt16LE(1,2);header.writeUInt16LE(entries.length,4);
  let offset=header.length;
  entries.forEach(({n,dib},i)=>{
    const p=6+i*16;header[p]=n;header[p+1]=n;
    header.writeUInt16LE(1,p+4);header.writeUInt16LE(32,p+6);
    header.writeUInt32LE(dib.length,p+8);header.writeUInt32LE(offset,p+12);offset+=dib.length;
  });
  const ico=Buffer.concat([header,...entries.map(e=>e.dib)]);
  writeFileSync("app/Generated/VNIKey.ico",ico);
}
console.log("TypeScript: "+cases.length+" VNI cases passed");
