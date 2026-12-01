using UnityEngine;

namespace Parque
{
    /// <summary>
    /// Al acercarse el jugador al NPC aparece un botón (p. ej. "Bienvenido a la cafetería").
    /// Al pulsarlo (o con E) se abre el diálogo de bienvenida. El Enlazador lo agrega a los NPC con tipo npc_dialogo.
    /// </summary>
    [RequireComponent(typeof(Interactable))]
    public class NPCProximityGreeter : MonoBehaviour
    {
        public Transform jugador;
        public bool girarHaciaJugador = true;

        Interactable interactable;
        InteractionUI ui;
        bool dentro;

        void Awake()
        {
            interactable = GetComponent<Interactable>();
            ui = FindFirstObjectByType<InteractionUI>();
        }

        void Start()
        {
            if (!jugador)
            {
                var p = GameObject.FindGameObjectWithTag("Player");
                if (p) jugador = p.transform;
            }
        }

        void Update()
        {
            if (!jugador || !ui) return;
            float d = Vector3.Distance(jugador.position, transform.position);
            bool cerca = d <= Mathf.Max(1f, interactable.radio);

            if (cerca && !dentro)
                ui.MostrarBotonSaludo(interactable.TextoAviso, () => ui.MostrarDialogo(interactable.TextoAviso, interactable.dialogo));
            else if (!cerca && dentro)
            {
                ui.OcultarBotonSaludo();
                ui.CerrarDialogo();
            }
            dentro = cerca;

            if (cerca && girarHaciaJugador)
            {
                var dir = jugador.position - transform.position; dir.y = 0;
                if (dir.sqrMagnitude > 0.01f)
                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), Time.deltaTime * 3f);
            }
        }
    }
}
