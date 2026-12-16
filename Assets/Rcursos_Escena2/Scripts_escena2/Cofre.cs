using UnityEngine;

public class Cofre : MonoBehaviour
{
    public KeyCode teclaAbrir = KeyCode.E;

    [Header("Opcionales")]
    public GameObject piedraVisual;     // la piedra que aparece al abrir
    public GameObject modeloCerrado;
    public GameObject modeloAbierto;

    
    [Header("Animación")]
    public Animator animator;
    [Range(0f, 1f)] public float puntoAbierto = 0.5f;
    private bool animando;

    private bool abierto;
    private bool jugadorCerca;

    void Start()
    {
        if (animator == null) animator = GetComponent<Animator>();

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
        if (animando && animator != null)
        {
            AnimatorStateInfo estado = animator.GetCurrentAnimatorStateInfo(0);
            if (estado.normalizedTime >= puntoAbierto)
            {
                animator.speed = 0f;
                animando = false;
            }
        }

        if (jugadorCerca && !abierto && Input.GetKeyDown(teclaAbrir))
            Abrir();
    }

    void Abrir()
    {
        abierto = true;
        
        if (animator != null)
        {
            animator.enabled = true;
            animator.speed = 1f;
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
        abierto = false;

        
        if (animator != null)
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
        if (other.CompareTag("Player")) jugadorCerca = true;
    }

    void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player")) jugadorCerca = false;
    }
}