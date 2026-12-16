using UnityEngine;
using UnityEngine.AI;

public class LoboAlfa : MonoBehaviour
{
    enum Estado { Merodeo, Persecucion, Ataque, Regreso, Muerto }
    Estado estado = Estado.Merodeo;

    [Header("Detección (aggro)")]
    public float radioAggro = 12f;      // distancia a la que detecta
    public float anguloVision = 140f;   // 360 = detecta alrededor
    public float radioAtaque = 2f;
    public float radioLeash = 25f;      // si se aleja tanto del spawn, se rinde

    [Header("Merodeo")]
    public float radioMerodeo = 8f;
    public float esperaMin = 2f, esperaMax = 6f;

    [Header("Velocidades")]
    public float velCaminar = 1.8f;
    public float velCorrer = 5.5f;

    [Header("Combate")]
    public float cooldownAtaque = 1.5f;
    public int danio = 10;
    public int vida = 100;

    NavMeshAgent agente;
    Animator anim;
    Transform jugador;
    Vector3 spawn;
    float tEspera, tAtaque, tIdleExtra, tBloqueoIdle;

    void Start()
    {
        agente = GetComponent<NavMeshAgent>();
        anim = GetComponentInChildren<Animator>();
        jugador = GameObject.FindGameObjectWithTag("Player").transform;
        spawn = transform.position;
        NuevoDestinoMerodeo();
    }

    void Update()
    {
        if (estado == Estado.Muerto) return;

        if (tBloqueoIdle > 0) tBloqueoIdle -= Time.deltaTime;

        float dist = Vector3.Distance(transform.position, jugador.position);

        switch (estado)
        {
            case Estado.Merodeo:
                agente.speed = velCaminar;

                if (!agente.pathPending && agente.remainingDistance <= agente.stoppingDistance + 0.1f)
                {
                    // Solo espera / elige nuevo destino si NO está en una idle extra
                    if (!EnIdleExtra())
                    {
                        tEspera -= Time.deltaTime;
                        IdleAleatorio();
                        if (tEspera <= 0) NuevoDestinoMerodeo();
                    }
                }

                if (VeAlJugador(dist))
                {
                    anim.ResetTrigger("IdleExtra");
                    estado = Estado.Persecucion;
                }
                break;

            case Estado.Persecucion:
                agente.speed = velCorrer;
                agente.SetDestination(jugador.position);

                if (dist <= radioAtaque) estado = Estado.Ataque;
                // leash: muy lejos del spawn o el jugador salió del aggro
                else if (Vector3.Distance(spawn, transform.position) > radioLeash
                         || dist > radioAggro * 1.8f)
                {
                    estado = Estado.Regreso;
                    agente.SetDestination(spawn);
                }
                break;

            case Estado.Ataque:
                agente.ResetPath();
                MirarAlJugador();
                tAtaque -= Time.deltaTime;

                if (dist > radioAtaque * 1.3f)
                {
                    estado = Estado.Persecucion;
                    break;
                }

                if (tAtaque <= 0)
                {
                    tAtaque = cooldownAtaque;
                    // 25% de probabilidad de golpe crítico
                    anim.SetTrigger(Random.value < 0.25f ? "Crit" : "Attack");
                    // El daño real se aplica con un Animation Event -> AplicarDanio()
                }
                break;

            case Estado.Regreso:
                agente.speed = velCorrer;
                agente.SetDestination(spawn);

                if (Vector3.Distance(transform.position, spawn) < 1.5f)
                {
                    estado = Estado.Merodeo;
                    NuevoDestinoMerodeo();
                }
                break;
        }

        // Animator: Speed según el movimiento real del agente
        anim.SetFloat("Speed", agente.velocity.magnitude, 0.1f, Time.deltaTime);
    }

    // ---------- Detección ----------
    bool VeAlJugador(float dist)
    {
        if (dist > radioAggro) return false;
        Vector3 dir = (jugador.position - transform.position).normalized;
        return Vector3.Angle(transform.forward, dir) <= anguloVision * 0.5f;
    }

    // ---------- Merodeo ----------
    void NuevoDestinoMerodeo()
    {
        tEspera = Random.Range(esperaMin, esperaMax);
        Vector3 punto = spawn + Random.insideUnitSphere * radioMerodeo;
        if (NavMesh.SamplePosition(punto, out NavMeshHit hit, radioMerodeo, NavMesh.AllAreas))
            agente.SetDestination(hit.position);
    }

    void IdleAleatorio()
    {
        tIdleExtra -= Time.deltaTime;
        if (tIdleExtra <= 0)
        {
            tIdleExtra = Random.Range(5f, 10f);
            anim.SetInteger("IdleVar", Random.Range(2, 4)); // 2 o 3
            anim.SetTrigger("IdleExtra");
            tBloqueoIdle = 0.3f; // cubre los frames hasta que el Animator entra al estado
        }
    }

    bool EnIdleExtra()
    {
        if (tBloqueoIdle > 0) return true;

        var info = anim.GetCurrentAnimatorStateInfo(0);
        if (info.IsName("Idle_var_2") || info.IsName("Idle_var_3")) return true;

        // También durante la transición hacia una idle extra
        if (anim.IsInTransition(0))
        {
            var next = anim.GetNextAnimatorStateInfo(0);
            if (next.IsName("Idle_var_2") || next.IsName("Idle_var_3")) return true;
        }
        return false;
    }

    // ---------- Combate ----------
    void MirarAlJugador()
    {
        Vector3 d = jugador.position - transform.position;
        d.y = 0;
        if (d != Vector3.zero)
            transform.rotation = Quaternion.Slerp(transform.rotation,
                Quaternion.LookRotation(d), 8f * Time.deltaTime);
    }

    // Llamar desde un Animation Event en el clip AttackUnarmed / CombatCritical
    public void AplicarDanio()
    {
        if (estado == Estado.Muerto) return;
        if (Vector3.Distance(transform.position, jugador.position) <= radioAtaque * 1.3f)
        {
            // Ajusta al nombre de tu script de vida del caballero, por ejemplo:
            // jugador.GetComponent<VidaCaballero>()?.RecibirDanio(danio);
            Debug.Log("Lobo golpea al jugador: " + danio);
        }
    }

    public void RecibirDanio(int cantidad)
    {
        if (estado == Estado.Muerto) return;

        vida -= cantidad;
        if (vida <= 0)
        {
            estado = Estado.Muerto;
            agente.ResetPath();
            agente.enabled = false;
            anim.SetBool("Dead", true);
        }
        else if (estado == Estado.Merodeo)
        {
            anim.ResetTrigger("IdleExtra");
            estado = Estado.Persecucion; // aggro al ser golpeado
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