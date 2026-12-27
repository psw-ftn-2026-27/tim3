"""Times the same requests on a server with little and with much data, and counts their queries.
Every request is sent 3 times to warm up and then up to 15 times, but a slow one only until 4 seconds have
passed; the middle and the slowest time are printed."""
import http.client, json, statistics, sys, time, datetime, os
SMALL, LARGE, LOGGED = 5001, 5002, 5003
LOG = os.path.join(os.path.dirname(os.path.abspath(__file__)), 'upiti.log')
today = datetime.datetime.now(datetime.timezone.utc).date()
def period(days): return f"from={today - datetime.timedelta(days=days - 1)}&to={today}"
A = '/api/administration/analytics/'
TOUR = 'a7a11000-0001-0000-0000-000000000001'
REQUESTS = [
 ('Spisak tura, 1. strana', 'explorer', 'GET', '/api/exploration/tours/published?page=1&pageSize=20'),
 ('Spisak tura, poslednja strana', 'explorer', 'GET', None),
 ('Stranica jedne ture', 'explorer', 'GET', f'/api/exploration/tours/{TOUR}'),
 ('Aktivna tura', 'explorer', 'GET', '/api/exploration/tour-executions/active'),
 ('Provera pozicije (na 10 s)', 'explorer', 'POST', '/api/exploration/tour-executions/active/check'),
 ('Korpa', 'explorer', 'GET', '/api/payment/cart'),
 ('Tabla: prihod, 30 dana', 'admin', 'GET', A + 'sales?' + period(30)),
 ('Tabla: prolasci, 30 dana', 'admin', 'GET', A + 'tour-activity?' + period(30)),
 ('Tabla: levak, 30 dana', 'admin', 'GET', A + 'funnel?' + period(30)),
 ('Tabla: levak, 90 dana', 'admin', 'GET', A + 'funnel?' + period(90)),
 ('Tabla: levak, 365 dana', 'admin', 'GET', A + 'funnel?' + period(365)),
 ('Tabla: pretraga, 30 dana', 'admin', 'GET', A + 'tours?' + period(30)),
 ('Tabla: pretraga, 90 dana', 'admin', 'GET', A + 'tours?' + period(90)),
]
class Client:
    def __init__(self, port):
        self.c = http.client.HTTPConnection('localhost', port, timeout=40); self.tokens = {}
        for who, mail in (('explorer', 'explorer2@explorer.dev'), ('admin', 'admin1@explorer.dev')):
            status, body = self.send('POST', '/api/identity/login', None, {'email': mail, 'password': 'Password1!'})
            self.tokens[who] = next(v for v in json.loads(body).values() if isinstance(v, str) and v.count('.') == 2)
    def send(self, method, path, who, body=None):
        h = {'Content-Type': 'application/json'}
        if who: h['Authorization'] = 'Bearer ' + self.tokens[who]
        self.c.request(method, path, json.dumps(body) if body is not None else None, h)
        r = self.c.getresponse(); return r.status, r.read()
def last_page(c):
    total = json.loads(c.send('GET', '/api/exploration/tours/published?page=1&pageSize=20', 'explorer')[1])['totalCount']
    return f'/api/exploration/tours/published?page={(total + 19) // 20}&pageSize=20'
def measure(c, method, path, who):
    times = []; began = time.perf_counter()
    for i in range(18):
        if time.perf_counter() - began > 4 and times: break
        t = time.perf_counter(); status, body = c.send(method, path, who); d = (time.perf_counter() - t) * 1000
        if status >= 400: return f'{status}: {body[:120]}', 0
        if i >= 3 or d > 1000: times.append(d)
    return statistics.median(times), max(times)
def queries(c, method, path, who):
    c.send(method, path, who); time.sleep(.3); start = os.path.getsize(LOG)
    c.send(method, path, who); time.sleep(.3)
    with open(LOG, encoding='utf-8', errors='replace') as f: f.seek(start); return f.read().count('Executed DbCommand')
if __name__ == '__main__':
    chosen = sys.argv[1] if len(sys.argv) > 1 else ''
    s, l, g = Client(SMALL), Client(LARGE), Client(LOGGED)
    print(f"{'zahtev':32}{'malo ms':>9}{'mnogo ms':>10}{'najsporiji':>12}{'puta':>7}{'upita':>7}")
    for name, who, method, path in REQUESTS:
        if chosen not in name: continue
        a, _ = measure(s, method, path or last_page(s), who); b, top = measure(l, method, path or last_page(l), who)
        n = queries(g, method, path or last_page(g), who)
        if isinstance(a, str) or isinstance(b, str): print(name, a, b); continue
        print(f'{name:32}{a:9.1f}{b:10.1f}{top:12.1f}{b / a:7.1f}{n:7}')
