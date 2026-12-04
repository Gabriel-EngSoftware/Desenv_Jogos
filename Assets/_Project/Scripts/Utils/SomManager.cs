using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class SomManager : MonoBehaviour
{
    static SomManager _i;
    static BancoSons _banco;

    readonly List<AudioSource> pool = new List<AudioSource>();
    readonly Dictionary<int, float> ultimoTempo = new Dictionary<int, float>();
    int indice;
    float proximoAmbiente = 5f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Resetar()
    {
        _i = null;
        _banco = null;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void IniciarNaCena()
    {
        Instancia();
    }

    static SomManager Instancia()
    {
        if (_i != null) return _i;
        var go = new GameObject("SomManager");
        DontDestroyOnLoad(go);
        _i = go.AddComponent<SomManager>();
        _i.InicializarPool();
        return _i;
    }

    static BancoSons Banco()
    {
        if (_banco == null) _banco = Resources.Load<BancoSons>("BancoSons");
        return _banco;
    }

    void InicializarPool()
    {
        for (int i = 0; i < 8; i++)
        {
            var src = gameObject.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.spatialBlend = 0f;
            pool.Add(src);
        }
    }

    void Update()
    {
        if (SceneManager.GetActiveScene().name != "01_Estufa") return;
        if (Time.unscaledTime < proximoAmbiente) return;
        proximoAmbiente = Time.unscaledTime + Random.Range(11f, 22f);

        var b = Banco();
        var clip = b != null ? b.Sorteio(SomTipo.AmbientePassaro) : null;
        if (clip != null) TocarInterno(clip, 0.14f, 0.06f);
    }

    public static void Tocar(SomTipo tipo, float volume = 0.8f, float varPitch = 0.05f)
    {
        var inst = Instancia();
        float agora = Time.unscaledTime;
        int chave = (int)tipo;
        if (inst.ultimoTempo.TryGetValue(chave, out float ult) && agora - ult < 0.045f)
            return;
        inst.ultimoTempo[chave] = agora;

        var b = Banco();
        var clip = b != null ? b.Sorteio(tipo) : null;
        if (clip != null) inst.TocarInterno(clip, volume, varPitch);
    }

    public static void TocarClipe(AudioClip clip, SomTipo fallback, float volume = 0.8f, float varPitch = 0.05f)
    {
        if (clip != null)
        {
            Instancia().TocarInterno(clip, volume, varPitch);
            return;
        }
        Tocar(fallback, volume, varPitch);
    }

    void TocarInterno(AudioClip clip, float volume, float varPitch)
    {
        if (clip == null || pool.Count == 0) return;
        AudioSource src = pool[indice];
        indice = (indice + 1) % pool.Count;
        src.pitch = varPitch > 0f ? Random.Range(1f - varPitch, 1f + varPitch) : 1f;
        src.volume = Mathf.Clamp01(volume);
        src.PlayOneShot(clip);
    }
}
