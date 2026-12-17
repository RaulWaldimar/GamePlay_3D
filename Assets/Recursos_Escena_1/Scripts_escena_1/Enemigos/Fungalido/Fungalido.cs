using UnityEngine;
using UnityEngine.AI;

public class Fungalido : MonoBehaviour, IDanable
{
    [Header("Rangos")]
    public float rangoDeteccion = 12f;
    public float rangoAtaque = 2f;
    public float rangoLeash = 25f;

    [Header("Patrulla")]
    public float radioPatrulla = 10f;
    public float esperaMin = 3f, esperaMax = 7f;
    public float velCaminar = 1.5f, velCorrer = 4f;

    [Header("Combate")]
    public int vida = 100;
    public int danio = 10;
    public float cooldownAtaque = 1.5f;
    public float delayGolpe = 0.4f;

    NavMeshAgent agent;
    Animator anim;
    Transform jugador;
    personaje scriptJugador;
    Vector3 spawn;
    float esperaHasta, proximoAtaque, proximoIdleExtra;
    bool muerto, enCombate, volviendo;
    bool tieneSpeed, tieneIdleExtra, tieneAttack, tieneAttackVar, tieneHit, tieneDead;

    public bool EstaMuerto => muerto;

    void Start()
    {
        agent = GetComponent<NavMeshAgent>();
        anim = GetComponentInChildren<Animator>();
        spawn = transform.position;
        if (vida <= 0) vida = 100;

        tieneSpeed     = CombateUtil.TieneParametro(anim, "Speed");
        tieneIdleExtra = CombateUtil.TieneParametro(anim, "IdleExtra");
        tieneAttack    = CombateUtil.TieneParametro(anim, "Attack");
        tieneAttackVar = CombateUtil.TieneParametro(anim, "AttackVar");
        tieneHit       = CombateUtil.TieneParametro(anim, "Hit");
        tieneDead      = CombateUtil.TieneParametro(anim, "Dead");

        BuscarJugador();
        proximoIdleExtra = Time.time + Random.Range(6f, 12f);
    }

    void BuscarJugador()
    {
        if (scriptJugador == null) scriptJugador = CombateUtil.BuscarJugador();
        if (scriptJugador != null)
        {
            jugador = scriptJugador.transform;
            CombateUtil.IgnorarColisionConJugador(gameObject, jugador);
        }
    }

    void Update()
    {
        if (muerto) return;
        if (jugador == null || scriptJugador == null) BuscarJugador();

        bool jugadorVivo = jugador != null && (scriptJugador == null || !scriptJugador.muerto);
        if (jugador != null)
            CombateUtil.MantenerDistanciaDelJugador(transform, jugador, agent, null, 1.8f);

        float rangoEfectivo = Mathf.Max(rangoAtaque, 2.2f);
        float distJ = jugadorVivo ? DistanciaHorizontal(transform.position, jugador.position) : Mathf.Infinity;
        float distSpawn = DistanciaHorizontal(transform.position, spawn);

        if (!jugadorVivo && enCombate)
        {
            enCombate = false;
            volviendo = true;
        }

        if (volviendo)
        {
            if (agent.isOnNavMesh)
            {
                agent.isStopped = false;
                agent.speed = velCorrer;
                agent.SetDestination(spawn);
            }
            if (distSpawn < 1.2f) { volviendo = false; enCombate = false; vida = 100; }
        }
        else if (jugadorVivo && (enCombate || distJ < rangoDeteccion))
        {
            enCombate = true;
            if (distSpawn > rangoLeash || distJ > rangoDeteccion * 2f)
            {
                volviendo = true;
            }
            else if (distJ <= rangoEfectivo)
            {
                if (agent.isOnNavMesh)
                {
                    agent.isStopped = true;
                    agent.velocity = Vector3.zero;
                }
                Vector3 dir = jugador.position - transform.position; dir.y = 0;
                if (dir.sqrMagnitude > 0.001f)
                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), 10f * Time.deltaTime);
                if (Time.time >= proximoAtaque)
                {
                    proximoAtaque = Time.time + cooldownAtaque;
                    if (tieneAttackVar) anim.SetInteger("AttackVar", Random.Range(0, 2));
                    if (tieneAttack) anim.SetTrigger("Attack");
                    Invoke(nameof(AplicarDanio), delayGolpe);
                }
            }
            else
            {
                if (agent.isOnNavMesh)
                {
                    agent.isStopped = false;
                    agent.speed = velCorrer;
                    Vector3 destino = CombateUtil.PosicionCercaSinEncimarse(transform.position, jugador.position, 1.95f);
                    agent.SetDestination(destino);
                }
            }
        }
        else
        {
            if (agent.isOnNavMesh)
            {
                agent.isStopped = false;
                agent.speed = velCaminar;
                Patrullar();
            }
        }

        if (tieneSpeed)
            anim.SetFloat("Speed", agent.velocity.magnitude, 0.1f, Time.deltaTime);

        if (tieneIdleExtra && agent.velocity.magnitude < 0.1f && Time.time > proximoIdleExtra)
        {
            anim.SetTrigger("IdleExtra");
            proximoIdleExtra = Time.time + Random.Range(8f, 15f);
        }
    }

    static float DistanciaHorizontal(Vector3 a, Vector3 b)
    {
        a.y = 0f; b.y = 0f;
        return Vector3.Distance(a, b);
    }

    void Patrullar()
    {
        if (!agent.isOnNavMesh || agent.pathPending || agent.remainingDistance > 0.5f) return;
        if (esperaHasta == 0) esperaHasta = Time.time + Random.Range(esperaMin, esperaMax);
        if (Time.time < esperaHasta) return;
        esperaHasta = 0;

        var filtro = new NavMeshQueryFilter
        {
            agentTypeID = agent.agentTypeID,
            areaMask = NavMesh.AllAreas
        };

        Vector3 punto = spawn + Random.insideUnitSphere * radioPatrulla;
        if (NavMesh.SamplePosition(punto, out NavMeshHit hit, 6f, filtro))
            agent.SetDestination(hit.position);
    }

    void AplicarDanio()
    {
        if (muerto || jugador == null || scriptJugador == null || scriptJugador.muerto) return;
        float rangoEfectivo = Mathf.Max(rangoAtaque, 2.2f);
        if (DistanciaHorizontal(transform.position, jugador.position) <= rangoEfectivo + 0.7f)
            scriptJugador.RecibirDano(danio);
    }

    public void RecibirDano(int cantidad)
    {
        RecibirDanio(cantidad);
    }

    public void RecibirDanio(int cantidad)
    {
        if (muerto) return;
        vida -= cantidad;
        enCombate = true;
        if (vida <= 0) { Morir(); return; }
        if (tieneHit) anim.SetTrigger("Hit");
    }

    void Morir()
    {
        muerto = true;
        CancelInvoke();
        if (agent.isOnNavMesh)
        {
            agent.ResetPath();
            agent.isStopped = true;
        }
        agent.enabled = false;
        foreach (var c in GetComponentsInChildren<Collider>()) c.enabled = false;
        if (tieneDead)
        {
            CombateUtil.PrepararAnimatorParaMuerte(anim);
            anim.SetBool("Dead", true);
            Destroy(gameObject, 5f);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    [ContextMenu("Test Daño")]
    void TestDanio() { RecibirDanio(30); }
}
