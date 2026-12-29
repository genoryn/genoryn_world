"""Generate a periodic RG volume, 192 x 64 x 192. R is extinction,
G is light transmission toward the moon through the same cloud bank."""
from pathlib import Path
import numpy as np
from scipy.ndimage import gaussian_filter
def make():
    rng=np.random.default_rng(521901)
    layers=(192,64,192)
    def field(scale):
        a=gaussian_filter(rng.standard_normal(layers,dtype=np.float32),
                          [scale,scale*.72,scale],mode='wrap')
        return (a-a.mean())/a.std()
    billow=field(13)*.62+field(6)*.38+field(2.7)*.21+field(1.3)*.115+field(.55)*.047
    # Y ranges from -14 to 58 metres, horizontal tile covers 384 metres.
    altitude=np.linspace(-14,58,64,dtype=np.float32)[None,:,None]
    mass=np.clip((32-altitude)*.117+.48+billow*1.01,0,1)
    mass=mass**2*(3-2*mass)
    mass*=np.clip((58-altitude)*.12,0,1)
    transmission=np.zeros_like(mass)
    for k in range(1,19):
        transmission[:,:-k,:]+=np.roll(mass[:,k:,:],(-k//2,k//3),axis=(0,2))
    t=np.exp(-transmission*.233)
    soft=gaussian_filter(t,[2,2,2],mode=('wrap','nearest','wrap'))
    packed=np.stack((mass,t*.72+soft*.28),axis=-1)
    out=Path(__file__).resolve().parents[1]/'Game/Assets/Resources/Stratus.bytes'
    (packed*255+.5).astype('u1').tofile(out)
    print(out.name,out.stat().st_size)
if __name__=='__main__':make()
