import re,sys,collections
def parts(f):
    b=open(f,'rb').read(); s=[]
    for m in re.finditer(rb'(?:[\x20-\x7e]\x00){4,}',b): s.append(m.group(0).decode('utf-16le'))
    return s
if __name__=='__main__':
    for f in sys.argv[1:]:
        s=parts(f); u=list(dict.fromkeys(s))
        print('##',f.split('/')[-1],len(s),len(u))
        p=[x for x in u if '-' in x]; print(len(p),p[:400]); print('OTHER',[x for x in u if '-' not in x][:120])
