using UnityEngine;
using UnityEngine.UI;

public class ContadorPiedras : MonoBehaviour
{
    public Image[] iconos;

    void Start()
    {
        Actualizar(0); // empiezan ocultas

        if (GestorPiedras.Instancia != null)
        {
            GestorPiedras.Instancia.AlCambiarPiedras += Actualizar;
            Actualizar(GestorPiedras.Instancia.piedras);
        }
        else Debug.LogWarning("ContadorPiedras: falta un objeto con el script GestorPiedras en la escena.");
    }

    void OnDestroy()
    {
        if (GestorPiedras.Instancia != null)
            GestorPiedras.Instancia.AlCambiarPiedras -= Actualizar;
    }

    void Actualizar(int piedras)
    {
        if (iconos == null) return;

        for (int i = 0; i < iconos.Length; i++)
            if (iconos[i] != null)
                iconos[i].enabled = i < piedras;
    }
}