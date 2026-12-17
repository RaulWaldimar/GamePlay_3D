using UnityEngine;

public class Camara : MonoBehaviour
{
    [Header("Objetivos")]
    public Transform jugador;      // el Caballero (si lo dejas vacío, lo busca solo)
    public Transform ojos;         // punto vacío a la altura de los ojos

    [Header("Cambiar vista")]
    public KeyCode teclaCambiar = KeyCode.P;
    public bool empezarEnPrimeraPersona = false;

    [Header("Mouse")]
    public float sensibilidadMouse = 3f;
    public bool girarJugador = false;

    [Header("Tercera persona (igual que antes)")]
    public Vector3 offset = new Vector3(0f, 2f, -4f);
    public float suavizadoCamara = 10f;
    public float limiteAbajo = -10f;
    public float limiteArriba = 60f;

    [Header("Primera persona")]
    public Vector3 desfaseOjos = new Vector3(0f, 0f, 0.15f);
    public float limiteAbajoOjos = -80f;
    public float limiteArribaOjos = 80f;

    [Header("Ocultar cabeza en primera persona (opcional)")]
    public Renderer[] ocultarEnPrimeraPersona;

    private bool primeraPersona;
    private float yaw;
    private float pitch = 15f;
    private Camera cam;

    void Start()
    {
        cam = GetComponent<Camera>();

        if (jugador == null)
        {
            personaje p = FindFirstObjectByType<personaje>();
            if (p != null) jugador = p.transform;
        }

        if (jugador == null) return;

        yaw = jugador.eulerAngles.y;
        primeraPersona = empezarEnPrimeraPersona;
        AplicarModo();
    }

    void Update()
    {
        if (Input.GetKeyDown(teclaCambiar))
        {
            primeraPersona = !primeraPersona;
            AplicarModo();
        }
    }

    void LateUpdate()
    {
        if (jugador == null) return;
        yaw += Input.GetAxis("Mouse X") * sensibilidadMouse;
        pitch -= Input.GetAxis("Mouse Y") * sensibilidadMouse;

        if (primeraPersona)
            pitch = Mathf.Clamp(pitch, limiteAbajoOjos, limiteArribaOjos);
        else
            pitch = Mathf.Clamp(pitch, limiteAbajo, limiteArriba);

        Quaternion rotacion = Quaternion.Euler(pitch, yaw, 0f);

        if (girarJugador)
            jugador.rotation = Quaternion.Euler(0f, yaw, 0f);

        if (primeraPersona)
        {
            Vector3 posOjos = ojos != null ? ojos.position : jugador.position + Vector3.up * 1.6f;
            transform.position = posOjos + Quaternion.Euler(0f, yaw, 0f) * desfaseOjos;
            transform.rotation = rotacion;
        }
        else
        {
            Vector3 posicionDeseada = jugador.position + rotacion * offset;
            transform.position = Vector3.Lerp(transform.position, posicionDeseada, suavizadoCamara * Time.deltaTime);
            transform.LookAt(jugador.position + Vector3.up * 1.5f);
        }
    }

    void AplicarModo()
    {
        cam.nearClipPlane = primeraPersona ? 0.05f : 0.3f;

        var modo = primeraPersona
            ? UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly
            : UnityEngine.Rendering.ShadowCastingMode.On;

        foreach (var r in ocultarEnPrimeraPersona)
            if (r != null) r.shadowCastingMode = modo;
    }
}