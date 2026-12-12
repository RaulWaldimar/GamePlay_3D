using UnityEngine;
using UnityEngine.AI;

public class Fungalido : MonoBehaviour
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
    Vector3 spawn;
    float esperaHasta, proximoAtaque, proximoIdleExtra;
    bool muerto, enCombate, volviendo;

    void Start()
    {
        agent = GetComponent<NavMeshAgent>();
        if (!agent.isOnNavMesh)
            Debug.LogWarning("Fungalido: el agente NO está sobre un NavMesh de su Agent Type");
        anim = GetComponentInChildren<Animator>();
        spawn = transform.position;
        var p = GameObject.FindGameObjectWithTag("Player");
        if (p) jugador = p.transform;
        proximoIdleExtra = Time.time + Random.Range(6f, 12f);
    }

    void Update()
    {
        if (muerto) return;
        if (jugador == null)
        {
            var p = GameObject.FindGameObjectWithTag("Player");
            if (p) jugador = p.transform;
        }

        float distJ = jugador ? Vector3.Distance(transform.position, jugador.position) : Mathf.Infinity;
        float distSpawn = Vector3.Distance(transform.position, spawn);

        if (volviendo)
        {
            agent.speed = velCorrer;
            agent.SetDestination(spawn);
            if (distSpawn < 1f) { volviendo = false; enCombate = false; vida = 100; }
        }
        else if (enCombate || distJ < rangoDeteccion)
        {
            enCombate = true;
            if (distSpawn > rangoLeash || distJ > rangoDeteccion * 2f)
            {
                volviendo = true;
            }
            else if (distJ <= rangoAtaque)
            {
                agent.isStopped = true;
                Vector3 dir = jugador.position - transform.position; dir.y = 0;
                if (dir != Vector3.zero)
                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), 10f * Time.deltaTime);
                if (Time.time >= proximoAtaque)
                {
                    proximoAtaque = Time.time + cooldownAtaque;
                    anim.SetInteger("AttackVar", Random.Range(0, 2));
                    anim.SetTrigger("Attack");
                    Invoke(nameof(AplicarDanio), delayGolpe);
                }
            }
            else
            {
                agent.isStopped = false;
                agent.speed = velCorrer;
                agent.SetDestination(jugador.position);
            }
        }
        else
        {
            agent.isStopped = false;
            agent.speed = velCaminar;
            Patrullar();
        }

        anim.SetFloat("Speed", agent.velocity.magnitude, 0.1f, Time.deltaTime);

        if (agent.velocity.magnitude < 0.1f && Time.time > proximoIdleExtra)
        {
            anim.SetTrigger("IdleExtra");
            proximoIdleExtra = Time.time + Random.Range(8f, 15f);
        }
    }

    void Patrullar()
    {
        if (agent.pathPending || agent.remainingDistance > 0.5f) return;
        if (esperaHasta == 0) esperaHasta = Time.time + Random.Range(esperaMin, esperaMax);
        if (Time.time < esperaHasta) return;
        esperaHasta = 0;

        var filtro = new NavMeshQueryFilter
        {
            agentTypeID = agent.agentTypeID,
            areaMask = NavMesh.AllAreas
        };

        Vector3 punto = spawn + Random.insideUnitSphere * radioPatrulla;
        if (NavMesh.SamplePosition(punto, out NavMeshHit hit, 3f, filtro))
            agent.SetDestination(hit.position);
        else
            Debug.LogWarning("Fungalido: no encontré punto en el NavMesh cerca de " + punto);
    }

    void AplicarDanio()
    {
        if (muerto || jugador == null) return;
        if (Vector3.Distance(transform.position, jugador.position) <= rangoAtaque + 0.5f)
            jugador.SendMessage("RecibirDanio", danio, SendMessageOptions.DontRequireReceiver);
    }

    // Lo llamará el caballero cuando tu compañero termine su parte
    public void RecibirDanio(int cantidad)
    {
        if (muerto) return;
        vida -= cantidad;
        enCombate = true;
        if (vida <= 0) { Morir(); return; }
        anim.SetTrigger("Hit");
    }

    void Morir()
    {
        muerto = true;
        agent.isStopped = true;
        agent.enabled = false;
        foreach (var c in GetComponents<Collider>()) c.enabled = false;
        anim.SetBool("Dead", true);
        Destroy(gameObject, 6f);
    }

    [ContextMenu("Test Daño")]
    void TestDanio() { RecibirDanio(30); }
}