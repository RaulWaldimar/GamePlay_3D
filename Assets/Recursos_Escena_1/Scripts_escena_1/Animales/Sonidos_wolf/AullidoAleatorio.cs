using UnityEngine;

public class AullidoAleatorio : MonoBehaviour
{
    public float esperaMinima = 20f;
    public float esperaMaxima = 60f;

    private AudioSource audioSource;

    void Start()
    {
        audioSource = GetComponent<AudioSource>();
        Invoke(nameof(Aullar), Random.Range(esperaMinima, esperaMaxima));
    }

    void Aullar()
    {
        audioSource.pitch = Random.Range(0.9f, 1.1f);
        audioSource.volume = Random.Range(0.5f, 0.8f);
        audioSource.Play();
        Invoke(nameof(Aullar), Random.Range(esperaMinima, esperaMaxima));
    }
}