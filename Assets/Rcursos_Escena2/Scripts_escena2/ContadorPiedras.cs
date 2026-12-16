using UnityEngine;
using UnityEngine.UI;

public class ContadorPiedras : MonoBehaviour
{
    public Image[] iconos;
    public Color colorVacio = new Color(0.15f, 0.15f, 0.15f, 0.7f);
    public Color colorLleno = Color.white;

    void Start()
    {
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
        for (int i = 0; i < iconos.Length; i++)
            iconos[i].color = (i < piedras) ? colorLleno : colorVacio;
    }
}