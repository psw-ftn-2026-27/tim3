import {as,st} from './lib.mjs';
const L=(await as('ana','POST',`/api/games/competitions/${st.c1}/lobbies`,{})).j;
await as('ana','POST',`/api/games/lobbies/${L}/clubs/${st.clubA}/register`,{});console.log('LOBBY',L);
