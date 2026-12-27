"""Independent original-Python placement fingerprint for C# gallery parity."""
from placement import compose
h=14695981039346656037

def append(text):
    global h
    for n in text.encode('ascii'):
        h=((h^n)*1099511628211)&0xffffffffffffffff

for seed in range(768):
    for phase,tag,limit in ((0,'garage',8),(1,'archive',12)):
        for rank in range(limit):
            key,mirror,mounts=compose(seed,tag,rank,12,fixture=rank%2==0,true_weak_x=-1.87 if rank%3==1 else None)
            append(f'{seed}|{phase}|{rank}|{key}|{int(mirror)};')
            for m in mounts:
                x,y,z=map(lambda a:round(a*1000),m['pose'])
                append(f'{m["id"]}|{m["asset"]}|{m["role"]}|{x}|{y}|{z};')
print(f'{h:016x}')
