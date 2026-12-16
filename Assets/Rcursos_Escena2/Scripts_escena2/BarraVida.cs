using UnityEngine;
using UnityEngine.UI;

public class BarraVida : MonoBehaviour
{
    public Image[] corazones;
    public Sprite corazonLleno;
    public Sprite corazonMedio;
    public Sprite corazonVacio;
    public int vidaMaxima = 100;

    public void ActualizarVida(int vidaActual)
    {
        vidaActual = Mathf.Clamp(vidaActual, 0, vidaMaxima);
        float vidaPorCorazon = (float)vidaMaxima / corazones.Length;

        for (int i = 0; i < corazones.Length; i++)
        {
            float vidaDeEste = vidaActual - i * vidaPorCorazon;

            if (vidaDeEste >= vidaPorCorazon)
                corazones[i].sprite = corazonLleno;
            else if (vidaDeEste >= vidaPorCorazon / 2f)
                corazones[i].sprite = corazonMedio;
            else
                corazones[i].sprite = corazonVacio;
        }
    }

    [ContextMenu("Probar vida 55")]
    void Probar() { ActualizarVida(55); }

    [ContextMenu("Probar vida 100")]
    void ProbarLlena() { ActualizarVida(100); }

    [ContextMenu("Probar vida 0")]
    void ProbarVacia() { ActualizarVida(0); }
    }