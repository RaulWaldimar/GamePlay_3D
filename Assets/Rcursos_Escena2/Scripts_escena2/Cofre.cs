using System.Collections;
using UnityEngine;

public class Cofre : MonoBehaviour
{
    [Header("Interacción automática")]
    public float tiempoEsperaTrasContacto = 2f;   // segundos después del contacto para abrirse
    public float radioDeteccionExtra = 2.2f;      // respaldo por distancia además del trigger

    [Header("Opcionales")]
    public GameObject piedraVisual;     // la piedra que aparece al abrir
    public GameObject modeloCerrado;
    public GameObject modeloAbierto;

    [Header("Animación")]
    public Animator animator;
    [Range(0f, 1f)] public float puntoAbierto = 0.7f;

    private bool animando;
    private bool abierto;
    private bool activado;
    private Coroutine rutinaApertura;
    private Transform jugador;

    void Start()
    {
        if (animator == null) animator = GetComponent<Animator>();

        personaje p = CombateUtil.BuscarJugador();
        if (p != null) jugador = p.transform;

        if (GestorPiedras.Instancia != null)
            GestorPiedras.Instancia.AlReiniciar += Cerrar;

        Cerrar();
    }

    void OnDestroy()
    {
        if (GestorPiedras.Instancia != null)
            GestorPiedras.Instancia.AlReiniciar -= Cerrar;
    }

    void Update()
    {
        if (animando && animator != null && animator.runtimeAnimatorController != null)
        {
            AnimatorStateInfo estado = animator.GetCurrentAnimatorStateInfo(0);
            if (estado.normalizedTime >= puntoAbierto)
            {
                animator.speed = 0f;
                animando = false;
            }
        }

        if (abierto || activado) return;

        if (jugador == null)
        {
            personaje p = CombateUtil.BuscarJugador();
            if (p != null) jugador = p.transform;
        }

        if (jugador != null)
        {
            Vector3 delta = jugador.position - transform.position;
            delta.y = 0f;
            if (delta.magnitude <= radioDeteccionExtra && Mathf.Abs(jugador.position.y - transform.position.y) <= 2.5f)
            {
                IniciarApertura();
            }
        }
    }

    void IniciarApertura()
    {
        if (abierto || activado) return;
        activado = true;
        rutinaApertura = StartCoroutine(EsperarYAbrir());
    }

    IEnumerator EsperarYAbrir()
    {
        if (tiempoEsperaTrasContacto > 0f)
            yield return new WaitForSeconds(tiempoEsperaTrasContacto);

        rutinaApertura = null;
        if (!abierto) Abrir();
    }

    void Abrir()
    {
        abierto = true;

        if (animator != null && animator.runtimeAnimatorController != null)
        {
            animator.enabled = true;
            animator.speed = 1f;
            animator.Rebind();
            animator.Update(0f);
            animando = true;
        }

        if (piedraVisual != null) piedraVisual.SetActive(true);
        if (modeloCerrado != null) modeloCerrado.SetActive(false);
        if (modeloAbierto != null) modeloAbierto.SetActive(true);

        if (GestorPiedras.Instancia != null)
            GestorPiedras.Instancia.RecogerPiedra();
    }

    void Cerrar()
    {
        if (rutinaApertura != null)
        {
            StopCoroutine(rutinaApertura);
            rutinaApertura = null;
        }

        abierto = false;
        activado = false;

        if (animator != null && animator.runtimeAnimatorController != null)
        {
            animando = false;
            animator.enabled = true;
            animator.speed = 1f;
            animator.Rebind();
            animator.Update(0f);
            animator.enabled = false;
        }

        if (piedraVisual != null) piedraVisual.SetActive(false);
        if (modeloCerrado != null) modeloCerrado.SetActive(true);
        if (modeloAbierto != null) modeloAbierto.SetActive(false);
    }

    void OnTriggerEnter(Collider other)
    {
        if (abierto || activado) return;
        if (other.CompareTag("Player") || other.GetComponentInParent<personaje>() != null)
            IniciarApertura();
    }
}
