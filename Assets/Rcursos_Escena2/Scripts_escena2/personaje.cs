using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class personaje : MonoBehaviour
{
    [Header("Movimiento")]
    public float velocidadCaminar = 2f;
    public float velocidadCorrer = 5f;      // trote (Ctrl)
    public float velocidadSprint = 8f;      // sprint (Shift)
    public float velocidadRotacion = 10f;
    public float fuerzaSalto = 3f;
    public float gravedad = -20f;

    [Header("Cámara")]
    public Transform camara;                 // para saber hacia dónde mirar y caminar

    [Header("Combate")]
    public int vidaMaxima = 100;
    public float tiempoEntreAtaques = 0.6f;
    public float velocidadBloqueando = 1.5f;
    public int danoAtaque = 10;
    public float alcanceAtaque = 3.5f;       // distancia máxima del golpe
    public float anguloAtaque = 100f;        // cono delante del caballero
    public float retrasoGolpe = 0.3f;

    [Header("Reaparecer")]
    public Transform puntoInicio;            // arrastra aquí tu objeto PuntoInicio
    public float tiempoRespawn = 4f;         // segundos después de morir

    [Header("Animación")]
    public Animator animator;

    [Header("Interfaz")]
    public BarraVida barraVida;

    public int vida;
    public bool muerto;

    private CharacterController controller;
    private Vector3 velocidadVertical;
    private float proximoAtaque;
    private bool bloqueando;
    private Vector3 posicionInicial;
    private Quaternion rotacionInicial;
    private bool tieneMoverX;
    private bool tieneMoverZ;

    void Start()
    {
        controller = GetComponent<CharacterController>();
        vida = vidaMaxima;
        if (barraVida != null) barraVida.ActualizarVida(vida);

        if (camara == null && Camera.main != null)
            camara = Camera.main.transform;

        if (animator == null)
            animator = GetComponentInChildren<Animator>();

        // Comprueba si el Animator ya tiene los parámetros de caminar en 4 direcciones
        tieneMoverX = TieneParametro("MoverX");
        tieneMoverZ = TieneParametro("MoverZ");

        // Guarda el lugar de inicio (por si no asignas PuntoInicio)
        posicionInicial = transform.position;
        rotacionInicial = transform.rotation;

        // Al empezar la escena, aparece en el punto de inicio
        if (puntoInicio != null)
        {
            controller.enabled = false;
            transform.position = puntoInicio.position;
            transform.rotation = puntoInicio.rotation;
            controller.enabled = true;
        }

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    bool TieneParametro(string nombre)
    {
        if (animator == null) return false;
        foreach (var p in animator.parameters)
            if (p.name == nombre) return true;
        return false;
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        // Muerto: sigue cayendo hasta tocar el piso
        if (muerto)
        {
            velocidadVertical.y += gravedad * Time.deltaTime;
            controller.Move(velocidadVertical * Time.deltaTime);
            return;
        }

        Combate();
        Mover();
    }

    void Combate()
    {
        bloqueando = Input.GetMouseButton(1);
        animator.SetBool("bloquear", bloqueando);

        if (Input.GetMouseButtonDown(0) && !bloqueando && Time.time >= proximoAtaque)
        {
            animator.SetTrigger("atacar");
            proximoAtaque = Time.time + tiempoEntreAtaques;
            StartCoroutine(GolpearConRetraso());
        }
    }

    // Daña a las arañas y esqueletos que estén delante, por distancia y ángulo
    System.Collections.IEnumerator GolpearConRetraso()
    {
        yield return new WaitForSeconds(retrasoGolpe);
        if (muerto) yield break;

        EnemigoArana[] aranas = FindObjectsByType<EnemigoArana>(FindObjectsSortMode.None);
        foreach (EnemigoArana a in aranas)
        {
            if (EstaEnRango(a.transform))
                a.RecibirDano(danoAtaque);
        }

        EnemigoEsqueleto[] esqueletos = FindObjectsByType<EnemigoEsqueleto>(FindObjectsSortMode.None);
        foreach (EnemigoEsqueleto e in esqueletos)
        {
            if (EstaEnRango(e.transform))
                e.RecibirDano(danoAtaque);
        }

        foreach (EsqueletoPatrulla s in FindObjectsByType<EsqueletoPatrulla>(FindObjectsSortMode.None))
        {
            if (EstaEnRango(s.transform))
                s.RecibirDanio(danoAtaque);
        }

        foreach (LoboAlfa l in FindObjectsByType<LoboAlfa>(FindObjectsSortMode.None))
        {
            if (EstaEnRango(l.transform))
                l.RecibirDanio(danoAtaque);
        }

        foreach (tigrepatulla t in FindObjectsByType<tigrepatulla>(FindObjectsSortMode.None))
        {
            if (EstaEnRango(t.transform))
                t.RecibirDanio(danoAtaque);
        }

        foreach (Esqueleto_1 c in FindObjectsByType<Esqueleto_1>(FindObjectsSortMode.None))
        {
            if (EstaEnRango(c.transform))
                c.RecibirDanio(danoAtaque);
        }
    }

    bool EstaEnRango(Transform objetivo)
    {
        Vector3 hacia = objetivo.position - transform.position;
        hacia.y = 0;

        if (hacia.magnitude > alcanceAtaque) return false;
        if (hacia.sqrMagnitude < 0.01f) return true;

        return Vector3.Angle(transform.forward, hacia) <= anguloAtaque / 2f;
    }

    void Mover()
    {
        // Guardamos el estado del suelo ANTES de mover nada
        bool enSuelo = controller.isGrounded;

        float h = Input.GetAxisRaw("Horizontal");
        float v = Input.GetAxisRaw("Vertical");
        Vector3 input = new Vector3(h, 0, v).normalized;

        bool sprint = Input.GetKey(KeyCode.LeftShift) && !bloqueando;
        bool trote = Input.GetKey(KeyCode.LeftControl) && !bloqueando;

        float velocidad = velocidadCaminar;
        float valorAnim = 0.33f;

        if (bloqueando)  { velocidad = velocidadBloqueando; valorAnim = 0.33f; }
        else if (sprint) { velocidad = velocidadSprint;     valorAnim = 1f; }
        else if (trote)  { velocidad = velocidadCorrer;     valorAnim = 0.66f; }

        bool atacando = Time.time < proximoAtaque - (tiempoEntreAtaques * 0.3f);
        if (atacando) input = Vector3.zero;

        // El caballero siempre mira hacia donde mira la cámara
        float yawCamara = camara != null ? camara.eulerAngles.y : transform.eulerAngles.y;
        Quaternion giroCamara = Quaternion.Euler(0, yawCamara, 0);

        bool hayMovimiento = input.magnitude >= 0.1f;
        bool debeGirar = hayMovimiento || bloqueando || Time.time < proximoAtaque;

        if (debeGirar)
            transform.rotation = Quaternion.Slerp(transform.rotation, giroCamara, velocidadRotacion * Time.deltaTime);

        // Gravedad y salto (usando enSuelo, no controller.isGrounded)
        if (enSuelo && velocidadVertical.y < 0)
            velocidadVertical.y = -2f;

        if (Input.GetButtonDown("Jump") && enSuelo && !bloqueando)
        {
            velocidadVertical.y = Mathf.Sqrt(fuerzaSalto * -2f * gravedad);
            animator.SetTrigger("saltar");
        }

        velocidadVertical.y += gravedad * Time.deltaTime;

        // UN SOLO Move(): horizontal + vertical juntos
        // W adelante, S atrás, A izquierda, D derecha, sin voltear al personaje
        Vector3 movimiento = Vector3.zero;
        if (hayMovimiento)
            movimiento = (giroCamara * input) * velocidad;
        movimiento.y = velocidadVertical.y;

        controller.Move(movimiento * Time.deltaTime);

        // Animaciones
        float objetivoAnim = hayMovimiento ? valorAnim : 0f;
        animator.SetFloat("Velocidad", objetivoAnim, 0.1f, Time.deltaTime);
        animator.SetBool("enSuelo", controller.isGrounded);

        if (tieneMoverX) animator.SetFloat("MoverX", input.x * valorAnim, 0.1f, Time.deltaTime);
        if (tieneMoverZ) animator.SetFloat("MoverZ", input.z * valorAnim, 0.1f, Time.deltaTime);
    }

    // Los enemigos llaman a esta función para hacer daño
    public void RecibirDano(int cantidad)
    {
        if (muerto) return;

        if (bloqueando) cantidad = cantidad / 4;

        vida -= cantidad;
        if (barraVida != null) barraVida.ActualizarVida(vida);

        if (vida <= 0)
        {
            vida = 0;
            muerto = true;
            animator.SetTrigger("morir");
            StartCoroutine(Reaparecer());
        }
        else if (!bloqueando)
        {
            animator.SetTrigger("dano");
        }
    }

    // Espera unos segundos y vuelve al punto de inicio con la vida llena
    System.Collections.IEnumerator Reaparecer()
    {
        yield return new WaitForSeconds(tiempoRespawn);

        Vector3 destino = puntoInicio != null ? puntoInicio.position : posicionInicial;
        Quaternion giro = puntoInicio != null ? puntoInicio.rotation : rotacionInicial;

        // El Character Controller se apaga un instante para poder teletransportar
        controller.enabled = false;
        transform.position = destino;
        transform.rotation = giro;
        controller.enabled = true;

        velocidadVertical = Vector3.zero;
        vida = vidaMaxima;
        if (barraVida != null) barraVida.ActualizarVida(vida);
        bloqueando = false;
        proximoAtaque = 0f;

        // Pierde las piedras y los cofres se cierran
        if (GestorPiedras.Instancia != null)
            GestorPiedras.Instancia.Reiniciar();

        // Saca al Animator del estado de muerte
        animator.Rebind();
        animator.Update(0f);

        muerto = false;
    }
}