using UnityEngine;

public class EsqueletoPatrulla_1 : MonoBehaviour
{
    public float velocidad = 2f;
    public float distanciaPatrulla = 4f;

    private Vector3 puntoInicial;
    private Vector3 destino;
    private Animator animator;

    void Start()
    {
        puntoInicial = transform.position;
        destino = puntoInicial + transform.forward * distanciaPatrulla;
        animator = GetComponent<Animator>();
        animator.SetBool("isWalking", true);
    }

    void Update()
    {
        transform.position = Vector3.MoveTowards(transform.position, destino, velocidad * Time.deltaTime);

        Vector3 direccion = (destino - transform.position).normalized;
        if (direccion != Vector3.zero)
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(direccion), Time.deltaTime * 5f);

        if (Vector3.Distance(transform.position, destino) < 0.2f)
        {
            destino = (destino == puntoInicial) ? puntoInicial + transform.forward * distanciaPatrulla : puntoInicial;
        }
    }
}
