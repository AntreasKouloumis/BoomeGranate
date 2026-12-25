"""Models and renders the Boomegranate icon.

python ArtSource/icon.py [size] [samples]        needs Python with bpy, numpy, scikit-image and pillow

Writes the transparent icon, its smaller copies and the three Android layers.
"""
import math
import os
import sys
import bpy
import numpy as np
from bpy_extras.object_utils import world_to_camera_view
from mathutils import Matrix, Vector
from PIL import Image, ImageFilter
from skimage.measure import label, marching_cubes

SIZE = int(sys.argv[1]) if len(sys.argv) > 1 else 1024
SAMPLES = int(sys.argv[2]) if len(sys.argv) > 2 else 72
ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..')
FOLDER = os.path.join(ROOT, 'Assets/Boomegranate/Icon')
LEAN, PETALS = 15, 5
FRONT_WIDE = .555

RED, CREAM, SEED, FUSE, YELLOW = '#d8142c', '#ffe9c6', '#c4002f', '#474b57', '#ffc21a'


# ---- Shapes as distance fields, so every part stays round and every joint is one clean crease ----

def union(a, b, k):
    """Smooth union; k is the width of the blend."""
    h = np.maximum(k - np.abs(a - b), 0) / k
    return np.minimum(a, b) - h * h * h * k / 6


def ellipsoid(p, c, axes, r):
    q = p - np.asarray(c, np.float32)
    u = np.stack([q @ np.asarray(a, np.float32) for a in axes], -1)
    r = np.asarray(r, np.float32)
    k0 = np.linalg.norm(u / r, axis=-1)
    k1 = np.linalg.norm(u / (r * r), axis=-1)
    return k0 * (k0 - 1) / np.maximum(k1, 1e-6)


def cone(p, a, b, ra, rb):
    """Ball at a and ball at b with a straight skin between them."""
    a, b = np.asarray(a, np.float32), np.asarray(b, np.float32)
    ab = b - a
    t = np.clip((p - a) @ ab / (ab @ ab), 0, 1)
    return np.linalg.norm(p - a - t[..., None] * ab, axis=-1) - (ra + (rb - ra) * t)


def solid(field, low, high, step, name, material):
    axes = [np.arange(l, h, step, np.float32) for l, h in zip(low, high)]
    grid = np.stack(np.meshgrid(*axes, indexing='ij'), -1)
    verts, faces, normals, _ = marching_cubes(field(grid), 0, spacing=(step,) * 3)
    verts += np.asarray(low)
    me = bpy.data.meshes.new(name)
    me.from_pydata(verts.tolist(), [], faces[:, ::-1].tolist())
    me.shade_smooth()
    me.normals_split_custom_set_from_vertices((normals).tolist())
    me.materials.append(material)
    o = bpy.data.objects.new(name, me)
    bpy.context.collection.objects.link(o)
    return o


def body(p):
    x, y, z = p[..., 0], p[..., 1], p[..., 2]
    r = np.sqrt(x * x + y * y + z * z) + 1e-6
    around, up = np.arctan2(y, x), z / r
    belt = np.sqrt(np.maximum(1 - up * up, 0))
    # A little wider than tall, with six soft swellings like a real pomegranate.
    size = 1 + .045 * belt ** 2 - .02 * up + .018 * np.cos(6 * around + .5) * belt ** 2
    d = r - size
    neck = cone(p, (0, 0, .74), (0, 0, 1.0), .46, .40)
    return union(d, neck, .40)


def petal(p, a, reach=.46, height=.50, wide=.43, thick=.16):
    """A plump petal that leaves the neck upright and curls outward."""
    out, side = np.array([math.cos(a), math.sin(a), 0]), np.array([-math.sin(a), math.cos(a), 0])
    d = None
    n = 18
    for i in range(n):
        t = i / (n - 1)
        c = out * (.29 + reach * t ** 1.6) + np.array([0, 0, .96 + height * t])
        tangent = out * reach * 1.6 * t ** .6 + np.array([0, 0, height])
        tangent /= np.linalg.norm(tangent)
        normal = np.cross(side, tangent)
        w = wide * (1 - .80 * t ** 1.5) * (.84 + .6 * t * (1 - t))
        e = ellipsoid(p, c, (side, normal, tangent), (w, thick * (1 - .42 * t ** 2), .13))
        d = e if d is None else union(d, e, .07)
    return d


def crown(p):
    d = None
    for i in range(PETALS):
        e = petal(p, 2 * math.pi * (i + .5) / PETALS + .12)
        d = e if d is None else union(d, e, .025)
    return d


# The opening faces the camera: a slanted almond with a plump rim.
FRONT = np.array([.30, -.94, .06])
FRONT /= np.linalg.norm(FRONT)
A1 = np.array([.42, .12, .90])
A1 -= FRONT * (A1 @ FRONT)
A1 /= np.linalg.norm(A1)
A2 = np.cross(FRONT, A1)


def almond(p, grow=0.):
    """Distance to a rod with an almond section that points at the camera."""
    u, v = p @ A1.astype(np.float32), p @ A2.astype(np.float32)
    half, bulge = .74 + grow, .49 + grow
    r = (half * half + bulge * bulge) / (2 * bulge)
    d = np.sqrt(u * u + (np.abs(v) + r - bulge) ** 2) - r
    return np.where(p @ FRONT.astype(np.float32) > 0, d, 1.)


def cut(a, b, k):
    return -union(-a, b, k)


def skin(p):
    d = body(p)
    top = int(np.argmax(p[0, 0, :, 2] > .62))
    d[..., top:] = union(d[..., top:], crown(p[:, :, top:]), .10)
    return cut(d, np.maximum(almond(p), .62 - p @ FRONT.astype(np.float32)), .09)


def pith(p):
    d = body(p) + .035
    return cut(d, np.maximum(almond(p, -.105), .66 - p @ FRONT.astype(np.float32)), .07)


def seeds(p):
    d = None
    rows = [(-.49, [0]), (-.25, [-.165, .165]), (.01, [-.30, 0, .30]), (.27, [-.165, .165]), (.51, [0])]
    for u, vs in rows:
        for v in vs:
            c = FRONT * (.82 - .30 * (u * u + v * v)) + A1 * u + A2 * v
            e = ellipsoid(p, c, (A1, A2, FRONT), (.175, .168, .19))
            d = e if d is None else union(d, e, .012)
    return d


def star(p):
    """Eight fat rays, long and short in turn, around a round middle."""
    d = np.linalg.norm(p * np.array([1, 1.15, 1], np.float32), axis=-1) - .20
    for i in range(8):
        a = math.pi * i / 4 + .22
        l = .39 if i % 2 == 0 else .32
        tip = (math.cos(a) * l, 0, math.sin(a) * l)
        d = union(d, cone(p, (0, 0, 0), tip, .15, .055), .05)
    return d


# ---- Looks ----

def linear(color):
    c = [int(color[i:i + 2], 16) / 255 for i in (1, 3, 5)]
    return [v / 12.92 if v <= .04045 else ((v + .055) / 1.055) ** 2.4 for v in c] + [1]


def look(color, rough=.32, coat=.35, soft=.10, glow=0):
    m = bpy.data.materials.new(color)
    m.use_nodes = True
    b = m.node_tree.nodes['Principled BSDF']
    c = linear(color)
    for name, value in {'Base Color': c, 'Roughness': rough, 'Coat Weight': coat, 'Coat Roughness': .16,
                        'Subsurface Weight': soft, 'Subsurface Scale': .12, 'Subsurface Radius': (1, .35, .25),
                        'Emission Color': c, 'Emission Strength': glow}.items():
        b.inputs[name].default_value = value
    return m


def shaded(m, top, bottom, low, high):
    """Colour runs from bottom to top along the object's own height."""
    nodes, links = m.node_tree.nodes, m.node_tree.links
    where, split, span, ramp = (nodes.new(n) for n in ('ShaderNodeTexCoord', 'ShaderNodeSeparateXYZ', 'ShaderNodeMapRange', 'ShaderNodeValToRGB'))
    span.inputs['From Min'].default_value, span.inputs['From Max'].default_value = low, high
    ramp.color_ramp.elements[0].color, ramp.color_ramp.elements[1].color = linear(bottom), linear(top)
    links.new(where.outputs['Object'], split.inputs[0])
    links.new(split.outputs['Z'], span.inputs['Value'])
    links.new(span.outputs['Result'], ramp.inputs['Fac'])
    links.new(ramp.outputs['Color'], nodes['Principled BSDF'].inputs['Base Color'])
    return m


def tube(points, radius, material):
    curve = bpy.data.curves.new('fuse', 'CURVE')
    curve.dimensions, curve.bevel_depth, curve.bevel_resolution, curve.resolution_u, curve.use_fill_caps = '3D', radius, 12, 24, True
    s = curve.splines.new('BEZIER')
    s.bezier_points.add(len(points) - 1)
    for b, p in zip(s.bezier_points, points):
        b.co, b.handle_left_type, b.handle_right_type = p, 'AUTO', 'AUTO'
    curve.materials.append(material)
    o = bpy.data.objects.new('fuse', curve)
    bpy.context.collection.objects.link(o)
    return o


def lamp(place, size, power, color='#ffffff'):
    l = bpy.data.lights.new('lamp', 'AREA')
    l.shape, l.size, l.energy, l.color = 'DISK', size, power, linear(color)[:3]
    o = bpy.data.objects.new('lamp', l)
    o.location = place
    o.rotation_euler = (Vector((0, 0, .3)) - Vector(place)).to_track_quat('-Z', 'Y').to_euler()
    o.visible_camera = False
    bpy.context.collection.objects.link(o)


# ---- Scene ----

bpy.ops.wm.read_factory_settings(use_empty=True)
step = .014 if SIZE > 500 else .024
parts = [
    solid(skin, (-1.25, -1.25, -1.15), (1.25, 1.25, 1.95), step, 'skin', shaded(look(RED), '#f0263a', '#c90d2b', -1, 1.7)),
    solid(pith, (-1.1, -1.1, -1.1), (1.1, 1.1, 1.1), step, 'pith', look(CREAM, .5, .1, .15, .22)),
    solid(seeds, (-1, -1.1, -1), (1, .2, 1), step * .7, 'seeds', look(SEED, .12, .8, .35)),
]
end = Vector((.55, -.12, 1.90))
parts.append(tube([(0, 0, .95), (.01, 0, 1.36), (.18, -.04, 1.72), end], .105, look(FUSE, .5, .15, 0)))
for o in parts:
    o.matrix_world = Matrix.Rotation(math.radians(LEAN), 4, 'Y') @ o.matrix_world
spark = solid(star, (-.5, -.25, -.5), (.5, .25, .5), .006 if SIZE > 500 else .01, 'spark', shaded(look(YELLOW, .3, .3, .15, .10), '#ffd23a', '#ff9f0a', -.42, .36))
spark.location = Matrix.Rotation(math.radians(LEAN), 4, 'Y') @ end + Vector((.24, -.14, .04))
spark.scale = (1.24,) * 3
spark.rotation_euler = (math.radians(-8), 0, math.radians(-14))

scene = bpy.context.scene
scene.world = bpy.data.worlds.new('world')
scene.world.use_nodes = True
nodes, links = scene.world.node_tree.nodes, scene.world.node_tree.links
where, split, ramp = (nodes.new(n) for n in ('ShaderNodeTexCoord', 'ShaderNodeSeparateXYZ', 'ShaderNodeValToRGB'))
links.new(where.outputs['Generated'], split.inputs[0])
links.new(split.outputs['Z'], ramp.inputs['Fac'])
links.new(ramp.outputs['Color'], nodes['Background'].inputs['Color'])
ramp.color_ramp.elements[0].color, ramp.color_ramp.elements[1].color = (.30, .10, .12, 1), (.95, .97, 1, 1)
ramp.color_ramp.elements[1].position = .7
scene.world.node_tree.nodes['Background'].inputs[1].default_value = .30
lamp((-3.4, -4.2, 5.2), 2.6, 430, '#fff6ea')
lamp((4.8, -3.6, 1.6), 4, 90, '#ffe6e0')
lamp((2.6, 4.2, 3.6), 2.4, 330, '#ffd9d2')

cam = bpy.data.cameras.new('cam')
cam.type, cam.lens = 'PERSP', 85
eye = bpy.data.objects.new('cam', cam)
aim = Vector((.27, 0, .50))
eye.location = aim + Vector((0, -11.2, 3.0))
eye.rotation_euler = (aim - eye.location).to_track_quat('-Z', 'Y').to_euler()
cam.sensor_width = 36
bpy.context.collection.objects.link(eye)
scene.camera = eye

r = scene.render
r.engine, r.film_transparent = 'CYCLES', True
r.resolution_x = r.resolution_y = SIZE
r.image_settings.file_format, r.image_settings.color_mode = 'PNG', 'RGBA'

bpy.context.view_layer.update()
for _ in range(3):
    graph, seen = bpy.context.evaluated_depsgraph_get(), []
    for o in parts + [spark]:
        e = o.evaluated_get(graph)
        points = [v.co for v in e.data.vertices][::40] if o.type == 'MESH' else []
        seen += [world_to_camera_view(scene, eye, o.matrix_world @ q)[:2] for q in points]
    low, high = np.min(seen, 0), np.max(seen, 0)
    span = (high - low).max()
    cam.shift_x += (low[0] + high[0]) / 2 - .5
    cam.shift_y += (low[1] + high[1]) / 2 - .5
    cam.lens *= .93 / span
    cam.shift_x *= .93 / span
    cam.shift_y *= .93 / span
    bpy.context.view_layer.update()

scene.view_settings.view_transform = 'Standard'
scene.cycles.samples, scene.cycles.use_denoising = SAMPLES, True
scene.cycles.device = 'CPU'
r.filepath = os.path.join(FOLDER, 'icon.png')
bpy.ops.render.render(write_still=True)


# ---- Copies and Android layers ----

def save(image, *place):
    path = os.path.join(ROOT, *place)
    os.makedirs(os.path.dirname(path), exist_ok=True)
    clean = Image.new(image.mode, image.size)
    clean.paste(image)
    clean.save(path, optimize=True)


def placed(image, wide, dy=0.):
    """The object, scaled into the part of an Android layer that every launcher shows."""
    n = round(1024 * wide)
    small = image.convert('RGBa').resize((n, n), Image.LANCZOS)
    layer = Image.new('RGBa', (1024, 1024))
    layer.paste(small, ((1024 - n) // 2, (1024 - n) // 2 + round(1024 * dy)))
    return layer.convert('RGBA')


icon = Image.open(r.filepath).convert('RGBA')
icon.load()
save(icon, FOLDER, 'icon.png')
save(icon.convert('RGBa').resize((256, 256), Image.LANCZOS).convert('RGBA'), '.github/icon.png')
for n in (24, 128, 384):
    save(icon.convert('RGBa').resize((n, n), Image.LANCZOS).convert('RGBA'), 'ArtSource/Icons/Boomegranate %d.png' % n)
save(placed(icon, FRONT_WIDE), FOLDER, 'iconFront.png')

# A plain sea blue that is lighter behind the fruit.
y, x = np.mgrid[0:1024, 0:1024] / 1023
near = np.clip(1 - np.hypot(x - .5, y - .44) / .62, 0, 1)[..., None] ** 1.2
blue = np.array([14, 84, 134]) * (1 - near) + np.array([54, 164, 222]) * near
save(Image.fromarray(np.round(blue + np.random.default_rng(1).uniform(-.5, .5, blue.shape)).astype(np.uint8)), FOLDER, 'iconBack.png')

# One colour for themed icons: the outline, with the rim of the slice cut out.
layer = np.asarray(placed(icon, FRONT_WIDE)).astype(float)
red, green, blue = layer[..., 0], layer[..., 1], layer[..., 2]
rim = (layer[..., 3] > 200) & (red > 120) & (green > .52 * red) & (blue > .42 * red)
pieces = label(rim)
rim = pieces == np.bincount(pieces.ravel())[1:].argmax() + 1      # the largest pale piece, without the highlights
shape = Image.fromarray(np.where(rim, 0, layer[..., 3]).astype(np.uint8)).filter(ImageFilter.MedianFilter(7))
mono = Image.new('RGBA', shape.size, (255, 255, 255, 0))
mono.putalpha(shape)
save(mono, FOLDER, 'iconMono.png')
