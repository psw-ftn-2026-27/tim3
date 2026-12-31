import fs from 'fs'; import crypto from 'crypto';
const B='http://localhost:5000'; const F=process.env.UXS+'/state.json';
export const st=fs.existsSync(F)?JSON.parse(fs.readFileSync(F)):{pw:'Aa1!'+crypto.randomBytes(9).toString('hex'),ids:{}};
export const save=()=>fs.writeFileSync(F,JSON.stringify(st,null,1));
const tok={};
export async function raw(t,m,p,b){const r=await fetch(B+p,{method:m,headers:{'content-type':'application/json',...(t?{authorization:'Bearer '+t}:{})},body:b===undefined?undefined:JSON.stringify(b)});const x=await r.text();let j;try{j=JSON.parse(x)}catch{j=x}return{s:r.status,j}}
export const mail=u=>u+'@ux.test';
export async function login(u){const r=await raw(null,'POST','/api/identity/login',{email:mail(u),password:st.pw});if(r.s!=200)throw Error(u+' '+JSON.stringify(r));tok[u]=r.j.accessToken}
export async function as(u,m,p,b,ok=true){if(!tok[u])await login(u);const r=await raw(tok[u],m,p,b);if(ok&&r.s>=300)throw Error(`${u} ${m} ${p} ${r.s} ${JSON.stringify(r.j)}`);return r}
