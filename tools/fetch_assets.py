"""Downloads the CC0 source assets into .tools/raw with curl and checks Poly Haven files against their published MD5."""
import json,os,subprocess,hashlib,sys,concurrent.futures as cf
sys.path.insert(0,os.path.dirname(__file__)); import asset_list as A
R=os.path.join(os.path.dirname(__file__),'..','.tools','raw'); os.makedirs(R+'/api',exist_ok=True); UA='game-asset-fetch'
def curl_many(jobs):
    jobs=[(u,p) for u,p in jobs if not os.path.exists(p) or os.path.getsize(p)==0]
    for i in range(0,len(jobs),300):
        cfg=R+'/curl.cfg'
        with open(cfg,'w') as f:
            for u,p in jobs[i:i+300]:
                os.makedirs(os.path.dirname(p),exist_ok=True); f.write('url="%s"\noutput="%s"\n'%(u,p.replace('\\','/')))
        subprocess.run(['curl','-fsSL','-A',UA,'--retry','4','-Z','--parallel-max','24','-K',cfg])
ids=list(A.PH_TEX.values())+A.PH_FURN+A.PH_PLANT
curl_many([('https://api.polyhaven.com/files/'+i,f'{R}/api/{i}.json') for i in ids])
jobs=[];md5={}
def add(f,p):
    if not f['url'].startswith('https://dl.polyhaven.org/') or any(c in f['url']+p for c in '"\r\n'): raise ValueError('unsafe asset entry: %r'%f['url'])
    jobs.append((f['url'],p)); md5[p]=f['md5']
def inside(base,rel):
    q=os.path.realpath(os.path.join(base,rel)); b=os.path.realpath(base)
    if os.path.commonpath([b,q])!=b: raise ValueError('unsafe asset path: %r'%rel)
    return q
for name,i in A.PH_TEX.items():
    try: d=json.load(open(f'{R}/api/{i}.json'))
    except Exception as e: print('MISSING api',i); continue
    for k,s in (('Diffuse','diff'),('nor_gl','nor'),('arm','arm'),('Displacement','disp')):
        if k in d: add(d[k]['1k'].get('jpg') or d[k]['1k']['png'],f'{R}/tex/{name}_{s}.jpg')
        else: print('no',k,i)
for i in A.PH_FURN+A.PH_PLANT:
    try: g=json.load(open(f'{R}/api/{i}.json'))['gltf']['1k']['gltf']
    except Exception as e: print('MISSING gltf',i); continue
    add(g,f'{R}/models/{i}/{i}.gltf')
    full=json.load(open(f'{R}/api/{i}.json'))
    if 'Alpha' in full: x=full['Alpha']['1k']; add(x.get('jpg') or x['png'],f'{R}/models/{i}/textures/{i}_alpha.'+('jpg' if 'jpg' in x else 'png'))
    for rel,f in g['include'].items(): add(f,inside(f'{R}/models/{i}',rel))
print('files',len(jobs)); curl_many(jobs)
def bad(p):
    return not os.path.exists(p) or hashlib.md5(open(p,'rb').read()).hexdigest()!=md5[p]
with cf.ThreadPoolExecutor(12) as ex: b=[p for p,x in zip(md5,ex.map(bad,md5)) if x]
for p in b:
    if os.path.exists(p): os.remove(p)
print('verified',len(md5)-len(b),'bad',b[:20])
curl_many([(f'https://ambientcg.com/get?file={a}_1K-JPG.zip',f'{R}/acg/{a}.zip') for a in A.ACG])
import zipfile
for a in A.ACG:
    try: zipfile.ZipFile(f'{R}/acg/{a}.zip').extractall(f'{R}/acg/{a}')
    except Exception as e: print('acg bad',a,e)
print('done')
