"""Variant b (all combinations) and c (only the bought pairs) one after the other: same answer and time."""
import sys; sys.path.insert(0, __import__('os').path.dirname(__import__('os').path.abspath(__file__)))
import merenje as m
b, c = m.Client(5012), m.Client(5022)
for d in (7, 30, 90, 365):
    u = m.A + 'funnel?' + m.period(d); same = b.send('GET', u, 'admin') == c.send('GET', u, 'admin')
    print(f'{d:4} dana  b %.0f ms  c %.0f ms ' % (m.measure(b, 'GET', u, 'admin')[0], m.measure(c, 'GET', u, 'admin')[0]), 'isti odgovor' if same else 'RAZLIKA', flush=True)
