import {as,st} from './lib.mjs';
const p={latitude:45.2551,longitude:19.8452};
const n=(await as('bojan','GET','/api/notifications?page=1&pageSize=10',undefined,false));console.log(n.s,JSON.stringify(n.j).slice(0,900));
const c=(await as('bojan','GET','/api/games/competitions/active')).j.items[0];const L=c.lobbyId;console.log(c.lobbyState,c.isInvited);
await as('bojan','PUT','/api/maps/user-positions/me',p);
// what an ordinary "Join" does for a member of a registered club
console.log('plain join',(await as('bojan','POST',`/api/games/lobbies/${L}/join`,{},false)).s);
let l=(await as('bojan','GET',`/api/games/lobbies/${L}`)).j;console.log(l.players.map(x=>[x.displayName,x.teamId]),l.teams.map(t=>t.name));
