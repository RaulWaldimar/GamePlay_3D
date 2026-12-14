using UnityEngine;

[RequireComponent(typeof(Terrain))]
public class MontanasBorde : MonoBehaviour
{
    [Header("Tamaño (en metros)")]
    public float anchoMetros = 12f;     // ancho de la pared; empieza cerca de tu Brush Size (8)
    public float alturaMetros = 15f;    // altura máxima de la pared
    [Range(0f, 1f)] public float variacion = 0.5f;  // 0 = pared pareja, 1 = muy irregular
    public float escalaRuido = 12f;     // más alto = picos más pequeños y seguidos
    public int semilla = 0;

    [Header("Lados donde se generan")]
    public bool oeste = true;
    public bool este  = true;
    public bool sur   = true;
    public bool norte = true;

    [SerializeField, HideInInspector] private float[] copiaOriginal;
    [SerializeField, HideInInspector] private int resCopia;

    TerrainData Data => GetComponent<Terrain>().terrainData;

    [ContextMenu("Generar montañas")]
    public void Generar()
    {
        TerrainData data = Data;
        int res = data.heightmapResolution;
        Vector3 size = data.size;

#if UNITY_EDITOR
        UnityEditor.Undo.RegisterCompleteObjectUndo(data, "Generar montañas");
        UnityEditor.Undo.RegisterCompleteObjectUndo(this, "Generar montañas");
#endif

        if (copiaOriginal == null || copiaOriginal.Length == 0 || resCopia != res)
            GuardarCopia(data, res);

        float[,] h = LeerCopia(res);

        Random.InitState(semilla);
        float offX = Random.value * 1000f;
        float offY = Random.value * 1000f;

        float alturaNorm = alturaMetros / size.y;   // altura como fracción de Terrain Height
        if (alturaNorm > 1f)
            Debug.LogWarning("alturaMetros supera el Terrain Height; aumenta Terrain Height en Terrain Settings.");

        for (int y = 0; y < res; y++)
        {
            for (int x = 0; x < res; x++)
            {
                float u = x / (res - 1f);
                float v = y / (res - 1f);

                // Distancia en metros al borde más cercano entre los lados activados
                float dist = float.MaxValue;
                if (oeste) dist = Mathf.Min(dist, u * size.x);
                if (este)  dist = Mathf.Min(dist, (1f - u) * size.x);
                if (sur)   dist = Mathf.Min(dist, v * size.z);
                if (norte) dist = Mathf.Min(dist, (1f - v) * size.z);

                if (dist >= anchoMetros) continue;   // fuera de la franja: no se toca

                // 1 en el borde, 0 al llegar al ancho indicado
                float t = 1f - dist / anchoMetros;
                t = t * t * (3f - 2f * t);

                // Ruido para que la altura cambie a lo largo de la pared
                float n = Mathf.PerlinNoise(u * escalaRuido + offX, v * escalaRuido + offY) * 0.7f
                        + Mathf.PerlinNoise(u * escalaRuido * 3f + offX, v * escalaRuido * 3f + offY) * 0.3f;
                float factor = Mathf.Lerp(1f, n, variacion);

                h[y, x] = Mathf.Clamp01(h[y, x] + t * factor * alturaNorm);
            }
        }
        data.SetHeights(0, 0, h);
    }

    [ContextMenu("Restaurar original")]
    public void Restaurar()
    {
        if (copiaOriginal == null || copiaOriginal.Length == 0)
        {
            Debug.LogWarning("No hay copia guardada para restaurar.");
            return;
        }

        TerrainData data = Data;
        if (data.heightmapResolution != resCopia)
        {
            Debug.LogWarning("La resolución del terrain cambió; no se puede restaurar.");
            return;
        }

#if UNITY_EDITOR
        UnityEditor.Undo.RegisterCompleteObjectUndo(data, "Restaurar terrain");
        UnityEditor.Undo.RegisterCompleteObjectUndo(this, "Restaurar terrain");
#endif

        data.SetHeights(0, 0, LeerCopia(resCopia));
        copiaOriginal = null;
    }

    [ContextMenu("Descartar copia (usar terreno actual como base)")]
    public void DescartarCopia()
    {
        copiaOriginal = null;
        Debug.Log("Copia descartada. La próxima generación usará el terreno actual como base.");
    }

    void GuardarCopia(TerrainData data, int res)
    {
        float[,] h = data.GetHeights(0, 0, res, res);
        copiaOriginal = new float[res * res];
        for (int y = 0; y < res; y++)
            for (int x = 0; x < res; x++)
                copiaOriginal[y * res + x] = h[y, x];
        resCopia = res;
    }

    float[,] LeerCopia(int res)
    {
        float[,] h = new float[res, res];
        for (int y = 0; y < res; y++)
            for (int x = 0; x < res; x++)
                h[y, x] = copiaOriginal[y * res + x];
        return h;
    }
}