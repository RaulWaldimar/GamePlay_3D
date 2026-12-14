using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class personaje : MonoBehaviour
{
    [Header("Movimiento")]
    public float velocidadCaminar = 2f;
    public float velocidadCorrer = 5f;      // trote (Ctrl)
    public float velocidadSprint = 8f;      // sprint (Shift)
    public float velocidadRotacion = 10f;
    public float fuerzaSalto = 1.2f;
    public float gravedad = -20f;

    [Header("Cámara")]
    public Transform camara;
    public Vector3 offset = new Vector3(0, 2f, -4f);
    public float sensibilidadMouse = 3f;
    public float suavizadoCamara = 10f;
    public float limiteAbajo = -10f;
    public float limiteArriba = 60f;

    [Header("Combate")]
    public int vidaMaxima = 100;
    public float tiempoEntreAtaques = 0.6f;
    public float velocidadBloqueando = 1.5f;

    [Header("Animación")]
    public Animator animator;

    public int vida;
    public bool muerto;

    private CharacterController controller;
    private Vector3 velocidadVertical;
    private float yaw;
    private float pitch = 15f;
    private float proximoAtaque;
    private bool bloqueando;

    void Start()
    {
        controller = GetComponent<CharacterController>();
        vida = vidaMaxima;

        if (camara == null && Camera.main != null)
            camara = Camera.main.transform;

        if (animator == null)
            animator = GetComponentInChildren<Animator>();

        yaw = transform.eulerAngles.y;

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        if (muerto) return;

        Combate();
        Mover();
    }

    void LateUpdate()
    {
        MoverCamara();
    }

    void Combate()
    {
        // Bloquear con clic derecho (mantener)
        bloqueando = Input.GetMouseButton(1);
        animator.SetBool("bloquear", bloqueando);

        // Atacar con clic izquierdo
        if (Input.GetMouseButtonDown(0) && !bloqueando && Time.time >= proximoAtaque)
        {
            animator.SetTrigger("atacar");
            proximoAtaque = Time.time + tiempoEntreAtaques;
        }
    }

    void Mover()
    {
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

        // No se mueve mientras ataca
        bool atacando = Time.time < proximoAtaque - (tiempoEntreAtaques * 0.3f);
        if (atacando) input = Vector3.zero;

        if (input.magnitude >= 0.1f)
        {
            float anguloObjetivo = Mathf.Atan2(input.x, input.z) * Mathf.Rad2Deg + camara.eulerAngles.y;
            Quaternion rotacionObjetivo = Quaternion.Euler(0, anguloObjetivo, 0);
            transform.rotation = Quaternion.Slerp(transform.rotation, rotacionObjetivo, velocidadRotacion * Time.deltaTime);

            Vector3 direccion = rotacionObjetivo * Vector3.forward;
            controller.Move(direccion * velocidad * Time.deltaTime);
        }

        // Gravedad y salto
        if (controller.isGrounded && velocidadVertical.y < 0)
            velocidadVertical.y = -2f;

        if (Input.GetButtonDown("Jump") && controller.isGrounded && !bloqueando)
        {
            velocidadVertical.y = Mathf.Sqrt(fuerzaSalto * -2f * gravedad);
            animator.SetTrigger("saltar");
        }

        velocidadVertical.y += gravedad * Time.deltaTime;
        controller.Move(velocidadVertical * Time.deltaTime);

        // Animación: 0 = idle, 0.33 = caminar, 0.66 = trote, 1 = sprint
        float objetivo = input.magnitude >= 0.1f ? valorAnim : 0f;
        animator.SetFloat("Velocidad", objetivo, 0.1f, Time.deltaTime);
        animator.SetBool("enSuelo", controller.isGrounded);
    }

    void MoverCamara()
    {
        if (camara == null) return;

        yaw += Input.GetAxis("Mouse X") * sensibilidadMouse;
        pitch -= Input.GetAxis("Mouse Y") * sensibilidadMouse;
        pitch = Mathf.Clamp(pitch, limiteAbajo, limiteArriba);

        Quaternion rotacion = Quaternion.Euler(pitch, yaw, 0);
        Vector3 posicionDeseada = transform.position + rotacion * offset;

        camara.position = Vector3.Lerp(camara.position, posicionDeseada, suavizadoCamara * Time.deltaTime);
        camara.LookAt(transform.position + Vector3.up * 1.5f);
    }

    // El enemigo llama a esta función para hacer daño
    public void RecibirDano(int cantidad)
    {
        if (muerto) return;

        // Si está bloqueando, recibe menos daño
        if (bloqueando) cantidad = cantidad / 4;

        vida -= cantidad;

        if (vida <= 0)
        {
            vida = 0;
            muerto = true;
            animator.SetTrigger("morir");
        }
        else if (!bloqueando)
        {
            animator.SetTrigger("dano");
        }
    }
}