# Top-down map preview renderer for Tools/MapPreview/run_map_preview.sh (reads grid.bin + placements.csv).
import numpy as np, struct, csv, sys
from PIL import Image, ImageDraw, ImageFont
ROOT=sys.argv[2] if len(sys.argv)>2 else '.'
sys.path.insert(0,ROOT+'/Tools/artgen')
import palette
N=640; half=640.0
raw=open('grid.bin','rb').read()
rec=np.frombuffer(raw,dtype=np.dtype([('h','<f4'),('s','u1')]))
h=rec['h'].reshape(N,N); s=rec['s'].reshape(N,N)
names=['grass','moss_light','leaf_mid','moss','sand','mud','mud','straw_dark','rock_mid','rock_light','bamboo_light','plaster_shadow','sand','rock_wet']
cols={n:np.array(palette.hex_to_rgb(x),float) for n,x in palette.SWATCHES}
img=np.zeros((N,N,3))
for k,n in enumerate(names): img[s==k]=cols[n]
gy,gx=np.gradient(h,2.0)
light=np.clip(0.75+(-gx*0.6+gy*0.6)*0.6,0.4,1.25)
img*=light[...,None]
water=h<0
depth=np.clip(-h/3,0,1)
wc=np.array([47,163,154])*(1-depth[...,None])+np.array([15,91,99])*depth[...,None]
img[water]=img[water]*0.25+wc[water]*0.75
img=np.clip(img,0,255).astype(np.uint8)[::-1]
im=Image.fromarray(img).resize((1280,1280),Image.NEAREST)
d=ImageDraw.Draw(im)
def px(x,z): return ((x+half)/(2*half)*1280, (half-z)/(2*half)*1280)
col={'Cay':(20,70,20),'Da':(90,90,90),'BuiCay':(60,120,40),'Co':None,'RungTre':(150,200,60),'LuyTre':(150,200,60),'RuongLua':(230,230,80),'KarstsSea':(120,110,100),'KarstsShallow':(160,150,140)}
try: font=ImageFont.truetype(ROOT+'/Assets/_Project/Art/Fonts/Inter-Regular.ttf',18)
except: font=None
for r in csv.reader(open('placements.csv')):
    a,g=r[0],r[1]; x,z=float(r[2]),float(r[4])
    X,Z=px(x,z)
    if a.startswith('LM:'):
        rad=float(r[6])/(2*half)*1280
        d.ellipse([X-rad,Z-rad,X+rad,Z+rad],outline=(255,255,255))
        d.text((X-60,Z-10),a[3:],fill=(255,255,255),font=font); continue
    if a=='SPAWN': d.rectangle([X-4,Z-4,X+4,Z+4],outline=(255,0,0),width=2); continue
    if a=='PLAYER': d.ellipse([X-6,Z-6,X+6,Z+6],fill=(255,0,255)); continue
    c=col.get(g,(200,40,30))
    if c is None: continue
    rr=1.5 if g in col else 3
    d.ellipse([X-rr,Z-rr,X+rr,Z+rr],fill=c)
b=(450+50+60)/(2*half)*1280; cx=640
d.ellipse([cx-b,cx-b,cx+b,cx+b],outline=(255,80,80))
im.save(sys.argv[1])
print(h.min(),h.max())
