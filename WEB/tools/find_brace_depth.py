from pathlib import Path
p=Path('index.html')
s=p.read_text(encoding='utf-8')
lines=s.splitlines()
d=0
maxd=0
maxline=0
for i,l in enumerate(lines, start=1):
    d += l.count('{') - l.count('}')
    if d>maxd:
        maxd=d
        maxline=i
print('max depth', maxd, 'at line', maxline)
for j in range(max(1,maxline-6), min(len(lines), maxline+6)+1):
    print(f'{j:4}: {lines[j-1]}')
print('\nFinal depth value:', d)
