using System.Collections;
using TMPro;
using UnityEngine;

public class CaixaVenda : MonoBehaviour, IInteragivel
{
    [Header("Visual")]
    [SerializeField] Transform visual;
    [SerializeField] Transform tampa;
    [SerializeField] float anguloAbertura = 65f;

    [Header("Audio")]
    [SerializeField] AudioClip somDeposito;

    Vector3 escalaVisual = Vector3.one;
    Quaternion rotTampaOriginal = Quaternion.identity;
    Coroutine rotinaAnim;

    void Awake()
    {
        if (visual != null) escalaVisual = visual.localScale;
        if (tampa != null) rotTampaOriginal = tampa.localRotation;
    }

    void OnEnable()  { Economia.OnVendaConfirmada += AoConfirmarVenda; }
    void OnDisable() { Economia.OnVendaConfirmada -= AoConfirmarVenda; }

    public AcaoTipo? AcaoAtual => (Economia.I != null && Economia.I.PrimeiraFlor() != null) ? AcaoTipo.Vender : (AcaoTipo?)null;

    public string Rotulo
    {
        get
        {
            var flor = Economia.I != null ? Economia.I.PrimeiraFlor() : null;
            if (flor == null) return "Caixa de venda (sem flores no estoque)";
            return "Depositar " + flor.nome + " (+$" + flor.precoVendaFlor + ")";
        }
    }

    public void Executar()
    {
        var flor = Economia.I != null ? Economia.I.PrimeiraFlor() : null;
        if (flor == null)
        {
            HUDManager.I.Toast("Sem flores para vender! Alguem precisa colher.");
            SomManager.Tocar(SomTipo.UIErro, 0.55f);
            return;
        }

        Economia.I.Vender(flor.id);
    }

    void AoConfirmarVenda(int valor)
    {
        if (HUDManager.I != null) HUDManager.I.Toast("+$" + valor + " para a estufa!");
        SomManager.TocarClipe(somDeposito, SomTipo.Vender, 0.78f);
        StartCoroutine(TextoFlutuante(valor));

        if (rotinaAnim != null) StopCoroutine(rotinaAnim);
        rotinaAnim = StartCoroutine(AnimarAbertura());
    }

    IEnumerator TextoFlutuante(int valor)
    {
        var go = new GameObject("FlutuanteValor");
        go.transform.position = transform.position + new Vector3(0f, 1.15f, 0f);

        var tmp = go.AddComponent<TextMeshPro>();
        tmp.text = "+$" + valor;
        tmp.fontSize = 5.5f;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = new Color(1f, 0.88f, 0.25f, 1f);
        tmp.rectTransform.sizeDelta = new Vector2(4f, 1.5f);

        Camera cam = Camera.main;
        float t = 0f;
        Vector3 posIni = go.transform.position;
        Color corIni = tmp.color;

        while (t < 0.95f)
        {
            t += Time.deltaTime;
            float p = Mathf.Clamp01(t / 0.95f);
            go.transform.position = posIni + Vector3.up * (1.05f * p);
            float esc = p < 0.2f ? Mathf.Lerp(0.4f, 1.15f, p / 0.2f) : Mathf.Lerp(1.15f, 1f, (p - 0.2f) / 0.8f);
            go.transform.localScale = Vector3.one * esc;
            tmp.color = new Color(corIni.r, corIni.g, corIni.b, 1f - Mathf.Pow(p, 2.2f));
            if (cam != null) go.transform.rotation = cam.transform.rotation;
            yield return null;
        }

        Destroy(go);
    }

    IEnumerator AnimarAbertura()
    {
        Transform corpo = visual != null ? visual : transform;

        if (tampa != null)
        {
            StartCoroutine(Fofura.Squash(corpo, escalaVisual, 0.22f));

            float t = 0f;
            while (t < 1f)
            {
                t += Time.deltaTime / 0.38f;
                float curva = Fofura.ElasticOut(Mathf.Clamp01(t));
                tampa.localRotation = rotTampaOriginal * Quaternion.Euler(-anguloAbertura * curva, 0f, 0f);
                yield return null;
            }

            yield return new WaitForSeconds(0.65f);

            Quaternion aberta = tampa.localRotation;
            float f = 0f;
            while (f < 1f)
            {
                f += Time.deltaTime / 0.28f;
                tampa.localRotation = Quaternion.Lerp(aberta, rotTampaOriginal, Fofura.ElasticOut(Mathf.Clamp01(f)));
                yield return null;
            }
            tampa.localRotation = rotTampaOriginal;
        }
        else
        {
            yield return Fofura.Squash(corpo, escalaVisual, 0.40f);
        }
    }
}
