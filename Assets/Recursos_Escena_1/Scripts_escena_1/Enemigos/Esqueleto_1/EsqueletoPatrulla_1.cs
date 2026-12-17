using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class Esqueleto_1 : MonoBehaviour, IDanable
{
    [Header("Patrulla")]
    public float velocidad = 1f;
    public float velocidadGiro = 90f;
    public float radioMaximo = 10f;

    [Header("Persecución y ataque")]
    public Transform jugador;
    public float rangoDeteccion = 10f;
    public float rangoAtaque = 2.2f;
    public float velocidadCorrer = 3f;
    public float cooldownAtaque = 1.5f;
    public float retrasoGolpe = 0.35f;

    [Header("Combate")]
    public int vida = 100;
    public int danio = 10;

    float tiempoUltimoAtaque;
    int rutina;
    float cronometro;
    bool muerto;
    Animator ani;
    CharacterController controller;
    personaje scriptJugador;
    Quaternion angulo;
    Vector3 puntoInicial;
    bool tieneWalk, tieneRun, tieneAttack, tieneDead, tieneHit;

    public bool EstaMuerto => muerto;

    void Start()
    {
        ani = GetComponentInChildren<Animator>();
        controller = GetComponent<CharacterController>();
        puntoInicial = transform.position;
        angulo = transform.rotation;
        if (vida <= 0) vida = 100;

        tieneWalk   = CombateUtil.TieneParametro(ani, "walk");
        tieneRun    = CombateUtil.TieneParametro(ani, "run");
        tieneAttack = CombateUtil.TieneParametro(ani, "attack");
        tieneDead   = CombateUtil.TieneParametro(ani, "Dead");
        tieneHit    = CombateUtil.TieneParametro(ani, "Hit");

        BuscarJugador();
    }

    void BuscarJugador()
    {
        if (scriptJugador == null)
        {
            scriptJugador = jugador != null
                ? jugador.GetComponentInParent<personaje>()
                : CombateUtil.BuscarJugador();
        }
        if (scriptJugador != null)
        {
            jugador = scriptJugador.transform;
            CombateUtil.IgnorarColisionConJugador(gameObject, jugador);
        }
    }

    void Update()
    {
        if (muerto) return;
        if (jugador == null || scriptJugador == null) BuscarJugador();
        if (jugador != null)
            CombateUtil.MantenerDistanciaDelJugador(transform, jugador, null, controller, 1.8f);
        Comportamiento_Esqueleto1();
    }

    public void Comportamiento_Esqueleto1()
    {
        bool jugadorVivo = jugador != null && (scriptJugador == null || !scriptJugador.muerto);
        float rangoEfectivo = Mathf.Max(rangoAtaque, 2.2f);

        if (jugadorVivo)
        {
            Vector3 dir = jugador.position - transform.position;
            dir.y = 0;
            float dist = dir.magnitude;

            if (dist <= rangoDeteccion)
            {
                if (dir != Vector3.zero)
                {
                    transform.rotation = Quaternion.RotateTowards(
                        transform.rotation,
                        Quaternion.LookRotation(dir),
                        velocidadGiro * 2f * Time.deltaTime);
                }

                if (dist > rangoEfectivo)
                {
                    controller.SimpleMove(transform.forward * velocidadCorrer);
                    if (tieneWalk) ani.SetBool("walk", true);
                    if (tieneRun) ani.SetBool("run", true);
                }
                else
                {
                    controller.SimpleMove(Vector3.zero);
                    if (tieneRun) ani.SetBool("run", false);
                    if (tieneWalk) ani.SetBool("walk", false);

                    if (Time.time - tiempoUltimoAtaque >= cooldownAtaque)
                    {
                        if (tieneAttack) ani.SetTrigger("attack");
                        tiempoUltimoAtaque = Time.time;
                        Invoke(nameof(AplicarDanio), retrasoGolpe);
                    }
                }
                return;
            }
            else
            {
                if (tieneRun) ani.SetBool("run", false);
            }
        }
        else
        {
            if (tieneRun) ani.SetBool("run", false);
        }

        // ---------- Patrulla ----------
        cronometro += Time.deltaTime;
        if (cronometro >= 4f)
        {
            rutina = Random.Range(0, 2);
            cronometro = 0;
        }

        if (Vector3.Distance(transform.position, puntoInicial) > radioMaximo)
        {
            Vector3 dir = puntoInicial - transform.position;
            dir.y = 0;
            if (dir != Vector3.zero) angulo = Quaternion.LookRotation(dir);
            rutina = 2;
        }

        switch (rutina)
        {
            case 0:
                if (tieneWalk) ani.SetBool("walk", false);
                break;

            case 1:
                angulo = Quaternion.Euler(0, Random.Range(0f, 360f), 0);
                rutina = 2;
                break;

            case 2:
                transform.rotation = Quaternion.RotateTowards(
                    transform.rotation, angulo, velocidadGiro * Time.deltaTime);
                controller.SimpleMove(transform.forward * velocidad);
                if (tieneWalk) ani.SetBool("walk", true);
                break;
        }
    }

    void AplicarDanio()
    {
        if (muerto || jugador == null || scriptJugador == null || scriptJugador.muerto) return;
        Vector3 dir = jugador.position - transform.position;
        dir.y = 0f;
        float rangoEfectivo = Mathf.Max(rangoAtaque, 2.2f);
        if (dir.magnitude <= rangoEfectivo + 0.7f)
            scriptJugador.RecibirDano(danio);
    }

    public void RecibirDano(int cantidad)
    {
        if (muerto) return;
        vida -= cantidad;
        if (vida <= 0)
        {
            muerto = true;
            CancelInvoke();
            controller.enabled = false;
            foreach (Collider c in GetComponentsInChildren<Collider>()) c.enabled = false;
            if (tieneDead)
            {
                CombateUtil.PrepararAnimatorParaMuerte(ani);
                ani.SetBool("Dead", true);
                Destroy(gameObject, 5f);
            }
            else
            {
                // Sin animación de muerte configurada: desaparece inmediatamente
                Destroy(gameObject);
            }
        }
        else if (tieneHit)
        {
            ani.SetTrigger("Hit");
        }
    }
}
