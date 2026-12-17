using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class Esqueleto_1 : MonoBehaviour
{
    [Header("Patrulla")]
    public float velocidad = 1f;
    public float velocidadGiro = 90f;   // grados por segundo
    public float radioMaximo = 10f;     // qué tanto puede alejarse de su punto inicial

    [Header("Persecución y ataque")]
    public Transform jugador;
    public float rangoDeteccion = 8f;
    public float rangoAtaque = 2.5f;
    public float velocidadCorrer = 3f;
    public float cooldownAtaque = 1.5f;

    [Header("Daño y vida")]
    public int danio = 10;
    public int vida = 100;
    bool muerto;

    float tiempoUltimoAtaque;
    int rutina;
    float cronometro;
    Animator ani;
    CharacterController controller;
    Quaternion angulo;
    Vector3 puntoInicial;

    void Start()
    {
        ani = GetComponentInChildren<Animator>();
        controller = GetComponent<CharacterController>();
        puntoInicial = transform.position;
        angulo = transform.rotation;

        if (ani == null)
            Debug.LogError("Esqueleto_1: no se encontró un Animator en " + name);

        // Si no se arrastró el jugador, lo busca por el tag "Player"
        if (jugador == null)
        {
            GameObject obj = GameObject.FindGameObjectWithTag("Player");
            if (obj != null) jugador = obj.transform;
            else Debug.LogWarning("Esqueleto_1: no hay jugador asignado ni ningún objeto con el tag Player.");
        }
    }

    void Update()
    {
        if (muerto) return;
        Comportamiento_Esqueleto1();
    }

    public void Comportamiento_Esqueleto1()
    {
        // ---------- Persecución y ataque ----------
        if (jugador != null)
        {
            // Distancia en horizontal (ignora diferencias de altura del pivote)
            Vector3 dir = jugador.position - transform.position;
            dir.y = 0;
            float dist = dir.magnitude;

            if (dist <= rangoDeteccion)
            {
                if (dir != Vector3.zero)
                {
                    transform.rotation = Quaternion.RotateTowards(
                        transform.rotation,
                        Quaternion.LookRotation(dir),
                        velocidadGiro * 2f * Time.deltaTime);
                }

                if (dist > rangoAtaque)
                {
                    controller.SimpleMove(transform.forward * velocidadCorrer);
                    ani.SetBool("walk", true);
                    ani.SetBool("run", true);
                }
                else
                {
                    ani.SetBool("run", false);
                    ani.SetBool("walk", false);

                    // Mínimo 1 segundo entre golpes para que no te mate al instante
                    if (Time.time - tiempoUltimoAtaque >= Mathf.Max(cooldownAtaque, 1f))
                    {
                        ani.SetTrigger("attack");
                        tiempoUltimoAtaque = Time.time;
                        Invoke(nameof(Golpe), 0.5f); // momento del impacto
                    }
                }
                return; // salta el comportamiento de patrulla
            }
            else
            {
                ani.SetBool("run", false);
            }
        }

        // ---------- Patrulla ----------
        cronometro += Time.deltaTime;
        if (cronometro >= 4f)
        {
            rutina = Random.Range(0, 2);
            cronometro = 0;
        }

        // Si se aleja demasiado, vuelve hacia su punto inicial
        if (Vector3.Distance(transform.position, puntoInicial) > radioMaximo)
        {
            Vector3 dir = puntoInicial - transform.position;
            dir.y = 0;
            if (dir != Vector3.zero)
            {
                angulo = Quaternion.LookRotation(dir);
            }
            rutina = 2;
        }

        switch (rutina)
        {
            case 0:
                ani.SetBool("walk", false);
                break;

            case 1:
                angulo = Quaternion.Euler(0, Random.Range(0f, 360f), 0);
                rutina = 2;
                break;

            case 2:
                transform.rotation = Quaternion.RotateTowards(
                    transform.rotation, angulo, velocidadGiro * Time.deltaTime);
                controller.SimpleMove(transform.forward * velocidad);
                ani.SetBool("walk", true);
                break;
        }
    }

    // El golpe que te quita vida
    void Golpe()
    {
        if (muerto || jugador == null) return;

        Vector3 dir = jugador.position - transform.position;
        dir.y = 0;
        if (dir.magnitude > rangoAtaque + 0.5f) return;

        personaje p = jugador.GetComponent<personaje>();
        if (p != null) p.RecibirDano(danio);
        else Debug.LogWarning("Esqueleto_1: el jugador no tiene el script personaje.");
    }

    // El caballero llama a esta función
    public void RecibirDanio(int cantidad)
    {
        if (muerto) return;

        vida -= cantidad;
        if (vida <= 0)
        {
            muerto = true;
            CancelInvoke();
            controller.enabled = false;
            if (ani != null) ani.enabled = false;
            transform.rotation = Quaternion.Euler(-90f, transform.eulerAngles.y, 0f); // cae de espaldas
            Destroy(gameObject, 3f);
        }
    }
}