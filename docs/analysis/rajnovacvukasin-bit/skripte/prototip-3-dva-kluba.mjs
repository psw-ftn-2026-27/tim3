import {as,st} from './lib.mjs';
let L=(await as('ana','GET','/api/games/competitions/active')).j.items[0].lobbyId;
for(const w of ['ceca','dejan','bojan','emil','fica'])console.log(w,(await as(w,'POST',`/api/games/lobbies/${L}/race/abandon`,{},false)).s);
L=(await as('ana','POST',`/api/games/competitions/${st.c1}/lobbies`,{})).j;const u=`/api/games/lobbies/${L}`;
await as('ana','POST',`${u}/clubs/${st.clubA}/register`,{});await as('emil','POST',`${u}/clubs/${st.clubB}/register`,{});console.log('NEW',L);
