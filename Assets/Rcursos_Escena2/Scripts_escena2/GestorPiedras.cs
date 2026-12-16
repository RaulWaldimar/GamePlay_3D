using UnityEngine;
using System;

public class GestorPiedras : MonoBehaviour
{
    public static GestorPiedras Instancia;

    public int piedrasNecesarias = 3;
    public int piedras;

    public event Action<int> AlCambiarPiedras;
    public event Action AlReiniciar;

    void Awake()
    {
        Instancia = this;
    }

    public void RecogerPiedra()
    {
        piedras++;
        AlCambiarPiedras?.Invoke(piedras);
    }

    public bool TieneTodas()
    {
        return piedras >= piedrasNecesarias;
    }

    // Se llama cuando el caballero muere
    public void Reiniciar()
    {
        piedras = 0;
        AlReiniciar?.Invoke();
        AlCambiarPiedras?.Invoke(piedras);
    }
}