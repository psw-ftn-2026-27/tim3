// WCAG 2.2 odnosi kontrasta za parove tokena koji se stvarno koriste zajedno. node contrast.mjs
const hex=h=>[1,3,5].map(i=>parseInt(h.slice(i,i+2),16));
const c=s=>s[0]==='#'?[...hex(s),1]:s.match(/[\d.]+/g).map(Number);
const over=(f,b)=>{f=c(f);b=typeof b==='string'?c(b):b;const a=f[3]??1;return [0,1,2].map(i=>f[i]*a+b[i]*(1-a)).concat(1)};
const L=v=>{const [r,g,b]=v.map(x=>{x/=255;return x<=.04045?x/12.92:((x+.055)/1.055)**2.4});return .2126*r+.7152*g+.0722*b};
const ratio=(f,b)=>{b=typeof b==='string'?over(b,'#ffffff'):b;f=over(f,b);const [x,y]=[L(f),L(b)].sort((p,q)=>q-p);return (x+.05)/(y+.05)};
const T={
light:{bg:'#f5f5f7',blobs:['#e4efee','#f4ece6','#eceaf4'],surface:'#ffffff',border:'#d2d2d7',hair:'#e5e5ea',fill:'#f5f5f7',text:'#1d1d1f',muted:'#5c5c62',danger:'#c4302b',dangerBg:'#fdeceb',success:'#1e7a50',successBg:'#e7f5ee',warning:'#875700',warningBg:'#fdf3e1',expl:'#cfefea',explInk:'#0e6b63',games:'#ffdcc4',gamesInk:'#a6430f',social:'#e8e3f7',violet:'#4b3b8f',accentText:'#ffffff',glass:'rgba(255,255,255,.55)',menu:'rgba(245,245,247,.9)',line:'rgba(29,29,31,.14)',strong:'rgba(29,29,31,.28)',glow:'rgb(190,176,245)',grad:['#a6430f','#b23a5e','#4b3b8f']},
dark:{bg:'#0f0f12',blobs:['#10302d','#2e1f17','#1f1b36'],surface:'#1c1c1f',border:'#3a3a40',hair:'#2c2c31',fill:'#232327',text:'#f5f5f7',muted:'#bcbcc3',danger:'#ff6b61',dangerBg:'#3a1614',success:'#4cc38a',successBg:'#10301f',warning:'#f0b44c',warningBg:'#33260b',expl:'#12403b',explInk:'#7fdccf',games:'#4a2a17',gamesInk:'#ffb78a',social:'#2c2645',violet:'#bdb2f0',accentText:'#1d1d1f',glass:'rgba(28,28,32,.55)',menu:'rgba(12,12,15,.88)',line:'rgba(245,245,247,.14)',strong:'rgba(245,245,247,.28)',glow:'rgb(190,176,245)',grad:['#ffb78a','#f08fb0','#bdb2f0']}};
for(const [n,t] of Object.entries(T)){
 console.log('\n## '+n);
 const p=(name,min,...rs)=>{const r=Math.min(...rs);console.log((r<min?'PAD ':'ok  ')+r.toFixed(2).padStart(6)+' (min '+min+') '+name)};
 const bgs=[t.bg,...t.blobs], gl=bgs.map(b=>over(t.glass,b));
 for(const k of ['text','muted','danger','success','warning','explInk','gamesInk','violet']){
  p(k+' / pozadina+mrlje (najgore)',4.5,...bgs.map(b=>ratio(t[k],b)));
  p(k+' / staklo na pozadini (najgore)',4.5,...gl.map(b=>ratio(t[k],b)));
  p(k+' / surface',4.5,ratio(t[k],t.surface));}
 for(const [f,b] of [['danger','dangerBg'],['success','successBg'],['warning','warningBg'],['muted','successBg'],['muted','warningBg'],['explInk','expl'],['gamesInk','games'],['violet','social'],['muted','social'],['muted','hair'],['muted','fill'],['muted','expl'],['muted','games'],['accentText','explInk'],['accentText','gamesInk'],['accentText','violet'],['accentText','text'],['surface','success']]) p(f+' / '+b,4.5,ratio(t[f],t[b]));
 p('naslov Games gradijent (krupan)',3,...t.grad.flatMap(g=>bgs.map(b=>ratio(g,b))));
 console.log('-- ne-tekst (3:1)');
 p('okvir polja border / surface',3,ratio(t.border,t.surface));
 p('fokus prsten line-strong / pozadina',3,...bgs.map(b=>ratio(t.strong,b)));
 p('fokus prsten line-strong / surface',3,ratio(t.strong,t.surface));
 p('predlog: explInk prsten / pozadina',3,...bgs.map(b=>ratio(t.explInk,b)));
 p('pilula glavnog menija (line) / staklo',3,...gl.map(b=>ratio(t.line,b)));
 p('pilula menija naloga (fill) / menu-panel',3,ratio(t.fill,over(t.menu,t.bg)));
 p('pilula menija naloga (fill) / surface',3,ratio(t.fill,t.surface));
 p('fokus my-blogs glow-social / surface',3,ratio(t.glow,t.surface));
 p('ivica odgovora u kvizu hairline / surface',3,ratio(t.hair,t.surface));
 p('korak kviza current(games) / hairline',3,ratio(t.games,t.hair));
 p('prazna zvezda border / surface',3,ratio(t.border,t.surface));
 p('puna zvezda gamesInk / surface',3,ratio(t.gamesInk,t.surface));
}
console.log('\n## tekst preko slike');
for(const b of ['#ffffff','#ffe1bd','#dff3f2','#ffd08a']) console.log('beo tekst, pun shade .72 preko '+b,ratio('#ffffff',over('rgba(12,18,40,.72)',b)).toFixed(2));
// landing: 90deg shade -> transparent 62%; alfa na x% sirine, nebo (dawn) low/mid
for(const x of [10,20,30,40,45]){const a=.72*(1-x/62);console.log(`landing/dashboard x=${x}% alfa ${a.toFixed(2)}`,['#5b6fa8','#e9a7a0','#ffe1bd','#83c5e8','#dff3f2'].map(b=>b+' '+ratio('#ffffff',over(`rgba(12,18,40,${a})`,b)).toFixed(2)).join('  '))}
console.log('beo tekst bez shade, nebo noc:',['#0b1437','#1f3468','#55729f'].map(b=>b+' '+ratio('#ffffff',b).toFixed(2)).join('  '));
console.log('beo tekst bez shade, gift-card iznos na vrhu neba:',['#5b6fa8','#2b7fc0','#7b3f7d','#0b1437'].map(b=>b+' '+ratio('#ffffff',b).toFixed(2)).join('  '));
