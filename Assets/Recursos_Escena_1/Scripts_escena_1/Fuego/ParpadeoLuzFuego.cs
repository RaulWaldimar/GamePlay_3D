using UnityEngine;

public class ParpadeoLuzFuego : MonoBehaviour
{
    public Light luz;
    public float intensidadBase = 2.5f;
    public float variacion = 0.6f;
    public float velocidad = 8f;

    float semilla;

    void Start()
    {
        if (luz == null) luz = GetComponent<Light>();
        semilla = Random.value * 100f;
    }

    void Update()
    {
        float ruido = Mathf.PerlinNoise(semilla, Time.time * velocidad);
        luz.intensity = intensidadBase + (ruido - 0.5f) * 2f * variacion;
    }
}