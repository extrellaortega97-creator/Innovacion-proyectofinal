using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// Selector de personaje (skin) del jugador. Cada skin es un modelo completo hijo del Jugador;
// solo uno está activo. Tecla C o el botón "Personaje" en Opciones. La elección se guarda en el navegador.
// Se pueden agregar más: copiar un .glb (o .fbx/.prefab) a Assets/Parque/Avatar/Skins y volver a correr Setup.
public class SkinsJugador : MonoBehaviour
{
    public static SkinsJugador I;
    public List<GameObject> skins = new List<GameObject>();
    public List<string> nombres = new List<string>();
    public int actual;
    public int Actual => actual;

    void Awake() { I = this; }

    void Start()
    {
        int g = PlayerPrefs.GetInt("skin", 0);
        Seleccionar(Mathf.Clamp(g, 0, Mathf.Max(0, skins.Count - 1)), false);
    }

    void Update()
    {
        var kb = Keyboard.current;
        bool bloqueado = UIParque.I != null && UIParque.I.Bloqueado;
        // C ahora abre el menú rápido (MenuRapido); el personaje se elige desde ahí
    }

    public string NombreActual => nombres.Count > actual ? nombres[actual] : "—";

    public void Siguiente() { if (skins.Count > 0) Seleccionar((actual + 1) % skins.Count, true); }

    public void Seleccionar(int i, bool avisar)
    {
        if (skins.Count == 0) return;
        actual = i;
        for (int k = 0; k < skins.Count; k++) if (skins[k] != null) skins[k].SetActive(k == i);
        if (CamaraPersona.I != null) CamaraPersona.I.CambiarAvatar(skins[i].transform);
        PlayerPrefs.SetInt("skin", i); PlayerPrefs.Save();
        if (avisar && UIParque.I != null) UIParque.I.Toast("Personaje: " + NombreActual, 1.4f);
    }
}
