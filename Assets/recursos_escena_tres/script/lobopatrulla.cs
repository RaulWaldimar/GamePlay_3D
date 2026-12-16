using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class lobopatrulla : MonoBehaviour
{
    [Header("Rango")]
    public float radioRango = 15f;
    public Transform centroRango;

    [Header("Caminata")]
    public float distanciaMin = 2f;
    public float distanciaMax = 6f;
    public float velocidad = 0.8f;
    public float velocidadGiro = 3f;
    public float distanciaLlegada = 0.4f;
    public int tramosAntesDeAccion = 3;

    [Header("Anti atasco")]
    public float tiempoMaxTramo = 8f;
    public float tiempoSinAvanzar = 1f;
    public float minimoAvance = 0.05f;

    [Header("Acciones")]
    public float duracionRascar = 3f;
    public float duracionDormir = 10f;

    [Header("Animacion (nombres EXACTOS de los estados del Animator)")]
    public Animator animator;
    public string estadoIdle = "Idle_New";
    public string estadoCaminar = "Walking_New";
    public string estadoRascar = "sitingIdle__New";
    public string estadoDormir = "sits down__New";
    public float suavizado = 0.15f;

    [Header("Sincronia pasos / avance")]
    [Tooltip("Velocidad (m/s) a la que avanza el zorro con la animacion a velocidad normal. " +
             "Pasos lentos -> BAJA este valor. Pasos muy rapidos -> SUBELO.")]
    public float velocidadClip = 0.8f;

    [Header("Sonido (llanto al acercarte)")]
    public AudioSource fuenteAudio;
    public Transform jugador;
    public float distanciaSonido = 10f;

    enum Estado { Caminando, Rascando, Durmiendo }
    Estado estado = Estado.Caminando;
    bool siguienteEsDormir = false;

    CharacterController cc;
    Vector3 centro, destino;
    float temporizador, velY;
    int tramos;

    float tiempoEnTramo, tiempoQuieto;
    Vector3 ultimaPosicion;
    string animActual = "";

    void Start()
    {
        cc = GetComponent<CharacterController>();
        if (animator == null) animator = GetComponentInChildren<Animator>();

        if (fuenteAudio == null) fuenteAudio = GetComponent<AudioSource>();
        if (fuenteAudio != null)
        {
            fuenteAudio.playOnAwake = false;
            fuenteAudio.Stop();
        }

        if (jugador == null)
        {
            GameObject p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) jugador = p.transform;
            else Debug.LogWarning("Lobo: no encontre al jugador. Ponle el Tag Player al Caballero o asignalo en el Inspector.", this);
        }

        if (animator != null)
        {
            animator.applyRootMotion = false;
            ComprobarEstado(estadoIdle);
            ComprobarEstado(estadoCaminar);
            ComprobarEstado(estadoRascar);
            ComprobarEstado(estadoDormir);
        }

        centro = centroRango != null ? centroRango.position : transform.position;
        ultimaPosicion = transform.position;
        NuevoDestino();
        Reproducir(estadoIdle);
    }

    void Update()
    {
        float mov = 0f;

        switch (estado)
        {
            case Estado.Caminando:
                Vector3 dir = destino - transform.position;
                dir.y = 0;

                if (dir.magnitude < distanciaLlegada)
                {
                    tramos++;
                    if (tramos >= tramosAntesDeAccion) IniciarAccion();
                    else NuevoDestino();
                    break;
                }

                tiempoEnTramo += Time.deltaTime;
                if (tiempoEnTramo > tiempoMaxTramo) { NuevoDestino(); break; }

                float avance = (transform.position - ultimaPosicion).magnitude / Mathf.Max(Time.deltaTime, 0.0001f);
                if (avance < minimoAvance) tiempoQuieto += Time.deltaTime;
                else tiempoQuieto = 0f;
                ultimaPosicion = transform.position;

                if (tiempoQuieto > tiempoSinAvanzar) { NuevoDestino(); break; }

                if (dir.sqrMagnitude > 0.0001f)
                {
                    Quaternion g = Quaternion.LookRotation(dir);
                    transform.rotation = Quaternion.Slerp(transform.rotation, g, velocidadGiro * Time.deltaTime);
                }
                mov = velocidad;
                Reproducir(estadoCaminar);
                break;

            case Estado.Rascando:
            case Estado.Durmiendo:
                temporizador -= Time.deltaTime;
                if (temporizador <= 0f) TerminarAccion();
                break;
        }

        // Mantiene los pasos sincronizados con la velocidad real (se puede ajustar en Play)
        if (animator != null)
            animator.speed = (animActual == estadoCaminar) ? velocidad / Mathf.Max(velocidadClip, 0.01f) : 1f;

        if (cc.isGrounded) velY = -1f;
        else velY += Physics.gravity.y * Time.deltaTime;
        cc.Move((transform.forward * mov + Vector3.up * velY) * Time.deltaTime);

        ActualizarSonido();
    }

    void ActualizarSonido()
    {
        if (fuenteAudio == null || jugador == null) return;

        float d = Vector3.Distance(transform.position, jugador.position);

        if (d <= distanciaSonido)
        {
            if (!fuenteAudio.isPlaying) fuenteAudio.Play();
        }
        else if (fuenteAudio.isPlaying)
        {
            fuenteAudio.Stop();
        }
    }

    void IniciarAccion()
    {
        tramos = 0;
        if (siguienteEsDormir)
        {
            estado = Estado.Durmiendo;
            temporizador = duracionDormir;
            Reproducir(estadoDormir);
        }
        else
        {
            estado = Estado.Rascando;
            temporizador = duracionRascar;
            Reproducir(estadoRascar);
        }
    }

    void TerminarAccion()
    {
        siguienteEsDormir = !siguienteEsDormir;
        estado = Estado.Caminando;
        NuevoDestino();
        Reproducir(estadoIdle);
    }

    void NuevoDestino()
    {
        tiempoEnTramo = 0f;
        tiempoQuieto = 0f;
        ultimaPosicion = transform.position;

        for (int i = 0; i < 10; i++)
        {
            Vector2 d = Random.insideUnitCircle.normalized;
            Vector3 c = transform.position + new Vector3(d.x, 0, d.y) * Random.Range(distanciaMin, distanciaMax);
            Vector3 delCentro = c - centro; delCentro.y = 0;
            if (delCentro.magnitude <= radioRango) { destino = c; return; }
        }
        destino = centro;
    }

    void OnControllerColliderHit(ControllerColliderHit hit)
    {
        if (estado == Estado.Caminando && hit.normal.y < 0.5f)
            NuevoDestino();
    }

    void Reproducir(string nombre)
    {
        if (animator == null || nombre == animActual) return;
        animActual = nombre;
        animator.CrossFadeInFixedTime(nombre, suavizado, 0);
    }

    void ComprobarEstado(string nombre)
    {
        if (!animator.HasState(0, Animator.StringToHash(nombre)))
            Debug.LogWarning("El Animator no tiene un estado llamado '" + nombre + "'. Revisa el nombre.", this);
    }

    void OnDrawGizmosSelected()
    {
        Vector3 c = Application.isPlaying ? centro :
            (centroRango != null ? centroRango.position : transform.position);
        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(c, radioRango);

        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, distanciaSonido);

        if (Application.isPlaying)
        {
            Gizmos.color = Color.red;
            Gizmos.DrawLine(transform.position, destino);
            Gizmos.DrawWireSphere(destino, 0.3f);
        }
    }
}