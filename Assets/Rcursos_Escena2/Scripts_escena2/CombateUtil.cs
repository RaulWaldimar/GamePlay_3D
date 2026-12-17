using UnityEngine;
using UnityEngine.AI;

public interface IDanable
{
    void RecibirDano(int cantidad);
    bool EstaMuerto { get; }
    Transform transform { get; }
}

public static class CombateUtil
{
    public static personaje BuscarJugador()
    {
        personaje p = Object.FindFirstObjectByType<personaje>();
        if (p != null) return p;

        GameObject obj = GameObject.FindWithTag("Player");
        if (obj != null) return obj.GetComponentInParent<personaje>();
        return null;
    }

    /// <summary>
    /// Evita que los colliders / CharacterController de los enemigos empujen físicamente al caballero.
    /// </summary>
    public static void IgnorarColisionConJugador(GameObject enemigo, Transform jugador)
    {
        if (enemigo == null || jugador == null) return;

        Collider[] colsJugador = jugador.GetComponentsInChildren<Collider>(true);
        Collider[] colsEnemigo = enemigo.GetComponentsInChildren<Collider>(true);

        foreach (Collider cj in colsJugador)
        {
            if (cj == null || cj.isTrigger) continue;
            foreach (Collider ce in colsEnemigo)
            {
                if (ce == null || ce.isTrigger || cj == ce) continue;
                Physics.IgnoreCollision(cj, ce, true);
            }
        }
    }

    /// <summary>
    /// Calcula un punto frente al jugador a una distancia segura para que el enemigo no se encime ni lo atraviese.
    /// </summary>
    public static Vector3 PosicionCercaSinEncimarse(Vector3 posEnemigo, Vector3 posJugador, float distanciaSegura)
    {
        Vector3 dir = posEnemigo - posJugador;
        dir.y = 0f;
        if (dir.sqrMagnitude < 0.001f) dir = Vector3.forward;
        return posJugador + dir.normalized * Mathf.Max(1.5f, distanciaSegura);
    }

    /// <summary>
    /// Mantiene al enemigo a una distancia mínima del caballero moviendo SOLO al enemigo hacia atrás
    /// para que nunca lo atraviese ni lo empuje.
    /// </summary>
    public static void MantenerDistanciaDelJugador(
        Transform enemigo,
        Transform jugador,
        NavMeshAgent agent,
        CharacterController cc,
        float distanciaMinima)
    {
        if (enemigo == null || jugador == null) return;

        Vector3 delta = enemigo.position - jugador.position;
        delta.y = 0f;
        float dist = delta.magnitude;

        if (dist >= distanciaMinima) return;

        Vector3 dir = dist > 0.001f ? (delta / dist) : -enemigo.forward;
        dir.y = 0f;
        if (dir.sqrMagnitude < 0.001f) dir = Vector3.forward;
        dir.Normalize();

        float empuje = Mathf.Min(distanciaMinima - dist, 8f * Time.deltaTime);

        if (agent != null && agent.enabled && agent.isOnNavMesh)
        {
            agent.Move(dir * empuje);
        }
        else if (cc != null && cc.enabled)
        {
            cc.Move(dir * empuje);
        }
        else
        {
            enemigo.position += dir * empuje;
        }
    }

    public static bool AnimatorListo(Animator anim)
    {
        return anim != null && anim.isActiveAndEnabled && anim.runtimeAnimatorController != null;
    }

    public static bool TieneParametro(Animator anim, string nombre)
    {
        if (!AnimatorListo(anim)) return false;
        foreach (var p in anim.parameters)
        {
            if (p.name == nombre) return true;
        }
        return false;
    }

    public static bool TieneParametro(Animator anim, int hash)
    {
        if (!AnimatorListo(anim)) return false;
        foreach (var p in anim.parameters)
        {
            if (p.nameHash == hash) return true;
        }
        return false;
    }

    /// <summary>
    /// Limpia triggers pendientes y velocidad antes de reproducir la animación de muerte.
    /// </summary>
    public static void PrepararAnimatorParaMuerte(Animator anim)
    {
        if (!AnimatorListo(anim)) return;
        foreach (var p in anim.parameters)
        {
            if (p.type == AnimatorControllerParameterType.Trigger &&
                p.name != "morir" && p.name != "Dead" && p.name != "Die")
            {
                anim.ResetTrigger(p.nameHash);
            }
            else if (p.type == AnimatorControllerParameterType.Float &&
                     (p.name == "Speed" || p.name == "Velocidad"))
            {
                anim.SetFloat(p.nameHash, 0f);
            }
            else if (p.type == AnimatorControllerParameterType.Bool &&
                     (p.name == "IdleExtra" || p.name == "walk" || p.name == "run"))
            {
                anim.SetBool(p.nameHash, false);
            }
        }
    }
}
