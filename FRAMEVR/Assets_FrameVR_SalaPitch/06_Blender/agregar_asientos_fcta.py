# Agrega asientos de FrameVR (Empties "..._fcta") en las sillas de la Sala de Pitch.
# Regla de Frame: Empty a ~0.42 m sobre el piso, eje Z hacia arriba y eje Y hacia adelante (hacia donde mira la persona sentada).
# Uso en Blender: pestaña Scripting > abrir este archivo > Run Script. Luego re-exportar el GLB de FrameVR.
import bpy, math
from mathutils import Vector
CLAVES = ("Chair", "Silla", "Sofa", "Sillon", "Sillón", "Banca", "Bench", "Stool", "Taburete")
col_pitch = next(c for c in bpy.data.collections if c.name.startswith("I "))   # "I - Sala de Pitch ..."
destino = bpy.data.collections.get("I - Asientos FrameVR (_fcta)") or bpy.data.collections.new("I - Asientos FrameVR (_fcta)")
if destino.name not in col_pitch.children: col_pitch.children.link(destino)
for o in list(destino.objects): bpy.data.objects.remove(o)          # solo borra los asientos creados por este script
def caja(o):
    bb = [o.matrix_world @ Vector(c) for c in o.bound_box]
    return Vector([min(v[i] for v in bb) for i in range(3)]), Vector([max(v[i] for v in bb) for i in range(3)])
mesas = [o for o in col_pitch.all_objects if o.type == 'MESH' and any(k in o.name for k in ("Desk", "Mesa", "Table", "Escritorio"))]
centros_mesas = [(sum(caja(m), Vector()) / 2) for m in mesas]
sillas = [o for o in col_pitch.all_objects if o.type == 'MESH' and any(k in o.name for k in CLAVES) and o.visible_get()]
puestos = []
for s in sillas:
    mn, mx = caja(s)
    if (mx.x - mn.x) > 3 or (mx.y - mn.y) > 3: continue               # no es una silla individual
    c = Vector(((mn.x + mx.x) / 2, (mn.y + mx.y) / 2, mn.z + 0.42))
    if any((c.xy - p.xy).length < 0.45 for p, _ in puestos): continue   # ya hay asiento ahí
    # mirar hacia la mesa más cercana (si está a menos de 2.5 m); si no, hacia el -Y local de la silla
    cerca = min(centros_mesas, key=lambda m: (m.xy - c.xy).length) if centros_mesas else None
    if cerca is not None and (cerca.xy - c.xy).length < 2.5: d = (cerca.xy - c.xy).normalized()
    else: d = (s.matrix_world.to_3x3() @ Vector((0, -1, 0))).xy.normalized()
    puestos.append((c, d))
for i, (c, d) in enumerate(puestos, 1):
    e = bpy.data.objects.new("I_Pitch-Asiento_%02d_fcta" % i, None)
    e.empty_display_type = 'ARROWS'; e.empty_display_size = 0.4
    e.location = c; e.rotation_euler = (0, 0, math.atan2(-d.x, d.y))  # +Y local apunta hacia adelante
    destino.objects.link(e)
print("Asientos _fcta creados:", len(puestos), "de", len(sillas), "sillas")
