using System.Collections;
using UnityEngine;

/// Animacoes "fofas" feitas em codigo (sem Animator).
public static class Fofura
{
    public static float ElasticOut(float x)
    {
        if (x <= 0f) return 0f;
        if (x >= 1f) return 1f;
        float c4 = (2f * Mathf.PI) / 3f;
        return Mathf.Pow(2f, -10f * x) * Mathf.Sin((x * 10f - 0.75f) * c4) + 1f;
    }

    /// Cresce de 0 ate a escala final com overshoot elastico.
    public static IEnumerator Pop(Transform t, Vector3 escalaFinal, float duracao = 0.5f)
    {
        if (t == null) yield break;
        float tempo = 0f;
        while (tempo < duracao)
        {
            if (t == null) yield break;
            tempo += Time.deltaTime;
            t.localScale = escalaFinal * ElasticOut(Mathf.Clamp01(tempo / duracao));
            yield return null;
        }
        if (t != null) t.localScale = escalaFinal;
    }

    /// Amassadinho rapido (feedback de interacao).
    public static IEnumerator Squash(Transform t, Vector3 escalaBase, float duracao = 0.25f)
    {
        if (t == null) yield break;
        float tempo = 0f;
        while (tempo < duracao)
        {
            if (t == null) yield break;
            tempo += Time.deltaTime;
            float k = Mathf.Sin(tempo / duracao * Mathf.PI);
            t.localScale = new Vector3(escalaBase.x * (1f + 0.2f * k),
                                       escalaBase.y * (1f - 0.25f * k),
                                       escalaBase.z * (1f + 0.2f * k));
            yield return null;
        }
        if (t != null) t.localScale = escalaBase;
    }
}
