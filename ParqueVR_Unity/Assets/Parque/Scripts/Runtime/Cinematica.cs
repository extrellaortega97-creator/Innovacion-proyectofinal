using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

// Recorrido aéreo de demostración (Plataforma VR del Centro de Innovación).
public class Cinematica : MonoBehaviour
{
    public static Cinematica I;
    public static bool Activa => I != null && I.activa;
    bool activa;
    void Awake() { I = this; }

    // Puntos en coordenadas de Blender (x, y, z) que recorre la cámara
    static readonly Vector3[] Ruta =
    {
        new Vector3(-34, 50, 18), new Vector3(-60, 30, 22), new Vector3(-90, 5, 26), new Vector3(-110, -40, 30),
        new Vector3(-80, -60, 24), new Vector3(-30, -40, 20), new Vector3(10, -10, 22), new Vector3(-20, 30, 20), new Vector3(-34, 50, 18)
    };
    static readonly Vector3 Mira = new Vector3(-55, -10, 0);

    public void Recorrido()
    {
        if (activa) return;
        StartCoroutine(Co());
    }

    IEnumerator Co()
    {
        var jug = FindAnyObjectByType<JugadorFPS>();
        var cam = jug.GetComponentInChildren<Camera>().transform;
        var lp = cam.localPosition; var lr = cam.localRotation;
        activa = true; jug.controlExterno = true;
        UIParque.I.Toast("Demo VR: recorrido aéreo del parque (Esc para salir)", 4f);
        float dur = 22f;
        for (float t = 0; t < dur; t += Time.deltaTime)
        {
            var kb = Keyboard.current; if (kb != null && kb.escapeKey.wasPressedThisFrame) break;
            float u = t / dur * (Ruta.Length - 1); int i = Mathf.Min((int)u, Ruta.Length - 2); float f = Mathf.SmoothStep(0, 1, u - i);
            Vector3 b = Vector3.Lerp(Ruta[i], Ruta[i + 1], f);
            cam.position = ContenidoParque.B2U(b.x, b.y, b.z);
            cam.rotation = Quaternion.Slerp(cam.rotation, Quaternion.LookRotation(ContenidoParque.B2U(Mira.x, Mira.y, Mira.z) - cam.position), Time.deltaTime * 2f);
            yield return null;
        }
        cam.localPosition = lp; cam.localRotation = lr;
        jug.controlExterno = false; activa = false;
        Persistencia.MarcarLogro("Explorador VR");
    }
}
