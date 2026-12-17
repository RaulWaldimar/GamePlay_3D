using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class EnemigoEsqueleto : MonoBehaviour, IDanable
{
    [Header("Estadísticas")]
    public int vida = 30;
    public int dano = 8;

    [Header("Deambular")]
    public float velocidadCaminar = 1f;
    public float tiempoCambioRutina = 4f;
    public float velocidadGiroDeambular = 90f;

    [Header("Detección")]
    public float rangoVision = 10f;
    public float anguloVision = 120f;
    public float alturaOjos = 1.5f;
    public LayerMask capasObstaculos = ~0;
    public float tiempoMemoria = 3f;

    [Header("Provocación")]
    public float tiempoProvocacion = 2.5f;   // lo que dura el choque de espada y escudo

    [Header("Sonido de provocación")]
    public AudioSource fuenteSonido;
    public AudioClip sonidoProvocar;
    public float retrasoSonido = 1f;   // ya no se usa, el sonido sale por Animation Event

    [Header("Persecución y ataque")]
    public float velocidadPerseguir = 3f;
    public float velocidadGiro = 180f;
    public float distanciaAtaque = 1.8f;
    public float tiempoEntreAtaques = 2f;

    [Header("Corrección de modelo")]
    public float giroModeloY = 180;           // prueba 180 si camina hacia atrás

    [Header("Físicas")]
    public float gravedad = -20f;

    CharacterController cc;
    Animator ani;
    Transform objetivo;
    personaje scriptJugador;

    float cronometro;
    int rutina;
    Quaternion anguloDeseado;
    float proximoAtaque;
    float ultimaVezVisto = -100f;
    float velocidadVertical;
    float velocidadActual;
    bool muerto;
    bool yaProvoco;
    float finProvocacion;

    public bool EstaMuerto => muerto;

    bool AnimatorListo()
    {
        return ani != null && ani.isActiveAndEnabled && ani.runtimeAnimatorController != null;
    }

    void Start()
    {
        cc = GetComponent<CharacterController>();
        ani = GetComponentInChildren<Animator>();

        scriptJugador = CombateUtil.BuscarJugador();
        if (scriptJugador != null)
        {
            objetivo = scriptJugador.transform;
            CombateUtil.IgnorarColisionConJugador(gameObject, objetivo);
        }

        anguloDeseado = transform.rotation;
    }

    void Update()
    {
        if (muerto) return;

        if (objetivo != null)
            CombateUtil.MantenerDistanciaDelJugador(transform, objetivo, null, cc, 1.8f);

        bool ve = VeAlPersonaje();
        if (ve) ultimaVezVisto = Time.time;

        bool persiguiendo = Time.time - ultimaVezVisto <= tiempoMemoria;
        if (scriptJugador != null && scriptJugador.muerto) persiguiendo = false;

        if (persiguiendo && objetivo != null)
        {
            // Primera vez que te ve: provoca
            if (!yaProvoco)
            {
                yaProvoco = true;
                finProvocacion = Time.time + tiempoProvocacion;
                if (AnimatorListo()) ani.SetTrigger("provocar");
            }

            if (Time.time < finProvocacion)
                Provocando();
            else
                PerseguirOAtacar();
        }
        else
        {
            yaProvoco = false;   // la próxima vez que te vea, provoca otra vez
            Deambular();
        }

        if (AnimatorListo())
            ani.SetFloat("Velocidad", velocidadActual, 0.1f, Time.deltaTime);
    }

    // ---------- SONIDO (lo llama el Animation Event del clip Skeleton_cast) ----------
    public void SonidoProvocar()
    {
        if (fuenteSonido != null && sonidoProvocar != null)
        {
            fuenteSonido.pitch = Random.Range(1f, 1.2f);
            fuenteSonido.PlayOneShot(sonidoProvocar);
        }
    }

    // ---------- VISIÓN ----------
    bool VeAlPersonaje()
    {
        if (objetivo == null) return false;

        Vector3 origen = transform.position + Vector3.up * alturaOjos;
        Vector3 destino = objetivo.position + Vector3.up * 1f;
        Vector3 direccion = destino - origen;

        if (direccion.magnitude > rangoVision) return false;

        Vector3 planoDir = new Vector3(direccion.x, 0, direccion.z);
        if (Vector3.Angle(DireccionFrente(), planoDir) > anguloVision / 2f) return false;

        if (Physics.Raycast(origen, direccion.normalized, out RaycastHit hit, rangoVision,
                            capasObstaculos, QueryTriggerInteraction.Ignore))
        {
            return hit.collider.GetComponentInParent<personaje>() != null;
        }
        return false;
    }

    // ---------- PROVOCAR ----------
    void Provocando()
    {
        Vector3 dir = objetivo.position - transform.position;
        dir.y = 0;
        Girar(dir, velocidadGiro);

        velocidadActual = 0f;
        AplicarGravedad(Vector3.zero);
    }

    // ---------- PERSEGUIR / ATACAR ----------
    void PerseguirOAtacar()
    {
        Vector3 dir = objetivo.position - transform.position;
        dir.y = 0;
        float dist = dir.magnitude;

        Girar(dir, velocidadGiro);

        float rangoEfectivo = Mathf.Max(distanciaAtaque, 2.2f);
        if (dist <= rangoEfectivo)
        {
            velocidadActual = 0f;
            AplicarGravedad(Vector3.zero);

            if (Time.time >= proximoAtaque)
            {
                proximoAtaque = Time.time + tiempoEntreAtaques;
                if (AnimatorListo()) ani.SetTrigger("atacar");
                if (scriptJugador != null) scriptJugador.RecibirDano(dano);
            }
        }
        else
        {
            velocidadActual = velocidadPerseguir;
            AplicarGravedad(DireccionFrente() * velocidadPerseguir);
        }
    }

    // ---------- DEAMBULAR ----------
    void Deambular()
    {
        cronometro += Time.deltaTime;
        if (cronometro >= tiempoCambioRutina)
        {
            rutina = Random.Range(0, 2);   // 0 = quieto, 1 = caminar
            cronometro = 0;
            if (rutina == 1)
                anguloDeseado = Quaternion.Euler(0, Random.Range(0f, 360f), 0);
        }

        if (rutina == 0)
        {
            velocidadActual = 0f;
            AplicarGravedad(Vector3.zero);
        }
        else
        {
            transform.rotation = Quaternion.RotateTowards(transform.rotation, anguloDeseado,
                                                          velocidadGiroDeambular * Time.deltaTime);
            velocidadActual = velocidadCaminar;
            AplicarGravedad(DireccionFrente() * velocidadCaminar);
        }
    }

    // ---------- UTILIDADES ----------
    Vector3 DireccionFrente()
    {
        return Quaternion.Euler(0, giroModeloY, 0) * transform.forward;
    }

    void Girar(Vector3 direccion, float velocidad)
    {
        if (direccion.sqrMagnitude < 0.001f) return;
        Quaternion rot = Quaternion.LookRotation(direccion) * Quaternion.Euler(0, -giroModeloY, 0);
        transform.rotation = Quaternion.RotateTowards(transform.rotation, rot, velocidad * Time.deltaTime);
    }

    void AplicarGravedad(Vector3 movimientoHorizontal)
    {
        if (cc.isGrounded && velocidadVertical < 0) velocidadVertical = -2f;
        velocidadVertical += gravedad * Time.deltaTime;

        Vector3 total = movimientoHorizontal;
        total.y = velocidadVertical;
        cc.Move(total * Time.deltaTime);
    }

    // ---------- DAÑO Y MUERTE ----------
    public void RecibirDano(int cantidad)
    {
        if (muerto) return;
        vida -= cantidad;

        if (vida <= 0)
        {
            muerto = true;
            velocidadActual = 0f;
            cc.enabled = false;
            foreach (Collider c in GetComponentsInChildren<Collider>()) c.enabled = false;
            if (CombateUtil.TieneParametro(ani, "morir"))
            {
                CombateUtil.PrepararAnimatorParaMuerte(ani);
                ani.SetTrigger("morir");
                Destroy(gameObject, 5f);
            }
            else
            {
                Destroy(gameObject);
            }
        }
        else if (AnimatorListo())
        {
            ani.SetTrigger("dano");
        }
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, rangoVision);

        Vector3 frente = DireccionFrente();
        Vector3 izq = Quaternion.Euler(0, -anguloVision / 2f, 0) * frente * rangoVision;
        Vector3 der = Quaternion.Euler(0, anguloVision / 2f, 0) * frente * rangoVision;
        Gizmos.color = Color.red;
        Gizmos.DrawRay(transform.position, izq);
        Gizmos.DrawRay(transform.position, der);
    }
}