using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class tigrepatulla : MonoBehaviour
{
    [Header("Jugador")]
    public Transform jugador;

    [Header("Vida")]
    public int vida = 100;
    bool muerto;

    [Header("Patrulla")]
    public float radioRango = 15f;
    public float velocidadCaminar = 1.4f;

    [Header("Persecucion")]
    public float rangoVision = 12f;
    public float rangoPerdida = 18f;
    public float velocidadCorrer = 4f;

    [Header("Ataque")]
    public float distanciaAtaque = 2.5f;
    public float tiempoEntreAtaques = 2f;
    public float danio = 10f;

    [Header("Manotazo (sin animacion)")]
    public float preparacion = 0.3f;
    public float fuerzaZarpazo = 6f;
    public float duracionZarpazo = 0.25f;
    public float inclinacion = 15f;
    public float recuperacion = 0.4f;

    [Header("Animator (Blend Tree)")]
    public Animator animator;
    public float vertCaminar = 0.5f;
    public float vertCorrer = 1f;

    [Header("Sonidos")]
    public AudioSource fuenteAudio;
    public AudioClip sonidoDeteccion;   // gruñido al verte
    public AudioClip sonidoAtaque;      // rugido al golpear

    enum Fase { Libre, Preparando, Saltando, Recuperando }
    Fase fase = Fase.Libre;
    float finFase, proximoAtaque;
    bool golpeDado;

    CharacterController cc;
    Vector3 centro, destino;
    float velY, espera;
    bool persiguiendo;
    float inclinacionActual;

    void Start()
    {
        cc = GetComponent<CharacterController>();
        if (animator == null) animator = GetComponentInChildren<Animator>();
        if (fuenteAudio == null) fuenteAudio = GetComponent<AudioSource>();

        if (jugador == null)
        {
            GameObject p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) jugador = p.transform;
            else Debug.LogWarning("Tigre: no encontre al jugador. Asignalo en el Inspector.");
        }

        centro = transform.position;
        NuevoDestino();
    }

    void Update()
    {
        if (muerto) return;

        float velocidad = 0f;

        if (jugador != null)
        {
            float d = DistanciaPlana(jugador.position);
            if (d <= rangoVision)
            {
                if (!persiguiendo) Reproducir(sonidoDeteccion);
                persiguiendo = true;
            }
            else if (d > rangoPerdida) persiguiendo = false;
        }

        switch (fase)
        {
            case Fase.Libre:
                velocidad = ComportamientoLibre();
                break;

            case Fase.Preparando:
                if (jugador != null) Mirar(jugador.position);
                if (Time.time >= finFase)
                {
                    fase = Fase.Saltando;
                    finFase = Time.time + duracionZarpazo;
                    golpeDado = false;
                    Reproducir(sonidoAtaque);
                }
                break;

            case Fase.Saltando:
                velocidad = fuerzaZarpazo;
                if (!golpeDado && jugador != null && DistanciaPlana(jugador.position) <= distanciaAtaque)
                {
                    golpeDado = true;
                    HacerDanio();
                }
                if (Time.time >= finFase)
                {
                    fase = Fase.Recuperando;
                    finFase = Time.time + recuperacion;
                }
                break;

            case Fase.Recuperando:
                if (Time.time >= finFase) fase = Fase.Libre;
                break;
        }

        // Gravedad y movimiento
        if (cc.isGrounded) velY = -1f;
        else velY += Physics.gravity.y * Time.deltaTime;
        cc.Move((transform.forward * velocidad + Vector3.up * velY) * Time.deltaTime);

        // Inclinacion del cuerpo
        float objetivoInc = 0f;
        if (fase == Fase.Preparando) objetivoInc = inclinacion;
        else if (fase == Fase.Saltando) objetivoInc = -inclinacion * 0.5f;
        inclinacionActual = Mathf.Lerp(inclinacionActual, objetivoInc, 12f * Time.deltaTime);
        Vector3 e = transform.eulerAngles;
        transform.rotation = Quaternion.Euler(inclinacionActual, e.y, 0f);

        // Animacion de caminar/correr
        if (animator != null)
        {
            float vert = 0f;
            if (fase == Fase.Libre && velocidad > 0f)
                vert = persiguiendo ? vertCorrer : vertCaminar;
            animator.SetFloat("Vert", vert, 0.1f, Time.deltaTime);
            animator.SetFloat("State", persiguiendo ? 1f : 0f, 0.1f, Time.deltaTime);
        }
    }

    public void RecibirDanio(int cantidad)
    {
        if (muerto) return;

        vida -= cantidad;
        if (vida <= 0)
        {
            muerto = true;
            cc.enabled = false;
            if (animator != null) animator.enabled = false;
            transform.rotation = Quaternion.Euler(0f, transform.eulerAngles.y, 90f); // cae de costado
            Destroy(gameObject, 3f); // desaparece a los 3 segundos
        }
        else persiguiendo = true; // si lo golpeas, te persigue
    }

    void HacerDanio()
    {
        personaje p = jugador.GetComponent<personaje>();
        if (p != null)
        {
            p.RecibirDano((int)danio);
            Debug.Log("Tigre dio un manotazo: " + danio);
        }
        else Debug.LogWarning("Tigre: el jugador no tiene el script personaje.");
    }

    void Reproducir(AudioClip clip)
    {
        if (fuenteAudio != null && clip != null)
            fuenteAudio.PlayOneShot(clip);
    }

    float ComportamientoLibre()
    {
        if (persiguiendo && jugador != null)
        {
            float d = DistanciaPlana(jugador.position);
            Mirar(jugador.position);

            if (d <= distanciaAtaque)
            {
                if (Time.time >= proximoAtaque)
                {
                    proximoAtaque = Time.time + tiempoEntreAtaques;
                    fase = Fase.Preparando;
                    finFase = Time.time + preparacion;
                }
                return 0f;
            }
            return velocidadCorrer;
        }

        // Patrulla
        if (espera > 0f) { espera -= Time.deltaTime; return 0f; }

        Vector3 dir = destino - transform.position;
        dir.y = 0;
        if (dir.magnitude > 0.5f)
        {
            Mirar(destino);
            return velocidadCaminar;
        }
        espera = Random.Range(2f, 5f);
        NuevoDestino();
        return 0f;
    }

    float DistanciaPlana(Vector3 punto)
    {
        Vector3 d = punto - transform.position;
        d.y = 0;
        return d.magnitude;
    }

    void Mirar(Vector3 punto)
    {
        Vector3 d = punto - transform.position;
        d.y = 0;
        if (d.sqrMagnitude > 0.01f)
        {
            Quaternion giro = Quaternion.LookRotation(d);
            Vector3 e = giro.eulerAngles;
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.Euler(inclinacionActual, e.y, 0f), 6f * Time.deltaTime);
        }
    }

    void NuevoDestino()
    {
        Vector2 p = Random.insideUnitCircle * radioRango;
        destino = new Vector3(centro.x + p.x, transform.position.y, centro.z + p.y);
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, rangoVision);
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, distanciaAtaque);
    }
}