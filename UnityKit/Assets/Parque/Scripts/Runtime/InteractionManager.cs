using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Parque
{
    /// <summary>
    /// Raycast desde la cámara: muestra "Presiona E — ..." y despacha la interacción según el tipo.
    /// Colocar en la cámara del jugador (o en el jugador, asignando la cámara).
    /// </summary>
    public class InteractionManager : MonoBehaviour
    {
        public Camera camara;
        public float alcance = 3.5f;
        public LayerMask capas = ~0;
        public InteractionUI ui;

        Interactable actual;

        void Awake()
        {
            if (!camara) camara = Camera.main;
            if (!ui) ui = FindFirstObjectByType<InteractionUI>();
        }

        void Update()
        {
            actual = null;
            var ray = camara.ViewportPointToRay(new Vector3(0.5f, 0.5f));
            if (Physics.Raycast(ray, out var hit, alcance, capas, QueryTriggerInteraction.Collide))
                actual = hit.collider.GetComponentInParent<Interactable>();

            if (ui) ui.MostrarAviso(actual ? $"Presiona E — {actual.TextoAviso}" : null);

            if (actual && PresionoE()) Despachar(actual);
        }

        static bool PresionoE()
        {
#if ENABLE_INPUT_SYSTEM
            return Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame;
#else
            return Input.GetKeyDown(KeyCode.E);
#endif
        }

        public void Despachar(Interactable i)
        {
            i.Interactuar();
            if (!ui) return;
            switch (i.tipo)
            {
                case "npc_dialogo": ui.MostrarDialogo(i.textoBoton, i.dialogo); break;
                case "npc_chat_ia": ui.AbrirChatIA(i); break;
                case "info": ui.MostrarDialogo(i.TextoAviso, i.dialogo); break;
                // "sentarse", "comprar", "mesa_trabajo": se resuelven en Fase 3 (SeatController, Tienda, etc.)
            }
        }
    }
}
