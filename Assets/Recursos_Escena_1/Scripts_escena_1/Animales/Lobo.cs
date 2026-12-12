using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
public class Lobo : MonoBehaviour
{
    enum Estado { Merodeo, Persecucion, Ataque, Regreso, Herido, Muerto }

    [Header("Referencias")]
    public Transform objetivo;          // el caballero
    public Animator anim;

    [Header("Vida")]
    public int vidaMaxima = 50;
    public int vidaActual;

    [Header("Distancias")]
    public float radioMerodeo = 10f;
    public float radioAgro = 8f;
    public float radioLeash = 20f;
    public float rangoAtaque = 1.8f;

    [Header("Velocidades")]
    public float velCaminar = 1.5f;
    public float velGalope = 6f;

    [Header("Tiempos")]
    public Vector2 pausaMerodeo = new Vector2(2f, 6f);
    public float cooldownAtaque = 1.5f;
    public float duracionHerida = 0.8f;
    public Vector2 intervaloIdleVar = new Vector2(5f, 12f);

    [Header("Ataque")]
    public int dañoAtaque = 10;
    public float tiempoDañoEnAtaque = 0.4f;   // segundos tras iniciar la animación

    // Hashes del Animator
    static readonly int pSpeed     = Animator.StringToHash("Speed");
    static readonly int pIdleVar   = Animator.StringToHash("IdleVar");
    static readonly int pIdleExtra = Animator.StringToHash("IdleExtra");
    static readonly int pAttack    = Animator.StringToHash("Attack");
    static readonly int pAttackVar = Animator.StringToHash("AttackVar");
    static readonly int pHit       = Animator.StringToHash("Hit");
    static readonly int pDead      = Animator.StringToHash("Dead");

    NavMeshAgent agent;
    Vector3 origen;
    Estado estado = Estado.Merodeo;
    float temporizador;
    float proximoAtaque;
    float finHerida;
    float proximoIdleVar;
    float tiempoDaño = -1f;     // momento en que se aplica el daño del ataque en curso

    void Start()
    {
        agent = GetComponent<NavMeshAgent>();
        if (anim == null) anim = GetComponentInChildren<Animator>();
        origen = transform.position;
        vidaActual = vidaMaxima;
        agent.speed = velCaminar;
        temporizador = Random.Range(pausaMerodeo.x, pausaMerodeo.y);
        proximoIdleVar = Time.time + Random.Range(intervaloIdleVar.x, intervaloIdleVar.y);
    }

    void Update()
    {
        if (estado == Estado.Muerto) return;

        float distObjetivo = objetivo ? Vector3.Distance(transform.position, objetivo.position) : Mathf.Infinity;
        float distOrigenObjetivo = objetivo ? Vector3.Distance(origen, objetivo.position) : Mathf.Infinity;

        switch (estado)
        {
            case Estado.Merodeo:
                Merodear();
                ActualizarIdleVariado();
                if (distObjetivo <= radioAgro && distOrigenObjetivo <= radioLeash)
                    IniciarPersecucion();
                break;

            case Estado.Persecucion:
                if (objetivo == null) { IniciarRegreso(); break; }
                agent.isStopped = false;
                agent.SetDestination(objetivo.position);
                if (Vector3.Distance(transform.position, origen) > radioLeash || distOrigenObjetivo > radioLeash)
                    IniciarRegreso();
                else if (distObjetivo <= rangoAtaque)
                    estado = Estado.Ataque;
                break;

            case Estado.Ataque:
                if (objetivo == null) { IniciarRegreso(); break; }
                agent.isStopped = true;
                MirarA(objetivo.position);

                if (Time.time >= proximoAtaque)
                {
                    proximoAtaque = Time.time + cooldownAtaque;
                    anim.SetInteger(pAttackVar, Random.Range(0, 2));   // var_0 o var_1
                    anim.SetTrigger(pAttack);
                    tiempoDaño = Time.time + tiempoDañoEnAtaque;
                }

                // Aplicar daño a mitad de la animación
                if (tiempoDaño > 0f && Time.time >= tiempoDaño)
                {
                    tiempoDaño = -1f;
                    if (distObjetivo <= rangoAtaque * 1.3f)
                        AplicarDañoAlObjetivo();
                }

                if (distObjetivo > rangoAtaque * 1.3f) estado = Estado.Persecucion;
                break;

            case Estado.Regreso:
                agent.isStopped = false;
                agent.speed = velGalope;
                agent.SetDestination(origen);
                if (!agent.pathPending && agent.remainingDistance <= 0.5f)
                {
                    estado = Estado.Merodeo;
                    agent.speed = velCaminar;
                    temporizador = Random.Range(pausaMerodeo.x, pausaMerodeo.y);
                }
                break;

            case Estado.Herido:
                agent.isStopped = true;
                if (Time.time >= finHerida)
                {
                    agent.isStopped = false;
                    IniciarPersecucion();
                }
                break;
        }

        // Una sola variable controla Idle / Walk / Run
        anim.SetFloat(pSpeed, agent.velocity.magnitude, 0.1f, Time.deltaTime);
    }

    // ---------- Transiciones de estado ----------

    void IniciarPersecucion()
    {
        estado = Estado.Persecucion;
        agent.speed = velGalope;
        anim.SetBool(pIdleExtra, false);
    }

    void IniciarRegreso()
    {
        estado = Estado.Regreso;
        agent.speed = velGalope;
        agent.SetDestination(origen);
    }

    // ---------- Combate ----------

    void AplicarDañoAlObjetivo()
    {
        // Cambia "Caballero" por el nombre real del script de vida de tu personaje
        // var vida = objetivo.GetComponent<Caballero>();
        // if (vida != null) vida.RecibirDaño(dañoAtaque);
        Debug.Log("Lobo golpea al caballero: " + dañoAtaque);
    }

    public void RecibirDaño(int cantidad)
    {
        if (estado == Estado.Muerto) return;

        vidaActual -= cantidad;
        if (vidaActual <= 0)
        {
            Morir();
            return;
        }

        anim.SetTrigger(pHit);
        estado = Estado.Herido;
        finHerida = Time.time + duracionHerida;
        tiempoDaño = -1f;   // cancela el golpe en curso
    }

    void Morir()
    {
        estado = Estado.Muerto;
        agent.isStopped = true;
        agent.enabled = false;
        anim.SetBool(pDead, true);
        // Opcional: desactivar collider y destruir el cuerpo después
        // GetComponent<Collider>().enabled = false;
        // Destroy(gameObject, 10f);
    }

    // ---------- Idle variado ----------

    void ActualizarIdleVariado()
    {
        bool quieto = agent.velocity.sqrMagnitude < 0.01f;

        if (!quieto)
        {
            anim.SetBool(pIdleExtra, false);
            proximoIdleVar = Time.time + Random.Range(intervaloIdleVar.x, intervaloIdleVar.y);
            return;
        }

        if (Time.time >= proximoIdleVar)
        {
            anim.SetInteger(pIdleVar, Random.Range(1, 4));   // Idle_Var1..3
            anim.SetBool(pIdleExtra, true);
            proximoIdleVar = Time.time + Random.Range(intervaloIdleVar.x, intervaloIdleVar.y);
            Invoke(nameof(ApagarIdleExtra), 0.2f);
        }
    }

    void ApagarIdleExtra() => anim.SetBool(pIdleExtra, false);

    // ---------- Movimiento ----------

    void Merodear()
    {
        agent.isStopped = false;
        bool llego = !agent.pathPending && agent.remainingDistance <= agent.stoppingDistance + 0.2f;
        if (llego)
        {
            temporizador -= Time.deltaTime;
            if (temporizador <= 0f)
            {
                Vector3 punto = origen + Random.insideUnitSphere * radioMerodeo;
                if (NavMesh.SamplePosition(punto, out NavMeshHit hit, 3f, NavMesh.AllAreas))
                    agent.SetDestination(hit.position);
                temporizador = Random.Range(pausaMerodeo.x, pausaMerodeo.y);
            }
        }
    }

    void MirarA(Vector3 pos)
    {
        Vector3 dir = pos - transform.position; dir.y = 0;
        if (dir.sqrMagnitude > 0.01f)
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), 10f * Time.deltaTime);
    }

    void OnDrawGizmosSelected()
    {
        Vector3 o = Application.isPlaying ? origen : transform.position;
        Gizmos.color = Color.green;  Gizmos.DrawWireSphere(o, radioMerodeo);
        Gizmos.color = Color.yellow; Gizmos.DrawWireSphere(transform.position, radioAgro);
        Gizmos.color = Color.red;    Gizmos.DrawWireSphere(o, radioLeash);
    }
}