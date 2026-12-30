"""Blender 5.3. Model space: right, forward, up in metres. Build from factory defaults."""
import bpy, math, random, struct, pathlib
from math import pi, sin, cos
from mathutils import Vector as V
root=pathlib.Path(__file__).resolve().parents[1]
res=root/'Game/Assets/Resources'
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.context.preferences.filepaths.save_version=0
random.seed(129)
rand=random.uniform
tau=pi*2
# Each entry stores linear luminance, surface behaviour and emission for the engine.
mats={}
# The first value is cloth reflectance. The last two are the surface family and trim.
for k,lum,kind,glow in [
 ('Midnight wool',.044,0,0),('Rain twill',.066,1,0),('Lining',.012,0,0),('Piping',.102,1,0),
 ('Carbon',.014,2,0),('Graphite',.042,2,0),('Silk',.094,0,0),('Void',.0003,3,0),('Onyx',.002,4,0),
 ('Satin',.142,1,0),('Titanium',.105,5,0),('Silver',.44,5,0),('Pewter',.16,5,0),('Treads',.021,6,0),('Thread',.158,0,0),
 ('Jade glass',.23,5,.48),('Dark',.061,7,0),('Iron',.147,7,0),('Ash',.31,7,0),('Pearl',.53,7,0),('Frost',.78,7,0)]:
 m=bpy.data.materials.new(k)
 ink=lum*(.106 if kind<=2 else 1.)
 m.diffuse_color=(ink*.95,ink*.99,ink,1)
 m.roughness={0:.29,1:.24,2:.34,3:1,4:.18,5:.26,6:.84,7:.55}[kind]
 m.metallic=.86 if kind==5 else 0
 m.use_nodes=True; surface=m.node_tree.nodes.get('Principled BSDF')
 surface.inputs['Base Color'].default_value=m.diffuse_color
 surface.inputs['Roughness'].default_value=m.roughness
 surface.inputs['Metallic'].default_value=m.metallic
 surface.inputs['Specular IOR Level'].default_value={0:.315,1:.34,3:0,4:.12,7:.22}.get(kind,.43)
 if kind<2:
  surface.inputs['Sheen Weight'].default_value=.018 if kind==0 else .029
  nodes=m.node_tree.nodes
  noise=nodes.new("ShaderNodeTexNoise");noise.inputs['Scale'].default_value=320
  bump=nodes.new("ShaderNodeBump");bump.inputs['Strength'].default_value=.18;bump.inputs['Distance'].default_value=.00041
  m.node_tree.links.new(noise.outputs['Fac'],bump.inputs['Height'])
  m.node_tree.links.new(bump.outputs['Normal'],surface.inputs['Normal'])
 if glow:
  surface.inputs['Emission Color'].default_value=(.15,.93,.69,1);surface.inputs['Emission Strength'].default_value=glow
 mats[k]=(m,lum,kind,glow)
def mesh(name,mat,verts,faces,level=0,smooth=True):
 data=bpy.data.meshes.new(name)
 data.from_pydata([(x,-y,z) for x,y,z in verts],[],faces)
 data.update();data.materials.append(mats[mat][0])
 ob=bpy.data.objects.new(name,data);bpy.context.collection.objects.link(ob)
 for f in data.polygons:f.use_smooth=smooth
 if level:
  mod=ob.modifiers.new('Tailoring','SUBSURF');mod.levels=mod.render_levels=level
 group.append(ob)
 return ob
def loft(n,m,rings,fold=.0,N=48,sub=1,custom=None):
 vs=[];fs=[]
 for j,(z,x,y,w,d) in enumerate(rings):
  for i in range(N):
   a=tau*i/N
   k=1+fold*(.45*sin(13*a+z*3)+.36*sin(8*a-z*5)+.18*cos(22*a+z*4))
   p=x+sin(a)*w*k,y+cos(a)*d*k,z
   vs.append(custom(*p,a,j) if custom else p)
   if j:
    u=j*N+i;v=j*N+(i+1)%N
    fs.append((u-N,v-N,v,u))
 fs.extend([tuple(reversed(range(N))),tuple(range(len(vs)-N,len(vs)))])
 return mesh(n,m,vs,fs,sub)
def oval(n,m,x,y,z,w,d,h,N=24):
 return loft(n,m,[(z+h*sin(a),x,y,w*cos(a),d*cos(a)) for a in [(i/12-.5)*3.13 for i in range(13)]],N=N,sub=1)
def pipes(name,mat,paths,n=6,sub=0):
 vs=[];fs=[]
 for path in paths:
  e=V((0,0,1))
  for j,p in enumerate(path):
   c=V(p[:3]);a=(V(path[min(j+1,len(path)-1)][:3])-V(path[max(j-1,0)][:3])).normalized()
   if abs(e.dot(a))>.98:e=V((1,0,0))
   b=a.cross(e).normalized();e=b.cross(a).normalized()
   base=len(vs)
   for i in range(n):
    ang=tau*i/n;vs.append(c+p[3]*(e*cos(ang)+b*sin(ang)))
    if j:
     u=base+i;v=base+(i+1)%n;fs.append((u-n,v-n,v,u))
 return mesh(name,mat,vs,fs,sub)
def rounded(name,m,x,y,z,w,d,h,r=.02):
 vs=[(x+w*a*.5,y+d*b*.5,z+h*c*.5) for c in [-1,1] for a,b in [(-1,-1),(1,-1),(1,1),(-1,1)]]
 ob=mesh(name,m,vs,[(0,1,2,3),(7,6,5,4)]+[(i,i+4,4+(i+1)%4,(i+1)%4) for i in range(4)],smooth=False)
 mod=ob.modifiers.new('Edge radius','BEVEL');mod.width=r;mod.segments=4;mod.harden_normals=True
 return ob

def unit(x):return max(0,min(1,x))
def smooth(x):return unit(x)**2*(3-2*unit(x))
def curve(n,m,pts,r=.002,N=6):
 return pipes(n,m,[[(*p,r) for p in pts]],N)
def cut_visor():
 # Single, opaque faceplate. Broader across the brow, with a chamfered jaw.
 rings=[(1.464,.031,.133,.031),(1.479,.06,.132,.046),(1.516,.09,.12,.074),
        (1.563,.108,.114,.091),(1.618,.115,.105,.096),(1.667,.115,.105,.093),
        (1.692,.109,.102,.088),(1.724,.09,.097,.075),(1.749,.048,.081,.045)]
 def point(a,j,e=0):
  z,w,y,d=rings[j];u=sin(a);v=cos(a)
  return .007+(w+e)*u,y+(d+e)*v+.012*v*u*u,z-.011*max(0,v)**2
 def mask(x,y,z,a,j):return point(a,j)
 loft('Head_Visor','Onyx',[(z,.007,y,w,d) for z,w,y,d in rings],0,64,2,mask)
 for side in (-1,1):
  for a,metal,t in [(1.02,'Titanium',.0026),(1.11,'Carbon',.0039)]:
   curve('Head_Frame',metal,[point(a*side,j,.003) for j in range(1,len(rings))],t)
  curve('Head_Fibre','Jade glass',[point(side*1.015,j,.005) for j in (2,3,4)],.0014)
def trim_jacket(profile,line):
 # The yoke, binding, placket and gussets share the cut of the jacket.
 def fit(i,a,push=.008):
  z,y,w,d=profile[i]
  k=1+.056*(.45*sin(13*a+z*3)+.36*sin(8*a-z*5)+.18*cos(22*a+z*4))
  return line((k*w+push)*sin(a),y+(k*d+push)*cos(a),z,a%tau,i)
 def between(r,a,lift):
  j=int(r);t=r-j
  return V(fit(j,a,lift)).lerp(V(fit(j+1,a,lift)),t)
 def panel(name,mat,rows,cols,fn):
  vs=[fn(i/rows,j/cols) for i in range(rows+1) for j in range(cols+1)]
  mesh('Body_'+name,mat,vs,[(a,a+1,a+cols+2,a+cols+1) for i in range(rows) for a in range(i*(cols+1),i*(cols+1)+cols)],1)
 for s in [-1,1]:
  # Contrasting cut on the shoulder, tapering into the side seam.
  def yoke(u,v):
   a=.086+v*1.54
   return between(13.63+1.18*v+u*3.44,s*a,.007)
  panel('StormYoke','Satin',9,36,yoke)
  curve('Body_YokeEdge','Titanium',[yoke(0,j/36) for j in range(37)],.0025)
  curve('Body_YokeEdge','Carbon',[yoke(.074,j/36) for j in range(37)],.003)
  curve('Body_Seam','Piping',[fit(j,s*.173) for j in range(2,17)],.0035)
  curve('Body_Binding','Pewter',[fit(j,s*.072) for j in range(1,16)],.0014)
  for j in range(3):
   t=j*.115
   curve('Body_Reflex','Silver',[between(14.38+t+u*.41,s*(.34+u*.25),.015) for u in [0,.33,.67,1]],.002)
  # Offset waist welt. A zipper pull and hand topstitching.
  def slit(t):return between(4.41+6.26*t,s*(.88-.46*t),.013)
  curve('Body_Welt','Graphite',[slit(j/30) for j in range(31)],.008)
  curve('Body_Welt','Titanium',[slit(j/30)+V((0,.006,0)) for j in range(31)],.00155)
  x,y,z=slit(.82)
  rounded('Body_Pull','Pewter',x,y+.009,z-.012,.009,.007,.036,.002)
 # Double hem and seam tape across the lower back.
 for j,m,r in [(1,'Titanium',.0025),(2,'Graphite',.006),(12,'Piping',.0035)]:
  a0=1.19 if j==12 else .055
  curve('Body_Trim',m,[fit(j,a0+(tau-a0*2)*i/100) for i in range(101)],r)
 for i in range(41):
  t=i/40
  z=.804+t*.48
  j=next(n for n in range(1,len(profile)) if profile[n][0]>z)
  start=profile[j-1];end=profile[j]
  y=V(start[:3]).lerp(V(end[:3]),(z-start[0])/(end[0]-start[0]))[1]
  y+=start[3]+(end[3]-start[3])*(z-start[0])/(end[0]-start[0])
  x=.0021*(-1 if i%2 else 1)
  curve('Body_Stitches','Titanium',[(x-.005,y+.012,z),(x+.005,y+.012,z)],.00185,5)
 rounded('Body_Clasp','Pewter',0,.216,1.249,.023,.014,.048,.005)
 rounded('Body_Inset','Carbon',0,.226,1.248,.012,.006,.034,.002)
 rounded('Body_Filament','Jade glass',0,.231,1.259,.008,.003,.005,.001)
def robe_inlay(surf):
 # Velvet stole with two metal selvedges and quiet, repeated lozenges.
 for s in (-1,1):
  def trim(j,u,e=.014):
   a=s*(.167+.171*u+.23*smooth((j-10)/4))
   return V(surf(j,a,e))
  vs=[trim(j,u/10) for j in range(16) for u in range(11)]
  fs=[(k,k+1,k+12,k+11) for j in range(15) for k in range(11*j,11*j+10)]
  mesh('Robe_Stole','Satin',vs,fs,2)
  for u,m,w in [(0,'Titanium',.0031),(.11,'Graphite',.0024),(.9,'Titanium',.0017),(1,'Pewter',.0032)]:
   pipes('Robe_Edge',m,[[(*trim(j,u,.018),w) for j in range(16)]],6,2)
  for i in range(4,14):
   a=trim(i,.5,.022)
   b=trim(i+1,.5,.022)
   p=trim(i,.14,.022).lerp(trim(i+1,.14,.022),.5)
   q=trim(i,.86,.022).lerp(trim(i+1,.86,.022),.5)
   curve('Robe_Embroidered','Titanium',[a.lerp(b,.16),p,a.lerp(b,.84),q,a.lerp(b,.16)],.00124,5)
  for j in (5,8,11):
   x,y,z=trim(j,.5,.025)
   oval('Robe_Pin','Jade glass',x,y,z,.003,.003,.005,8)
def finish_cuffs(q,s,dx,dy,dz,host):
 for z,tone,r in [(.887,'Carbon',.011),(.898,'Titanium',.003),(.876,'Titanium',.002)]:
  curve(q+'Arm_Rim',tone,[(s*.291+dx+.057*cos(i*tau/36),.044+dy+.06*sin(i*tau/36),z+dz) for i in range(37)],r)
 if s<0:
  x=s*.29+dx
  rounded(q+'Arm_Dial','Pewter',x,.105+dy,.888+dz,.041,.012,.032,.005)
  rounded(q+'Arm_Dial','Onyx',x,.112+dy,.888+dz,.036,.005,.027,.003)
  rounded(q+'Arm_Dial','Jade glass',x,.115+dy,.888+dz,.023,.002,.003,.0008)

def hood(host):
 # Outer cloth returns inside the brim. The cut is asymmetric and flares
 # at both cheeks. The hood is recessed above the eyes.
 S=1.103 if host else 1.
 loops=[(-.199,.013,.017,1.616),(-.183,.082,.119,1.62),(-.124,.139,.179,1.623),(-.061,.15,.200,1.62),(-.012,.157,.202,1.622),(.019,.152,.201,1.626),(.047,.149,.198,1.631),(.081,.15,.192,1.631),(.123,.143,.18,1.622),(.151,.136,.17,1.617),(.163,.13,.166,1.618),(.164,.127,.163,1.618),(.16,.123,.161,1.618),(.146,.121,.16,1.618),(.091,.118,.158,1.614),(.032,.101,.136,1.61),(-.014,.031,.053,1.607)]
 def pt(a,j,extra=0):
  f,w,h,z=loops[j]; c=cos(a);s=sin(a)
  rim=smooth((j-4)/6)
  # A bias-cut seam and folded gusset create a curved brow and draped sides.
  rho=.003*sin(5*a+j*.43)+.0018*sin(11*a-j*.67)+.0016*sin(3*a+j)
  rho+=.0045*sin(9*a+j*.36)*max(0,1-c*c)+.007*sin(14*a+.45*j)*max(0,-c)
  y=f+rim*(.053*c-.028*max(0,-c)+.009*sin(5*a+.3))+.004*sin(a*2-.61*j)
  y+=.018*max(0,c)*rim if host else .007*rim
  if not host:h-=.019*max(0,c)**2
  x=(w+rho+extra)*s*(1-.154*c)+.008*sin(c*4+j*.29)
  Z=z+(h+rho+extra)*c+.009*sin(a*3)*rim-.013*rim*max(0,c)**2+.009*max(0,c)*cos(2*a)
  if host:Z-=.153*max(0,c)**1.37*rim+.034*max(0,c)*smooth((j-1)/5)+.008*rim
  if host:Z+=.011*rim*max(0,c)
  return .007+S*x,.051+S*y,1.618+(Z-1.618)*S
 N=96
 vs=[pt(i*tau/N,j) for j in range(len(loops)) for i in range(N)]
 fs=[]
 for j in range(1,len(loops)):
  for i in range(N):
   u=j*N+i;v=j*N+(i+1)%N;fs.append((u,u-N,v-N,v))
 fs.append(tuple(reversed(range(N))))
 hood=mesh('Head_Hood','Midnight wool' if host else 'Rain twill',vs,fs,2)
 hood.data.materials.append(mats['Lining'][0])
 for face in hood.data.polygons:
  if face.index>=11*N:face.material_index=1
 for j,sz,col in [(10,.0035,'Carbon'),(11,.00125,'Pewter' if host else 'Piping'),(8,.0017,'Piping')]:
  curve('Head_Welt',col,[pt(tau*i/160,j,.001) for i in range(161)],sz)
 for s in [-1,1]:
  curve('Head_Piping','Titanium',[pt(s*(.54+j*.023),9,.0033) for j in range(84)],.0021)
  if host:
   for i in range(5):
    a=.39+i*.198
    curve('Head_Pattern','Titanium',[pt(s*(a+t*.139),j,.004) for t,j in [(0,9),(.5,8),(1,9)]],.0014)
  for a in (.69,.73):
   curve('Head_Panel','Piping' if a==.69 else 'Carbon',[pt(s*a+.07*sin(j*.33),j,.001) for j in range(1,11)],.00139)
 stitches=[]
 for i in range(150):stitches.append([(*pt(tau*(i+q)/150,9,.0013),.00058) for q in [0,.58]])
 pipes('Head_Stitches','Thread',stitches,4)
 # No eyes or inset facial features. The visitors have one seamless smoked visor.
 oval('Head_Recess','Void',.007,.061,1.602,.13*S,.115,.17)
 if not host:cut_visor()
 if host:beard()
def beard():
 # Bell-shaped cut, white at the tips. Each wisp follows a guide curl and
 # has an individual taper, phase and eccentricity.
 random.seed(42641)
 pal=['Dark','Iron','Ash','Pearl','Frost']
 hair={m:[] for m in pal}
 def lock(a,d,t,L,seed,q,sw):
  x=(.091*a*(1-.51*t**2)+.009*sin(t*8.6+a*10)+.003*sin(t*23+seed)+.0023*sin(t*37+q)+.0024*sin(t*41+seed))*(1-.11*t)
  y=.192+.023*d-.054*a*a+.038*sin(t*2.21)+.068*t-.0036*cos(13*t+sw)+.003*cos(30*t+seed)+.0027*sin(37*t+q)
  z=1.561+.034*abs(a)**2+.007*d-L*t+.003*sin(8*t+q)*t
  return .007+x,y,z
 # Dense undercoat and distinct wavy guide bundles on the exposed surface.
 loft('Head_Underbeard','Dark',[(z,.007,y,w,d) for z,y,w,d in [(1.353,.254,.008,.01),(1.41,.236,.041,.034),(1.48,.197,.073,.042),(1.54,.167,.089,.036),(1.562,.158,.077,.024)]],fold=.07)
 for n in range(170):
  a=rand(-1,1);d=rand(-1,1);seed=rand(0,tau);sw=rand(0,tau)
  L=(.221-.102*abs(a)**1.8+.013*sin(9*a)+rand(-.016,.016))
  tone=rand(0,1)+.18*d-.31*abs(a)
  for k in range(16):
   q=rand(0,tau);b=a+rand(-.058,.058);D=d+rand(-.32,.32);length=L*rand(.83,1.14)
   r=rand(.00072,.00161) if k<10 else rand(.00023,.00079)
   idx=round(1.46+1.86*tone+rand(-1.31,.84))
   idx=max(0,min(4,idx))
   hair[pal[idx]].append([(*lock(b,D,t,length,seed,q,sw),r*(1-.94*t**1.34)) for t in (j/19 for j in range(20))])
 # Moustache grows out along the cheek, with a tapered droop at either end.
 for s in [-1,1]:
  for n in range(415):
   d=rand(-1,1);h=rand(-1,1);k=rand(-.9,.85);e=rand(.65,1.17);r=rand(.00044,.00142)
   col=pal[int(max(0,min(4,2+d*.61+rand(-1.3,1.92))))]
   path=[]
   for j in range(15):
    t=j/14
    x=.007+s*(-.003+.006*k+.091*e*(t+.112*sin(4.3*t)))
    y=.224+.009*d-.034*t*t+.014*sin(3*t)+.002*sin(k+12*t)
    z=1.573+.014*h-.04*t+.008*sin(5*t+k)+.003*sin(t*9+k)
    path.append((x,y,z,r*(1-t*.93)))
   hair[col].append(path)
 for col,paths in hair.items():pipes('Head_Whiskers',col,paths,3)

def sleeve(s,host):
 q='Left' if s<0 else 'Right'
 dx=-.005 if s<0 else 0
 dy=.031 if s<0 else -.031
 dz=.012 if s<0 else -.012
 cuff=.892+dz
 profile=[(.867,.29,.047,.049,.052),(.877,.29,.046,.052,.055),(.903,.292,.041,.054,.055),
 (.919,.291,.042,.069,.069),(.928,.293,.042,.077,.079),(.943,.296,.039,.073,.083),(.954,.3,.034,.063,.077),(.973,.298,.026,.073,.083),(.985,.294,.026,.071,.079),(.995,.294,.026,.063,.071),(1.03,.299,.02,.079,.089),(1.104,.301,-.004,.08,.097),(1.125,.301,-.007,.083,.089),(1.137,.301,-.009,.067,.082),(1.147,.301,-.011,.086,.108),(1.165,.299,-.013,.091,.097),(1.182,.294,-.012,.075,.092),(1.202,.295,-.01,.086,.106),(1.253,.284,-.003,.087,.098),(1.314,.266,.004,.102,.111),(1.37,.246,.018,.101,.115),(1.425,.222,.025,.087,.098),(1.454,.206,.023,.045,.061),(1.459,.2,.021,.017,.034)]
 def fabric(x,y,z,a,i):
  f=smooth((i-2)/2)*smooth((23-i)/2)
  tuck=.55+.4*smooth((1.28-z)*5)
  return x+.003*f*sin(6*a+z*57),y+.003*f*sin(9*a+z*36),z+f*tuck*(.013*sin(a+z*31)+.009*cos(a*2-z*28)+.007*sin(5*a+z*17))
 # Ease out the repeated ridges around the elbow and taper toward the cuff.
 rings=[]
 for j,(z,x,y,w,d) in enumerate(profile):
  if j in range(4,20):
   w=.6*w+.2*(profile[j-1][3]+profile[j+1][3])
   d=.6*d+.2*(profile[j-1][4]+profile[j+1][4])
  rings.append((z+dz,s*x+dx,y+dy,w*.936,d*.955))
 def seam(j,a):
  z,x,y,w,d=rings[j]
  return fabric(x+(w+.004)*sin(a),y+(d+.004)*cos(a),z,a,j)
 if not host:
  for j,m,w in [(16,'Piping',.005),(17,'Titanium',.0022)]:
   curve(q+'Arm_Seam',m,[seam(j,i*tau/32) for i in range(33)],w)
  for m,delta,r in [('Carbon',0,.006),('Titanium',.059,.00152)]:
   curve(q+'Arm_Panel',m,[seam(j,s*(1.07+delta+.12*sin(j*.24))) for j in range(3,21)],r)
 loft(q+'Arm_Sleeve','Midnight wool' if host else 'Rain twill',rings,.032,44,2,fabric)
 finish_cuffs(q,s,dx,dy,dz,host)
 # Gathered wrist, recessed side seam, bound cuff.
 for z,col in [(.873,'Piping'),(.884,'Lining'),(.907,'Piping')]:
  curve(q+'Arm_Cuff',col,[(s*.291+dx+.054*cos(i*tau/40),.044+dy+.056*sin(i*tau/40),z+dz) for i in range(41)],.002)
 for a in (s*1.23,s*1.284):
  path=[fabric(x+sin(a)*(w+.003),y+cos(a)*(d+.003),z,a,i) for i,(z,x,y,w,d) in enumerate(rings)]
  pipes(q+'Arm_Binding','Carbon',[[(*p,.0022) for p in path]],6,1)
 # Tailored full gloves. Knuckle profile, palm heel, tapered phalanges.
 hand=q+'Hand'
 def local(x,y,z):return s*x+dx,y+dy,z+dz
 palm=[(.777,.277,.063,.019,.042),(.795,.28,.063,.025,.051),(.821,.286,.06,.029,.054),(.847,.292,.057,.031,.055),(.866,.293,.049,.026,.044),(.897,.292,.049,.024,.038),(.919,.292,.049,.025,.036)]
 loft(hand+'_Palm','Graphite',[(z+dz,s*x+dx,y+dy,w,d) for z,x,y,w,d in palm],.016,32,2)
 for i in range(4):
  y=.025+i*.023; L=[.065,.083,.087,.079][i];path=[]
  for j in range(13):
   t=j/12
   path.append((*local(.284-.026*t-.027*t*t,y+.006*(i-1.8)*t,.807-L*t+.008*t*t),.0126*(1-.14*t)*smooth((1.09-t)/.235)))
  pipes(hand+'_Finger','Graphite',[path],12,1)
  curve(hand+'_Dart','Piping',[local(.305,.032+i*.017,.847),local(.307,.028+i*.021,.823),local(.295,y,.801)],.00095)
 thumb=[(*local(x,y,z),r) for x,y,z,r in [(.292,.082,.861,.021),(.269,.093,.832,.024),(.26,.108,.81,.018),(.25,.118,.794,.016),(.237,.116,.779,.014),(.23,.112,.775,.008),(.228,.11,.775,.002)]]
 pipes(hand+'_Thumb','Graphite',[thumb],12,2)
def trousers(s):
 q='LeftLeg' if s<0 else 'RightLeg'
 knee=.17 if s<0 else .046
 foot=.061 if s<0 else -.111
 ankle=.153 if s<0 else .131
 def pos(z):
  a=unit((z-.106)/.38);b=unit((z-.486)/.417)
  return s*(ankle+(.16-ankle)*a-.038*b-.03*smooth((z-.69)/.168)),foot+(knee-foot)*a+(.005-knee)*b
 profile=[(.108,.055),(.125,.065),(.155,.072),(.178,.065),(.185,.081),(.206,.081),(.226,.067),(.24,.077),(.25,.074),(.272,.064),(.309,.073),(.375,.079),(.423,.079),(.45,.072),(.459,.085),(.481,.09),(.493,.083),(.51,.085),(.534,.093),(.553,.084),(.609,.092),(.727,.093),(.792,.079),(.83,.078),(.95,.071)]
 def wrinkle(x,y,z,a,j):
  f=smooth((j-1)/3)
  return x,y+.007*sin(z*39+a*4)*f,z+f*(.008*sin(a*2+z*19)+.015*cos(a*2-z*31))
 loft(q+'_Trouser','Midnight wool',[(z,*pos(z),w,w*1.12) for z,w in profile],.074,36,2,wrinkle)
 # Discreet ankle-facing reflective inserts sit above the heel seam.
 for i in (3,4):
  z,w=profile[i];x,y=pos(z)
  curve(q+'_Tape','Titanium',[(x+(w+.003)*sin(a),y+(1.12*w+.005)*cos(a),z+.004*sin(a)) for a in (s*(.35+k*.108) for k in range(18))],.0023)
 # Rounded heel, lifted toe, double-stitched welt and contoured vamp.
 shoe='LeftFoot' if s<0 else 'RightFoot'
 def shaped(x,y,z,a,j):
  f=sin(a);c=cos(a)
  return s*ankle+x+.029*s*c,y+foot,z+.018*max(0,c)**4
 for mat,profile in [
  ('Treads',[(.003,.041,.052,.136),(.004,.041,.06,.143),(.019,.041,.064,.145),(.038,.041,.065,.145),(.046,.041,.064,.145)]),
  ('Graphite',[(.034,.041,.062,.14),(.048,.042,.064,.141),(.072,.04,.062,.139),(.081,.037,.061,.137),(.097,.014,.056,.108),(.13,-.007,.055,.087),(.153,-.009,.057,.08),(.19,-.009,.053,.071),(.201,-.009,.051,.068)])]:
  loft(shoe+'_Boot',mat,[(z,0,y,w,d) for z,y,w,d in profile],.01,40,2,shaped)
 for z in (.029,.046):
  curve(shoe+'_Welt','Piping',[shaped(.064*sin(a),.041+.144*cos(a),z,a,0) for a in (i*tau/56 for i in range(57))],.0018)
 for j in range(5):
  y=foot+.069+j*.012
  curve(shoe+'_Lace','Carbon',[(s*ankle+x+.018*s,y+x*.17,.148-.011*j-.012*(x/.038)**2) for x in [-.038,-.026,0,.026,.038]],.003)

def torso(host):
 if host:return vestment()
 profile=[(.765,.002,.228,.159),(.777,.002,.23,.158),(.791,0,.234,.157),(.809,0,.235,.156),(.858,-.008,.229,.154),(.953,-.013,.223,.151),(.992,-.014,.205,.151),(1.012,-.009,.214,.157),(1.041,0,.215,.159),(1.059,0,.198,.149),(1.078,.006,.211,.156),(1.099,.009,.202,.147),(1.155,.014,.21,.15),(1.21,.021,.222,.154),(1.271,.023,.235,.165),(1.337,.027,.246,.165),(1.39,.026,.257,.146),(1.422,.025,.242,.136),(1.444,.028,.202,.132),(1.46,.031,.145,.11),(1.509,.041,.082,.098)]
 def line(x,y,z,a,i):
  a=a if a<pi else a-tau
  flat=smooth(abs(a)*4)
  f=flat*(.62+.3*cos(15*z))
  z+=.012*sin(2*a-z*18)*f+.014*sin(4*a+z*6)*f+.019*cos(a)*smooth((7-i)/7)
  return x+.01*sin(a*8+z*14)*f,y+(.013*sin(a*12+z*7)+.004*cos(a*7+z*30))*f,z
 loft('Body_Jacket','Midnight wool' if host else 'Rain twill',[(z,0,y,w,d) for z,y,w,d in profile],.056,88,2,line)
 for s in [-1,1]:
  pipes('Body_Zip','Carbon',[[(*(.008*s,y+d+.004,z+.019*smooth((7-i)/7)),.007) for i,(z,y,w,d) in enumerate(profile)]],8,2)
  a=s*.77
  seam=[line(sin(a)*w,y+cos(a)*(d+.005),z,a,i) for i,(z,y,w,d) in enumerate(profile)]
  pipes('Body_Side','Carbon',[[(*p,.0023) for p in seam]],8,1)
  # Slanted inset pockets with twin edges.
  for k in [0,1]:
   path=[]
   for j in range(19):
    t=j/18;a=s*(.88-.38*t+.053*k);z=.856+.177*t
    path.append((.222*sin(a),-.008+.162*cos(a),z,.006 if k==0 else .003))
   pipes('Body_Pocket','Carbon' if not k else 'Piping',[path])
 pipes('Body_Zip','Silver' if host else 'Pewter',[[(0,y+d+.009,z+.019*smooth((7-i)/7),.0036 if host else .0017) for i,(z,y,w,d) in enumerate(profile)]],8,2)
 trim_jacket(profile,line)
 # Folded collar with distinct cotton lining.
 for i in range(3 if host else 2):
  def drape(x,y,z,a,j):return x,y,z-.059*cos(a+i*.36)+.012*sin(4*a+.93*i)
  loft('Neck_Wrap','Lining' if i==1 else 'Midnight wool',[(1.382+z+i*.048,0,.021,w,d) for z,w,d in [(0,.149,.132),(.052,.205,.17),(.074,.201,.171),(.09,.19,.164),(.118,.152,.134)]],.088,64,2,drape)
 if not host:
  for s in [-1,1]:
   curve('Body_Draw','Carbon',[(s*(.063+.007*sin(t*4+s)),.188+.033*sin(t*2.77),1.407-t*(.231+.017*s)) for t in (j/22 for j in range(23))],.0039)
   curve('Body_Tip','Pewter',[(s*(.063+.007*sin(4+s)),.2,1.176-.017*s-.026*j) for j in [0,1]],.004)
def mantle():
 # A pleated half-circle mantle, split at the chest and cut clear of the forearms.
 rows=[(.181,.467,.34,1.04),(.192,.465,.34,1.04),(.268,.447,.334,1.02),(.702,.392,.297,.98),(.943,.378,.262,1.11),(1.153,.389,.243,1.26),(1.197,.393,.237,1.27),(1.264,.39,.231,1.1),(1.338,.38,.225,.8),(1.4,.352,.212,.58),(1.444,.314,.209,.43),(1.474,.246,.184,.36),(1.502,.183,.14,.24),(1.543,.133,.119,.19)]
 def cloth(i,t,lift=0):
  z,w,d,cut=rows[i]; a=cut+t*(tau-2*cut)
  wave=(.0121+.005*sin(t*41+2*z))*(sin(28*t*tau+z*3)+.38*cos(56*t*tau+z*6))+.012*sin(t*9*tau+z*5)
  k=smooth((12-i)/3)
  r=k*wave+lift
  return (w+r)*sin(a),.014+(d+r)*cos(a)-.078*smooth((6-i)/5),z+.015*sin(t*33)*k+.026*cos(a*2)*smooth((3-i)/3)
 N=224
 vs=[cloth(i,j/N) for i in range(len(rows)) for j in range(N+1)]
 fs=[(u,u+1,u+N+2,u+N+1) for i in range(len(rows)-1) for u in range((N+1)*i,(N+1)*i+N)]
 mesh('Cape_Pleats','Midnight wool',vs,fs,1)
 for s in [0,1]:
  pipes('Cape_Braid','Piping',[[(*cloth(i,s),.0058) for i in range(len(rows))]],8,2)
  pipes('Cape_Filament','Pewter',[[(*cloth(i,s,.005),.0017) for i in range(len(rows))]],6,2)
 curve('Cape_Hem','Carbon',[cloth(0,j/N) for j in range(N+1)],.0048)

def vestment():
 # A closed, flared cassock. Pleats deepen below the high waist and pool at the hem.
 profile=[(.067,.358,.314),(.078,.357,.313),(.094,.356,.31),(.118,.354,.31),(.195,.343,.301),(.304,.324,.29),(.485,.311,.274),(.691,.276,.226),(.803,.26,.208),(.925,.242,.185),(1.05,.227,.167),(1.18,.234,.167),(1.294,.248,.181),(1.371,.264,.174),(1.427,.238,.158),(1.468,.181,.134),(1.492,.126,.124)]
 def drape(x,y,z,a,j):
  L=1-smooth((z-.38)/.97)
  f=(.006+.023*L)*(.97*sin(a*19+1.26*z)+.34*sin(a*38+2*z)+.49*sin(a*11-z*4.2)+.31*cos(6*a+z*7))
  return x+f*sin(a),y+f*cos(a)+.084*max(0,-sin(a))*L*max(0,cos(a))+.027*L*max(0,cos(a))+.021*smooth((z-1.1)/.22),z+.013*L*sin(6*a)+.005*cos(3*a)
 loft('Robe_Cassock','Midnight wool',[(z,0,.005,w,d) for z,w,d in profile],0,184,2,drape)
 def surf(j,a,b=.004):
  z,w,d=profile[j]
  return drape((w+b)*sin(a),.005+(d+b)*cos(a),z,a,j)
 robe_inlay(surf)
 for a in [-.083,-.057,0,.057,.083]:
  pipes('Robe_Border','Piping' if abs(a)==.083 else 'Lining',[[(*surf(j,a,.008),.0028 if a else .006) for j in range(len(profile))]],8,2)
 for j in (1,3):
  curve('Robe_Galloon','Piping',[surf(j,i*tau/345) for i in range(346)],.003)
 for i in range(3):
  def drape_collar(x,y,z,a,j):return x,y,z-.055*cos(a+i*.36)+.011*sin(4*a+i*.93)
  loft('Neck_Fold','Lining' if i==1 else 'Midnight wool',[(1.394+z+i*.044,0,.021,w,d) for z,w,d in [(0,.149,.132),(.052,.205,.17),(.074,.201,.171),(.09,.19,.164),(.118,.152,.134)]],.069,64,2,drape_collar)
 # Two ranks of interlocking links. A black enamel field holds the raised Genoryn mark.
 for s in (-1,1):
  links=[]
  for i in range(52):
   t=i/51
   P=V((s*(.012+.145*t),.246-.103*t*t,1.222+.162*t+.02*t*t))
   along=V((s*.145,-.206*t,.219+.04*t)).normalized()
   axis=(along.cross(V((0,1,0)))).normalized()
   if i%2:axis=(axis*.38+along.cross(axis)*.92).normalized()
   links.append([(*(P+.0044*along*cos(a)+.0026*axis*sin(a)),.00112) for a in (j*tau/10 for j in range(11))])
  pipes('Body_Chain','Silver',links,6)
 def ring(name,r,b,col,y,z):
  curve(name,col,[(r*cos(a),y,z+r*sin(a)) for a in (j*tau/80 for j in range(81))],b,10)
 Z=1.172
 oval('Body_Medallion','Onyx',0,.241,Z,.054,.01,.054,48)
 ring('Body_Bail',.009,.0028,'Silver',.245,Z+.052)
 ring('Body_Rim',.053,.0038,'Silver',.245,Z)
 ring('Body_Fillet',.047,.0016,'Jade glass',.247,Z)
 def relief(coords,r):curve('Body_Genoryn','Silver',[(x,.255,z+Z) for x,z in coords],r,12)
 relief([(.027*cos(a),.027*sin(a)) for a in ((36+325*j/60)*pi/180 for j in range(61))],.0064)
 relief([(.002,0),(.031,0)],.0063)
 for s in (-1,1):
  for x in (-.008,.008):relief([(x,.027*s),(x,.04*s)],.0031)
def build(host):
 torso(host)
 for s in [-1,1]:
  trousers(s);sleeve(s,host)
 if host:mantle()
 hood(host)

import numpy as np
def pack(name,far=False):
 graph=bpy.context.evaluated_depsgraph_get()
 parts={}
 # Group by joint region. A single draw call supplies each skinned outfit.
 for obj in group:
  if far and any(key in obj.name for key in ('Stitches','Binding','Dart','Welt','Lace','Pocket','Panel','Tip','Draw')):continue
  ev=obj.evaluated_get(graph);data=ev.to_mesh()
  data.calc_loop_triangles()
  key=obj.name.split('_')[0]
  m,l,k,g=mats[data.materials[0].name]
  nv=len(data.vertices);nf=len(data.loop_triangles)
  pos=np.empty(nv*3,dtype=np.float32);norm=pos.copy()
  data.vertices.foreach_get("co",pos);data.vertices.foreach_get("normal",norm)
  pos=pos.reshape(-1,3)[:,[0,2,1]];pos[:,2]*=-1
  norm=norm.reshape(-1,3)[:,[0,2,1]];norm[:,2]*=-1
  if 'Body_Genoryn' in obj.name:
   pos[:,0]*=-1;norm[:,0]*=-1
  style=np.tile(np.array([l,k,g],dtype=np.float32),(nv,1))
  tri=np.empty(nf*3,dtype=np.int32);data.loop_triangles.foreach_get('vertices',tri)
  if 'Head_Hood' in obj.name:
   for face in data.polygons:
    if face.material_index==1:style[list(face.vertices),0]=.009
  order=[0,1,2] if 'Body_Genoryn' in obj.name else [0,2,1]
  parts.setdefault(key,[]).append((np.hstack((pos,norm,style)),tri.reshape(-1,3)[:,order]))
  ev.to_mesh_clear()
 total=0;triangle=0
 with (res/(name+'.bytes')).open('wb') as out:
  out.write(struct.pack('<i',len(parts)))
  for key,groups in parts.items():
   nv=0;vs=[];fs=[]
   for v,t in groups:
    vs.append(v);fs.append(t+nv);nv+=len(v)
   vs=np.vstack(vs);fs=np.vstack(fs);total+=len(vs);triangle+=len(fs)
   out.write(struct.pack('<B',len(key))+key.encode('ascii')+struct.pack('<ii',len(vs),fs.size))
   out.write(vs.tobytes());out.write(fs.tobytes())
 print(name,total,'vertices',triangle,'tris')
def collection(label):
 col=bpy.data.collections.new(label);bpy.context.scene.collection.children.link(col)
 for ob in group:
  col.objects.link(ob);bpy.context.scene.collection.objects.unlink(ob)
 return col
for host in (False,True):
 group=[]
 build(host)
 name='Elder' if host else 'Passenger'
 collection('Zarazi Sokani' if host else 'Visitor')
 pack(name)
 if not host:
  for o in group:
   for m in o.modifiers:
    if m.type=='SUBSURF':m.levels=0
  pack(name+'Far',True)
  for o in group:
   for m in o.modifiers:
    if m.type=='SUBSURF':m.levels=m.render_levels
 for o in group:
  o.location.x=.59 if host else -.59
  if host:o.scale=(1.08,)*3
bpy.context.scene.render.engine='CYCLES'
bpy.ops.wm.save_as_mainfile(filepath=str(root/'Art'/'Wayfarers.blend'))
