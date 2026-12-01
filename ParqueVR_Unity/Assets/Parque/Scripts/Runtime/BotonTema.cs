using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Botón/fila de menú con resaltado al pasar el ratón o al seleccionar con el teclado:
// cambia el fondo, muestra una barra de acento a la izquierda y avisa para mostrar su descripción.
public class BotonTema : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler
{
    public Image fondo, barra;
    public Color normal, resaltado;
    public string descripcion;
    public Action<string> alResaltar;
    bool sobre, sel;

    public void Pintar()
    {
        bool on = sobre || sel;
        if (fondo != null) fondo.color = on ? resaltado : normal;
        if (barra != null) barra.enabled = on;
    }
    public void OnPointerEnter(PointerEventData e) { sobre = true; Pintar(); alResaltar?.Invoke(descripcion); }
    public void OnPointerExit(PointerEventData e) { sobre = false; Pintar(); }
    public void OnSelect(BaseEventData e) { sel = true; Pintar(); alResaltar?.Invoke(descripcion); }
    public void OnDeselect(BaseEventData e) { sel = false; Pintar(); }
    void OnEnable() { sobre = sel = false; Pintar(); }
}
