import {as,st,save} from './lib.mjs';
const loc={latitude:45.2551,longitude:19.8452};
const mk=async(name,n)=>{const r=(await as('admin','POST','/api/games/competitions',{name,description:'Vecernja trka.',type:'Team',experienceGained:100,gatheringLatitude:45.2551,gatheringLongitude:19.8452,maxParticipants:4,maxTeamSize:4,maxDurationInMinutes:60})).j;const id=r.id??r;await as('admin','POST','/api/games/social-challenges',{name:n,activePeriodStart:'00:00:00',activePeriodEnd:'23:59:00',peopleRequired:3,gatheringRadius:30,experienceGained:0,endMessage:'Bravo!',...loc,chainMembership:{kind:'Competition',chainId:id}});await as('admin','POST',`/api/games/competitions/${id}/publish`,{});return id};
const a=await mk('Vecernja trka','Okupljanje na keju');
const L=(await as('ana','POST',`/api/games/competitions/${a}/lobbies`,{})).j;const u=`/api/games/lobbies/${L}`;
await as('ana','POST',`${u}/clubs/${st.clubA}/register`,{});
const dto=(await as('ana','GET',u)).j;console.log('lobby shows min size?',JSON.stringify(dto.competition).slice(0,500));
console.log('LOBBY',L);
// last member leaving closes the lobby
const b=await mk('Probna trka','Okupljanje');const L2raw=(await as('dejan','POST',`/api/games/competitions/${b}/lobbies`,{})).j;await as('dejan','POST',`/api/games/lobbies/${L2raw}/clubs/${st.clubA}/register`,{});
await as('dejan','PUT','/api/maps/user-positions/me',loc);await as('dejan','POST',`/api/games/lobbies/${L2raw}/join`,{});await as('dejan','POST',`/api/games/lobbies/${L2raw}/leave`,{});
const l=(await as('dejan','GET',`/api/games/lobbies/${L2raw}`)).j;console.log('after last leaves:',l.state);
