// Google search only. User must turn off the Windows VNI engine while using this adapter.
(()=>{
  const core=globalThis.VNIKeyCore, undo=new WeakMap();
  let enabled=true;
  document.addEventListener("keydown",e=>{
    if(e.ctrlKey&&e.altKey&&!e.shiftKey&&e.code==="KeyV"){enabled=!enabled;return;}
    const t=e.target;
    if(!enabled||e.defaultPrevented||e.isComposing||e.ctrlKey||e.altKey||e.metaKey||
       !(t instanceof HTMLInputElement||t instanceof HTMLTextAreaElement)||t.name!=="q"||t.disabled||t.readOnly||
       (t instanceof HTMLInputElement&&!["text","search"].includes(t.type)))return;
    const start=t.selectionStart,end=t.selectionEnd;
    if(start==null||start!==end){undo.delete(t);return;}
    const match=t.value.slice(0,start).match(/[\p{L}]{1,32}$/u);
    if(!match){undo.delete(t);return;}
    const before=match[0], pos=start-before.length, k=e.key;
    let next=null, digit=false, restore=false;
    if(/^[0-9]$/.test(k)&&!e.shiftKey){
      const u=undo.get(t);
      if(u&&u.key===k&&u.word===before&&u.end===start){next=u.previous+k;restore=true;}
      else {next=core.apply(before,k);digit=true;}
    }else if(/^[a-zA-Z]$/.test(k)){
      const raw=before+k, n=core.normalizeWord(raw);if(n!==raw)next=n;
    }else if(k===" "&&!e.shiftKey){
      const n=core.correct(before);if(n!==before)next=n+" ";
    }else if(k==="Backspace"){
      const raw=before.slice(0,-1), n=core.normalizeWord(raw);if(n!==raw)next=n;
    }
    undo.delete(t);
    if(next===null)return;
    // Recheck selection and value after calculation. Update the actual input, not simulated keys.
    if(t!==document.activeElement||t.selectionStart!==start||t.selectionEnd!==end||t.value.slice(pos,start)!==before)return;
    try{t.setRangeText(next,pos,start,"end");}catch{return;}
    e.preventDefault();
    if(digit&&!restore)undo.set(t,{key:k,word:next,previous:before,end:pos+next.length});
    t.dispatchEvent(new InputEvent("input",{bubbles:true,composed:true,inputType:"insertReplacementText",data:next}));
  },true);
  for(const event of ["blur","pointerdown","compositionstart","paste","cut"])document.addEventListener(event,e=>undo.delete(e.target),true);
})();
