using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Parque
{
    /// <summary>
    /// UI mínima: aviso inferior, panel de diálogo y botón de saludo de NPC.
    /// El chat con IA queda como panel placeholder: la llamada real va a un backend propio (nunca la API key en el build).
    /// </summary>
    public class InteractionUI : MonoBehaviour
    {
        [Header("Aviso (Presiona E)")]
        public TMP_Text aviso;

        [Header("Diálogo")]
        public GameObject panelDialogo;
        public TMP_Text tituloDialogo;
        public TMP_Text textoDialogo;

        [Header("Botón de saludo de NPC (al acercarse)")]
        public Button botonSaludo;
        public TMP_Text textoBotonSaludo;

        [Header("Chat IA (sección F)")]
        public GameObject panelChatIA;
        public string urlBackendIdeas = "";   // p. ej. https://tu-backend/ideas  (Fase 4)

        System.Action accionSaludo;

        void Start()
        {
            if (panelDialogo) panelDialogo.SetActive(false);
            if (panelChatIA) panelChatIA.SetActive(false);
            if (botonSaludo)
            {
                botonSaludo.gameObject.SetActive(false);
                botonSaludo.onClick.AddListener(() => accionSaludo?.Invoke());
            }
            MostrarAviso(null);
        }

        public void MostrarAviso(string t)
        {
            if (!aviso) return;
            aviso.gameObject.SetActive(!string.IsNullOrEmpty(t));
            if (!string.IsNullOrEmpty(t)) aviso.text = t;
        }

        public void MostrarDialogo(string titulo, string texto)
        {
            if (!panelDialogo) return;
            panelDialogo.SetActive(true);
            if (tituloDialogo) tituloDialogo.text = titulo;
            if (textoDialogo) textoDialogo.text = string.IsNullOrEmpty(texto) ? "" : texto;
        }

        public void CerrarDialogo() { if (panelDialogo) panelDialogo.SetActive(false); }

        public void MostrarBotonSaludo(string texto, System.Action alPulsar)
        {
            if (!botonSaludo) return;
            accionSaludo = alPulsar;
            if (textoBotonSaludo) textoBotonSaludo.text = texto;
            botonSaludo.gameObject.SetActive(true);
        }

        public void OcultarBotonSaludo()
        {
            if (botonSaludo) botonSaludo.gameObject.SetActive(false);
            accionSaludo = null;
        }

        public void AbrirChatIA(Interactable origen)
        {
            if (panelChatIA) panelChatIA.SetActive(true);
            // Fase 3-4: enviar la idea con UnityWebRequest a urlBackendIdeas y guardar en la base de datos.
        }
    }
}
