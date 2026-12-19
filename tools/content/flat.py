"""Flatten an SE2 SDK definition (follow BaseDefinition chain). usage: flat.py GUIDprefix|pathfragment [-c chain only]"""
import json,sys,os,copy
A=r"C:/Program Files (x86)/Steam/steamapps/common/Space Engineers 2 - Mod SDK/GameData/Vanilla/Assets"
IDX=dict(l.rstrip('\n').split('\t') for l in open(os.path.join(os.path.dirname(__file__),'index.tsv')))
def load(g): return json.load(open(os.path.join(A,IDX[g]),encoding='utf-8-sig'))
def aslist(b):
    if b is None: return [],{}
    if isinstance(b,dict) and '_data' in b: b=b['_data']
    if isinstance(b,dict) and '$keys' in b: return b['$keys'],b['$vals']
    ks=[];vs={}
    for i,e in enumerate(b):
        if isinstance(e,dict) and set(e)=={'Key','Value'}: ks.append(e['Key']);vs[e['Key']]=e['Value']
        else: ks.append('#%d'%i);vs['#%d'%i]=e
    return ks,vs
def merge(b,d):
    if isinstance(d,dict) and d.get('$DeltaEncoded'):
        if 'Keys' in d:
            ks,vs=aslist(b); vs=dict(vs)
            for c in d['Changed']:
                k=d['Keys'][c['Index']]
                vs[k]=merge(vs.get(k),c['Value']) if c['Kind']=='Update' else c['Value']
            for k in d['Keys']:
                if k not in vs: vs[k]='??missing in base'
            return {'$keys':list(d['Keys']),'$vals':{k:vs[k] for k in d['Keys']}}
        if 'ModifiedKeys' in d:
            cur={}
            if isinstance(b,list):
                for e in b: cur[json.dumps(e.get('$Key',e.get('Key')))]=e.get('$Value',e.get('Value'))
            elif isinstance(b,dict): cur={ (k if k.startswith('"') or k.startswith('{') else json.dumps(k)):v for k,v in b.items() if k!='$Type'}
            for k in d['RemovedKeys']: cur.pop(json.dumps(k),None)
            for e in d['ModifiedKeys']:
                k=json.dumps(e['$Key']); cur[k]=merge(cur.get(k),e['$Value'])
            return cur
        return {'$base':b,'$delta':d}
    if isinstance(d,dict) and isinstance(b,dict) and '$keys' not in b:
        if '$Type' in d and d['$Type']!=b.get('$Type') and '$Type' in b: return d
        r=dict(b)
        for k,v in d.items(): r[k]=merge(b.get(k),v)
        return r
    return d
def clean(v):
    if isinstance(v,dict):
        if '$keys' in v: return [{'Key':k,'Value':clean(v['$vals'][k])} for k in v['$keys']]
        return {k:clean(x) for k,x in v.items()}
    if isinstance(v,list): return [clean(x) for x in v]
    return v
def flat(g,chain):
    j=load(g); chain.append((g,IDX[g]))
    v=j['$Value']
    if 'PartialDefinitionDiff' in j['$Type']:
        b,_=flat(v['BaseDefinition'],chain)
        return merge(b,v['Manipulator']),v['DefinitionType']
    return v,j['$Type']
def find(q):
    if q in IDX: return q
    c=[g for g,p in IDX.items() if g.startswith(q) or (q in p and p.endswith('def'))]
    if len(c)!=1: sys.exit('matches: '+'\n'.join(f'{g} {IDX[g]}' for g in c[:40]))
    return c[0]
if __name__=='__main__':
    for q in [a for a in sys.argv[1:] if not a.startswith('-')]:
        g=find(q); chain=[]; v,t=flat(g,chain)
        print('#',t); 
        for c in chain: print('#  <-',c[0],c[1])
        if '-c' not in sys.argv:
            s=json.dumps(clean(v),indent=1)
            # annotate guids
            if '-a' in sys.argv:
                import re
                s=re.sub(r'"(\{G\})?([0-9a-f]{8}-[0-9a-f-]{27})"',lambda m: m.group(0)+('  //'+IDX[m.group(2)] if m.group(2) in IDX else ''),s)
            print(s)
