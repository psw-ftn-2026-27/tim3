import {st,save,raw,as,mail,login} from './lib.mjs'; import {execFileSync} from 'child_process'; import fs from 'fs';
save();
const users=['admin','ana','bojan','ceca','dejan','emil','fica','gost'];
for(const u of users){const r=await raw(null,'POST','/api/identity/register',{email:mail(u),password:st.pw});if(r.s>=300&&!JSON.stringify(r.j).includes('taken'))throw Error(JSON.stringify(r));}
const cs=JSON.parse(fs.readFileSync(process.env.UXCFG)).ConnectionStrings.Database;const pw=/Password=([^;]*)/.exec(cs)[1];
const sql=q=>execFileSync('C:/Program Files/PostgreSQL/18/bin/psql.exe',['-h','localhost','-U','postgres','-d','explorer_ux_review','-tA','-c',q],{env:{...process.env,PGPASSWORD:pw}}).toString().trim();
console.log(sql(`insert into identity."AspNetUserRoles"("UserId","RoleId") select u."Id",r."Id" from identity."AspNetUsers" u, identity."AspNetRoles" r where u."Email"='admin@ux.test' and r."Name"='administrator' on conflict do nothing; delete from identity."AspNetUserRoles" where "UserId"=(select "Id" from identity."AspNetUsers" where "Email"='admin@ux.test') and "RoleId"=(select "Id" from identity."AspNetRoles" where "Name"='explorer')`));
for(const l of sql('select "Email",\'|\',"Id" from identity."AspNetUsers"').split('\n')){const p=l.split('|');st.ids[p[0].split('@')[0]]=p.at(-1)}save();
const club=async(o,n,ms)=>{const c=(await as(o,'POST','/api/social/clubs',{name:n,description:'Zajedno na stazi.',images:['klub.jpg']})).j;const id=c.id??c;for(const m of ms){await as(o,'POST',`/api/social/clubs/${id}/invitations/${st.ids[m]}`,{});await as(m,'POST',`/api/social/clubs/${id}/invitations/accept`,{})}return id};
st.clubA=await club('ana','Planinarsko drustvo Fruska gora',['bojan','ceca','dejan']);
st.clubB=await club('emil','Gradski istrazivaci',['fica','ana']);save();
const comp=async(name,type)=>{const team=type=='Team';const id=(await as('admin','POST','/api/games/competitions',{name,description:'Obidjite centar grada i resite izazove pre ostalih.',type,experienceGained:200,gatheringLatitude:45.2551,gatheringLongitude:19.8452,maxParticipants:4,maxTeamSize:team?4:null,maxDurationInMinutes:60})).j;const cid=id.id??id;return cid};
const c1=await comp('Trka kroz centar','Team');
for(const n of ['Okupljanje na trgu','Okupljanje kod katedrale'])await as('admin','POST','/api/games/social-challenges',{name:n,activePeriodStart:'00:00:00',activePeriodEnd:'23:59:00',peopleRequired:2,gatheringRadius:30,experienceGained:0,endMessage:'Bravo!',latitude:45.2551,longitude:19.8452,chainMembership:{kind:'Competition',chainId:c1}});
await as('admin','POST',`/api/games/competitions/${c1}/publish`,{});st.c1=c1;save();
console.log(JSON.stringify((await as('ana','GET','/api/games/competitions/active')).j).slice(0,600));
