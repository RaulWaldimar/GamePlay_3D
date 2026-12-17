using UnityEngine;
using UnityEngine.AI;

public class LoboAlfa : MonoBehaviour, IDanable
{
    enum Estado { Merodeo, Persecucion, Ataque, Regreso, Muerto }
    Estado estado = Estado.Merodeo;

    [Header("Detección (aggro)")]
    public float radioAggro = 12f;
    public float anguloVision = 360f;
    public float radioAtaque = 2.2f;
    public float radioLeash = 25f;

    [Header("Merodeo")]
    public float radioMerodeo = 8f;
    public float esperaMin = 2f, esperaMax = 6f;

    [Header("Velocidades")]
    public float velCaminar = 1.8f;
    public float velCorrer = 5.5f;

    [Header("Combate")]
    public float cooldownAtaque = 1.5f;
    public float retrasoGolpe = 0.4f;
    public int danio = 12;
    public int vida = 100;

    NavMeshAgent agente;
    Animator anim;
    Transform jugador;
    personaje scriptJugador;
    Vector3 spawn;
    float tEspera, tAtaque, tIdleExtra, tBloqueoIdle;
    bool danoPendiente;
    bool tieneSpeed, tieneIdleVar, tieneIdleExtra, tieneAttack, tieneCrit, tieneDead;

    public bool EstaMuerto => estado == Estado.Muerto;

    void Start()
    {
        agente = GetComponent<NavMeshAgent>();
        anim = GetComponentInChildren<Animator>();
        spawn = transform.position;
        if (vida <= 0) vida = 100;

        tieneSpeed     = CombateUtil.TieneParametro(anim, "Speed");
        tieneIdleVar   = CombateUtil.TieneParametro(anim, "IdleVar");
        tieneIdleExtra = CombateUtil.TieneParametro(anim, "IdleExtra");
        tieneAttack    = CombateUtil.TieneParametro(anim, "Attack");
        tieneCrit      = CombateUtil.TieneParametro(anim, "Crit");
        tieneDead      = CombateUtil.TieneParametro(anim, "Dead");

        BuscarJugador();
        NuevoDestinoMerodeo();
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
        if (estado == Estado.Muerto) return;
        if (jugador == null || scriptJugador == null) BuscarJugador();

        if (tBloqueoIdle > 0) tBloqueoIdle -= Time.deltaTime;

        bool jugadorVivo = jugador != null && (scriptJugador == null || !scriptJugador.muerto);
        if (jugador != null)
            CombateUtil.MantenerDistanciaDelJugador(transform, jugador, agente, null, 2.2f);

        float rangoEfectivo = Mathf.Max(radioAtaque, 2.6f);
        float dist = jugadorVivo ? DistanciaHorizontal(transform.position, jugador.position) : Mathf.Infinity;

        switch (estado)
        {
            case Estado.Merodeo:
                agente.speed = velCaminar;
                if (agente.isOnNavMesh)
                {
                    agente.isStopped = false;
                    if (!agente.pathPending && agente.remainingDistance <= agente.stoppingDistance + 0.1f)
                    {
                        if (!EnIdleExtra())
                        {
                            tEspera -= Time.deltaTime;
                            IdleAleatorio();
                            if (tEspera <= 0) NuevoDestinoMerodeo();
                        }
                    }
                }

                if (jugadorVivo && VeAlJugador(dist))
                {
                    if (tieneIdleExtra) anim.ResetTrigger("IdleExtra");
                    estado = Estado.Persecucion;
                }
                break;

            case Estado.Persecucion:
                if (!jugadorVivo) { IrARegreso(); break; }
                agente.speed = velCorrer;
                if (agente.isOnNavMesh)
                {
                    agente.isStopped = false;
                    Vector3 destino = CombateUtil.PosicionCercaSinEncimarse(transform.position, jugador.position, 2.35f);
                    agente.SetDestination(destino);
                }

                if (dist <= rangoEfectivo)
                    estado = Estado.Ataque;
                else if (DistanciaHorizontal(spawn, transform.position) > radioLeash || dist > radioAggro * 1.8f)
                    IrARegreso();
                break;

            case Estado.Ataque:
                if (!jugadorVivo) { IrARegreso(); break; }
                if (agente.isOnNavMesh)
                {
                    agente.isStopped = true;
                    agente.velocity = Vector3.zero;
                }
                MirarAlJugador();
                tAtaque -= Time.deltaTime;

                if (dist > rangoEfectivo * 1.25f)
                {
                    estado = Estado.Persecucion;
                    if (agente.isOnNavMesh) agente.isStopped = false;
                    break;
                }

                if (tAtaque <= 0)
                {
                    tAtaque = cooldownAtaque;
                    bool esCritico = Random.value < 0.25f;
                    if (esCritico && tieneCrit) anim.SetTrigger("Crit");
                    else if (tieneAttack) anim.SetTrigger("Attack");

                    danoPendiente = true;
                    CancelInvoke(nameof(AplicarDanio));
                    Invoke(nameof(AplicarDanio), retrasoGolpe);
                }
                break;

            case Estado.Regreso:
                agente.speed = velCorrer;
                if (agente.isOnNavMesh)
                {
                    agente.isStopped = false;
                    agente.SetDestination(spawn);
                }

                if (DistanciaHorizontal(transform.position, spawn) < 1.5f)
                {
                    estado = Estado.Merodeo;
                    NuevoDestinoMerodeo();
                }
                break;
        }

        if (tieneSpeed)
            anim.SetFloat("Speed", agente.velocity.magnitude, 0.1f, Time.deltaTime);
    }

    static float DistanciaHorizontal(Vector3 a, Vector3 b)
    {
        a.y = 0f; b.y = 0f;
        return Vector3.Distance(a, b);
    }

    void IrARegreso()
    {
        estado = Estado.Regreso;
        danoPendiente = false;
        CancelInvoke(nameof(AplicarDanio));
        if (agente.isOnNavMesh)
        {
            agente.isStopped = false;
            agente.SetDestination(spawn);
        }
    }

    bool VeAlJugador(float dist)
    {
        if (dist > radioAggro) return false;
        if (dist <= 4f || anguloVision >= 359f) return true;
        Vector3 dir = jugador.position - transform.position;
        dir.y = 0f;
        if (dir.sqrMagnitude < 0.001f) return true;
        return Vector3.Angle(transform.forward, dir.normalized) <= anguloVision * 0.5f;
    }

    void NuevoDestinoMerodeo()
    {
        tEspera = Random.Range(esperaMin, esperaMax);
        if (!agente.isOnNavMesh) return;
        Vector3 punto = spawn + Random.insideUnitSphere * radioMerodeo;
        if (NavMesh.SamplePosition(punto, out NavMeshHit hit, radioMerodeo, NavMesh.AllAreas))
            agente.SetDestination(hit.position);
    }

    void IdleAleatorio()
    {
        if (!tieneIdleExtra) return;
        tIdleExtra -= Time.deltaTime;
        if (tIdleExtra <= 0)
        {
            tIdleExtra = Random.Range(5f, 10f);
            if (tieneIdleVar) anim.SetInteger("IdleVar", Random.Range(2, 4));
            anim.SetTrigger("IdleExtra");
            tBloqueoIdle = 0.3f;
        }
    }

    bool EnIdleExtra()
    {
        if (tBloqueoIdle > 0) return true;
        if (!CombateUtil.AnimatorListo(anim)) return false;

        var info = anim.GetCurrentAnimatorStateInfo(0);
        if (info.IsName("Idle_var_2") || info.IsName("Idle_var_3")) return true;

        if (anim.IsInTransition(0))
        {
            var next = anim.GetNextAnimatorStateInfo(0);
            if (next.IsName("Idle_var_2") || next.IsName("Idle_var_3")) return true;
        }
        return false;
    }

    void MirarAlJugador()
    {
        Vector3 d = jugador.position - transform.position;
        d.y = 0;
        if (d.sqrMagnitude > 0.001f)
            transform.rotation = Quaternion.Slerp(transform.rotation,
                Quaternion.LookRotation(d), 8f * Time.deltaTime);
    }

    public void AplicarDanio()
    {
        if (estado == Estado.Muerto || !danoPendiente || jugador == null) return;
        danoPendiente = false;
        float rangoEfectivo = Mathf.Max(radioAtaque, 2.6f);
        if (DistanciaHorizontal(transform.position, jugador.position) <= rangoEfectivo * 1.25f)
        {
            if (scriptJugador != null && !scriptJugador.muerto)
                scriptJugador.RecibirDano(danio);
        }
    }

    public void RecibirDano(int cantidad)
    {
        RecibirDanio(cantidad);
    }

    public void RecibirDanio(int cantidad)
    {
        if (estado == Estado.Muerto) return;

        vida -= cantidad;
        if (vida <= 0)
        {
            estado = Estado.Muerto;
            danoPendiente = false;
            CancelInvoke();
            if (agente.isOnNavMesh)
            {
                agente.ResetPath();
                agente.isStopped = true;
            }
            agente.enabled = false;
            foreach (Collider c in GetComponentsInChildren<Collider>()) c.enabled = false;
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
        else if (estado == Estado.Merodeo || estado == Estado.Regreso)
        {
            if (tieneIdleExtra) anim.ResetTrigger("IdleExtra");
            estado = Estado.Persecucion;
        }
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, radioAggro);
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, radioAtaque);
    }
}
