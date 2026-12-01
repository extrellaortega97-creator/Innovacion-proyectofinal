# Exportador Blender -> Unity del Parque Tecnológico Virtual
# Uso: abrir Parque_Maestro.blend, pestaña Scripting, abrir este archivo y "Run Script".
# Genera en Exports/Unity/: un GLB por sección + interacciones.json (nombres e interact_id).
# Se puede exportar solo algunas secciones editando SOLO = ["J_Cafeteria", ...].
import bpy, os, json, sys, io

CARPETA = r"C:\Poryecto-Innovacion\Exports\Unity"
VERSION = "v8"
SOLO = []   # vacío = todas
SECC = {
    "A-D - Campus base": "AD_Campus",
    "E - Base sin mobiliario": "E_Salas",
    "F - Sala de Procesos Creativos (Pabellón R)": "F_ProcesosCreativos",
    "G - Feria (stands)": "G_Feria",
    "H - Centro de Innovación": "H_Innovacion",
    "I - Sala de Pitch": "I_Pitch",
    "J - Cafetería": "J_Cafeteria",
    "P - Perímetro y terreno": "P_Perimetro",
    "V - Vegetación y pasto": "V_Vegetacion",
    "Nav - Conexiones": "Nav_Conexiones",
}
OMITIR_PROPS = {"nombre_original", "_RNA_UI"}

def _find(lc, name):
    if lc.collection.name == name:
        return lc
    for ch in lc.children:
        r = _find(ch, name)
        if r:
            return r

def exportar():
    os.makedirs(CARPETA, exist_ok=True)
    nombres = {}
    items = []
    for cname, code in SECC.items():
        for o in bpy.data.collections[cname].all_objects:
            nombres.setdefault(o.name, 0)
            nombres[o.name] += 1
            if "interact_id" in o:
                d = {"nombre": o.name, "seccion": code, "tipo_objeto": o.type}
                for k in o.keys():
                    if k in OMITIR_PROPS:
                        continue
                    v = o[k]
                    d[k] = v if isinstance(v, (str, int, float, bool)) else str(v)
                w = o.matrix_world.translation
                d["pos_blender"] = [round(w.x, 3), round(w.y, 3), round(w.z, 3)]
                items.append(d)
    ids = [i["interact_id"] for i in items]
    dup = sorted({x for x in ids if ids.count(x) > 1})
    meta = {"version_modelo": VERSION, "fuente": os.path.basename(bpy.data.filepath),
            "nota": "Unity enlaza la lógica por 'nombre' e 'interact_id'. Mantener nombres estables entre exportaciones.",
            "secciones": list(SECC.values()), "interact_id_duplicados": dup, "objetos_interactivos": items}
    with open(os.path.join(CARPETA, "interacciones.json"), "w", encoding="utf-8") as f:
        json.dump(meta, f, ensure_ascii=False, indent=1)

    vl = bpy.context.view_layer
    hechos = {}
    salida = sys.stdout
    sys.stdout = io.StringIO()
    try:
        for cname, code in SECC.items():
            if SOLO and code not in SOLO:
                continue
            vl.active_layer_collection = _find(vl.layer_collection, cname)
            fp = os.path.join(CARPETA, f"Parque_{code}.glb")
            bpy.ops.export_scene.gltf(filepath=fp, export_format='GLB', use_active_collection=True,
                                      use_active_collection_with_nested=True, use_visible=True, export_apply=True,
                                      export_extras=True, export_cameras=False, export_lights=False, export_yup=True)
            hechos[code] = round(os.path.getsize(fp) / 1e6, 2)
    finally:
        sys.stdout = salida
    print("Exportado:", hechos, "| interactivos:", len(items), "| duplicados:", dup)
    return hechos, len(items), dup

if __name__ == "__main__":
    exportar()
