import sys, zlib, struct
class RObj:
    def __init__(s,cls): s.cls=cls; s.attrs={}
    def __repr__(s): return f"<{s.cls}>"
class Reader:
    def __init__(s,b): s.b=b; s.p=2; s.syms=[]; s.objs=[]
    def byte(s): v=s.b[s.p]; s.p+=1; return v
    def int(s):
        c=struct.unpack('b',bytes([s.byte()]))[0]
        if c==0: return 0
        if 5<c<128: return c-5
        if -129<c<-5: return c+5
        if c>0:
            v=0
            for i in range(c): v|=s.byte()<<(8*i)
            return v
        c=-c; v=-1
        for i in range(c): v&=~(0xff<<(8*i)); v|=s.byte()<<(8*i)
        return v
    def raw(s): n=s.int(); d=s.b[s.p:s.p+n]; s.p+=n; return d
    def sym(s):
        t=chr(s.byte())
        if t==':': v=s.raw().decode('utf8','replace'); s.syms.append(v); return v
        if t==';': return s.syms[s.int()]
        raise Exception('sym '+t)
    def r(s):
        t=chr(s.byte())
        if t=='0': return None
        if t=='T': return True
        if t=='F': return False
        if t=='i': return s.int()
        if t==':' or t==';': s.p-=1; return s.sym()
        if t=='"': v=s.raw(); s.objs.append(v); return v
        if t=='I':
            v=s.r(); n=s.int()
            for _ in range(n): s.sym(); s.r()
            if isinstance(v,bytes):
                try: dv=v.decode('utf8')
                except UnicodeDecodeError: return v
                # replace in objs
                for i in range(len(s.objs)-1,-1,-1):
                    if s.objs[i] is v: s.objs[i]=dv; break
                return dv
            return v
        if t=='[':
            a=[]; s.objs.append(a); n=s.int()
            for _ in range(n): a.append(s.r())
            return a
        if t=='{' or t=='}':
            d={}; s.objs.append(d); n=s.int()
            for _ in range(n):
                k=s.r(); d[k if not isinstance(k,list) else id(k)]=s.r()
            if t=='}': s.r()
            return d
        if t=='o':
            o=RObj(s.sym()); s.objs.append(o); n=s.int()
            for _ in range(n): k=s.sym(); o.attrs[k.lstrip('@')]=s.r()
            return o
        if t=='u':
            c=s.sym(); d=s.raw(); o=RObj(c); o.attrs['_data']=d; s.objs.append(o); return o
        if t=='@': return s.objs[s.int()]
        if t=='f': v=s.raw(); x=float(v.split(b'\0')[0]) if v not in (b'inf',b'-inf',b'nan') else 0.0; s.objs.append(x); return x
        if t=='l': sign=chr(s.byte()); n=s.int(); d=s.b[s.p:s.p+n*2]; s.p+=n*2; v=int.from_bytes(d,'little'); v=-v if sign=='-' else v; s.objs.append(v); return v
        if t=='e': s.sym(); return s.r()
        if t=='C': s.sym(); return s.r()
        if t=='/': v=s.raw(); s.byte(); s.objs.append(v); return v
        if t=='S':
            o=RObj(s.sym()); s.objs.append(o); n=s.int()
            for _ in range(n): k=s.sym(); o.attrs[k]=s.r()
            return o
        raise Exception(f'type {t} at {s.p}')
def load(path): return Reader(open(path,'rb').read()).r()
