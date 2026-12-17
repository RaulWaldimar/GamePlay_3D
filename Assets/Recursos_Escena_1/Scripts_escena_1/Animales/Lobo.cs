using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
public class Lobo : MonoBehaviour, IDanable
{
    enum Estado { Merodeo, Persecucion, Ataque, Regreso, Herido, Muerto }

    [Header("Referencias")]
    public Transform objetivo;          // el caballero
    public Animator anim;

    [Header("Vida")]
    public int vidaMaxima = 100;
    public int vidaActual;

    [Header("Distancias")]
    public float radioMerodeo = 10f;
    public float radioAgro = 10f;
    public float radioLeash = 22f;
    public float rangoAtaque = 2.0f;

    [Header("Velocidades")]
    public float velCaminar = 1.5f;
    public float velGalope = 6f;

    [Header("Tiempos")]
    public Vector2 pausaMerodeo = new Vector2(2f, 6f);
    public float cooldownAtaque = 1.5f;
    public float duracionHerida = 0.5f;
    public Vector2 intervaloIdleVar = new Vector2(5f, 12f);

    [Header("Ataque")]
    public int dañoAtaque = 10;
    public float tiempoDañoEnAtaque = 0.4f;

    static readonly int pSpeed     = Animator.StringToHash("Speed");
    static readonly int pIdleVar   = Animator.StringToHash("IdleVar");
    static readonly int pIdleExtra = Animator.StringToHash("IdleExtra");
    static readonly int pAttack    = Animator.StringToHash("Attack");
    static readonly int pAttackVar = Animator.StringToHash("AttackVar");
    static readonly int pHit       = Animator.StringToHash("Hit");
    static readonly int pDead      = Animator.StringToHash("Dead");

    NavMeshAgent agent;
    personaje scriptJugador;
    Vector3 origen;
    Estado estado = Estado.Merodeo;
    float temporizador;
    float proximoAtaque;
    float finHerida;
    float proximoIdleVar;
    float tiempoDaño = -1f;
    bool tieneIdleVar, tieneIdleExtra, tieneAttack, tieneAttackVar, tieneHit, tieneDead, tieneSpeed;

    public bool EstaMuerto => estado == Estado.Muerto;

    void Start()
    {
        agent = GetComponent<NavMeshAgent>();
        if (anim == null) anim = GetComponentInChildren<Animator>();

        origen = transform.position;
        if (vidaMaxima <= 0) vidaMaxima = 100;
        vidaActual = vidaMaxima;
        agent.speed = velCaminar;
        temporizador = Random.Range(pausaMerodeo.x, pausaMerodeo.y);
        proximoIdleVar = Time.time + Random.Range(intervaloIdleVar.x, intervaloIdleVar.y);

        tieneSpeed     = CombateUtil.TieneParametro(anim, pSpeed);
        tieneIdleVar   = CombateUtil.TieneParametro(anim, pIdleVar);
        tieneIdleExtra = CombateUtil.TieneParametro(anim, pIdleExtra);
        tieneAttack    = CombateUtil.TieneParametro(anim, pAttack);
        tieneAttackVar = CombateUtil.TieneParametro(anim, pAttackVar);
        tieneHit       = CombateUtil.TieneParametro(anim, pHit);
        tieneDead      = CombateUtil.TieneParametro(anim, pDead);

        BuscarJugador();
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

        bool jugadorVivo = objetivo != null && (scriptJugador == null || !scriptJugador.muerto);
        if (objetivo != null)
            CombateUtil.MantenerDistanciaDelJugador(transform, objetivo, agent, null, 2.2f);

        float rangoEfectivo = Mathf.Max(rangoAtaque, 2.6f);
        float distObjetivo = jugadorVivo ? DistanciaHorizontal(transform.position, objetivo.position) : Mathf.Infinity;
        float distOrigenObjetivo = jugadorVivo ? DistanciaHorizontal(origen, objetivo.position) : Mathf.Infinity;

        switch (estado)
        {
            case Estado.Merodeo:
                Merodear();
                ActualizarIdleVariado();
                if (jugadorVivo && distObjetivo <= radioAgro && distOrigenObjetivo <= radioLeash)
                    IniciarPersecucion();
                break;

            case Estado.Persecucion:
                if (!jugadorVivo) { IniciarRegreso(); break; }
                if (agent.isOnNavMesh)
                {
                    agent.isStopped = false;
                    Vector3 destino = CombateUtil.PosicionCercaSinEncimarse(transform.position, objetivo.position, 2.35f);
                    agent.SetDestination(destino);
                }
                if (DistanciaHorizontal(transform.position, origen) > radioLeash || distOrigenObjetivo > radioLeash)
                    IniciarRegreso();
                else if (distObjetivo <= rangoEfectivo)
                    estado = Estado.Ataque;
                break;

            case Estado.Ataque:
                if (!jugadorVivo) { IniciarRegreso(); break; }
                if (agent.isOnNavMesh)
                {
                    agent.isStopped = true;
                    agent.velocity = Vector3.zero;
                }
                MirarA(objetivo.position);

                if (Time.time >= proximoAtaque)
                {
                    proximoAtaque = Time.time + cooldownAtaque;
                    if (tieneAttackVar) anim.SetInteger(pAttackVar, Random.Range(0, 2));
                    if (tieneAttack) anim.SetTrigger(pAttack);
                    tiempoDaño = Time.time + tiempoDañoEnAtaque;
                }

                if (tiempoDaño > 0f && Time.time >= tiempoDaño)
                {
                    tiempoDaño = -1f;
                    if (distObjetivo <= rangoEfectivo * 1.25f)
                        AplicarDañoAlObjetivo();
                }

                if (distObjetivo > rangoEfectivo * 1.25f)
                {
                    estado = Estado.Persecucion;
                    if (agent.isOnNavMesh) agent.isStopped = false;
                }
                break;

            case Estado.Regreso:
                if (agent.isOnNavMesh)
                {
                    agent.isStopped = false;
                    agent.speed = velGalope;
                    agent.SetDestination(origen);
                    if (!agent.pathPending && agent.remainingDistance <= 0.6f)
                    {
                        estado = Estado.Merodeo;
                        agent.speed = velCaminar;
                        temporizador = Random.Range(pausaMerodeo.x, pausaMerodeo.y);
                    }
                }
                else
                {
                    estado = Estado.Merodeo;
                }
                break;

            case Estado.Herido:
                if (agent.isOnNavMesh) agent.isStopped = true;
                if (Time.time >= finHerida)
                {
                    if (agent.isOnNavMesh) agent.isStopped = false;
                    if (jugadorVivo) IniciarPersecucion();
                    else estado = Estado.Merodeo;
                }
                break;
        }

        if (tieneSpeed)
            anim.SetFloat(pSpeed, agent.velocity.magnitude, 0.1f, Time.deltaTime);
    }

    static float DistanciaHorizontal(Vector3 a, Vector3 b)
    {
        a.y = 0f; b.y = 0f;
        return Vector3.Distance(a, b);
    }

    void IniciarPersecucion()
    {
        estado = Estado.Persecucion;
        agent.speed = velGalope;
        if (tieneIdleExtra) anim.SetBool(pIdleExtra, false);
    }

    void IniciarRegreso()
    {
        estado = Estado.Regreso;
        tiempoDaño = -1f;
        agent.speed = velGalope;
        if (agent.isOnNavMesh)
        {
            agent.isStopped = false;
            agent.SetDestination(origen);
        }
    }

    void AplicarDañoAlObjetivo()
    {
        if (scriptJugador != null && !scriptJugador.muerto)
            scriptJugador.RecibirDano(dañoAtaque);
    }

    public void RecibirDano(int cantidad)
    {
        RecibirDaño(cantidad);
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

        if (tieneHit) anim.SetTrigger(pHit);
        estado = Estado.Herido;
        finHerida = Time.time + duracionHerida;
        tiempoDaño = -1f;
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
            CombateUtil.PrepararAnimatorParaMuerte(anim);
            anim.SetBool(pDead, true);
            Destroy(gameObject, 5f);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    void ActualizarIdleVariado()
    {
        if (!tieneIdleExtra) return;
        bool quieto = agent.velocity.sqrMagnitude < 0.01f;

        if (!quieto)
        {
            anim.SetBool(pIdleExtra, false);
            proximoIdleVar = Time.time + Random.Range(intervaloIdleVar.x, intervaloIdleVar.y);
            return;
        }

        if (Time.time >= proximoIdleVar)
        {
            if (tieneIdleVar) anim.SetInteger(pIdleVar, Random.Range(1, 4));
            anim.SetBool(pIdleExtra, true);
            proximoIdleVar = Time.time + Random.Range(intervaloIdleVar.x, intervaloIdleVar.y);
            Invoke(nameof(ApagarIdleExtra), 0.2f);
        }
    }

    void ApagarIdleExtra()
    {
        if (tieneIdleExtra) anim.SetBool(pIdleExtra, false);
    }

    void Merodear()
    {
        if (!agent.isOnNavMesh) return;
        agent.isStopped = false;
        bool llego = !agent.pathPending && agent.remainingDistance <= agent.stoppingDistance + 0.2f;
        if (llego)
        {
            temporizador -= Time.deltaTime;
            if (temporizador <= 0f)
            {
                Vector3 punto = origen + Random.insideUnitSphere * radioMerodeo;
                if (NavMesh.SamplePosition(punto, out NavMeshHit hit, 4f, NavMesh.AllAreas))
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
