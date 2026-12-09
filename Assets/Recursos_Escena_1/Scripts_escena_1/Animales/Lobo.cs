using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
public class Lobo : MonoBehaviour
{
    enum Estado { Merodeo, Persecucion, Ataque, Regreso }

    [Header("Referencias")]
    public Transform objetivo;          // el caballero
    public Animator anim;

    [Header("Distancias")]
    public float radioMerodeo = 10f;
    public float radioAgro = 8f;
    public float radioLeash = 20f;      // distancia máx. desde el punto de origen
    public float rangoAtaque = 1.8f;

    [Header("Velocidades")]
    public float velCaminar = 1.5f;
    public float velGalope = 6f;

    [Header("Tiempos")]
    public Vector2 pausaMerodeo = new Vector2(2f, 6f);
    public float cooldownAtaque = 1.5f;

    NavMeshAgent agent;
    Vector3 origen;
    Estado estado = Estado.Merodeo;
    float temporizador;
    float proximoAtaque;

    void Start()
    {
        agent = GetComponent<NavMeshAgent>();
        if (anim == null) anim = GetComponentInChildren<Animator>();
        origen = transform.position;
        agent.speed = velCaminar;
        temporizador = Random.Range(pausaMerodeo.x, pausaMerodeo.y);
    }

    void Update()
    {
        float distObjetivo = objetivo ? Vector3.Distance(transform.position, objetivo.position) : Mathf.Infinity;
        float distOrigenObjetivo = objetivo ? Vector3.Distance(origen, objetivo.position) : Mathf.Infinity;

        switch (estado)
        {
            case Estado.Merodeo:
                Merodear();
                if (distObjetivo <= radioAgro) { estado = Estado.Persecucion; agent.speed = velGalope; }
                break;

            case Estado.Persecucion:
                agent.isStopped = false;
                agent.SetDestination(objetivo.position);
                if (Vector3.Distance(transform.position, origen) > radioLeash || distOrigenObjetivo > radioLeash)
                {
                    estado = Estado.Regreso;
                    agent.SetDestination(origen);
                }
                else if (distObjetivo <= rangoAtaque) { estado = Estado.Ataque; }
                break;

            case Estado.Ataque:
                agent.isStopped = true;
                MirarA(objetivo.position);
                if (Time.time >= proximoAtaque)
                {
                    proximoAtaque = Time.time + cooldownAtaque;
                    // anim.SetTrigger("Attack");   // cuando tengas la animación
                    // aquí aplicas daño al caballero
                }
                if (distObjetivo > rangoAtaque * 1.3f) estado = Estado.Persecucion;
                break;

            case Estado.Regreso:
                agent.isStopped = false;
                agent.speed = velGalope;
                agent.SetDestination(origen);
                if (!agent.pathPending && agent.remainingDistance <= 0.5f)
                {
                    estado = Estado.Merodeo;
                    agent.speed = velCaminar;
                    temporizador = Random.Range(pausaMerodeo.x, pausaMerodeo.y);
                }
                break;
        }

        // Animator: una sola variable controla Idle/Walk/Gallop
        anim.SetFloat("Speed", agent.velocity.magnitude, 0.1f, Time.deltaTime);
    }

    void Merodear()
    {
        agent.isStopped = false;
        bool llego = !agent.pathPending && agent.remainingDistance <= agent.stoppingDistance + 0.2f;
        if (llego)
        {
            temporizador -= Time.deltaTime;
            if (temporizador <= 0f)
            {
                Vector3 punto = origen + Random.insideUnitSphere * radioMerodeo;
                if (NavMesh.SamplePosition(punto, out NavMeshHit hit, 3f, NavMesh.AllAreas))
                    agent.SetDestination(hit.position);
                temporizador = Random.Range(pausaMerodeo.x, pausaMerodeo.y);
            }
        }
    }

    void MirarA(Vector3 pos)
    {
        Vector3 dir = pos - transform.position; dir.y = 0;
        if (dir.sqrMagnitude > 0.01f)
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), 10f * Time.deltaTime);
    }

    void OnDrawGizmosSelected()
    {
        Vector3 o = Application.isPlaying ? origen : transform.position;
        Gizmos.color = Color.green;  Gizmos.DrawWireSphere(o, radioMerodeo);
        Gizmos.color = Color.yellow; Gizmos.DrawWireSphere(transform.position, radioAgro);
        Gizmos.color = Color.red;    Gizmos.DrawWireSphere(o, radioLeash);
    }
}