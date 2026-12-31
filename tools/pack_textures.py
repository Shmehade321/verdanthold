"""Turns the raw scans into game-ready layers: work/block/NAME_a.png (colour + height), NAME_n.png (normal xy, roughness, occlusion) and work/leaf/NAME.png."""
import os,sys,glob,json,numpy as np
from concurrent.futures import ProcessPoolExecutor
from PIL import Image,ImageDraw,ImageFilter
from scipy import ndimage as nd
H=os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0,H); import asset_list as A
RAW=H+'/../.tools/raw'; OUT=H+'/../.tools/work'; S=1024
def lum(a): return a@np.array([.3,.59,.11])
def load(p,s=S,mode='RGB'):
    im=Image.open(p).convert(mode)
    if im.size[0]!=im.size[1]:   # tile narrow scans to a square
        w,h=im.size; k=max(1,round(h/w)) if h>w else 1; j=max(1,round(w/h)) if w>h else 1
        c=Image.new(mode,(w*k,h*j)); [c.paste(im,(x*w,y*h)) for x in range(k) for y in range(j)]; im=c
    return np.asarray(im.resize((s,s),Image.LANCZOS)).astype(np.float32)/255
# name: (saturation, target mean luminance or None, tint)
GRADE=dict(turf=(1.1,.32,(.98,1.03,.80)),stone=(.18,.36,(1,1,1.02)),grass=(1,.30,(1,1.0,.85)),deepslate=(.3,.17,(.95,.98,1.05)),basalt=(.5,.16,None),dirt=(1.15,.27,(1.05,1,.93)),granite=(.6,.40,(1.12,.96,.9)),
 snow=(.25,.86,(.98,1,1.03)),sand=(.9,.62,(1.03,1,.93)),red_sand=(1.15,.42,(1.12,.95,.85)),clay=(.3,.50,(.95,1,1.06)),cobblestone=(.35,.36,None),mud=(1,.20,None),podzol=(.9,.26,None),
 forest_floor=(.9,.27,(1,.98,.85)),marble=(.25,.80,(1,1,1)),concrete=(0,.62,None),plaster=(.1,.74,None),stucco=(.1,.84,None),planks_white=(.35,.72,None),wool=(0,.62,None),
 velvet=(0,.55,None),carpet=(0,.45,None),leather=(1,.24,None),metal_plate=(0,.42,None),corrugated=(0,.55,None),stone_bricks=(.35,.36,None),planks_oak=(.95,.42,(1.04,1,.92)),planks_walnut=(1.1,.17,(1.15,.97,.82)),
 planks_cedar=(.85,.38,None),planks_deck=(.8,.28,None),brick_mossy=(.9,.20,None),thatch=(1.1,.42,(1.35,1.1,.7)),bark_birch=(.12,.68,(1.02,1,.97)),bark_willow=(1,.20,None),bark_oak=(.75,.24,None),bark_cherry=(1,.26,(1.08,.94,.94)),
 moss=(.9,.24,(.72,1.1,.5)),panel_wood=(.85,.16,None),cinder_block=(.1,.46,None),veneer_walnut=(1.05,.20,(1.1,.97,.85)),slate_floor=(.5,.16,None),metal_blue=(0,.6,None),metal_green=(.7,.2,None),sandstone=(.85,.60,None),rusty_metal=(.85,.35,None))
ROUGH=dict(turf=.88,grass=.9,forest_floor=.88,podzol=.85,moss=.85,autumn_floor=.8,dirt=.85,sand=.8,snow=.6,farmland=.85)
def grade(a,n):
    if n not in GRADE: return a
    s,m,t=GRADE[n]; l=lum(a)[...,None]; a=l+(a-l)*s
    if t: a=a*np.array(t)
    if m: a=a*(m/max(lum(a).mean(),1e-3)) if m<.6 else 1-(1-a)*((1-m)/max(1-lum(a).mean(),1e-3))
    return np.clip(a,0,1).astype(np.float32)
def nrm_from_h(h,k=3.):
    dx=(np.roll(h,-1,1)-np.roll(h,1,1))*k*S/256; dy=(np.roll(h,-1,0)-np.roll(h,1,0))*k*S/256
    n=np.stack([-dx,dy,np.ones_like(h)],-1); return n/np.linalg.norm(n,axis=-1,keepdims=True)*.5+.5
def save(n,a,h,nr,r,ao):
    h=(h-np.percentile(h,1))/(np.percentile(h,99)-np.percentile(h,1)+1e-4)
    f=lambda *c:Image.fromarray((np.clip(np.dstack(c),0,1)*255+.5).astype(np.uint8),'RGBA')
    f(a,np.clip(h,0,1)).save(f'{OUT}/block/{n}_a.png',compress_level=1); f(nr[...,:2],np.clip(np.maximum(r,ROUGH.get(n,0)),.04,1),ao).save(f'{OUT}/block/{n}_n.png',compress_level=1)
def ph(n):
    a=load(f'{RAW}/tex/{n}_diff.jpg'); nr=load(f'{RAW}/tex/{n}_nor.jpg'); arm=load(f'{RAW}/tex/{n}_arm.jpg'); h=load(f'{RAW}/tex/{n}_disp.jpg',mode='L'); return grade(a,n),h,nr,arm[...,1],arm[...,0]
def do_ph(n):
    try: save(n,*ph(n))
    except FileNotFoundError as e: return f'skip {n}'
def acg(i):
    d=f'{RAW}/acg/{i}/{i}_1K-JPG_'; a=load(d+'Color.jpg'); nr=load(d+'NormalGL.jpg'); h=load(d+'Displacement.jpg',mode='L'); r=load(d+'Roughness.jpg',mode='L')
    ao=load(d+'AmbientOcclusion.jpg',mode='L') if os.path.exists(d+'AmbientOcclusion.jpg') else np.clip(.6+.8*(h-nd.gaussian_filter(h,12,mode='wrap')+.25),0,1); return a,h,nr,r,ao
def do_acg(t):
    n,i=t; a,h,nr,r,ao=acg(i); save(n,grade(a,n),h,nr,r,ao)
def rng(n): return np.random.default_rng(abs(hash(n))%2**32 if False else sum(ord(c)*31**k for k,c in enumerate(n))%2**32)
def vor(n,cnt,jx=1):
    r=rng(n); p=r.random((cnt,2))*S; q=np.concatenate([p+[x*S,y*S] for x in(-1,0,1) for y in(-1,0,1)]); from scipy.spatial import cKDTree
    g=np.stack(np.meshgrid(np.arange(S),np.arange(S)),-1).reshape(-1,2); d,i=cKDTree(q).query(g,k=2); return d[:,0].reshape(S,S),d[:,1].reshape(S,S),(i[:,0]%cnt).reshape(S,S)
def noise(n,sig):
    x=nd.gaussian_filter(rng(n+str(sig)).standard_normal((S,S)),sig,mode='wrap'); return x/x.std()
ORES=dict(coal=((.05,.05,.055),.45),iron=((.72,.50,.38),.5),copper=((.75,.38,.22),.4),gold=((1,.72,.22),.28),diamond=((.35,.92,.95),.1),emerald=((.1,.78,.32),.1),ruby=((.85,.06,.10),.1),lapis=((.10,.22,.78),.3))
def do_ore(n):
    a,h,nr,r,ao=ph('stone'); col,rough=ORES[n]; d1,d2,i=vor(n,240); rr=rng(n+'s'); size=rr.uniform(6,26,240); cl=noise(n,46); on=(d1+4*noise(n,5)<size[i]*np.clip(.75+cl*.7,0,1.4)); m=nd.gaussian_filter(on.astype(np.float32),1.2,mode='wrap')
    f=vor(n+'f',2600); facet=rng(n+'c').uniform(.55,1.35,2600)[f[2]]; edge=np.clip((f[1]-f[0])/3,0,1); h2=h*.6+m*.5*(.7+.3*facet); c=np.array(col)*(facet*(.7+.3*edge))[...,None]
    rim=np.clip(nd.gaussian_filter(m,5,mode='wrap')-m,0,1); a=a*(1-rim*.7)[...,None]; a=a*(1-m[...,None])+c*m[...,None]; n2=nrm_from_h(nd.gaussian_filter(h2,1,mode='wrap'),2.2); nr=nr*(1-m[...,None])+n2*m[...,None]
    save('ore_'+n,a,h2,nr,r*(1-m)+rough*m,ao*(1-rim*.5))
def do_end(t):
    n,src,bark,col=t; d=f'{RAW}/acg/{src}/{src}_1K-JPG_'; a=load(d+'Color.jpg'); al=load(d+'Opacity.jpg',mode='L') if os.path.exists(d+'Opacity.jpg') else (lum(a)>.06).astype(np.float32); ys,xs=np.where(al>.5); x0,x1,y0,y1=xs.min(),xs.max(),ys.min(),ys.max()
    def warp(z,o=1):   # stretch the round slice to fill the square face
        g=np.stack(np.meshgrid(np.linspace(-1,1,S),np.linspace(-1,1,S)),-1); u,v=g[...,0],g[...,1]; k=np.maximum(np.abs(u),np.abs(v))/np.maximum(np.hypot(u,v),1e-4); k=.93*(k*.75+.25*.8); px=(x0+x1)/2+u*k*(x1-x0)/2; py=(y0+y1)/2+v*k*(y1-y0)/2
        return np.stack([nd.map_coordinates(z[...,c],[py,px],order=1,mode='nearest') for c in range(z.shape[2])],-1) if z.ndim==3 else nd.map_coordinates(z,[py,px],order=1,mode='nearest')
    c=warp(a); nr=warp(load(d+'NormalGL.jpg')); h=warp(load(d+'Displacement.jpg',mode='L')); al=np.clip(warp(al),0,1); b=ph(bark) if bark in A.PH_TEX else acg(bark); c=c*np.array(col); m=al[...,None]
    save(n,np.clip(c*m+b[0]*(1-m)*.7,0,1),h*.5+al*.5,nr*m+b[2]*(1-m),np.full((S,S),.85),.6+.4*al)
def do_proc(n):
    yy,xx=np.mgrid[0:S,0:S]/S
    if n=='books':
        a=np.zeros((S,S,3),np.float32); h=np.zeros((S,S),np.float32); r=np.full((S,S),.6,np.float32); g=rng(n); w=ph('veneer_walnut')[0]; a[:]=w*.35; pal=[(.35,.08,.07),(.10,.18,.30),(.12,.25,.15),(.42,.30,.14),(.22,.10,.22),(.55,.47,.35),(.08,.08,.09),(.45,.18,.08),(.16,.30,.33)]
        for sh in range(3):
            y0=int(S*(sh/3+.028)); y1=int(S*((sh+1)/3-.022)); x=int(S*.03)
            while x<S*.965:
                bw=int(g.integers(22,62)); bw=min(bw,int(S*.97)-x)
                if bw<14: break
                if g.random()<.05: x+=bw; continue
                top=y0+int(g.integers(6,70)); c=np.array(pal[g.integers(len(pal))])*g.uniform(.7,1.35); u=np.linspace(-1,1,bw); prof=np.sqrt(1-.8*u*u); a[top:y1,x:x+bw]=c*(.35+.65*prof)[None,:,None]; h[top:y1,x:x+bw]=.45+.45*prof[None]
                gold=np.array((.75,.58,.28)); 
                for yb in ((.1,.12),(.82,.84),(.2,.21)) if g.random()<.7 else ((.45,.6),): ya=top+int((y1-top)*yb[0]); yb2=top+int((y1-top)*yb[1])+2; a[ya:yb2,x+3:x+bw-3]=gold*(.4+.6*prof[3:-3])[None,:,None]
                x+=bw
            for e in (int(S*sh/3),): a[max(0,e-22):e+26]=w[max(0,e-22):e+26]; h[max(0,e-22):e+26]=1
        a[-22:]=w[-22:]; h[-22:]=1; a[:,:26]=w[:,:26]; a[:,-26:]=w[:,-26:]; h[:,:26]=1; h[:,-26:]=1; hs=nd.gaussian_filter(h,1.5); ao=np.clip(.35+.75*h,0,1); return save(n,a,h,nrm_from_h(hs,2.5),r,ao)
    if n=='cactus':
        rib=np.abs(np.sin(xx*np.pi*8)); h=rib**.7; a=np.stack([.16+.10*h,.32+.16*h,.13+.05*h],-1)*(1+.10*noise(n,4)[...,None]); dy=((yy*16+.5*(np.floor(xx*8)%2))%1-.5)/16; dx=((xx*8)%1-.5)/8; s=np.exp(-(dx**2+dy**2)/(.0045**2)); a=a*(1-s[...,None])+np.array((.85,.8,.6))*s[...,None]
        return save(n,a,h+s,nrm_from_h(nd.gaussian_filter(h+s*.4,2,mode='wrap'),4),np.full((S,S),.6),.55+.45*h)
    if n in('pumpkin','melon'):
        rib=np.abs(np.sin(xx*np.pi*(6 if n=='pumpkin' else 4)))**.5; k=noise(n,7)
        if n=='pumpkin': a=np.array((.86,.40,.07))*(.5+.5*rib+.05*k)[...,None]; h=rib
        else: st=np.clip(np.sin(xx*np.pi*16+k*1.1)*2+.3,0,1); a=np.array((.10,.26,.06))*(1-st[...,None])+np.array((.42,.56,.20))*st[...,None]; h=np.ones((S,S))*.5+.02*k
        return save(n,a,h,nrm_from_h(nd.gaussian_filter(h,3,mode='wrap'),4 if n=='pumpkin' else .5),np.full((S,S),.42),.6+.4*rib if n=='pumpkin' else np.ones((S,S)))
    if n in('lamp_panel','lamp_grid'):
        k=1 if n=='lamp_panel' else 4; u=(xx*k)%1; v=(yy*k)%1; e=np.minimum(np.minimum(u,1-u),np.minimum(v,1-v)); b=.055 if k==1 else .07; g=np.clip((e-b)/.02,0,1); a=np.array((.10,.10,.11))*(1-g[...,None])+np.array((1,1,1))*g[...,None]*(.86+.14*np.clip(e*4,0,1))[...,None]; h=1-g*.6
        return save(n,a,h,nrm_from_h(nd.gaussian_filter(h,2,mode='wrap'),2),.35+.1*g,np.ones((S,S)))
    if n=='tnt':   # a pine crate with steel straps and a painted burst
        v=yy*5; row=np.floor(v); e=np.minimum(v%1,1-v%1)/5; gap=np.clip((e-.002)/.004,0,1); tone=np.array([.92,1.06,.97,1.1,.9])[np.minimum(row,4).astype(int)]; g=np.sin((yy*70+noise(n,2.5)*1.1+row*3)*2*np.pi)*.5+.5
        a=np.array((.56,.41,.23))*((tone*(.82+.20*g+.05*noise(n,30))*(.35+.65*gap))[...,None]); h=.5*gap+.03*g; r=np.full((S,S),.8)
        dx=xx-.5; im=Image.new('L',(S*2,S*2)); tip=[(.29,.115,.20,.115)[k%4] for k in range(32)]; ImageDraw.Draw(im).polygon([(S+2*S*t*np.cos(k*np.pi/16),S+2*S*t*np.sin(k*np.pi/16)) for k,t in enumerate(tip)],fill=255); ink=np.asarray(im.resize((S,S),Image.LANCZOS))/255.*np.clip((np.hypot(dx,yy-.5)-.05)/.004,0,1)*(.93+.04*np.clip(noise(n,6),-1,1)); a=a*(1-ink[...,None])+np.array((.05,.16,.19))*ink[...,None]
        q=np.abs(dx); s=(np.clip((.455-q)/.004,0,1)*np.clip((q-.355)/.004,0,1)); a=a*(1-s[...,None])+(np.array((.17,.18,.19))*(1+.10*noise(n,20))[...,None])*s[...,None]; h=h*(1-s)+.85*s; r=r*(1-s)+.5*s
        for by in (.1,.5,.9): b=np.clip((.018-np.hypot(q-.405,yy-by))/.004,0,1); h=h+b*.4; a=a*(1+.5*b[...,None])
        return save(n,a,h,nrm_from_h(nd.gaussian_filter(h,2,mode='wrap'),2.5),r,np.clip(.55+.45*gap+.4*s,0,1))
    if n=='smooth':
        k=noise(n,3)*.012+noise(n,40)*.018; return save(n,np.repeat((.8+k)[...,None],3,-1),.5+k,nrm_from_h(k,.6),.55+noise(n,20)*.03,np.ones((S,S)))
    if n=='fluted':
        r=np.abs(np.sin(xx*np.pi*16)); return save(n,np.repeat((.72+.06*r+noise(n,3)*.012)[...,None],3,-1),r,nrm_from_h(r,3),np.full((S,S),.6),.5+.5*r)
LEAF=512
def sprites(i,thr=.5,minpx=1500):
    d=f'{RAW}/acg/{i}/{i}_1K-JPG_'; c=np.asarray(Image.open(d+'Color.jpg').convert('RGB')); o=np.asarray(Image.open(d+'Opacity.jpg').convert('L')); lab,n=nd.label(o>128); out=[]
    for k,sl in enumerate(nd.find_objects(lab)):
        m=lab[sl]==k+1
        if m.sum()<minpx: continue
        out.append(Image.fromarray(np.dstack([c[sl],(o[sl]*m).astype(np.uint8)]),'RGBA'))
    return out
def bleed(im):
    a=np.asarray(im).copy(); m=a[...,3]>100; i=nd.distance_transform_edt(~m,return_distances=False,return_indices=True); a[...,:3]=a[...,:3][i[0],i[1]]; return Image.fromarray(a,'RGBA')
def cluster(n,src,cnt,size,tint=(1,1,1),sat=1,fill=.98,droop=0,rot=180,branch=True):
    r=rng(n); sp=[s for q in src for s in sprites(q)]; X=2; L=LEAF*X; W=Image.new('RGBA',(L,L)); d=ImageDraw.Draw(W); C=L/2
    tips=[]
    for k in range(9):
        an=r.uniform(0,2*np.pi); ln=r.uniform(.25,.46)*L; e=(C+np.cos(an)*ln,C+np.sin(an)*ln); tips.append(e)
        if branch: d.line([(C,C),e],fill=(70,52,38,255),width=int(r.uniform(3,7)))
    for k in range(cnt):
        t=k/cnt; rad=np.sqrt(r.random())*.5*fill*L*(1.0-.12*t); an=r.uniform(0,2*np.pi); x=C+np.cos(an)*rad; y=C+np.sin(an)*rad; s=sp[r.integers(len(sp))]; z=size*L*r.uniform(.7,1.2)/max(s.size); q=s.resize((max(2,int(s.size[0]*z)),max(2,int(s.size[1]*z))),Image.LANCZOS)
        q=q.rotate(np.degrees(-an)+90+r.uniform(-rot,rot)*.4 if not droop else r.uniform(-14,14)+90,expand=True,resample=Image.BICUBIC); a=np.asarray(q).astype(np.float32); sh=(.42+.62*t)*r.uniform(.82,1.12); l=a[...,:3]@np.array([.3,.59,.11],np.float32); a[...,:3]=(l[...,None]+(a[...,:3]-l[...,None])*sat)*np.array(tint)*sh; q=Image.fromarray(np.clip(a,0,255).astype(np.uint8),'RGBA')
        W.alpha_composite(q,(int(np.clip(x-q.size[0]/2,0,L-q.size[0])),int(np.clip(y-q.size[1]/2,0,L-q.size[1]))))
    bleed(W.resize((LEAF,LEAF),Image.LANCZOS)).save(f'{OUT}/leaf/{n}.png')
def tuft(n,src,cnt,hh,spread,tint=(1,1,1),lean=22,width=1.,flip=False):
    r=rng(n); sp=[q for q in sprites(src,minpx=600) if src!='Foliage001' or min(q.size)/max(q.size)<.10] or sprites(src,minpx=600); L=LEAF*2; W=Image.new('RGBA',(L,L))
    for k in range(cnt):
        s=sp[r.integers(len(sp))]
        if s.size[0]>s.size[1]: s=s.rotate(90 if flip else -90,expand=True)
        hgt=L*hh*r.uniform(.55,1.); s=s.resize((max(3,int(s.size[0]*hgt/s.size[1]*width)),int(hgt)),Image.LANCZOS); x=L/2+r.normal()*spread*L*.5; an=float(np.clip(r.normal()*lean-(x-L/2)/L*30,-34,34)); P=Image.new('RGBA',(int(hgt*2.2),int(hgt*2.2))); c=P.size[0]//2; P.alpha_composite(s,(c-s.size[0]//2,c-s.size[1])); P=P.rotate(an,resample=Image.BICUBIC,center=(c,c)); t=k/cnt
        a=np.asarray(P).astype(np.float32); g=np.linspace(1.15,.45,c); a[:c,:,:3]*=g[:,None,None]*(.65+.45*t)*r.uniform(.85,1.1)*np.array(tint); P=Image.fromarray(np.clip(a,0,255).astype(np.uint8),'RGBA'); X=int(np.clip(x,L*.06,L*.94)-c); Y=L-c; T=Image.new('RGBA',(L,L)); T.paste(P,(X,Y)); W.alpha_composite(T)
    bleed(W.resize((LEAF,LEAF),Image.LANCZOS)).save(f'{OUT}/leaf/{n}.png')
def palm():
    sp=sprites('Foliage008'); r=rng('palm'); L=LEAF*2; W=Image.new('RGBA',(L,L)); d=ImageDraw.Draw(W); C=L/2
    for k in range(9):
        an=k*2*np.pi/9+r.uniform(-.2,.2)
        for j in range(26):
            t=.08+.9*j/26; x=C+np.cos(an)*t*L*.44; y=C+np.sin(an)*t*L*.44
            for sd in(-1,1):
                s=sp[r.integers(len(sp))]; ln=L*.17*np.sin(np.pi*min(1,.25+t*.72))*r.uniform(.85,1.1); s=s.resize((max(3,int(ln)),max(3,int(ln*.09))),Image.LANCZOS); a2=an+sd*(1.0-.45*t); q=s.rotate(-np.degrees(a2),expand=True,resample=Image.BICUBIC); a=np.asarray(q).astype(np.float32); a[...,:3]*=np.array((.95,1.05,.62))*r.uniform(.6,1.1); q=Image.fromarray(np.clip(a,0,255).astype(np.uint8),'RGBA'); W.alpha_composite(q,(int(np.clip(x+np.cos(a2)*ln/2-q.size[0]/2,0,L-q.size[0])),int(np.clip(y+np.sin(a2)*ln/2-q.size[1]/2,0,L-q.size[1]))))
        d.line([(C,C),(C+np.cos(an)*L*.44,C+np.sin(an)*L*.44)],fill=(110,120,60,255),width=5)
    bleed(W.resize((LEAF,LEAF),Image.LANCZOS)).save(f'{OUT}/leaf/leaves_palm.png')
CL=[('leaves_oak',['LeafSet016'],150,.15,(.72,.86,.55),.95),('leaves_beech',['LeafSet024','LeafSet005'],150,.14,(.72,.9,.62),.95),('leaves_birch',['LeafSet024'],170,.10,(1.0,1.02,.6),.95),('leaves_maple',['LeafSet010'],110,.18,(.85,.95,.75),.95),
 ('leaves_autumn',['LeafSet027'],110,.17,(1.05,.92,.8),1.05),('leaves_golden',['LeafSet021'],120,.16,(1.1,.95,.6),1.1),('leaves_jungle',['LeafSet024'],80,.24,(.45,.78,.42),1.),('leaves_cherry',['LeafSet024'],260,.08,(2.15,1.42,1.62),.12),
 ('leaves_ivy',['LeafSet029'],90,.16,(.75,.9,.7),.95),('leaves_acacia',['LeafSet024'],260,.065,(.95,.95,.55),.9)]
def do_cl(t): cluster(*t)
def do_leaf(n):
    if n=='spruce': cluster('leaves_spruce',['LeafSet019'],46,.42,(1.15,1.15,1.15),.9,.95,rot=60)
    if n=='pine': cluster('leaves_pine',['LeafSet019'],60,.30,(1.45,1.35,.95),.8,.95,rot=90)
    if n=='willow': cluster('leaves_willow',['Foliage008'],110,.26,(1.05,1.05,.7),.8,.95,droop=1,branch=False)
    if n=='palm': palm()
    if n=='g1': tuft('grass_short',['Foliage001'][0],42,.55,.42,(1.25,1.2,.85),26,2.2)
    if n=='g2': tuft('grass_tall',['Foliage001'][0],46,.95,.30,(1.2,1.2,.8),15,1.6)
    if n=='g3': tuft('grass_seed',['Foliage007'][0],22,.9,.34,(1.1,1.05,.8),14,1.1)
    if n=='g4': tuft('grass_dry',['Foliage001'][0],38,.8,.36,(2.6,1.65,1.0),20,1.5)
    if n=='g5': tuft('reeds',['Foliage001'][0],26,1.0,.32,(1.2,1.15,.75),7,2.0)
    if n=='g6': tuft('wheat',['Foliage001'][0],36,.96,.42,(3.0,1.9,.75),7,1.3)
if __name__=='__main__':
    os.makedirs(OUT+'/block',exist_ok=True); os.makedirs(OUT+'/leaf',exist_ok=True)
    J=[(do_ph,n) for n in A.PH_TEX]+[(do_acg,t) for t in (('turf','Grass004'),('ice','Ice003'),('ice_blue','Ice002'),('metal_brushed','Metal032'),('lava','Lava004'),('obsidian','Rock035'),('bark_grey','Bark001'),('bark_plane','Bark007'),('snow_packed','Snow006'))]
    J+=[(do_ore,n) for n in ORES]+[(do_end,t) for t in (('end_oak','TreeEnd002','bark_oak',(.9,.9,.85)),('end_pine','TreeEnd004','bark_pine',(1,.95,.85)),('end_birch','TreeEnd001','bark_birch',(1.05,1.05,1)),('end_dark','TreeEnd002','bark_willow',(.6,.5,.42)),('end_cherry','TreeEnd001','bark_cherry',(1,.72,.62)))]
    J+=[(do_proc,n) for n in ('books','cactus','pumpkin','melon','lamp_panel','lamp_grid','tnt','smooth','fluted')]+[(do_cl,t) for t in CL]+[(do_leaf,n) for n in ('spruce','pine','willow','palm','g1','g2','g3','g4','g5','g6')]
    only=sys.argv[1:]
    if only: J=[j for j in J if any(o in str(j[1]) for o in only)]
    with ProcessPoolExecutor(10) as ex:
        for j,f in [(j,ex.submit(*j)) for j in J]:
            try:
                x=f.result()
                if x: print(x)
            except Exception as e: print('FAIL',j[1],repr(e))
