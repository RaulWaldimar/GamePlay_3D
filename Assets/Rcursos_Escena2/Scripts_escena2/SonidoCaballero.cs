using UnityEngine;

public class SonidoCaballero : StateMachineBehaviour
{
    [Header("Sonidos")]
    public AudioClip[] sonidos;

    [Header("Configuración")]
    [Range(0f, 1f)] public float volumen = 1f;
    public Vector2 rangoDeTono = new Vector2(0.95f, 1.05f);

    // Se ejecuta al entrar en el estado de la animación
    public override void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (sonidos == null || sonidos.Length == 0) return;

        var fuente = animator.GetComponent<AudioSource>();
        if (fuente == null) return;

        // Elige un sonido al azar de la lista
        AudioClip sonido = sonidos[Random.Range(0, sonidos.Length)];

        fuente.pitch = Random.Range(rangoDeTono.x, rangoDeTono.y);
        fuente.PlayOneShot(sonido, volumen);
    }
}