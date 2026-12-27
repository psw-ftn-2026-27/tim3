"""The present funnel against the prototype: the same answers ('isto'), and the prototype's time ('brzina')."""
import sys, json, time; sys.path.insert(0, __import__('os').path.dirname(__import__('os').path.abspath(__file__)))
import merenje as m
OLD_SMALL, OLD_LARGE, NEW_SMALL, NEW_LARGE = (m.Client(p) for p in (5001, 5002, 5011, 5012))
url = lambda d: m.A + 'funnel?' + m.period(d)
if sys.argv[1] == 'isto':
    for name, old, new, days in (('malo', OLD_SMALL, NEW_SMALL, (1, 7, 30, 90, 365)), ('mnogo', OLD_LARGE, NEW_LARGE, (1,))):
        for d in days:
            t = time.perf_counter(); a = old.send('GET', url(d), 'admin'); told = time.perf_counter() - t
            b = new.send('GET', url(d), 'admin')
            print(f'{name:6}{d:4} dana', 'ISTO' if a == b and a[0] == 200 else f'RAZLIKA {a} {b}', f'(sadasnji {told:.2f} s)', b[1].decode()[:260] if d == 7 else '', flush=True)
else:
    for d in (1, 7, 30, 90, 365): print(f'mnogo {d:4} dana  sredina %s  najsporiji %s ms' % tuple(round(x) if not isinstance(x, str) else x for x in m.measure(NEW_LARGE, 'GET', url(d), 'admin')), flush=True)
