// 원본(VARCO Sound)에서 한 입 소리만 잘라 후보를 만든다. 후보마다 세 개씩: 네 입을 먹어도 똑같이 들리지 않게.  실행: node cut.js <원본 폴더> <나갈 폴더>
const fs=require('fs'),path=require('path'),{execFileSync:x}=require('child_process');const [,,I,O]=process.argv,R=44100;
const rd=(n,s,d,f)=>{const b=x('ffmpeg',['-v','error','-ss',String(Math.max(0,s-.012)),'-t',String(d),'-i',path.join(I,n+'.wav'),...(f?['-af',f]:[]),'-ac','1','-ar',String(R),'-f','f32le','-'],{maxBuffer:1e8});return new Float32Array(b.buffer.slice(b.byteOffset,b.byteOffset+b.length))};
const mix=(a,b,g)=>{const o=new Float32Array(Math.max(a.length,b.length));const pk=v=>v.reduce((m,q)=>Math.max(m,Math.abs(q)),1e-9),A=pk(a),B=pk(b);for(let i=0;i<o.length;i++)o[i]=(a[i]||0)/A+g*(b[i]||0)/B;return o};
const C={1:[['baguette_bite_1',.08,.33],['baguette_bite_1',3.11,.33],['baguette_bite_1',5.47,.33]],
2:[['crunchy_bite_1',3.33,.30],['crunchy_bite_1',.12,.34],['crunchy_bite_1',6.81,.27]],
3:[['crunchy_bite_5',2.07,.36],['crunchy_bite_5',.13,.30],['crunchy_bite_5',5.32,.32]],
4:[['cartoon_chomp_4',1.43,.24],['cartoon_chomp_4',2.84,.22],['cartoon_chomp_4',5.47,.25]],
5:[['cartoon_chomp_2',2.29,.24,'baguette_bite_1',3.11],['cartoon_chomp_2',3.56,.22,'baguette_bite_1',.08],['cartoon_chomp_2',.07,.20,'baguette_bite_1',5.47]]};
fs.mkdirSync(O,{recursive:true});
for(const k in C)C[k].forEach(([n,s,d,m,ms],j)=>{let a=rd(n,s,d);if(m)a=mix(a,rd(m,ms,.30,'highpass=f=1500'),.45);
{const e=Math.round(.02*R),L=[];for(let q=0;q+e<=a.length;q+=100){let z=0;for(let i=q;i<q+e;i++)z+=a[i]**2;L.push(Math.sqrt(z/e))}const m=Math.max(...L),q=L.findIndex(v=>v>.5*m)*100;a=a.slice(Math.max(0,q-Math.round(.03*R)))}   // 베어 무는 순간이 앞에 오게 앞의 조용한 곳을 뺀다
const i0=Math.round(.006*R),fo=Math.round(.07*R);for(let i=0;i<a.length;i++){if(i<i0)a[i]*=i/i0;if(i>a.length-fo)a[i]*=((a.length-i)/fo)**1.5}
const e=Math.round(.05*R);let top=0,pk=0;for(let q=0;q+e<=a.length;q+=200){let z=0;for(let i=q;i<q+e;i++)z+=a[i]**2;top=Math.max(top,Math.sqrt(z/e))}for(const v of a)pk=Math.max(pk,Math.abs(v));const g=Math.min(.16/top,.9/pk);   // 가장 큰 50ms의 크기를 맞춘다
const w=Buffer.alloc(44+a.length*2);w.write('RIFF',0);w.writeUInt32LE(36+a.length*2,4);w.write('WAVEfmt ',8);w.writeUInt32LE(16,16);w.writeUInt16LE(1,20);w.writeUInt16LE(1,22);w.writeUInt32LE(R,24);w.writeUInt32LE(R*2,28);w.writeUInt16LE(2,32);w.writeUInt16LE(16,34);w.write('data',36);w.writeUInt32LE(a.length*2,40);a.forEach((v,i)=>w.writeInt16LE(Math.round(v*g*32767),44+i*2));
fs.writeFileSync(path.join(O,`한입_${k}_${'abc'[j]}.wav`),w);console.log(k,'abc'[j],(a.length/R).toFixed(2),'peak',(pk*g).toFixed(2),'rms',(top*g).toFixed(2))});
