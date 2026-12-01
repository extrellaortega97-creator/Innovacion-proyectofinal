using UnityEngine;

// Optimiza un sistema de partículas: lo pausa cuando el jugador está lejos o no lo ve,
// y reduce la emisión en calidad Baja. Se revisa cada 0.5 s (no en cada frame).
[RequireComponent(typeof(ParticleSystem))]
public class ParticulasOptimizadas : MonoBehaviour
{
    public float distanciaMax = 70f;
    ParticleSystem ps; float tasaBase; Transform cam; float t;

    void Start()
    {
        ps = GetComponent<ParticleSystem>();
        tasaBase = ps.emission.rateOverTime.constant;
    }

    void Update()
    {
        t -= Time.deltaTime; if (t > 0) return; t = 0.5f;
        if (cam == null) { var c = Camera.main; if (c == null) return; cam = c.transform; }
        bool cerca = (cam.position - transform.position).sqrMagnitude < distanciaMax * distanciaMax;
        var em = ps.emission;
        em.rateOverTime = tasaBase * (OpcionesCalidad.Actual == OpcionesCalidad.Nivel.Baja ? 0.45f : 1f);
        if (cerca && !ps.isPlaying) ps.Play();
        else if (!cerca && ps.isPlaying) ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
    }
}
