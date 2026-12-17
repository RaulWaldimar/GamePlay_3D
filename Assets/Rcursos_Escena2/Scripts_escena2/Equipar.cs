using UnityEngine;

public class Equipar : MonoBehaviour
{
    [Header("Prefabs")]
    public GameObject espadaPrefab;
    public GameObject escudoPrefab;

    [Header("Ajuste espada (mano derecha)")]
    public Vector3 posEspada;
    public Vector3 rotEspada;
    public Vector3 escalaEspada = Vector3.one;

    [Header("Ajuste escudo (antebrazo izquierdo)")]
    public Vector3 posEscudo;
    public Vector3 rotEscudo;
    public Vector3 escalaEscudo = Vector3.one;

    private GameObject espada;
    private GameObject escudo;

    void Start()
    {
        Animator ani = GetComponentInChildren<Animator>();
        if (ani == null || !ani.isHuman)
        {
            Debug.LogWarning("[Equipar] El Animator en '" + name + "' no tiene un Avatar Humanoid válido; se omite equipar espada y escudo.");
            return;
        }

        Transform manoDer = ani.GetBoneTransform(HumanBodyBones.RightHand);
        Transform brazoIzq = ani.GetBoneTransform(HumanBodyBones.LeftLowerArm);

        espada = Crear(espadaPrefab, manoDer);
        escudo = Crear(escudoPrefab, brazoIzq);
    }

    void LateUpdate()
    {
        Aplicar(espada, posEspada, rotEspada, escalaEspada);
        Aplicar(escudo, posEscudo, rotEscudo, escalaEscudo);
    }

    GameObject Crear(GameObject prefab, Transform hueso)
    {
        if (prefab == null || hueso == null)
        {
            Debug.LogWarning("Falta prefab o hueso: " + (prefab != null ? prefab.name : "sin prefab"));
            return null;
        }

        GameObject obj = Instantiate(prefab, hueso);
        foreach (Collider c in obj.GetComponentsInChildren<Collider>())
            c.enabled = false;
        return obj;
    }

    void Aplicar(GameObject obj, Vector3 pos, Vector3 rot, Vector3 escala)
    {
        if (obj == null) return;
        obj.transform.localPosition = pos;
        obj.transform.localRotation = Quaternion.Euler(rot);
        obj.transform.localScale = escala;
    }
}