using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
public class EsqueletoPatrulla : MonoBehaviour, IDanable
{
    enum Estado { Patrulla, Persecucion, Ataque, Regreso, Muerto }

    [Header("Referencias")]
    public Animator animator;
    [Tooltip("El caballero. Si está vacío, busca el objeto con tag Player")]
    public Transform objetivo;

    [Header("Zona de patrulla")]
    public float radioPatrulla = 12f;
    public float distanciaMinima = 4f;

    [Header("Movimiento")]
    public float velocidadCaminar = 1.2f;
    public float velocidadCorrer = 4f;

    [Header("Animación")]
    public float suavizadoSpeed = 0.05f;

    [Header("Pausas (idle)")]
    public float pausaMin = 3f;
    public float pausaMax = 8f;
    [Range(0f, 1f)] public float probabilidadVariacion = 0.5f;
    public int cantidadVariaciones = 3;
    public string estadoIdle = "Idle";

    [Header("Combate (estilo WoW)")]
    public float radioAggro = 10f;
    public float radioLeash = 25f;
    public float rangoAtaque = 2.0f;
    public float cooldownAtaque = 2f;
    public int cantidadAtaques = 2;
    public float danio = 10f;
    public float vida = 100f;

    NavMeshAgent agent;
    personaje scriptJugador;
    Estado estado = Estado.Patrulla;
    Vector3 origen;
    bool pausando;
    float timerPausa, timerVariacion, timerAtaque;
    bool variacionHecha;
    bool tieneSpeed, tieneIdleVar, tieneIdleExtra, tieneAttack, tieneAttackVar, tieneDead, tieneHit;

    public bool EstaMuerto => estado == Estado.Muerto;

    void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        if (animator == null) animator = GetComponentInChildren<Animator>();
    }

    void Start()
    {
        origen = transform.position;
        if (vida <= 0f) vida = 100f;
        agent.speed = velocidadCaminar;

        tieneSpeed     = CombateUtil.TieneParametro(animator, "Speed");
        tieneIdleVar   = CombateUtil.TieneParametro(animator, "IdleVar");
        tieneIdleExtra = CombateUtil.TieneParametro(animator, "IdleExtra");
        tieneAttack    = CombateUtil.TieneParametro(animator, "Attack");
        tieneAttackVar = CombateUtil.TieneParametro(animator, "AttackVar");
        tieneDead      = CombateUtil.TieneParametro(animator, "Dead");
        tieneHit       = CombateUtil.TieneParametro(animator, "Hit");

        BuscarJugador();
        IniciarPausa();
    }

    void BuscarJugador()
    {
        if (scriptJugador == null)
        {
            scriptJugador = objetivo != null
                ? objetivo.GetComponentInParent<personaje>()
                : CombateUtil.BuscarJugador();
        }
        if (scriptJugador != null)
        {
            objetivo = scriptJugador.transform;
            CombateUtil.IgnorarColisionConJugador(gameObject, objetivo);
        }
    }

    void Update()
    {
        if (estado == Estado.Muerto) return;
        if (objetivo == null || scriptJugador == null) BuscarJugador();
        if (objetivo != null)
            CombateUtil.MantenerDistanciaDelJugador(transform, objetivo, agent, null, 1.8f);

        float velocidad = (pausando || estado == Estado.Ataque)
            ? agent.velocity.magnitude
            : Mathf.Max(agent.velocity.magnitude, agent.desiredVelocity.magnitude);
        if (tieneSpeed)
            animator.SetFloat("Speed", velocidad, suavizadoSpeed, Time.deltaTime);

        switch (estado)
        {
            case Estado.Patrulla:    UpdatePatrulla();    break;
            case Estado.Persecucion: UpdatePersecucion(); break;
            case Estado.Ataque:      UpdateAtaque();      break;
            case Estado.Regreso:     UpdateRegreso();     break;
        }
    }

    void UpdatePatrulla()
    {
        if (CaballeroEnAggro()) { Enganchar(); return; }

        if (pausando)
        {
            timerPausa -= Time.deltaTime;
            timerVariacion -= Time.deltaTime;

            if (!variacionHecha && timerVariacion <= 0f)
            {
                variacionHecha = true;
                if (tieneIdleExtra && Random.value < probabilidadVariacion &&
                    CombateUtil.AnimatorListo(animator) &&
                    animator.GetCurrentAnimatorStateInfo(0).IsName(estadoIdle))
                {
                    if (tieneIdleVar) animator.SetInteger("IdleVar", Random.Range(1, cantidadVariaciones + 1));
                    animator.SetTrigger("IdleExtra");
                }
            }
            if (timerPausa <= 0f) ElegirDestino();
        }
        else if (agent.isOnNavMesh && !agent.pathPending && agent.remainingDistance <= agent.stoppingDistance + 0.2f)
        {
            IniciarPausa();
        }
    }

    void UpdatePersecucion()
    {
        if (!JugadorVivo()) { Regresar(); return; }

        if (Distancia(transform.position, origen) > radioLeash ||
            Distancia(transform.position, objetivo.position) > radioAggro * 2.5f)
        {
            Regresar();
            return;
        }

        float rangoEfectivo = Mathf.Max(rangoAtaque, 2.2f);
        if (agent.isOnNavMesh)
        {
            agent.isStopped = false;
            Vector3 destino = CombateUtil.PosicionCercaSinEncimarse(transform.position, objetivo.position, 1.95f);
            agent.SetDestination(destino);
        }

        if (Distancia(transform.position, objetivo.position) <= rangoEfectivo)
        {
            estado = Estado.Ataque;
            if (agent.isOnNavMesh)
            {
                agent.isStopped = true;
                agent.velocity = Vector3.zero;
            }
            timerAtaque = 0.25f;
        }
    }

    void UpdateAtaque()
    {
        if (!JugadorVivo()) { Regresar(); return; }

        if (agent.isOnNavMesh)
        {
            agent.isStopped = true;
            agent.velocity = Vector3.zero;
        }

        Vector3 dir = objetivo.position - transform.position; dir.y = 0f;
        if (dir.sqrMagnitude > 0.01f)
            transform.rotation = Quaternion.Slerp(transform.rotation,
                Quaternion.LookRotation(dir), 10f * Time.deltaTime);

        float rangoEfectivo = Mathf.Max(rangoAtaque, 2.2f);
        float d = Distancia(transform.position, objetivo.position);

        if (d > rangoEfectivo + 0.5f && timerAtaque <= 0f)
        {
            estado = Estado.Persecucion;
            agent.speed = velocidadCorrer;
            if (agent.isOnNavMesh) agent.isStopped = false;
            return;
        }

        timerAtaque -= Time.deltaTime;
        if (timerAtaque <= 0f && d <= rangoEfectivo + 0.5f)
        {
            if (tieneAttackVar) animator.SetInteger("AttackVar", Random.Range(1, cantidadAtaques + 1));
            if (tieneAttack) animator.SetTrigger("Attack");
            timerAtaque = cooldownAtaque;
            Invoke(nameof(Golpe), 0.45f);
        }
    }

    void Golpe()
    {
        if (estado != Estado.Ataque || !JugadorVivo()) return;
        float rangoEfectivo = Mathf.Max(rangoAtaque, 2.2f);
        if (Distancia(transform.position, objetivo.position) > rangoEfectivo + 0.7f) return;

        if (scriptJugador != null)
            scriptJugador.RecibirDano(Mathf.RoundToInt(danio));
    }

    void Regresar()
    {
        estado = Estado.Regreso;
        CancelInvoke(nameof(Golpe));
        if (tieneAttack) animator.ResetTrigger("Attack");
        agent.speed = velocidadCorrer;
        if (agent.isOnNavMesh)
        {
            agent.isStopped = false;
            agent.SetDestination(origen);
        }
    }

    void UpdateRegreso()
    {
        if (!agent.isOnNavMesh || (!agent.pathPending && agent.remainingDistance <= agent.stoppingDistance + 0.3f))
        {
            estado = Estado.Patrulla;
            agent.speed = velocidadCaminar;
            vida = 100f;
            IniciarPausa();
        }
    }

    public void RecibirDano(int cantidad)
    {
        RecibirDanio(cantidad);
    }

    public void RecibirDanio(float cantidad)
    {
        if (estado == Estado.Muerto) return;
        vida -= cantidad;
        if (vida <= 0f) { Morir(); return; }
        if (tieneHit) animator.SetTrigger("Hit");
        if (estado == Estado.Patrulla || estado == Estado.Regreso) Enganchar();
    }

    void Morir()
    {
        estado = Estado.Muerto;
        CancelInvoke();
        if (agent.isOnNavMesh)
        {
            agent.ResetPath();
            agent.isStopped = true;
        }
        agent.enabled = false;
        foreach (Collider c in GetComponentsInChildren<Collider>()) c.enabled = false;

        if (tieneDead)
        {
            CombateUtil.PrepararAnimatorParaMuerte(animator);
            animator.SetBool("Dead", true);
            Destroy(gameObject, 5f);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    bool JugadorVivo()
    {
        return objetivo != null && (scriptJugador == null || !scriptJugador.muerto);
    }

    void Enganchar()
    {
        estado = Estado.Persecucion;
        pausando = false;
        if (tieneIdleExtra) animator.ResetTrigger("IdleExtra");
        agent.speed = velocidadCorrer;
        if (agent.isOnNavMesh) agent.isStopped = false;
    }

    bool CaballeroEnAggro()
    {
        return JugadorVivo() &&
               Distancia(transform.position, objetivo.position) <= radioAggro &&
               Distancia(objetivo.position, origen) <= radioLeash;
    }

    static float Distancia(Vector3 a, Vector3 b)
    {
        a.y = 0f; b.y = 0f;
        return Vector3.Distance(a, b);
    }

    void IniciarPausa()
    {
        pausando = true;
        if (agent.isOnNavMesh) agent.isStopped = true;
        timerPausa = Random.Range(pausaMin, pausaMax);
        timerVariacion = Random.Range(1f, Mathf.Max(1.1f, timerPausa - 1f));
        variacionHecha = false;
    }

    void ElegirDestino()
    {
        if (!agent.isOnNavMesh) return;
        for (int i = 0; i < 10; i++)
        {
            Vector2 c = Random.insideUnitCircle * radioPatrulla;
            Vector3 punto = origen + new Vector3(c.x, 0f, c.y);

            if (NavMesh.SamplePosition(punto, out NavMeshHit hit, 4f, NavMesh.AllAreas) &&
                Vector3.Distance(transform.position, hit.position) >= distanciaMinima)
            {
                pausando = false;
                agent.isStopped = false;
                agent.SetDestination(hit.position);
                return;
            }
        }
        IniciarPausa();
    }

    void OnDrawGizmosSelected()
    {
        Vector3 centro = Application.isPlaying ? origen : transform.position;
        Gizmos.color = Color.yellow; Gizmos.DrawWireSphere(centro, radioPatrulla);
        Gizmos.color = Color.red;    Gizmos.DrawWireSphere(transform.position, radioAggro);
        Gizmos.color = Color.cyan;   Gizmos.DrawWireSphere(centro, radioLeash);
    }
}
