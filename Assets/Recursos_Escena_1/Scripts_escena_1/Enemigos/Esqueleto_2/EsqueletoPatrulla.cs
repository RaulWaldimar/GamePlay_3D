using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
public class EsqueletoPatrulla : MonoBehaviour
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
    public float radioAggro = 8f;          // a qué distancia te detecta
    public float radioLeash = 25f;         // máx. distancia desde su origen antes de rendirse
    public float rangoAtaque = 1.8f;
    public float cooldownAtaque = 2f;
    public int cantidadAtaques = 2;        // AttackUnarmed_var_1 y _2
    public float danio = 10f;
    public float vida = 100f;

    NavMeshAgent agent;
    Estado estado = Estado.Patrulla;
    Vector3 origen;
    bool pausando;
    float timerPausa, timerVariacion, timerAtaque;
    bool variacionHecha;

    void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        if (animator == null) animator = GetComponentInChildren<Animator>();
    }

    void Start()
    {
        origen = transform.position;
        agent.speed = velocidadCaminar;
        if (objetivo == null)
        {
            var p = GameObject.FindWithTag("Player");
            if (p != null) objetivo = p.transform;
        }
        IniciarPausa();
    }

    void Update()
    {
        if (estado == Estado.Muerto) return;

        float velocidad = (pausando || estado == Estado.Ataque)
            ? agent.velocity.magnitude
            : Mathf.Max(agent.velocity.magnitude, agent.desiredVelocity.magnitude);
        animator.SetFloat("Speed", velocidad, suavizadoSpeed, Time.deltaTime);

        switch (estado)
        {
            case Estado.Patrulla:    UpdatePatrulla();    break;
            case Estado.Persecucion: UpdatePersecucion(); break;
            case Estado.Ataque:      UpdateAtaque();      break;
            case Estado.Regreso:     UpdateRegreso();     break;
        }
    }

    // ---------- PATRULLA ----------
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
                if (Random.value < probabilidadVariacion &&
                    animator.GetCurrentAnimatorStateInfo(0).IsName(estadoIdle))
                {
                    animator.SetInteger("IdleVar", Random.Range(1, cantidadVariaciones + 1));
                    animator.SetTrigger("IdleExtra");
                }
            }
            if (timerPausa <= 0f) ElegirDestino();
        }
        else if (!agent.pathPending && agent.remainingDistance <= agent.stoppingDistance + 0.2f)
        {
            IniciarPausa();
        }
    }

    // ---------- PERSECUCIÓN ----------
    void UpdatePersecucion()
    {
        if (objetivo == null) { Regresar(); return; }

        // Leash: si te alejas mucho o él se aleja de su zona, se resetea
        if (Distancia(transform.position, origen) > radioLeash ||
            Distancia(transform.position, objetivo.position) > radioAggro * 2.5f)
        {
            Regresar();
            return;
        }

        agent.SetDestination(objetivo.position);

        if (Distancia(transform.position, objetivo.position) <= rangoAtaque)
        {
            estado = Estado.Ataque;
            agent.isStopped = true;
            timerAtaque = 0.3f; // pequeño retraso antes del primer golpe
        }
    }

    // ---------- ATAQUE ----------
    void UpdateAtaque()
    {
        if (objetivo == null) { Regresar(); return; }

        // Mirar al caballero
        Vector3 dir = objetivo.position - transform.position; dir.y = 0f;
        if (dir.sqrMagnitude > 0.01f)
            transform.rotation = Quaternion.Slerp(transform.rotation,
                Quaternion.LookRotation(dir), 10f * Time.deltaTime);

        float d = Distancia(transform.position, objetivo.position);

        // Si se aleja, vuelve a perseguir (sin cortar un ataque en curso)
        if (d > rangoAtaque + 0.6f && timerAtaque <= 0f)
        {
            estado = Estado.Persecucion;
            agent.speed = velocidadCorrer;
            agent.isStopped = false;
            return;
        }

        timerAtaque -= Time.deltaTime;
        if (timerAtaque <= 0f && d <= rangoAtaque + 0.6f)
        {
            animator.SetInteger("AttackVar", Random.Range(1, cantidadAtaques + 1));
            animator.SetTrigger("Attack");
            timerAtaque = cooldownAtaque;
            Invoke(nameof(Golpe), 0.5f); // ajusta al momento del impacto del clip
        }
    }

    // Se ejecuta cuando el golpe "conecta". Ajusta el 0.5f de arriba al clip
    // (o llámalo desde un Animation Event si prefieres precisión).
    void Golpe()
    {
        if (estado != Estado.Ataque || objetivo == null) return;
        if (Distancia(transform.position, objetivo.position) > rangoAtaque + 0.6f) return;

        // Cambia esto por la vida real del caballero (el script que tu compañero hizo):
        // objetivo.GetComponent<VidaCaballero>()?.RecibirDanio(danio);
        Debug.Log($"{name} golpea al caballero por {danio}");
    }

    // ---------- REGRESO (evade) ----------
    void Regresar()
    {
        estado = Estado.Regreso;
        CancelInvoke(nameof(Golpe));
        animator.ResetTrigger("Attack");
        agent.speed = velocidadCorrer;
        agent.isStopped = false;
        agent.SetDestination(origen);
    }

    void UpdateRegreso()
    {
        if (!agent.pathPending && agent.remainingDistance <= agent.stoppingDistance + 0.3f)
        {
            estado = Estado.Patrulla;
            agent.speed = velocidadCaminar;
            vida = 100f; // en WoW se cura al resetear
            IniciarPausa();
        }
    }

    // ---------- DAÑO Y MUERTE ----------
    public void RecibirDanio(float cantidad)
    {
        if (estado == Estado.Muerto) return;
        vida -= cantidad;
        if (vida <= 0f) { Morir(); return; }
        if (estado == Estado.Patrulla) Enganchar(); // aggro por daño
    }

    void Morir()
    {
        estado = Estado.Muerto;
        CancelInvoke();
        agent.isStopped = true;
        agent.enabled = false;
        animator.SetBool("Dead", true);
    }

    // ---------- AUXILIARES ----------
    void Enganchar()
    {
        estado = Estado.Persecucion;
        pausando = false;
        animator.ResetTrigger("IdleExtra");
        agent.speed = velocidadCorrer;
        agent.isStopped = false;
    }

    bool CaballeroEnAggro()
    {
        return objetivo != null &&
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
        agent.isStopped = true;
        timerPausa = Random.Range(pausaMin, pausaMax);
        timerVariacion = Random.Range(1f, Mathf.Max(1.1f, timerPausa - 1f));
        variacionHecha = false;
    }

    void ElegirDestino()
    {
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