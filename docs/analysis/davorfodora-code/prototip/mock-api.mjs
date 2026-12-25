// Lažni API za pregled ekrana bez baze. Pokretanje: node mock-api.mjs  (port 5055)
// Greška po želji: MOCK_FAIL="cart,wallet" node mock-api.mjs -> ti endpointi vraćaju 500.
// Istek sesije: MOCK_EXPIRED=1 -> sve sem objavljenih tura i prijave vraća 401.
import http from 'node:http';
const ROLE = 'http://schemas.microsoft.com/ws/2008/06/identity/claims/role';
const b64 = (o) => Buffer.from(JSON.stringify(o)).toString('base64url');
const page = (items) => ({ items, totalCount: items.length });
const id = (n) => `00000000-0000-0000-0000-${String(n).padStart(12, '0')}`;
const names = ['Tvrđava u zoru', 'Dunavski kej', 'Fruškogorski manastiri', 'Stari grad peške', 'Vinski podrumi Karlovaca', 'Noćna šetnja Podgrađem'];
const tours = names.map((name, i) => ({
  id: id(100 + i), authorId: id(i === 3 ? 2 : 3), name,
  description: 'Obilazak u kom svaka tačka donosi deo priče o gradu i ljudima koji su ga gradili.',
  difficulty: ['Easy', 'Moderate', 'Hard'][i % 3], tags: ['istorija', 'priroda', 'reka'].slice(0, 1 + (i % 3)),
  status: 'Published', publishedAt: '2026-11-02T09:00:00Z', archivedAt: null,
  recommendedGroupSize: { from: 2, to: 6 }, transportTimes: [{ transport: 'Walking', minutes: 95 }],
  priceInEc: i === 0 ? 0 : 40 + i * 10,
}));
const loc = { latitude: 45.2525, longitude: 19.8619 };
const points = ['Kapija', 'Sat', 'Vidikovac'].map((name, i) => ({ name, description: 'Kratka priča o ovom mestu.', imageAddress: '', location: { latitude: 45.2525 + i / 900, longitude: 19.8619 + i / 700 } }));
let cart = [];
const cartDto = () => {
  const total = cart.reduce((s, t) => s + t.priceInEc, 0);
  return { items: cart.map((t) => ({ productId: t.id, tourId: t.id, bundleId: null, name: t.name, priceInEc: t.priceInEc, discountedPriceInEc: t.priceInEc, ownershipDiscountInEc: 0, personalizedPriceInEc: t.priceInEc, giftCardInEc: 0, tours: [] })),
    coupons: [], giftCard: null, totalInEc: total, discountedTotalInEc: total, totalFromWalletInEc: total, ownershipDiscountInEc: 0,
    confirmation: { appliedGiftCardId: null, unusedGiftCardInEc: 0, items: cart.map((t) => ({ productId: t.id, priceInEc: t.priceInEc, ownershipDiscountInEc: 0, couponId: null, couponDiscountInEc: 0, giftCardInEc: 0, tourIdsToAcquire: [t.id] })) } };
};
const quizzes = [{ id: id(200), title: 'Tajne Petrovaradina', description: 'Pet pitanja o tvrđavi.', experiencePoints: 50, location: loc, questionCount: 5, isSolved: false, correctAnswerCount: 0 }];
// Greške se menjaju i u radu: GET /__fail?on=active ili /__fail?on= (gasi ih); /__expire?on=1 za istek sesije.
let expired = Boolean(process.env.MOCK_EXPIRED);
let fail = (process.env.MOCK_FAIL ?? '').split(',').filter(Boolean);
function answer(method, path) {
  if (method === 'POST' && path === '/api/social/blogs') return { id: id(500) };
  if (path.startsWith('/api/exploration/tours/published')) return page(tours);
  if (path.startsWith('/api/exploration/tours/purchased/')) return { tour: tours[1], keyPoints: points };
  if (path.startsWith('/api/exploration/tours/purchased')) return page([tours[1]]);
  if (path === '/api/exploration/tours/mine') return [{ ...tours[3] }, { ...tours[4], id: id(150), name: 'Nacrt ture', status: 'Draft', publishedAt: null }];
  if (path.endsWith('/reviews')) return { averageRating: 4.5, reviewCount: 2, ratingCounts: [5, 4, 3, 2, 1].map((rating) => ({ rating, count: rating > 3 ? 1 : 0 })), reviews: [] };
  if (path.endsWith('/key-points')) return { id: id(150), name: 'Nacrt ture', status: 'Draft', keyPoints: points.map((p, i) => ({ ...p, id: id(300 + i), order: i + 1, secret: null, visibleWithoutPurchase: i === 0, distanceToNextInMetres: 180 })), length: { kilometres: 1.2, isStraightLine: false }, priceInEc: null, freeKeyPoints: null };
  if (path === '/api/exploration/tour-executions/active') return { executionId: id(400), tourId: tours[1].id, tourName: tours[1].name, isPurchased: true, reachedKeyPoints: [{ name: 'Kapija', secret: 'Kamen sa natpisom.', reachedAt: '2026-12-25T09:10:00Z' }], nextKeyPoint: { name: 'Sat', location: points[1].location, isLocked: false } };
  if (path.startsWith('/api/exploration/tours/')) { const t = tours.find((x) => path.endsWith(x.id)) ?? tours[1]; return { ...t, length: { kilometres: 3.4, isStraightLine: false }, isOwnTour: false, keyPoints: points.slice(0, 1), trial: null }; }
  if (path === '/api/payment/cart') return cartDto();
  if (path === '/api/payment/cart/checkout') { cart = []; return {}; }
  if (path.startsWith('/api/payment/cart/items/products/')) { cart = cart.filter((t) => !path.endsWith(t.id)); return {}; }
  if (path.startsWith('/api/payment/cart/items/')) { const t = tours.find((x) => path.endsWith(x.id)); if (t && !cart.includes(t)) cart.push(t); return {}; }
  if (path === '/api/payment/wallet/me') return { balance: 500, transactions: page([]) };
  if (path === '/api/payment/bundles') return page([]);
  if (path === '/api/games/experience/progress') return { totalExperience: 130, currentTitle: { name: 'Wanderer', requiredExperience: 100 }, nextTitle: { name: 'Pathfinder', requiredExperience: 300 }, experienceToNextTitle: 170, titleHistory: [] };
  if (path === '/api/games/experience/history') return page([]);
  if (path === '/api/games/personal-goals') return { active: [], history: [], statistics: { byType: [], averageFulfillmentHours: null } };
  if (path === '/api/games/quizzes/published') return page(quizzes);
  if (path.endsWith('/play')) return { quizId: id(200), title: quizzes[0].title, pass: 1, questionCount: 2, currentQuestion: { id: id(201), position: 1, text: 'Ko je projektovao tvrđavu?', answers: ['Voban', 'Eugen', 'Marija'] }, lastAnswerCorrect: null, lockedQuestions: [], correctAnswerCount: 0, experienceGained: null, thematicChallengeId: null };
  if (path.startsWith('/api/games/thematic-challenges')) return { weekly: null, monthly: null };
  if (path === '/api/maps/user-positions/me') return { ...loc, setAt: '2026-12-25T09:00:00Z' };
  if (path.startsWith('/api/maps/walking-routes')) return { points: points.map((p) => p.location), lengthInKilometres: 1.2, isStale: false };
  if (path === '/api/notifications/unread-count') return { count: 2 };
  if (path === '/api/social/profile/summary') return { followersCount: 3, followingCount: 5 };
  return page([]);
}
http.createServer((req, res) => {
  let body = '';
  req.on('data', (c) => (body += c));
  req.on('end', () => {
    const path = req.url.split('?')[0];
    const send = (status, data) => { res.writeHead(status, { 'content-type': 'application/json' }); res.end(JSON.stringify(data)); };
    const on = new URL(req.url, 'http://x').searchParams.get('on') ?? '';
    if (path === '/__fail') { fail = on.split(',').filter(Boolean); return send(200, { fail }); }
    if (path === '/__expire') { expired = on === '1'; return send(200, { expired }); }
    // /__fail?on=izgubljen-odgovor: server izvrši kupovinu, a veza pukne pre odgovora.
    if (path === '/api/payment/cart/checkout' && fail.includes('izgubljen-odgovor')) { cart = []; return req.socket.destroy(); }
    if (path.startsWith('/api/identity/')) {
      expired = false; // nova prijava daje važeći token
      const { email, password } = JSON.parse(body);
      if (password === 'pogresna') return send(401, { title: 'Invalid email or password.', status: 401 });
      const role = email.startsWith('admin') ? 'administrator' : 'explorer';
      return send(200, { accessToken: `${b64({})}.${b64({ sub: id(role === 'explorer' ? 2 : 1), email, [ROLE]: role })}.x` });
    }
    if (path.startsWith('/hubs')) return send(404, {});
    // deo-adrese vraća 500, deo-adrese:400 taj status; $ na kraju znači da adresa tu i završava.
    const rule = fail.find((f) => { const part = f.split(':')[0]; return part.endsWith('$') ? path.endsWith(part.slice(0, -1)) : path.includes(part); });
    const status = Number(rule?.split(':')[1] ?? 500);
    if (rule && status !== 500) return send(status, status === 400 ? { title: 'Set your position on the map first.', status } : {});
    if (rule) return send(500, { title: 'Server error', status: 500, detail: null });
    // Kao na pravom serveru: bez prijave rade samo prijava, ulične rute i slike.
    const open = path.startsWith("/api/maps/walking-routes");
    if (!open && (expired || !req.headers.authorization)) return send(401, {});
    console.log(req.method, path);
    send(200, answer(req.method, path));
  });
}).listen(5055, () => console.log('mock na 5055'));
