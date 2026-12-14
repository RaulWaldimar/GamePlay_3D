using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
public class NPCSeparacion : MonoBehaviour
{
    [Header("Referencia (vacío = busca el tag Player)")]
    public Transform jugador;

    [Header("Tamaños (ajusta por NPC: el lobo más grande)")]
    public float radioNPC = 0.5f;
    public float radioJugador = 0.4f;
    public float margen = 0.15f;

    [Header("Collider automático")]
    public bool crearColliderSiFalta = true;

    [Header("Suavidad del empuje")]
    public float velocidadEmpuje = 6f;

    NavMeshAgent agent;

    void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        agent.radius = radioNPC;
        agent.obstacleAvoidanceType = ObstacleAvoidanceType.HighQualityObstacleAvoidance;
        agent.avoidancePriority = Random.Range(30, 70); // evita que dos NPC se bloqueen entre sí

        if (crearColliderSiFalta && GetComponent<Collider>() == null)
        {
            var col = gameObject.AddComponent<CapsuleCollider>();
            col.radius = radioNPC;
            col.height = Mathf.Max(agent.height, radioNPC * 2f);
            col.center = new Vector3(0f, col.height * 0.5f, 0f);
        }
    }

    void Start()
    {
        if (jugador == null)
        {
            var p = GameObject.FindWithTag("Player");
            if (p != null) jugador = p.transform;
        }
    }

    void LateUpdate()
    {
        if (jugador == null || !agent.enabled || !agent.isOnNavMesh) return;

        Vector3 delta = transform.position - jugador.position;
        delta.y = 0f;
        float distancia = delta.magnitude;
        float minima = radioNPC + radioJugador + margen;

        if (distancia < minima)
        {
            Vector3 dir = distancia > 0.001f ? delta / distancia : -transform.forward;
            float correccion = Mathf.Min((minima - distancia), velocidadEmpuje * Time.deltaTime);
            agent.Move(dir * correccion); // respeta el NavMesh, no lo saca del suelo
        }
    }
}