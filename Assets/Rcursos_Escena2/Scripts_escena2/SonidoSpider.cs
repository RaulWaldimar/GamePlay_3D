using UnityEngine;

public class SonidoSpider : StateMachineBehaviour
{
    [Header("Sonidos")]
    public AudioClip[] sonidos;

    [Header("Configuración")]
    [Range(0f, 1f)] public float volumen = 1f;
    public Vector2 rangoDeTono = new Vector2(0.9f, 1.1f);

    [Tooltip("Para caminar: suena en bucle mientras el estado esté activo")]
    public bool repetirMientrasEsteActivo;

    // Se ejecuta al entrar en el estado de la animación
    public override void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (sonidos == null || sonidos.Length == 0) return;

        var fuentes = animator.GetComponents<AudioSource>();
        if (fuentes.Length == 0) return;

        // Elige un sonido al azar de la lista
        AudioClip sonido = sonidos[Random.Range(0, sonidos.Length)];

        if (repetirMientrasEsteActivo)
        {
            // Segunda fuente de audio: bucle (caminar)
            var fuenteBucle = fuentes.Length > 1 ? fuentes[1] : fuentes[0];
            fuenteBucle.clip = sonido;
            fuenteBucle.loop = true;
            fuenteBucle.volume = volumen;
            fuenteBucle.pitch = Random.Range(rangoDeTono.x, rangoDeTono.y);
            fuenteBucle.Play();
        }
        else
        {
            // Primera fuente de audio: efectos (ataque, golpe, muerte)
            var fuenteEfectos = fuentes[0];
            fuenteEfectos.pitch = Random.Range(rangoDeTono.x, rangoDeTono.y);
            fuenteEfectos.PlayOneShot(sonido, volumen);
        }
    }

    // Se ejecuta al salir del estado de la animación
    public override void OnStateExit(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (!repetirMientrasEsteActivo) return;

        var fuentes = animator.GetComponents<AudioSource>();
        if (fuentes.Length == 0) return;

        var fuenteBucle = fuentes.Length > 1 ? fuentes[1] : fuentes[0];
        fuenteBucle.Stop();
        fuenteBucle.loop = false;
    }
}