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
export const cases: [string,string,string|null][] = [
 ["a","1","á"],["a","2","à"],["a","3","ả"],["a","4","ã"],["a","5","ạ"],
 ["tieng","6","tiêng"],["tiêng","1","tiếng"],["Viet","6","Viêt"],["Viêt","5","Việt"],
 ["duong","9","đuong"],["đuong","7","đương"],["đương","2","đường"],
 ["thang","8","thăng"],["thăng","1","thắng"],["qua","1","quá"],["gia","3","giả"],
 ["hoa","2","hòa"],["hoan","2","hoàn"],["nguoi","7","ngươi"],["ngươi","2","người"],
 ["quoc","6","quôc"],["quôc","1","quốc"],["D","9","Đ"],["A","8","Ă"],["Ă","5","Ặ"],
 ["tiếng","0","tiêng"],["abc","9",null],["xyz","6",null],["","1",null],
 ["á","1",null],["a","9",null],["b","1",null],["quơ","7",null],["quy","3","quỷ"],["hello","1",null],["test","1",null],["word","1",null],["Excel","1",null],["Windows","1",null],["Python","1",null],["đ","1",null],["tie","6","tiê"],["Vie","6","Viê"]
];
for(const [w,k,e] of cases) assert.equal(apply(w,k),e,w+"+"+k);
if(process.argv.includes("--generate")) {
  mkdirSync("app/Generated",{recursive:true});
  const q=(s:string|null)=>s===null?"null":JSON.stringify(s);
  writeFileSync("app/Generated/Rules.g.cs","// Generated from core/rules.ts; do not edit.\nnamespace VNIKey { internal static class Rules { internal const string Grammar = "+q(grammar)+"; internal static readonly string[] Rows = {"+rows.map(q).join(",")+"}; internal static readonly string[] Shapes = {"+[shapes["6"],shapes["7"],shapes["8"]].map(q).join(",")+"}; internal static readonly string[,] Cases = {"+cases.map(c=>"{"+c.map(q).join(",")+"}").join(",")+"}; } }\n");
  // ICO, 32x32 BGRA, red field with a yellow V. No external image dependency.
  const n=32, xor=n*n*4, mask=n*4, ico=Buffer.alloc(22+40+xor+mask);
  ico.writeUInt16LE(1,2); ico.writeUInt16LE(1,4); ico[6]=n; ico[7]=n;
  ico.writeUInt16LE(1,10); ico.writeUInt16LE(32,12); ico.writeUInt32LE(40+xor+mask,14); ico.writeUInt32LE(22,18);
  ico.writeUInt32LE(40,22); ico.writeInt32LE(n,26); ico.writeInt32LE(n*2,30);
  ico.writeUInt16LE(1,34); ico.writeUInt16LE(32,36); ico.writeUInt32LE(xor,42);
  for(let y=0;y<n;y++) for(let x=0;x<n;x++) {
    const p=62+((n-1-y)*n+x)*4;
    const v=y>=6&&y<=25&&Math.abs(Math.abs(x-15.5)-(9-(y-6)*0.43))<2.7;
    ico[p]=v?0:16; ico[p+1]=v?222:16; ico[p+2]=v?255:210; ico[p+3]=255;
  }
  writeFileSync("app/Generated/VNIKey.ico",ico);
}
console.log("TypeScript: "+cases.length+" VNI cases passed");
