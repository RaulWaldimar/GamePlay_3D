using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
public class LoboPatrulla : MonoBehaviour
{
    [Header("Referencias")]
    public Animator animator;

    [Header("Zona de patrulla")]
    public float radioPatrulla = 15f;      // radio alrededor del punto donde lo colocas
    public float distanciaMinima = 4f;     // para que no elija puntos pegados a él

    [Header("Movimiento")]
    public float velocidadCaminar = 1.5f;

    [Header("Pausas (idle)")]
    public float pausaMin = 3f;
    public float pausaMax = 9f;
    [Range(0f, 1f)] public float probabilidadVariacion = 0.5f;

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
        // Speed del Animator = velocidad real del agente (con suavizado)
        animator.SetFloat("Speed", agent.velocity.magnitude, 0.1f, Time.deltaTime);

        if (pausando)
        {
            timerPausa -= Time.deltaTime;
            timerVariacion -= Time.deltaTime;

            // Variación de idle (una vez por pausa, como mucho)
            if (!variacionHecha && timerVariacion <= 0f)
            {
                variacionHecha = true;
                if (Random.value < probabilidadVariacion &&
                    animator.GetCurrentAnimatorStateInfo(0).IsName("Idle"))
                {
                    animator.SetInteger("IdleVar", Random.Range(1, 4)); // 1, 2 o 3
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
        IniciarPausa(); // no encontró punto válido: espera y reintenta
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Vector3 centro = Application.isPlaying ? origen : transform.position;
        Gizmos.DrawWireSphere(centro, radioPatrulla);
    }
}