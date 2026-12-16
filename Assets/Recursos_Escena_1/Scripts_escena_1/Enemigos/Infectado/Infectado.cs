using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public class Infectado : MonoBehaviour
{
    enum Estado { Merodeo, Alerta, Persecucion, Ataque, Evadir, Muerto }

    [Header("Objetivo")]
    public Transform caballero;

    [Header("Aggro")]
    public float radioAggro = 10f;
    [Range(0, 360)] public float anguloVision = 360f;   // 360 = WoW clásico
    public float retrasoAlerta = 0.5f;
    public float radioAyuda = 12f;                      // aliados que se unen al combate

    [Header("Leash")]
    public float distanciaLeash = 25f;                  // máximo alejamiento desde su origen

    [Header("Combate")]
    public float radioAtaque = 1.8f;
    public float cooldownAtaque = 2f;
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
    public float tiempoRespawn = 30f;                   // 0 = no reaparece

    static readonly List<Infectado> todos = new List<Infectado>();

    NavMeshAgent agent;
    Animator anim;
    Vector3 origen;
    Estado estado = Estado.Merodeo;
    float vida, tEspera, tAtaque, tAlerta;
    bool esperando;

    void OnEnable()  { todos.Add(this); }
    void OnDisable() { todos.Remove(this); }

    void Start()
    {
        agent = GetComponent<NavMeshAgent>();
        anim = GetComponentInChildren<Animator>();
        origen = transform.position;
        vida = vidaMax;

        if (caballero == null)
        {
            GameObject p = GameObject.FindWithTag("Player");
            if (p != null) caballero = p.transform;
        }
        if (anim == null) Debug.LogError("Falta el Animator en " + name, this);

        CambiarEstado(Estado.Merodeo);
    }

    void Update()
    {
        if (estado == Estado.Muerto || caballero == null) return;

        float dist = Vector3.Distance(transform.position, caballero.position);
        float distOrigen = Vector3.Distance(transform.position, origen);

        switch (estado)
        {
            case Estado.Merodeo:
                if (PuedeVer(dist)) IniciarCombate(true, retrasoAlerta);
                else Merodear();
                break;

            case Estado.Alerta:
                MirarAlCaballero();
                if (Time.time >= tAlerta) CambiarEstado(Estado.Persecucion);
                break;

            case Estado.Persecucion:
                if (distOrigen > distanciaLeash) { CambiarEstado(Estado.Evadir); break; }
                agent.SetDestination(caballero.position);
                if (dist <= radioAtaque) CambiarEstado(Estado.Ataque);
                break;

            case Estado.Ataque:
                if (distOrigen > distanciaLeash) { CambiarEstado(Estado.Evadir); break; }
                MirarAlCaballero();
                if (dist > radioAtaque + 0.5f) { CambiarEstado(Estado.Persecucion); break; }
                if (Time.time >= tAtaque)
                {
                    anim.SetInteger("AttackVar", Random.Range(0, 2)); // 0 o 1
                    anim.SetTrigger("Attack");
                    tAtaque = Time.time + cooldownAtaque;
                }
                break;

            case Estado.Evadir:
                // En evade ignora al jugador hasta llegar a su origen
                if (!agent.pathPending && agent.remainingDistance <= 0.5f)
                    CambiarEstado(Estado.Merodeo);
                break;
        }

        anim.SetFloat("Speed", agent.velocity.magnitude, 0.1f, Time.deltaTime);
    }

    // ---------- Estados ----------
    void CambiarEstado(Estado nuevo)
    {
        estado = nuevo;
        switch (nuevo)
        {
            case Estado.Merodeo:
                agent.speed = velMerodeo;
                agent.ResetPath();
                esperando = false;
                break;
            case Estado.Alerta:
                agent.ResetPath();
                break;
            case Estado.Persecucion:
                agent.speed = velCarrera;
                break;
            case Estado.Ataque:
                agent.ResetPath();
                break;
            case Estado.Evadir:
                agent.speed = velEvadir;
                vida = vidaMax;                 // se cura al evadir, como en WoW
                agent.SetDestination(origen);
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
        Vector3 dir = (caballero.position - transform.position).normalized;
        return Vector3.Angle(transform.forward, dir) <= anguloVision * 0.5f;
    }

    // ---------- Merodeo ----------
    void Merodear()
    {
        if (agent.pathPending) return;
        if (agent.remainingDistance > agent.stoppingDistance + 0.1f) return; // aún caminando

        if (!esperando)
        {
            esperando = true;
            tEspera = Time.time + Random.Range(esperaEntrePuntos.x, esperaEntrePuntos.y);
            if (Random.value < probIdleExtra) anim.SetTrigger("IdleExtra");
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
        if (dir != Vector3.zero)
            transform.rotation = Quaternion.Slerp(transform.rotation,
                Quaternion.LookRotation(dir), 8f * Time.deltaTime);
    }

    // ---------- API pública ----------
    public void RecibirDanio(float cantidad)
    {
        if (estado == Estado.Muerto || estado == Estado.Evadir) return; // inmune al evadir

        vida -= cantidad;
        if (vida <= 0f) { Morir(); return; }

        // Si lo golpean sin estar en combate, reacciona de inmediato
        if (estado == Estado.Merodeo || estado == Estado.Alerta)
            IniciarCombate(true, 0f);
    }

    public void ObjetivoMuerto()   // llámalo cuando muera el caballero
    {
        if (estado != Estado.Muerto) CambiarEstado(Estado.Evadir);
    }

    public void Golpear()          // lo llama el Animation Event del ataque
    {
        if (estado != Estado.Ataque) return;
        if (Vector3.Distance(transform.position, caballero.position) <= radioAtaque + 0.5f)
            caballero.SendMessage("RecibirDanio", danio, SendMessageOptions.DontRequireReceiver);
    }

    public void Morir()
    {
        estado = Estado.Muerto;
        agent.enabled = false;
        anim.SetBool("Dead", true);
        if (tiempoRespawn > 0f) Invoke(nameof(Reaparecer), tiempoRespawn);
    }

    void Reaparecer()
    {
        agent.enabled = true;
        agent.Warp(origen);
        vida = vidaMax;
        anim.SetBool("Dead", false);
        anim.Play("Idle_Var1");
        CambiarEstado(Estado.Merodeo);
    }
}