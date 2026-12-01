using UnityEngine;

// Guía (NPC) detrás de la mesa de un stand de la feria.
// Inteligencia básica: mira al visitante cuando se acerca, saluda la primera vez, habla (animación) mientras explica,
// asiente o niega en la prueba rápida y recuerda qué temas ya viste (GuiaStandUI).
public class NPCGuiaStand : MonoBehaviour
{
    public int indice;                 // ContenidoFeria.Guias[indice]
    public Animator animador;
    public Transform cuerpo;           // modelo que gira hacia el jugador
    Transform jugador;
    Quaternion rotBase;
    float hablarHasta, gestoHasta; int gesto;
    bool saludado, cerca;

    public ContenidoFeria.Guia Guia => ContenidoFeria.Guias[indice];

    void Start() { if (cuerpo == null) cuerpo = transform; rotBase = cuerpo.rotation; }

    public void Hablar(float seg) { hablarHasta = Time.time + Mathf.Clamp(seg, 0.6f, 12f); }
    public void Callar() { hablarHasta = 0; }
    public void Gesto(int emote, float seg) { gesto = emote; gestoHasta = Time.time + seg; }

    void Update()
    {
        if (jugador == null) { var j = GameObject.FindWithTag("Player"); if (j) jugador = j.transform; else return; }
        Vector3 d = jugador.position - transform.position; d.y = 0;
        float dist = d.magnitude;
        bool conversando = GuiaStandUI.Abierto && GuiaStandUI.I.npc == this;

        // mirar al jugador (solo hacia el frente del stand, ±65°)
        Quaternion objetivo = rotBase;
        if ((dist < 7f || conversando) && dist > 0.2f)
        {
            float ang = Vector3.SignedAngle(rotBase * Vector3.forward, d, Vector3.up);
            objetivo = rotBase * Quaternion.Euler(0, Mathf.Clamp(ang, -65f, 65f), 0);
        }
        cuerpo.rotation = Quaternion.Slerp(cuerpo.rotation, objetivo, Time.deltaTime * 3f);

        // saludo la primera vez que el jugador se acerca
        bool ahoraCerca = dist < 4.5f;
        if (ahoraCerca && !cerca && !saludado && !conversando) { saludado = true; Gesto(1, 2.2f); }
        cerca = ahoraCerca;

        if (animador == null) return;
        int e = 0;
        if (Time.time < gestoHasta) e = gesto;
        else if (Time.time < hablarHasta) e = 4;                 // Hablar
        else if (!conversando && dist > 12f) e = 13;              // brazos cruzados cuando no hay nadie cerca
        animador.SetInteger("Emote", e);
        animador.SetFloat("Vel", 0f);
    }
}
