import {as,st} from './lib.mjs';
const p={latitude:45.2551,longitude:19.8452};const L=(await as('ana','GET','/api/games/competitions/active')).j.items[0].lobbyId;const u=`/api/games/lobbies/${L}`;
const T=async c=>(await as('ana','GET',u)).j.teams.find(t=>t.clubId===c).id;
const jt=async(w,c)=>{await as(w,'PUT','/api/maps/user-positions/me',p);await as(w,'POST',`${u}/club-teams/${await T(c)}/join`,{})};
const step=process.argv[2];
if(step==='two'){await as('emil','POST',`${u}/clubs/${st.clubB}/register`,{});await jt('emil',st.clubB);await jt('fica',st.clubB);}
if(step==='start'){await jt('ceca',st.clubA);await jt('dejan',st.clubA);const l=(await as('ana','GET',u)).j;const h=['ana','bojan','ceca','dejan','emil','fica'].find(x=>st.ids[x].trim()===l.hostId);const r=await as(h,'POST',u+'/start',{},false);console.log('start by',h,r.s,r.j?.title??'')}
if(step==='full'){await jt('ceca',st.clubA);await jt('dejan',st.clubA);await as('ana','POST',`/api/social/clubs/${st.clubA}/invitations/${st.ids.gost}`,{});await as('gost','POST',`/api/social/clubs/${st.clubA}/invitations/accept`,{});await jt('ana',st.clubA);await jt('gost',st.clubA)}
const l=(await as('emil','GET',u)).j;console.log(l.state,l.teams.map(t=>t.name.trim()+': '+l.players.filter(x=>x.teamId===t.id).map(x=>x.displayName)),'none',l.players.filter(x=>!x.teamId).map(x=>x.displayName));
