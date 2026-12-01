#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Parque.EditorTools
{
    /// <summary>
    /// Menú Parque ▸ Enlazar interacciones y colisiones.
    /// Idempotente: se puede ejecutar cada vez que se reimporten los GLB (el modelo puede cambiar).
    /// 1) Lee Assets/Parque/Modelos/interacciones.json
    /// 2) Busca en la escena cada nodo por nombre y agrega/actualiza Interactable (+ NPCProximityGreeter en NPC)
    /// 3) Agrega colisiones: MeshCollider a la arquitectura, BoxCollider a interactivos; marca estático lo que no se mueve.
    /// </summary>
    public static class ParqueEnlazador
    {
        const string RutaJson = "Assets/Parque/Modelos/interacciones.json";
        static readonly string[] SinColision = { "V_Vegetacion-PASTO", "Lampara", "Luz_techo", "PostIt", "Texto", "Botellas" };

        [MenuItem("Parque/Enlazar interacciones y colisiones")]
        public static void Enlazar()
        {
            var json = AssetDatabase.LoadAssetAtPath<TextAsset>(RutaJson);
            var datos = InteraccionesArchivo.Desde(json);
            if (datos == null) { EditorUtility.DisplayDialog("Parque", $"No se encontró {RutaJson}", "OK"); return; }

            var todos = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            var porNombre = new Dictionary<string, Transform>();
            foreach (var t in todos) if (!porNombre.ContainsKey(t.name)) porNombre[t.name] = t;

            int enlazados = 0, faltan = 0;
            foreach (var o in datos.objetos_interactivos)
            {
                if (!porNombre.TryGetValue(o.nombre, out var t)) { faltan++; Debug.LogWarning($"[Parque] No está en la escena: {o.nombre} ({o.interact_id})"); continue; }
                var i = t.GetComponent<Interactable>();
                if (i == null) i = Undo.AddComponent<Interactable>(t.gameObject);
                i.interactId = o.interact_id; i.tipo = o.tipo_interaccion; i.seccion = o.seccion;
                i.textoBoton = o.texto_boton; i.dialogo = string.IsNullOrEmpty(o.dialogo) ? o.descripcion : o.dialogo;
                i.radio = o.radio_interaccion_m > 0 ? o.radio_interaccion_m : 3f;

                // collider para el raycast (los empties/anclas usan el modelo hijo si existe)
                var r = t.GetComponentInChildren<Renderer>();
                if (r && !t.GetComponentInChildren<Collider>())
                {
                    var bc = r.gameObject.AddComponent<BoxCollider>();
                    bc.isTrigger = false;
                }
                if (o.tipo_interaccion == "npc_dialogo" && !t.GetComponent<NPCProximityGreeter>())
                    Undo.AddComponent<NPCProximityGreeter>(t.gameObject);
                enlazados++;
            }

            // colisiones de arquitectura: todo MeshRenderer sin collider, salvo vegetación ligera y decoración pequeña
            int cols = 0;
            foreach (var mr in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (SinColision.Any(s => mr.name.Contains(s))) continue;
                if (mr.GetComponent<Collider>() || mr.GetComponentInParent<Interactable>()) continue;
                var mf = mr.GetComponent<MeshFilter>(); if (!mf || !mf.sharedMesh) continue;
                var mc = mr.gameObject.AddComponent<MeshCollider>(); mc.sharedMesh = mf.sharedMesh; cols++;
                GameObjectUtility.SetStaticEditorFlags(mr.gameObject, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic);
            }

            EditorUtility.DisplayDialog("Parque",
                $"Modelo {datos.version_modelo}\nInteractivos enlazados: {enlazados}\nNo encontrados: {faltan}\nColisiones de arquitectura: {cols}", "OK");
        }
    }
}
#endif
