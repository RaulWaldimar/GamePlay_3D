using UnityEngine;

public class ArbolesParaNavMesh : MonoBehaviour
{
    public Terrain terreno;

    [Header("Si un prefab no tiene CapsuleCollider se usan estos valores")]
    public float radioPorDefecto = 0.4f;
    public float alturaPorDefecto = 4f;

    [Header("Margen extra alrededor del tronco")]
    public float margen = 0f;

    [Header("Ignorar árboles cuyo prefab contenga estas palabras")]
    public string[] ignorarNombres = { "poppy", "mushroom", "seta" };

    [ContextMenu("Generar colliders de árboles")]
    void Generar()
    {
        Borrar();

        TerrainData td = terreno.terrainData;
        TreePrototype[] prototipos = td.treePrototypes;

        foreach (TreeInstance ti in td.treeInstances)
        {
            GameObject prefab = prototipos[ti.prototypeIndex].prefab;

            // Salta hongos y otros objetos pequeños
            if (prefab != null)
            {
                bool ignorar = false;
                foreach (string n in ignorarNombres)
                {
                    if (prefab.name.ToLower().Contains(n.ToLower())) { ignorar = true; break; }
                }
                if (ignorar) continue;
            }

            float radio = radioPorDefecto;
            float altura = alturaPorDefecto;
            Vector3 centro;

            CapsuleCollider cp = prefab != null ? prefab.GetComponentInChildren<CapsuleCollider>() : null;

            if (cp != null)
            {
                float escalaPrefab = Mathf.Max(prefab.transform.localScale.x, prefab.transform.localScale.z);
                radio = cp.radius * escalaPrefab * ti.widthScale;
                altura = cp.height * prefab.transform.localScale.y * ti.heightScale;
                centro = cp.center * ti.heightScale;
            }
            else
            {
                radio *= ti.widthScale;
                altura *= ti.heightScale;
                centro = new Vector3(0, altura / 2f, 0);
            }

            Vector3 pos = Vector3.Scale(ti.position, td.size) + terreno.transform.position;

            GameObject g = new GameObject("ArbolNav");
            g.transform.SetParent(transform);
            g.transform.position = pos;

            CapsuleCollider c = g.AddComponent<CapsuleCollider>();
            c.radius = radio + margen;
            c.height = Mathf.Max(altura, c.radius * 2f);
            c.center = centro;
        }
    }

    [ContextMenu("Borrar colliders de árboles")]
    void Borrar()
    {
        for (int i = transform.childCount - 1; i >= 0; i--)
            DestroyImmediate(transform.GetChild(i).gameObject);
    }
}