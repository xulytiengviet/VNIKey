// Generated from core/rules.ts (shared functions); no external dependency.
(()=>{
const lower = ["aáàảãạ","ăắằẳẵặ","âấầẩẫậ","eéèẻẽẹ","êếềểễệ","iíìỉĩị","oóòỏõọ","ôốồổỗộ","ơớờởỡợ","uúùủũụ","ưứừửữự","yýỳỷỹỵ"];
const rows = [...lower,...lower.map(s=>s.toUpperCase())];
const shapes = {"6":"aâeêoô","7":"oơuư","8":"aă"};
function row(c) { return rows.find(s=>s.includes(c)); }
function base(c) { return row(c)?.[0].toLowerCase() ?? c.toLowerCase(); }
function tone(c) { return row(c)?.indexOf(c) ?? 0; }
function mark(c,t) { return row(c)?.[t] ?? c; }
const grammar = "^(?:(?:ngh|ng|gh|gi|ch|kh|nh|ph|th|tr|qu|[bcdghklmnpqrstvxđ])?[aeiouy]{1,3}(?:ch|ng|nh|[cmnpt])?|[dđ])$";
function eligible(word) { return new RegExp(grammar).test(word.normalize("NFD").replace(/[\u0300-\u036f]/g,"").toLowerCase()); }
function target(a) {
  const v = a.map((c,i)=>row(c)?i:-1).filter(i=>i>=0);
  if(v.length>1 && v[0]===1 && v[1]===2 && ((base(a[0])==="q"&&base(a[1])==="u")||(base(a[0])==="g"&&base(a[1])==="i"))) v.shift();
  if(!v.length || v.length>3 || v.some((n,i)=>i>0&&n!==v[i-1]+1)) return -1;
  for(const s of ["êơ","âăô","ư"]) { const k=v.find(i=>s.includes(base(a[i]))); if(k!==undefined) return k; }
  return v.length===3?v[1]:v.length===2&&v[1]<a.length-1?v[1]:v[0];
}
function shape(c, pairs) {
  const b=base(c), i=pairs.indexOf(b);
  if(i<0||i%2!==0) return c;
  const n=pairs[i+1]; return mark(c===c.toUpperCase()?n.toUpperCase():n,tone(c));
}
// Conservative spelling list: exact complete words only, never a language model.
const corrections = [["nghành","ngành"],["nghỉa","nghĩa"],["khuyếch","khuếch"],["xữ","xử"]];
function correct(word) {
  const lower = word.toLowerCase();
  const hit = corrections.find(([a])=>a===lower);
  if (!hit) return word;
  if (word===word.toUpperCase()) return hit[1].toUpperCase();
  if (word===lower) return hit[1];
  if (word===word[0].toUpperCase()+lower.slice(1)) return hit[1][0].toUpperCase()+hit[1].slice(1);
  return word;
}
function normalizeWord(word) {
  const a=[...word.normalize("NFC")];
  // A horn entered before the next vowel extends to ươ.
  for(let i=1;i<a.length;i++) if(base(a[i-1])==="ư"&&base(a[i])==="o") a[i]=shape(a[i],shapes["7"]);
  const t=a.map(tone).find(n=>n>0)??0, at=target(a);
  if(t&&at>=0&&eligible(a.join(""))){for(let i=0;i<a.length;i++) a[i]=mark(a[i],0);a[at]=mark(a[at],t);}
  return a.join("");
}
function apply(word,key) {
  if(!word || word.length>32 || !/^[0-9]$/.test(key) || !eligible(word)) return null;
  const a=[...word.normalize("NFC")]; const old=a.map(tone).find(t=>t>0)??0;
  if(key==="9") { if(a[0]==="d"||a[0]==="D") a[0]=a[0]==="d"?"đ":"Đ"; }
  else if(key==="0"||"12345".includes(key)) {
    const i=target(a); if(i<0&&key!=="0") return null;
    for(let j=0;j<a.length;j++) a[j]=mark(a[j],0);
    if(i>=0) a[i]=mark(a[i],Number(key));
  } else {
    const pairs=shapes[key];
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
function convertDraft(input) {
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

globalThis.VNIKeyCore=Object.freeze({apply,normalizeWord,correct,convertDraft});
})();
