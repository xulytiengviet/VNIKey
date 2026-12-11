const test=require('node:test'),assert=require('node:assert/strict'),C=require('../core.js');
test('timestamps',()=>assert.equal(C.stamp(3661002),'01:01:01,002'));
test('cue no overlap',()=>{const a=C.cue([],{elapsed:5000,ja:'こんにちは'}),b=C.cue([a],{elapsed:5100,ja:'日本語'});assert.ok(b.start>=a.end&&b.end>b.start);});
test('export bilingual',()=>{const rows=[{ja:'こんにちは',vi:'Xin chào',start:0,end:2000}];assert.match(C.exportText(rows,'srt',true),/こんにちは\nXin chào/);assert.match(C.exportText(rows,'vtt',false),/^WEBVTT/);assert.equal(C.exportText(rows,'txt',false),'Xin chào');});
test('split UTF8 lossless',()=>{const s='日本語😀'.repeat(120),p=C.split(s);assert.equal(p.join(''),s);assert.ok(p.every(x=>Buffer.byteLength(x)<=450));});
