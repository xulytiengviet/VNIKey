import { rows, shapes, grammar, cases, corrections, sequences } from "../core/rules.ts";
import { writeFileSync, mkdirSync } from "node:fs";
const q=(s:string|null)=>s===null?'L""':'L'+JSON.stringify(s);
mkdirSync("tsf/generated",{recursive:true});
writeFileSync("tsf/generated/rules.h", "#pragma once\ninline constexpr const wchar_t* Rows[]={"+rows.map(q).join(",")+"};\ninline constexpr const wchar_t* Shapes[]={"+[shapes["6"],shapes["7"],shapes["8"]].map(q).join(",")+"};\ninline constexpr auto Grammar="+q(grammar)+";\nstruct Pair { const wchar_t* input; const wchar_t* output; };\ninline constexpr Pair Corrections[]={"+corrections.map(c=>"{"+c.map(q).join(",")+"}").join(",")+"};\ninline constexpr Pair Sequences[]={"+sequences.map(c=>"{"+c.map(q).join(",")+"}").join(",")+"};\nstruct Fixture { const wchar_t* word; wchar_t key; const wchar_t* expected; };\ninline constexpr Fixture Cases[]={"+cases.map(([w,k,e])=>"{"+q(w)+",L'"+k+"',"+q(e)+"}").join(",")+"};\n");
