import numpy as np
from PIL import Image,ImageDraw
rng=np.random.default_rng(20)
w,h=2880,1800
x=np.arange(w,dtype='f')[None,:]/w;y=np.arange(h,dtype='f')[:,None]/h
def col(s):return np.array(bytes.fromhex(s).hex() and list(bytes.fromhex(s)),dtype='f')
def blend(a,b,k):return a+(b-a)*np.clip(k,0,1)[:,:,None]
im=blend(col('0c1847'),col('615ba9'),(y+.09*x)/.52)
im=blend(im,col('f08c97'),(y-.32)/.3)
r=np.hypot((x-.702)*1.6,y-.535)
im=blend(im,col('ffbd8b'),np.exp(-r*4.7))
im=blend(im,col('ffe8bd'),(.071-r)*1600)
for i in range(540):
 a,b=rng.integers(2,w-2),rng.integers(0,770)
 im[b:b+2,a:a+2]+=rng.uniform(20,165)*(1-b/835)
def noise(n):
 return np.interp(x,np.linspace(0,1,n),rng.normal(0,1,n)).astype('f')
def ridge(points,c,base,amp):
 global im
 z=np.interp(x,np.linspace(0,1,len(points)),points)
 for n in [42,96,250,650,1500]:z+=noise(n)*amp*(42/n)**.69
 im=blend(im,blend(col(c),col(base),(y-.46)*2.5),(y-z)*h)
ridge([.35,.39,.43,.37,.48,.53,.5,.57,.61,.49,.52,.42,.39],'88609b','ed8998',.012)
ridge([.4,.42,.49,.46,.55,.6,.57,.61,.645,.59,.51,.55,.48],'514480','a56ca4',.008)
ridge([.39,.51,.5,.54,.63,.66,.625,.65,.68,.63,.61,.515,.52],'35346c','77609e',.009)
ridge([.48,.54,.6,.64,.655,.68,.69,.704,.71,.68,.65,.62,.589],'242952','675a99',.004)
sea=int(h*.715)
lines=rng.normal(0,1,h-sea).astype('f')[:,None]
dy=y[sea:]-.715
ref=im[np.clip((sea-1-dy*h*.91+lines*dy*75).astype(int).ravel(),0,sea-1)]
ocean=blend(ref,col('28265b'),dy*3+.16)
ocean=blend(ocean,col('faa5ae'),np.exp(-abs(x-.689)*8)*np.exp(-dy*6)*.86)
ocean=blend(ocean,col('ffc5ad'),np.exp(-abs(x-.685+lines*.018)*33)*rng.random((h-sea,1))*.89)
im[sea:]=ocean+lines[:,:,None]*2.5
ridge([.56,.62,.67,.71,.73,.774,.81,.88,.99,1.04,1.09,.99,.91,.82,.788,.745,.68],'131e42','111a3c',.004)
ridge([.63,.71,.76,.79,.86,.92,.97,1.02,1.09,1.2,1.07,.98,.89,.83,.8,.74],'0b142e','12152d',.005)
im*=np.clip(.48+x*1.04,.5,1)[:,:,None]
im+=rng.normal(0,1.25,(h,w,1))
pic=Image.fromarray(np.uint8(im.clip(0,255)))
pic.save('assets/Dusk.jpg',quality=95)
