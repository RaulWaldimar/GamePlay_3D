using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class Esqueleto_1 : MonoBehaviour
{
    public float velocidad = 1f;
    public float velocidadGiro = 90f;   // grados por segundo
    public float radioMaximo = 10f;     // qué tanto puede alejarse de su punto inicial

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
    }

    void Update()
    {
        Comportamiento_Esqueleto1();
    }

    public void Comportamiento_Esqueleto1()
    {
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
            angulo = Quaternion.LookRotation(dir);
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
                // SimpleMove aplica gravedad y respeta el terrain
                controller.SimpleMove(transform.forward * velocidad);
                ani.SetBool("walk", true);
                break;
        }
    }
}
