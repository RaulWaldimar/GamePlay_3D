using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public class Infectado : MonoBehaviour, IDanable
{
    enum Estado { Merodeo, Alerta, Persecucion, Ataque, Evadir, Muerto }

    [Header("Objetivo")]
    public Transform caballero;

    [Header("Aggro")]
    public float radioAggro = 10f;
    [Range(0, 360)] public float anguloVision = 360f;
    public float retrasoAlerta = 0.5f;
    public float radioAyuda = 12f;

    [Header("Leash")]
    public float distanciaLeash = 25f;

    [Header("Combate")]
    public float radioAtaque = 2.0f;
    public float cooldownAtaque = 2f;
    public float retrasoGolpe = 0.45f;
    public float danio = 10f;
    public float vidaMax = 100f;

    [Header("Velocidades")]
    public float velMerodeo = 1.2f;
    public float velCarrera = 4f;
    public float velEvadir = 6f;

    [Header("Merodeo")]
    public float radioMerodeo = 8f;
    public Vector2 esperaEntrePuntos = new Vector2(3f, 7f);
    [Range(0, 1)] public float probIdleExtra = 0.3f;

    [Header("Respawn")]
    public float tiempoRespawn = 30f;

    static readonly List<Infectado> todos = new List<Infectado>();

    NavMeshAgent agent;
    Animator anim;
    personaje scriptJugador;
    Vector3 origen;
    Estado estado = Estado.Merodeo;
    float vida, tEspera, tAtaque, tAlerta;
    bool esperando;
    bool danoPendiente;
    bool tieneIdleExtra, tieneSpeed, tieneAttack, tieneAttackVar, tieneDead, tieneHit;

    public bool EstaMuerto => estado == Estado.Muerto;

    void OnEnable()  { todos.Add(this); }
    void OnDisable() { todos.Remove(this); }

    void Start()
    {
        agent = GetComponent<NavMeshAgent>();
        anim = GetComponentInChildren<Animator>();
        origen = transform.position;
        if (vidaMax <= 0f) vidaMax = 100f;
        vida = vidaMax;

        tieneIdleExtra = CombateUtil.TieneParametro(anim, "IdleExtra");
        tieneSpeed     = CombateUtil.TieneParametro(anim, "Speed");
        tieneAttack    = CombateUtil.TieneParametro(anim, "Attack");
        tieneAttackVar = CombateUtil.TieneParametro(anim, "AttackVar");
        tieneDead      = CombateUtil.TieneParametro(anim, "Dead");
        tieneHit       = CombateUtil.TieneParametro(anim, "Hit");

        BuscarJugador();
        CambiarEstado(Estado.Merodeo);
    }

    void BuscarJugador()
    {
        if (scriptJugador == null)
        {
            scriptJugador = caballero != null
                ? caballero.GetComponentInParent<personaje>()
                : CombateUtil.BuscarJugador();
        }
        if (scriptJugador != null)
        {
            caballero = scriptJugador.transform;
            CombateUtil.IgnorarColisionConJugador(gameObject, caballero);
        }
    }

    void Update()
    {
        if (estado == Estado.Muerto) return;
        if (caballero == null || scriptJugador == null) BuscarJugador();
        if (caballero == null) return;

        bool jugadorVivo = scriptJugador == null || !scriptJugador.muerto;
        if (!jugadorVivo && (estado == Estado.Alerta || estado == Estado.Persecucion || estado == Estado.Ataque))
            CambiarEstado(Estado.Evadir);

        CombateUtil.MantenerDistanciaDelJugador(transform, caballero, agent, null, 1.8f);

        float rangoEfectivo = Mathf.Max(radioAtaque, 2.2f);
        float dist = DistanciaHorizontal(transform.position, caballero.position);
        float distOrigen = DistanciaHorizontal(transform.position, origen);

        switch (estado)
        {
            case Estado.Merodeo:
                if (jugadorVivo && PuedeVer(dist)) IniciarCombate(true, retrasoAlerta);
                else Merodear();
                break;

            case Estado.Alerta:
                MirarAlCaballero();
                if (Time.time >= tAlerta) CambiarEstado(Estado.Persecucion);
                break;

            case Estado.Persecucion:
                if (distOrigen > distanciaLeash) { CambiarEstado(Estado.Evadir); break; }
                if (agent.isOnNavMesh)
                {
                    agent.isStopped = false;
                    Vector3 destino = CombateUtil.PosicionCercaSinEncimarse(transform.position, caballero.position, 1.95f);
                    agent.SetDestination(destino);
                }
                if (dist <= rangoEfectivo) CambiarEstado(Estado.Ataque);
                break;

            case Estado.Ataque:
                if (distOrigen > distanciaLeash) { CambiarEstado(Estado.Evadir); break; }
                if (agent.isOnNavMesh)
                {
                    agent.isStopped = true;
                    agent.velocity = Vector3.zero;
                }
                MirarAlCaballero();
                if (dist > rangoEfectivo + 0.5f) { CambiarEstado(Estado.Persecucion); break; }
                if (Time.time >= tAtaque)
                {
                    if (tieneAttackVar) anim.SetInteger("AttackVar", Random.Range(0, 2));
                    if (tieneAttack) anim.SetTrigger("Attack");
                    tAtaque = Time.time + cooldownAtaque;
                    danoPendiente = true;
                    CancelInvoke(nameof(Golpear));
                    Invoke(nameof(Golpear), retrasoGolpe);
                }
                break;

            case Estado.Evadir:
                if (!agent.isOnNavMesh || (!agent.pathPending && agent.remainingDistance <= 0.6f))
                    CambiarEstado(Estado.Merodeo);
                break;
        }

        if (tieneSpeed)
            anim.SetFloat("Speed", agent.velocity.magnitude, 0.1f, Time.deltaTime);
    }

    static float DistanciaHorizontal(Vector3 a, Vector3 b)
    {
        a.y = 0f; b.y = 0f;
        return Vector3.Distance(a, b);
    }

    void CambiarEstado(Estado nuevo)
    {
        estado = nuevo;
        switch (nuevo)
        {
            case Estado.Merodeo:
                agent.speed = velMerodeo;
                if (agent.isOnNavMesh) { agent.isStopped = false; agent.ResetPath(); }
                esperando = false;
                break;
            case Estado.Alerta:
                if (agent.isOnNavMesh) agent.ResetPath();
                break;
            case Estado.Persecucion:
                agent.speed = velCarrera;
                if (agent.isOnNavMesh) agent.isStopped = false;
                break;
            case Estado.Ataque:
                if (agent.isOnNavMesh) { agent.ResetPath(); agent.isStopped = true; agent.velocity = Vector3.zero; }
                break;
            case Estado.Evadir:
                danoPendiente = false;
                CancelInvoke(nameof(Golpear));
                agent.speed = velEvadir;
                vida = vidaMax;
                if (agent.isOnNavMesh) { agent.isStopped = false; agent.SetDestination(origen); }
                break;
        }
    }

    void IniciarCombate(bool propagar, float retraso)
    {
        CambiarEstado(Estado.Alerta);
        tAlerta = Time.time + retraso;

        if (!propagar) return;
        foreach (Infectado otro in todos)
        {
            if (otro == this || otro.estado != Estado.Merodeo) continue;
            if (Vector3.Distance(transform.position, otro.transform.position) <= radioAyuda)
                otro.IniciarCombate(false, Random.Range(0.2f, 0.8f));
        }
    }

    bool PuedeVer(float dist)
    {
        if (dist > radioAggro) return false;
        if (anguloVision >= 359f || dist <= 4f) return true;
        Vector3 dir = caballero.position - transform.position;
        dir.y = 0f;
        if (dir.sqrMagnitude < 0.001f) return true;
        return Vector3.Angle(transform.forward, dir.normalized) <= anguloVision * 0.5f;
    }

    void Merodear()
    {
        if (!agent.isOnNavMesh) return;
        if (agent.pathPending) return;
        if (agent.remainingDistance > agent.stoppingDistance + 0.1f) return;

        if (!esperando)
        {
            esperando = true;
            tEspera = Time.time + Random.Range(esperaEntrePuntos.x, esperaEntrePuntos.y);
            if (tieneIdleExtra && Random.value < probIdleExtra)
                anim.SetTrigger("IdleExtra");
        }
        else if (Time.time >= tEspera)
        {
            esperando = false;
            Vector3 p = origen + Random.insideUnitSphere * radioMerodeo;
            if (NavMesh.SamplePosition(p, out NavMeshHit hit, radioMerodeo, NavMesh.AllAreas))
                agent.SetDestination(hit.position);
        }
    }

    void MirarAlCaballero()
    {
        Vector3 dir = caballero.position - transform.position;
        dir.y = 0;
        if (dir.sqrMagnitude > 0.001f)
            transform.rotation = Quaternion.Slerp(transform.rotation,
                Quaternion.LookRotation(dir), 8f * Time.deltaTime);
    }

    public void RecibirDano(int cantidad)
    {
        RecibirDanio(cantidad);
    }

    public void RecibirDanio(float cantidad)
    {
        if (estado == Estado.Muerto || estado == Estado.Evadir) return;

        vida -= cantidad;
        if (vida <= 0f) { Morir(); return; }
        if (tieneHit) anim.SetTrigger("Hit");

        if (estado == Estado.Merodeo || estado == Estado.Alerta)
            IniciarCombate(true, 0f);
    }

    public void ObjetivoMuerto()
    {
        if (estado != Estado.Muerto) CambiarEstado(Estado.Evadir);
    }

    public void Golpear()
    {
        if (estado != Estado.Ataque || !danoPendiente || caballero == null) return;
        danoPendiente = false;
        float rangoEfectivo = Mathf.Max(radioAtaque, 2.2f);
        if (DistanciaHorizontal(transform.position, caballero.position) <= rangoEfectivo + 0.7f)
        {
            if (scriptJugador != null && !scriptJugador.muerto)
                scriptJugador.RecibirDano(Mathf.RoundToInt(danio));
        }
    }

    public void Morir()
    {
        estado = Estado.Muerto;
        danoPendiente = false;
        CancelInvoke(nameof(Golpear));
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
            anim.SetBool("Dead", true);
            if (tiempoRespawn > 0f) Invoke(nameof(Reaparecer), tiempoRespawn);
            else Destroy(gameObject, 5f);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    void Reaparecer()
    {
        agent.enabled = true;
        if (agent.isOnNavMesh) agent.Warp(origen);
        foreach (Collider c in GetComponentsInChildren<Collider>()) c.enabled = true;
        if (caballero != null) CombateUtil.IgnorarColisionConJugador(gameObject, caballero);
        vida = vidaMax;
        if (tieneDead) anim.SetBool("Dead", false);
        if (CombateUtil.AnimatorListo(anim)) anim.Play("Idle_Var1");
        CambiarEstado(Estado.Merodeo);
    }
}
