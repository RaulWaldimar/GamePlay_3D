using UnityEngine;

public class AjustarATerreno : MonoBehaviour
{
    [Header("Referencias")]
    public Transform modelo;               // Wolf_gris (el hijo)

    [Header("Altura")]
    public float offsetPies = 0f;          // sube o baja el modelo si queda hundido o flotando

    [Header("Pendiente")]
    public bool inclinarConPendiente = true;
    public float velocidadInclinacion = 8f;

    Quaternion rotLocalInicial;

    void Start()
    {
        if (modelo == null && transform.childCount > 0) modelo = transform.GetChild(0);
        rotLocalInicial = modelo.localRotation;
    }

    void LateUpdate()
    {
        Terrain t = Terrain.activeTerrain;
        if (t == null || modelo == null) return;

        Vector3 pos = transform.position;

        // Altura real del terreno bajo el lobo
        float y = t.SampleHeight(pos) + t.transform.position.y + offsetPies;
        modelo.position = new Vector3(pos.x, y, pos.z);

        // Inclinación según la pendiente
        if (inclinarConPendiente)
        {
            Vector3 tam = t.terrainData.size;
            Vector3 local = pos - t.transform.position;
            Vector3 normal = t.terrainData.GetInterpolatedNormal(local.x / tam.x, local.z / tam.z);

            Quaternion destino = Quaternion.FromToRotation(Vector3.up, normal)
                                 * transform.rotation * rotLocalInicial;
            modelo.rotation = Quaternion.Slerp(modelo.rotation, destino,
                                               velocidadInclinacion * Time.deltaTime);
        }
        else
        {
            modelo.localRotation = rotLocalInicial;
        }
    }
}