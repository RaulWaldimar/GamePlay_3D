using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
public class EnemigoArana : MonoBehaviour, IDanable
{
    [Header("Estadísticas")]
    public int vida = 20;
    public int dano = 5;

    [Header("Detección y ataque")]
    public float rangoDeteccion = 12f;
    public float rangoAtaque = 3f;
    public float tiempoEntreAtaques = 1.5f;
    public float velocidadGiro = 10f;

    [Header("Patrulla (cerca del nido)")]
    public Transform nido;
    public float radioPatrulla = 12f;
    public float esperaMin = 1f;
    public float esperaMax = 3f;
    public float velocidadPatrulla = 1.5f;
    public float velocidadPersecucion = 4f;

    [Header("Corrección de modelo")]
    public float giroModeloY = 180;   // prueba 180, 90 o -90 si camina de lado o hacia atrás

    NavMeshAgent agente;
    Animator anim;
    Transform jugador;
    personaje scriptJugador;
    float proximoAtaque;
    float tiempoEspera;
    bool muerto;
    Vector3 centroNido;

    public bool EstaMuerto => muerto;

    void Start()
    {
        agente = GetComponent<NavMeshAgent>();
        anim = GetComponentInChildren<Animator>();

        scriptJugador = CombateUtil.BuscarJugador();
        if (scriptJugador != null)
        {
            jugador = scriptJugador.transform;
            CombateUtil.IgnorarColisionConJugador(gameObject, jugador);
        }

        centroNido = nido != null ? nido.position : transform.position;

        agente.updateRotation = false; // giramos nosotros
        agente.stoppingDistance = 0.3f;
    }

    void Update()
    {
        if (muerto) return;

        if (jugador != null)
            CombateUtil.MantenerDistanciaDelJugador(transform, jugador, agente, null, 2.2f);

        // Si el caballero murió, la araña lo ignora y vuelve a patrullar
        bool jugadorVivo = jugador != null && scriptJugador != null && !scriptJugador.muerto;

        float rangoEfectivo = Mathf.Max(rangoAtaque, 2.6f);
        float dist = jugadorVivo
            ? Vector3.Distance(transform.position, jugador.position)
            : float.MaxValue;

        if (dist <= rangoEfectivo)
            Atacando();
        else if (dist <= rangoDeteccion)
            Persiguiendo();
        else
            Patrullando();

        // Girar hacia donde camina
        if (dist > rangoEfectivo && agente.velocity.sqrMagnitude > 0.05f)
            Girar(agente.velocity);

        // Animación de caminar (siempre refleja el movimiento real)
        if (CombateUtil.AnimatorListo(anim))
            anim.SetFloat("Velocidad", agente.velocity.magnitude, 0.1f, Time.deltaTime);
    }

    void Patrullando()
    {
        agente.speed = velocidadPatrulla;
        agente.stoppingDistance = 0.3f;
        agente.isStopped = false;

        if (!agente.pathPending && agente.remainingDistance <= agente.stoppingDistance + 0.2f)
        {
            tiempoEspera -= Time.deltaTime;
            if (tiempoEspera <= 0f)
            {
                tiempoEspera = Random.Range(esperaMin, esperaMax);
                Vector3 punto = centroNido + Random.insideUnitSphere * radioPatrulla;
                punto.y = centroNido.y;
                if (NavMesh.SamplePosition(punto, out NavMeshHit hit, 5f, NavMesh.AllAreas))
                    agente.SetDestination(hit.position);
            }
        }
    }

    void Persiguiendo()
    {
        agente.speed = velocidadPersecucion;
        agente.stoppingDistance = 0.3f;
        agente.isStopped = false;

        // Destino un poco antes del jugador para no montarse encima
        Vector3 haciaMi = (transform.position - jugador.position).normalized;
        Vector3 destino = jugador.position + haciaMi * (rangoAtaque * 0.8f);
        agente.SetDestination(destino);
    }

    void Atacando()
    {
        agente.isStopped = true;
        agente.velocity = Vector3.zero;

        Girar(jugador.position - transform.position);

        if (Time.time >= proximoAtaque)
        {
            proximoAtaque = Time.time + tiempoEntreAtaques;
            Atacar();
        }
    }

    void Girar(Vector3 direccion)
    {
        direccion.y = 0;
        if (direccion.sqrMagnitude < 0.001f) return;
        Quaternion rot = Quaternion.LookRotation(direccion) * Quaternion.Euler(0, giroModeloY, 0);
        transform.rotation = Quaternion.Slerp(transform.rotation, rot, velocidadGiro * Time.deltaTime);
    }

    void Atacar()
    {
        if (anim != null)
        {
            anim.SetInteger("tipoAtaque", Random.Range(0, 3));
            anim.SetTrigger("atacar");
        }

        if (scriptJugador != null) scriptJugador.RecibirDano(dano);
    }

    public void RecibirDano(int cantidad)
    {
        if (muerto) return;
        vida -= cantidad;

        if (vida <= 0)
        {
            muerto = true;
            if (agente.isOnNavMesh)
            {
                agente.ResetPath();
                agente.isStopped = true;
            }
            agente.enabled = false;
            foreach (Collider c in GetComponentsInChildren<Collider>()) c.enabled = false;
            if (CombateUtil.TieneParametro(anim, "morir"))
            {
                CombateUtil.PrepararAnimatorParaMuerte(anim);
                anim.SetTrigger("morir");
                Destroy(gameObject, 4f);
            }
            else
            {
                Destroy(gameObject);
            }
        }
        else if (CombateUtil.AnimatorListo(anim))
        {
            anim.SetTrigger("dano");
        }
    }

    void OnDrawGizmosSelected()
    {
        Vector3 c = nido != null ? nido.position : transform.position;
        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(c, radioPatrulla);
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, rangoDeteccion);
    }
}