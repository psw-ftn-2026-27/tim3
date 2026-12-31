import {as,st} from './lib.mjs';
const p={latitude:45.2551,longitude:19.8452};const L=(await as('ana','GET','/api/games/competitions/active')).j.items[0].lobbyId;const u=`/api/games/lobbies/${L}`;
const show=async t=>{const l=(await as('ana','GET',u)).j;console.log(t,l.state,l.secondsLeft,'host',l.hostName,l.teams.map(t=>t.name.trim()+': '+l.players.filter(x=>x.teamId===t.id).map(x=>x.displayName)),'none:',l.players.filter(x=>!x.teamId).map(x=>x.displayName));return l};
const pos=async w=>as(w,'PUT','/api/maps/user-positions/me',p);
// invite first, then change of mind
console.log('invite B',(await as('emil','POST',`${u}/clubs/${st.clubB}/invite`,{},false)).s);
let r=await as('emil','POST',`${u}/clubs/${st.clubB}/register`,{},false);console.log('then register',r.s,r.j.title);
await pos('emil');await as('emil','POST',u+'/join',{});r=await as('emil','POST',u+'/teams',{name:'Protivnici'});const T=r.j.id??r.j;
r=await as('ana','POST',u+'/start',{},false);console.log('start with 1-member teams',r.s,r.j.title);
await show('after refused start');
await pos('fica');await as('fica','POST',u+'/join',{});await as('fica','POST',`${u}/teams/${T}/join`,{});
await pos('ceca');let l=await show('before ceca');await as('ceca','POST',`${u}/club-teams/${l.teams.find(t=>t.clubId).id}/join`,{});
await show('ready');
