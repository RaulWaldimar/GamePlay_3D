using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
public class EsqueletoPatrulla : MonoBehaviour
{
    [Header("Referencias")]
    public Animator animator;

    [Header("Zona de patrulla")]
    public float radioPatrulla = 12f;
    public float distanciaMinima = 4f;

    [Header("Movimiento")]
    public float velocidadCaminar = 1.2f;

    [Header("Animación")]
    [Tooltip("Menor valor = el Animator reacciona más rápido al empezar a caminar")]
    public float suavizadoSpeed = 0.05f;

    [Header("Pausas (idle)")]
    public float pausaMin = 3f;
    public float pausaMax = 8f;
    [Range(0f, 1f)] public float probabilidadVariacion = 0.5f;
    public int cantidadVariaciones = 3;      // Idle_Var1 a Idle_Var3

    [Header("Nombre del estado idle en el Animator")]
    public string estadoIdle = "Idle";

    NavMeshAgent agent;
    Vector3 origen;
    bool pausando;
    float timerPausa;
    float timerVariacion;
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
        IniciarPausa();
    }

    void Update()
    {
        // Mientras camina usa la velocidad deseada (reacciona antes);
        // en pausa usa la real para que frene suave
        float velocidad = pausando ? agent.velocity.magnitude
                                   : Mathf.Max(agent.velocity.magnitude, agent.desiredVelocity.magnitude);
        animator.SetFloat("Speed", velocidad, suavizadoSpeed, Time.deltaTime);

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
        Gizmos.color = Color.yellow;
        Vector3 centro = Application.isPlaying ? origen : transform.position;
        Gizmos.DrawWireSphere(centro, radioPatrulla);
    }
}