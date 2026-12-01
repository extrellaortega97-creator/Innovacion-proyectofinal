using UnityEngine;

// Detecta en qué zona está el jugador, actualiza el HUD y el pasaporte.
public class ZonasParque : MonoBehaviour
{
    Transform jugador;
    string actual = "";
    float prox;

    void Start()
    {
        jugador = FindAnyObjectByType<JugadorFPS>().transform;
        Refrescar("Exteriores");
    }

    void Refrescar(string nombre)
    {
        if (UIParque.I != null) UIParque.I.Zona(nombre, Persistencia.ZonasVisitadas().Count, ContenidoParque.Zonas.Length);
    }

    void Update()
    {
        if (Time.time < prox) return;
        prox = Time.time + 0.3f;
        Vector2 b = ContenidoParque.U2B(jugador.position);
        ContenidoParque.Zona z = null;
        foreach (var zz in ContenidoParque.Zonas) if (zz.Contiene(b)) { z = zz; break; }
        string id = z != null ? z.id : "";
        if (id == actual) return;
        actual = id;
        if (z == null) { Refrescar("Exteriores"); return; }
        bool nueva = Persistencia.MarcarZona(z.id);
        Refrescar(z.nombre);
        var ui = UIParque.I; if (ui == null) return;
        int n = Persistencia.ZonasVisitadas().Count;
        if (nueva && n == ContenidoParque.Zonas.Length) ui.Toast("¡Pasaporte completo! Visitaste las " + n + " zonas del parque", 5f);
        else ui.Toast((nueva ? "Nueva zona: " : "") + z.nombre);
    }
}
