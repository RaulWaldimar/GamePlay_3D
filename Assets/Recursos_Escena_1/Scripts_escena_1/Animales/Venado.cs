using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
public class Venado : MonoBehaviour
{
    [Header("Zona")]
    public Transform centroZona;         // opcional: objeto vacío que marca el centro
    public float radioZona = 12f;
    public float esperaMin = 2f;
    public float esperaMax = 6f;

    [Header("Comportamiento")]
    [Range(0f, 1f)] public float probabilidadComer = 0.6f;

    [Header("Movimiento")]
    public float velocidadCaminar = 1.5f;

    [Header("Altura")]
    public float offsetPies = 0f;        // sube (+) o baja (-) el modelo si las pezuñas no tocan bien

    NavMeshAgent agente;
    Animator ani;
    Vector3 centro;
    float temporizador;
    bool esperando;

    void Start()
    {
        if (GetComponent<CharacterController>() != null)
        {
            Debug.LogError("Venado está en un objeto con CharacterController (" + name + "). Quítalo de ahí.");
            enabled = false;
            return;
        }
        agente = GetComponent<NavMeshAgent>();
        ani = GetComponentInChildren<Animator>();

        centro = centroZona != null ? centroZona.position : transform.position;

        agente.speed = velocidadCaminar;
        agente.stoppingDistance = 0.3f;
        agente.updatePosition = false;   // el script mueve el transform, no el agente

        // Asegura que el agente empiece sobre el NavMesh
        if (NavMesh.SamplePosition(transform.position, out NavMeshHit inicio, 10f, NavMesh.AllAreas))
        {
            agente.Warp(inicio.position);
        }
        else
        {
            Debug.LogError("Venado: no hay NavMesh cerca. Hornea el NavMesh o acerca al venado a la zona azul.");
            enabled = false;
            return;
        }

        ElegirDestino();
    }

    void Update()
    {
        if (!agente.isOnNavMesh) return;

        bool llego = !agente.pathPending && agente.remainingDistance <= agente.stoppingDistance;

        if (llego && !esperando)
        {
            esperando = true;
            if (ani != null) ani.SetBool("walk", false);

            if (Random.value < probabilidadComer)
            {
                // Come: espera lo que dura la animación (ajusta a tu gusto)
                temporizador = Random.Range(8f, 14f);
                if (ani != null) ani.SetTrigger("eating");
            }
            else
            {
                temporizador = Random.Range(10f, 12f);
            }
        }

        if (esperando)
        {
            temporizador -= Time.deltaTime;
            if (temporizador <= 0f)
            {
                esperando = false;
                ElegirDestino();
            }
        }
    }

    void LateUpdate()
    {
        if (!agente.isOnNavMesh) return;

        // X y Z las da el agente; la Y sale del terreno real
        Vector3 p = agente.nextPosition;
        Terrain t = Terrain.activeTerrain;
        if (t != null)
        {
            p.y = t.SampleHeight(p) + t.transform.position.y + offsetPies;
        }
        transform.position = p;
    }

    void ElegirDestino()
    {
        for (int i = 0; i < 15; i++)
        {
            Vector2 c = Random.insideUnitCircle * radioZona;
            Vector3 punto = new Vector3(centro.x + c.x, centro.y, centro.z + c.y);

            if (NavMesh.SamplePosition(punto, out NavMeshHit hit, 8f, NavMesh.AllAreas))
            {
                Vector3 a = hit.position; a.y = 0;
                Vector3 b = centro; b.y = 0;
                if (Vector3.Distance(a, b) > radioZona) continue;

                agente.SetDestination(hit.position);
                if (ani != null) ani.SetBool("walk", true);
                return;
            }
        }
        Debug.LogWarning("Venado: no encontró un destino válido en la zona.");
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Vector3 c = Application.isPlaying ? centro :
                    (centroZona != null ? centroZona.position : transform.position);
        Gizmos.DrawWireSphere(c, radioZona);
    }
}