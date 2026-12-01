using System.Collections.Generic;
using UnityEngine;

// Luces de una sala controladas por un interruptor (lo crea ParqueConstructor en el Setup).
// Apagar: desactiva las luces puntuales y quita la emisión de los paneles del techo.
public class GrupoLuces : MonoBehaviour
{
    public List<Light> luces = new List<Light>();
    public List<Renderer> paneles = new List<Renderer>();
    static readonly int idEmision = Shader.PropertyToID("_EmissionColor");
    static readonly int idEmisionGltf = Shader.PropertyToID("emissiveFactor");
    MaterialPropertyBlock bloque;

    public void Aplicar(bool encendido)
    {
        foreach (var l in luces) if (l != null) l.enabled = encendido;
        if (bloque == null) bloque = new MaterialPropertyBlock();
        foreach (var r in paneles)
        {
            if (r == null) continue;
            if (encendido) r.SetPropertyBlock(null);
            else
            {
                r.GetPropertyBlock(bloque);
                bloque.SetColor(idEmision, Color.black);
                bloque.SetColor(idEmisionGltf, Color.black);
                r.SetPropertyBlock(bloque);
            }
        }
    }
}
