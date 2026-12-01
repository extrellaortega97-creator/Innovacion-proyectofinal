using UnityEngine;

// Animación simple del agua de la pileta: desplaza la textura y ondula levemente la superficie.
public class AguaAnimada : MonoBehaviour
{
    public Vector2 velocidad = new Vector2(0.03f, 0.02f);
    public float ondulacion = 0.012f;
    Material mat; Vector3 pos0; string prop;

    void Start()
    {
        var r = GetComponent<Renderer>(); if (r == null) { enabled = false; return; }
        mat = r.material; pos0 = transform.localPosition;
        foreach (var p in new[] { "_BaseMap", "baseColorTexture", "_MainTex" }) if (mat.HasProperty(p)) { prop = p; break; }
    }

    void Update()
    {
        if (prop != null) mat.SetTextureOffset(prop, velocidad * Time.time);
        transform.localPosition = pos0 + Vector3.up * Mathf.Sin(Time.time * 1.7f) * ondulacion;
    }
}
