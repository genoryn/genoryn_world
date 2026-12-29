import bpy,math,sys
from pathlib import Path
root=Path(__file__).resolve().parents[1]
(root/'work').mkdir(exist_ok=True)
from mathutils import Vector
scene=bpy.context.scene;scene.render.engine='CYCLES'
scene.cycles.samples=48
scene.cycles.use_denoising=True
scene.cycles.max_bounces=4
scene.render.film_transparent=False
scene.view_settings.view_transform='AgX'
scene.view_settings.look='AgX - Medium High Contrast'
prefs=bpy.context.preferences.addons["cycles"].preferences
try:
 prefs.compute_device_type="OPTIX";prefs.get_devices()
 for d in prefs.devices:d.use=d.type=='OPTIX'
 if any(d.use for d in prefs.devices):scene.cycles.device='GPU'
except Exception:pass
scene.world=bpy.data.worlds.new('Studio')
scene.world.color=(.008,.012,.015)
scene.view_settings.exposure=-.58
def point(o,p):o.rotation_euler=(Vector(p)-o.location).to_track_quat('-Z','Y').to_euler()
def light(pos,energy,size,color,target=(0,0,1.34),width=None):
 bpy.ops.object.light_add(type='AREA',location=pos)
 obj=bpy.context.object;obj.data.energy=energy;obj.data.shape='RECTANGLE';obj.data.size=size;obj.data.size_y=width or size;obj.data.color=color
 point(obj,target)
light((-2.3,-2.6,3.1),123,.64,(.86,.9,1),width=2.37)
light((2.26,-1.2,1.48),61,.66,(.73,.83,.92),width=2)
light((.5,.6,3.21),85,1.05,(.9,.98,1))
light((2.12,.51,1.81),149,.32,(.29,.97,.84),width=2.61)
light((-2.22,.48,1.36),112,.18,(.5,.81,1.),width=2.68)
light((0,-2.24,1.64),12,1.91,(1,.91,.86))
bpy.ops.mesh.primitive_plane_add(size=2000,location=(0,0,-.001))
floor=bpy.context.object
m=bpy.data.materials.new('Cyclorama');m.use_nodes=True
p=m.node_tree.nodes.get('Principled BSDF')
p.inputs['Base Color'].default_value=(.026,.034,.042,1);p.inputs['Roughness'].default_value=.34
floor.data.materials.append(m)
bpy.ops.object.camera_add();scene.camera=bpy.context.object
def shot(label,location,target,lens,w,h):
 c=scene.camera;c.location=location;point(c,target);c.data.lens=lens
 scene.render.resolution_x=w;scene.render.resolution_y=h;scene.render.resolution_percentage=100
 scene.render.filepath=str(root/'work'/('studio'+label+'.png'))
 bpy.ops.render.render(write_still=True)
shot("Both",(.52,-4.51,1.16),(0,0,1.015),63,1960,1960)
shot("Monolith",(1.02,-1.91,1.71),(.585,-.13,1.533),62,1950,2040)
shot("Guest",(-1.46,-1.79,1.59),(-.59,-.051,1.391),70,1890,2025)
bpy.ops.wm.save_as_mainfile(filepath=str(root/'Art/Wayfarers-Studio.blend'))

