import {as,st} from './lib.mjs';
const p={latitude:45.2551,longitude:19.8452};const L=(await as('ana','GET','/api/games/competitions/active')).j.items[0].lobbyId;
const race=(await as('ceca','GET',`/api/games/lobbies/${L}/race`)).j;
for(const c of race.challenges){for(const w of ['ana','ceca']){await as(w,'PUT','/api/maps/user-positions/me',p);const a=await as(w,'POST',`/api/games/social-challenges/${c.id}/activate?lobbyId=${L}`,{},false);const b=await as(w,'POST',`/api/games/social-challenges/${c.id}/position-reports?lobbyId=${L}`,{},false);console.log(c.name,w,a.s,a.j?.title??'',b.s,b.j?.title??'');}}
const bj=(await as('bojan','GET',`/api/games/lobbies/${L}/race`)).j;console.log('bojan plays in:',bj.participants.find(x=>x.isMine)?.name);
console.log(bj.state,bj.secondsLeft,JSON.stringify(bj.participants));
