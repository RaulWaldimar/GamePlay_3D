using UnityEngine;

public class enemigo1 : MonoBehaviour
{
    [Header("Deambular")]
    public int rutina;
    public float cronometro;
    public Animator ani;
    public Quaternion angulo;
    public float grado;
    public float velocidadCaminar = 1f;

    [Header("Detección")]
    public float rangoVision = 10f;       // Distancia máxima a la que ve al personaje
    public float anguloVision = 120f;     // Campo de visión (grados, frente al enemigo)
    public float alturaOjos = 1.5f;       // Altura desde donde "mira" el enemigo
    public LayerMask capasObstaculos = ~0; // Capas que pueden bloquear la vista

    [Header("Persecución")]
    public float velocidadPerseguir = 3f;
    public float velocidadGiro = 180f;
    public float distanciaParar = 1.5f;   // Se detiene cerca del personaje

    private Transform objetivo;
    private bool persiguiendo;

    void Start()
    {
        ani = GetComponent<Animator>();

        // Busca al personaje por su script
        personaje p = FindFirstObjectByType<personaje>();
        if (p != null)
            objetivo = p.transform;
    }

    bool VeAlPersonaje()
    {
        if (objetivo == null) return false;

        Vector3 origen = transform.position + Vector3.up * alturaOjos;
        Vector3 destino = objetivo.position + Vector3.up * 1f;
        Vector3 direccion = destino - origen;

        // 1. ¿Está dentro del rango?
        if (direccion.magnitude > rangoVision) return false;

        // 2. ¿Está dentro del ángulo de visión?
        Vector3 planoDir = new Vector3(direccion.x, 0, direccion.z);
        if (Vector3.Angle(transform.forward, planoDir) > anguloVision / 2f) return false;

        // 3. ¿Hay algo en medio (árbol, pared, etc.)?
        if (Physics.Raycast(origen, direccion.normalized, out RaycastHit hit, rangoVision, capasObstaculos, QueryTriggerInteraction.Ignore))
        {
            return hit.collider.GetComponentInParent<personaje>() != null;
        }

        return false;
    }

    void Perseguir()
    {
        Vector3 direccion = objetivo.position - transform.position;
        direccion.y = 0;

        // Si ya está cerca, se detiene
        if (direccion.magnitude <= distanciaParar)
        {
            ani.SetBool("walk", false);
            return;
        }

        // Girar hacia el personaje
        Quaternion rotacionObjetivo = Quaternion.LookRotation(direccion);
        transform.rotation = Quaternion.RotateTowards(transform.rotation, rotacionObjetivo, velocidadGiro * Time.deltaTime);

        // Avanzar
        transform.Translate(Vector3.forward * velocidadPerseguir * Time.deltaTime);
        ani.SetBool("walk", true);
    }

    public void Comportamiento_Enemigo()
    {
        cronometro += 1 * Time.deltaTime;
        if (cronometro >= 4)
        {
            rutina = Random.Range(0, 2);
            cronometro = 0;
        }

        switch (rutina)
        {
            case 0:
                ani.SetBool("walk", false);
                break;

            case 1:
                grado = Random.Range(0, 360);
                angulo = Quaternion.Euler(0, grado, 0);
                rutina++;
                break;

            case 2:
                transform.rotation = Quaternion.RotateTowards(transform.rotation, angulo, 0.5f);
                transform.Translate(Vector3.forward * velocidadCaminar * Time.deltaTime);
                ani.SetBool("walk", true);
                break;
        }
    }

    void Update()
    {
        persiguiendo = VeAlPersonaje();

        if (persiguiendo)
            Perseguir();
        else
            Comportamiento_Enemigo();
    }

    // Dibuja el rango de visión en la ventana Scene (solo para ayudarte a ajustar)
    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, rangoVision);

        Vector3 izq = Quaternion.Euler(0, -anguloVision / 2f, 0) * transform.forward * rangoVision;
        Vector3 der = Quaternion.Euler(0, anguloVision / 2f, 0) * transform.forward * rangoVision;
        Gizmos.color = Color.red;
        Gizmos.DrawRay(transform.position, izq);
        Gizmos.DrawRay(transform.position, der);
    }
}