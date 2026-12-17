using UnityEngine;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(Collider))]
public class CarpaCambioEscena : MonoBehaviour
{
    [Header("Siguiente nivel")]
    public string nombreEscenaSiguiente = "Escena2";

    private bool cargando;

    void Awake()
    {
        Collider col = GetComponent<Collider>();
        if (col != null) col.isTrigger = true;
    }

    void OnTriggerEnter(Collider other)
    {
        if (cargando) return;

        if (other.CompareTag("Player") || other.GetComponentInParent<personaje>() != null)
        {
            cargando = true;
            SceneManager.LoadScene(nombreEscenaSiguiente);
        }
    }
}
