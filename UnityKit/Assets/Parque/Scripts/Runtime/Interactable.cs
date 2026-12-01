using UnityEngine;
using UnityEngine.Events;

namespace Parque
{
    /// <summary>
    /// Componente que el Enlazador agrega automáticamente a cada objeto con interact_id.
    /// No se edita a mano: si el modelo cambia, se reimporta y se vuelve a enlazar.
    /// La lógica específica se cuelga de onInteractuar o se resuelve por tipo en InteractionManager.
    /// </summary>
    [DisallowMultipleComponent]
    public class Interactable : MonoBehaviour
    {
        public string interactId;
        public string tipo;
        public string seccion;
        [TextArea] public string textoBoton;
        [TextArea] public string dialogo;
        public float radio = 3f;

        public UnityEvent<Interactable> onInteractuar = new UnityEvent<Interactable>();

        public string TextoAviso =>
            !string.IsNullOrEmpty(textoBoton) ? textoBoton :
            tipo switch
            {
                "sentarse" => "Sentarse",
                "comprar" => "Comprar",
                "npc_dialogo" => "Hablar",
                "npc_chat_ia" => "Dejar una idea",
                "mesa_trabajo" => "Usar mesa",
                _ => "Interactuar"
            };

        public void Interactuar() => onInteractuar.Invoke(this);
    }
}
