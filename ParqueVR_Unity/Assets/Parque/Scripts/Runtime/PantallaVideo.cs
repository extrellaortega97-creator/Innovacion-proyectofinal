using UnityEngine;
using UnityEngine.Video;

// Reproduce en bucle un video en la pantalla grande de la Sala de Pitch.
// En WebGL el video se carga por URL desde StreamingAssets (no va dentro del build).
[RequireComponent(typeof(VideoPlayer))]
public class PantallaVideo : MonoBehaviour
{
    public string archivo = "video_pitch.mp4";
    public float distanciaAudio = 35f;
    public bool silenciado = true;      // el video se reproduce sin sonido
    [Range(0, 1)] public float volumenMax = 0.25f;
    VideoPlayer vp; Transform jugador; bool iniciado; RenderTexture rt;

    void Start()
    {
        vp = GetComponent<VideoPlayer>();
        vp.source = VideoSource.Url;
        vp.url = System.IO.Path.Combine(Application.streamingAssetsPath, archivo);
        vp.isLooping = true; vp.playOnAwake = false; vp.skipOnDrop = true;
        rt = new RenderTexture(848, 480, 0);
        vp.renderMode = VideoRenderMode.RenderTexture; vp.targetTexture = rt;
        var mat = GetComponent<Renderer>().material;
        if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", rt);
        if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", rt);
        vp.audioOutputMode = silenciado ? VideoAudioOutputMode.None : VideoAudioOutputMode.Direct;
        vp.errorReceived += (v, msg) => Debug.LogWarning("[Video] " + msg);
        var j = GameObject.FindWithTag("Player"); if (j) jugador = j.transform;
    }

    void Update()
    {
        if (jugador == null) return;
        // el navegador solo permite reproducir tras un clic del usuario: empezamos cuando ya jugó
        if (!iniciado && Cursor.lockState == CursorLockMode.Locked) { iniciado = true; vp.Play(); }
        if (!iniciado || silenciado) return;
        float d = Vector3.Distance(jugador.position, transform.position);
        float vol = volumenMax * Mathf.Clamp01(1f - (d - 8f) / distanciaAudio);
        for (ushort i = 0; i < vp.audioTrackCount; i++) vp.SetDirectAudioVolume(i, vol);
    }
}
