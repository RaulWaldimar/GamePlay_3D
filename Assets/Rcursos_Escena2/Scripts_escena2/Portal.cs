using UnityEngine;
using UnityEngine.SceneManagement;

public class Portal : MonoBehaviour
{
    public string nombreEscenaSiguiente = "Escena3";
    public bool requiereTodasLasPiedras = false;

    [Header("Objetos")]
    public GameObject bloqueo;          // pared invisible que impide pasar
    public GameObject efectoAbierto;    // opcional: luz o partículas al abrir

    private bool abierto;

    void Start()
    {
        if (!requiereTodasLasPiedras)
        {
            abierto = true;
            if (bloqueo != null) bloqueo.SetActive(false);
            if (efectoAbierto != null) efectoAbierto.SetActive(true);
            return;
        }

        if (GestorPiedras.Instancia != null)
        {
            GestorPiedras.Instancia.AlCambiarPiedras += Actualizar;
            Actualizar(GestorPiedras.Instancia.piedras);
        }
    }

    void OnDestroy()
    {
        if (GestorPiedras.Instancia != null)
            GestorPiedras.Instancia.AlCambiarPiedras -= Actualizar;
    }

    void Actualizar(int piedras)
    {
        abierto = GestorPiedras.Instancia.TieneTodas();

        if (bloqueo != null) bloqueo.SetActive(!abierto);
        if (efectoAbierto != null) efectoAbierto.SetActive(abierto);
    }

    void OnTriggerEnter(Collider other)
    {
        if (abierto && other.CompareTag("Player"))
            SceneManager.LoadScene(nombreEscenaSiguiente);
    }
}