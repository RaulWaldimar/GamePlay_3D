using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class NPCSonido : MonoBehaviour
{
    [Header("Jugador (si lo dejas vacío busca el tag Player)")]
    public Transform jugador;

    [Header("Distancias")]
    public float radioDeteccion = 12f;
    public float radioAtaque = 2.5f;

    [Header("Sonidos (puedes poner varios para variar)")]
    public AudioClip[] sonidosAlerta;
    public AudioClip[] sonidosAtaque;
    public AudioClip[] sonidosMuerte;

    [Header("Tiempos")]
    public float intervaloAtaque = 1.5f;   // cada cuánto ataca
    public float retardoGolpe = 0.3f;      // para que coincida con la animación
    public float cooldownAlerta = 10f;     // evita repetir la alerta

    private AudioSource audioSource;
    private bool detectado;
    private bool muerto;
    private float proximoAtaque;
    private float ultimaAlerta = -999f;

    void Awake()
    {
        audioSource = GetComponent<AudioSource>();
    }

    void Start()
    {
        if (jugador == null)
        {
            GameObject p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) jugador = p.transform;
        }
    }

    void Update()
    {
        if (muerto || jugador == null) return;

        float distancia = Vector3.Distance(transform.position, jugador.position);

        // Detección
        if (!detectado && distancia <= radioDeteccion)
        {
            detectado = true;
            if (Time.time - ultimaAlerta >= cooldownAlerta)
            {
                ultimaAlerta = Time.time;
                Reproducir(sonidosAlerta);
            }
        }
        else if (detectado && distancia > radioDeteccion * 1.3f)
        {
            detectado = false; // el caballero se alejó
        }

        // Ataque
        if (detectado && distancia <= radioAtaque && Time.time >= proximoAtaque)
        {
            proximoAtaque = Time.time + intervaloAtaque;
            Invoke(nameof(SonidoAtaque), retardoGolpe);
        }
    }

    void SonidoAtaque()
    {
        if (muerto) return;
        Reproducir(sonidosAtaque);
    }

    // Llama a este método cuando el NPC muera
    public void Morir()
    {
        if (muerto) return;
        muerto = true;
        detectado = false;
        CancelInvoke();                // cancela un ataque pendiente
        audioSource.Stop();            // corta cualquier sonido en curso
        Reproducir(sonidosMuerte);
    }

    void Reproducir(AudioClip[] clips)
    {
        if (clips == null || clips.Length == 0) return;
        audioSource.pitch = Random.Range(0.92f, 1.08f);
        audioSource.PlayOneShot(clips[Random.Range(0, clips.Length)]);
    }

    [ContextMenu("Probar muerte")]
    void ProbarMuerte()
    {
        Morir();
    }

    // Dibuja los radios al seleccionar el NPC en la Scene
    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, radioDeteccion);
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, radioAtaque);
    }
}