"""Fills the cart of explorer2 with n tours and buys them on the large database: time and number of queries."""
import sys, time, json, os; sys.path.insert(0, __import__('os').path.dirname(__import__('os').path.abspath(__file__)))
import merenje as m
c = m.Client(m.LOGGED)
def counted(method, path, body=None):
    time.sleep(.3); start = os.path.getsize(m.LOG); t = time.perf_counter()
    status, data = c.send(method, path, 'explorer', body); ms = (time.perf_counter() - t) * 1000
    time.sleep(.3)
    with open(m.LOG, encoding='utf-8', errors='replace') as f: f.seek(start); n = f.read().count('Executed DbCommand')
    return status, data, ms, n
tours = [t['id'] for p in (2, 3, 4) for t in json.loads(c.send('GET', f'/api/exploration/tours/published?page={p}&pageSize=20', 'explorer')[1])['items']]
for n in (1, 1, 5, 20):
    added = [c.send('POST', '/api/payment/cart/items/' + tours.pop(), 'explorer') for _ in range(n)]
    bad = [a for a in added if a[0] >= 400]
    if bad: print('dodavanje', bad[0])
    s, data, ms, k = counted('GET', '/api/payment/cart'); cart = json.loads(data)
    total = cart['totalFromWalletInEc'] if 'totalFromWalletInEc' in cart else sorted(cart)
    print(f'{n:3} tura  korpa {s} {ms:6.0f} ms {k:3} upita', end='   ')
    s, data, ms, k = counted('POST', '/api/payment/cart/checkout', {'seenTotalInEc': total, 'confirmation': cart.get('confirmation')})
    print(f'kupovina {s} {ms:6.0f} ms {k:3} upita', data[:150] if s >= 400 else '')
