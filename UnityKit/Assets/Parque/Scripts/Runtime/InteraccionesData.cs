using System;
using System.Collections.Generic;
using UnityEngine;

namespace Parque
{
    /// <summary>
    /// Estructura de Exports/Unity/interacciones.json (generado desde Blender).
    /// Unity enlaza la lógica por "nombre" (nombre del nodo glTF) e "interact_id".
    /// Los campos que no existan en un objeto quedan vacíos; JsonUtility ignora los desconocidos.
    /// </summary>
    [Serializable]
    public class ObjetoInteractivo
    {
        public string nombre;
        public string seccion;
        public string tipo_objeto;
        public string interact_id;
        public string tipo_interaccion;   // sentarse | info | comprar | npc_dialogo | npc_chat_ia | mesa_trabajo ...
        public string texto_boton;
        public string dialogo;
        public string descripcion;
        public float radio_interaccion_m;
        public float[] pos_blender;
    }

    [Serializable]
    public class InteraccionesArchivo
    {
        public string version_modelo;
        public string fuente;
        public string nota;
        public List<string> secciones = new List<string>();
        public List<ObjetoInteractivo> objetos_interactivos = new List<ObjetoInteractivo>();

        public static InteraccionesArchivo Desde(TextAsset json)
        {
            return json == null ? null : JsonUtility.FromJson<InteraccionesArchivo>(json.text);
        }
    }
}
