"""Room-side walkable geometry of Meridian. Units in metres, origin at stairs."""
import math

DECK = 4.4
# Unity stops slightly farther away from props. Leave a contact tolerance
# for chord interpolation between position samples and float32 transforms.
WALLS = (-40.5,-33,-25,-19,-10,7,15,23,31)


def boarding(index):
    if index == 1:
        return (0.,0.,-26.8)
    return (((index-1)%7-3)*.93,0.,-28.73+((index-1)//7%7)*.91)


# Two window pairs and two forward pairs per deck. Even numbers are port.
PANORAMA={}
for upper, numbers in [(False,(108,166,168,170)),(True,(126,144,162,164))]:
    for n,(x,z) in zip(numbers,((5.39,40.69),(5.24,42.65),(1.77,44.96 if upper else 49.76),(3.48,44.33 if upper else 48.68))):
        for offset in (0,1):
            PANORAMA[n+offset]=((2*offset-1)*x,DECK if upper else 0.,z)


# The ten chairs in the aft salon face the common table on the lower deck.
ROUND_Z = -41.7
ROUND = {172+i: (2.69*math.sin(math.tau*(i+.5)/10),0.,ROUND_Z+2.69*math.cos(math.tau*(i+.5)/10)) for i in range(10)}

def obstacles(location, meetings):
    cells = {}
    def circle(x,y,z,r):
        for a in range(math.floor(x-r),math.floor(x+r)+1):
            for b in range(math.floor(z-r),math.floor(z+r)+1):
                cells.setdefault((y>2,a,b),[]).append((x,z,r*r))
    circle(0.,0.,ROUND_Z,2.26)
    for x,y,z in ROUND.values():
        circle(x,y,z,.77)
    for n in range(1,max(PANORAMA)+1):
        if 146<=n<=153:
            continue
        x,y,z=location(n)
        if n in PANORAMA:
            circle(x,y,z,.827)
            continue
        circle(x,y,z,.465 if n<=100 else .68)
        if 102<=n<128 and n not in meetings:
            circle(x,y,z+1.06,.58)
    return cells


def clear(x,z,upper,phase,cells):
    a=abs(x)
    if abs(z)>45.62:
        reach=2.88 if upper else 6.65
        if (a/7.14)**2+((abs(z)-45.62)/reach)**2>1:return False
    if x< -7.16:
        return False
    if x>7.13:
        if not upper or not 512<phase<596 or x>24.91 or abs(z+15)>10.01:
            return False
        if x<8.78 and abs(z+15)>1.3:
            return False
        return x>=19.91 or abs(z+15)<=7.78
    if a>6.9 and abs(z)<32.91 and abs(z%5-2.5)<.39:
        return False
    if upper:
        if a>5.37 and abs(z)<4.64:
            return False
        if a>3.87 and any(abs(z-b)<.45 for b in WALLS):
            return False
        for center in (-29,11,27):
            d=abs(z-center)
            if d>4:continue
            if 3.57<a<4.21 and d>.85:return False
            if center==-29:
                if (a-5.705)**2+d*d<.63:return False
            elif abs(a-5.705)<1.21 and d<.88:return False
    else:
        if x*x+(z+16)**2<4.82**2 or (a>5.62 and abs(z+16)<3.5):return False
        if 29.28<z<30.62 and a<1.4 or 30.28<z<33.05 and a<2.55:return False
        if a>5.27 and abs(z-30.5)<1.32:return False
    return not any((x-cx)**2+(z-cz)**2<r2
                   for cx,cz,r2 in cells.get((upper,math.floor(x),math.floor(z)),()))


def move(old,point,phase,cells):
    """Reconstruct the deck from topology, never from claimed height."""
    x0,y,z0=old
    x1,claimed,z1=point
    n=max(1,math.ceil(math.hypot(x1-x0,z1-z0)/.055))
    upper=y>DECK-.01
    stairs=abs(x0)<1.76 and abs(z0)<4.8
    for i in range(1,n+1):
        x=x0+(x1-x0)*i/n
        z=z0+(z1-z0)*i/n
        if abs(z)<4.8 and abs(x)<2.48:
            if abs(x)>1.77:return None
            if not stairs and (upper!=(z>0)):return None
            stairs=True
            y=(z+4.8)*DECK/9.6
            continue
        if stairs:
            if abs(z)<4.8:return None
            upper=z>0
            stairs=False
        if abs(x)<2.33 and (upper and -5.05<z<=-4.8 or not upper and 4.8<=z<5.1):
            return None
        y=DECK if upper else 0.
        if not clear(x,z,upper,phase,cells):return None
    return (x1,y,z1) if abs(y-claimed)<.025 else None
