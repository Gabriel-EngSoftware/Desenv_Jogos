using System.Collections;
using System.Text;
using Photon.Pun;
using Photon.Realtime;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// HUD 2D da cena 01_Estufa (Canvas Screen Space - Overlay).
public class HUDManager : MonoBehaviourPunCallbacks
{
    public static HUDManager I { get; private set; }

    [Header("Papel")]
    [SerializeField] TMP_Text papelTxt;
    [SerializeField] Image painelPapel;

    [Header("Economia compartilhada")]
    [SerializeField] TMP_Text dinheiroTxt;
    [SerializeField] TMP_Text sementesTxt;
    [SerializeField] TMP_Text floresTxt;
    [SerializeField] TMP_Text estoquePosTxt;
    [SerializeField] Image iconeDinheiro;
    [SerializeField] Image iconeSementes;
    [SerializeField] Image iconeFlores;

    [Header("Avisos")]
    [SerializeField] TMP_Text promptTxt;
    [SerializeField] GameObject painelPrompt;
    [SerializeField] TMP_Text toastTxt;
    [SerializeField] TMP_Text jogadoresTxt;
    [SerializeField] TMP_Text pedidoTxt;

    int ultimoDinheiro = int.MinValue;
    int ultimasSementes = int.MinValue;
    int ultimasFlores = int.MinValue;
    Coroutine toastRoutine;

    GameObject PromptRoot => painelPrompt != null ? painelPrompt : (promptTxt != null ? promptTxt.gameObject : null);

    void Awake()
    {
        I = this;
        if (PromptRoot != null) PromptRoot.SetActive(false);
        if (toastTxt != null) toastTxt.gameObject.SetActive(false);
    }

    public override void OnEnable()
    {
        base.OnEnable();
        Economia.OnMudou += AtualizarEconomia;
        Economia.OnPedidoConcluido += AoConcluirPedido;
        RoleManager.OnPapelMudou += AtualizarPapel;
    }

    public override void OnDisable()
    {
        base.OnDisable();
        Economia.OnMudou -= AtualizarEconomia;
        Economia.OnPedidoConcluido -= AoConcluirPedido;
        RoleManager.OnPapelMudou -= AtualizarPapel;
    }

    void Start()
    {
        AtualizarEconomia();
        if (RoleManager.I != null) AtualizarPapel(RoleManager.I.MeuPapel);
        AtualizarLista();
    }

    public override void OnPlayerEnteredRoom(Player p) { AtualizarLista(); }
    public override void OnPlayerLeftRoom(Player p) { AtualizarLista(); }

    public override void OnDisconnected(DisconnectCause cause)
    {
        if (jogadoresTxt != null) jogadoresTxt.text = "Desconectado (" + cause + ")";
        Toast("Conexao perdida: " + cause);
    }

    void AtualizarPapel(Papel p)
    {
        Color cor = Roles.Cor(p);
        if (painelPapel != null)
        {
            painelPapel.color = Color.Lerp(new Color(0.88f, 0.66f, 0.44f, 1f), new Color(cor.r, cor.g, cor.b, 1f), 0.35f);
            if (papelTxt != null) papelTxt.color = Color.white;
        }
        else if (papelTxt != null)
        {
            papelTxt.color = cor;
        }

        if (papelTxt != null) papelTxt.text = "Seu Papel: " + Roles.Nome(p);
        if (papelTxt != null) if (papelTxt != null) if (papelTxt != null) StartCoroutine(Fofura.Pop(papelTxt.transform, Vector3.one, 0.4f));
        AtualizarLista();
    }

    void AtualizarEconomia()
    {
        if (Economia.I == null) return;

        int dinheiro = Economia.I.Dinheiro;
        int sementes = Economia.I.TotalSementes();
        int flores = Economia.I.TotalFlores();

        if (dinheiroTxt != null)
        {
            dinheiroTxt.text = "$ " + dinheiro;
            if (dinheiro != ultimoDinheiro && ultimoDinheiro != int.MinValue)
            {
                StartCoroutine(Fofura.Squash(dinheiroTxt.transform, Vector3.one, 0.25f));
                if (iconeDinheiro != null) StartCoroutine(Fofura.Squash(iconeDinheiro.transform, Vector3.one, 0.25f));
            }
        }
        if (sementesTxt != null)
        {
            sementesTxt.text = "Sementes: " + sementes;
            if (sementes != ultimasSementes && ultimasSementes != int.MinValue && iconeSementes != null)
                StartCoroutine(Fofura.Squash(iconeSementes.transform, Vector3.one, 0.25f));
        }
        if (floresTxt != null)
        {
            floresTxt.text = "Flores: " + flores;
            if (flores != ultimasFlores && ultimasFlores != int.MinValue && iconeFlores != null)
                StartCoroutine(Fofura.Squash(iconeFlores.transform, Vector3.one, 0.25f));
        }
        if (estoquePosTxt != null)
            estoquePosTxt.text = "Estoque: " + Economia.I.ResumoEstoque();

        ultimoDinheiro = dinheiro;
        ultimasSementes = sementes;
        ultimasFlores = flores;
        AtualizarPedido();
    }

    void AtualizarPedido()
    {
        if (pedidoTxt == null || Economia.I == null) return;
        string florId = Economia.I.PedidoFlorId;
        var sem = CatalogoLoja.I != null ? CatalogoLoja.I.Semente(florId) : null;
        string nomeFlor = sem != null ? sem.nome : florId;
        int prog = Economia.I.PedidoProgresso;
        int meta = Mathf.Max(1, Economia.I.PedidoMeta);
        int bonus = Economia.I.PedidoBonus;
        int num = Mathf.Max(1, Economia.I.PedidoNumero);
        string trava = (!string.IsNullOrEmpty(florId) && !Economia.I.EstaDesbloqueado(florId))
            ? " <color=#B85C1C>(Desbloquear)</color>" : "";
        pedidoTxt.text = $"<b>PEDIDO #{num}</b>{trava}\n{nomeFlor}: {prog}/{meta}  <color=#388A30>(+${bonus})</color>";
    }

    void AoConcluirPedido(string nomeFlor, int bonus)
    {
        Toast($"Pedido concluido ({nomeFlor})! +${bonus} bonus!");
        SomManager.Tocar(SomTipo.Desbloquear, 0.80f);
        if (pedidoTxt != null) StartCoroutine(Fofura.Pop(pedidoTxt.transform, Vector3.one, 0.4f));
    }

    static readonly string[] CoresJogadores = { "#F08C3A", "#3B9AE8", "#3BB268", "#E65C92" };

    void AtualizarLista()
    {
        if (jogadoresTxt == null || !PhotonNetwork.InRoom) return;
        var lista = Roles.Ordenados();
        var sb = new StringBuilder();
        for (int i = 0; i < lista.Length; i++)
        {
            if (i > 0) sb.AppendLine();
            string cor = CoresJogadores[i % CoresJogadores.Length];
            string voce = lista[i].IsLocal ? " <color=#8A6A52>(voce)</color>" : "";
            string papel = Roles.Nome(Roles.Obter(i, lista.Length));
            sb.Append($"<color={cor}>●</color> <b>{lista[i].NickName}</b>{voce} <color=#8A6A52>· {papel}</color>");
        }
        jogadoresTxt.text = sb.ToString();
    }

    public void MostrarPrompt(string texto, Color cor)
    {
        var r = PromptRoot;
        if (r == null || promptTxt == null) return;
        if (!r.activeSelf) r.SetActive(true);
        if (promptTxt.text != texto) if (promptTxt.text != texto) if (promptTxt.text != texto) promptTxt.text = texto;
        promptTxt.color = cor;
    }

    public void EsconderPrompt()
    {
        var r = PromptRoot;
        if (r != null && r.activeSelf) r.SetActive(false);
    }

    public void DefinirPapelVisivel(bool visivel)
    {
        if (painelPapel != null) painelPapel.gameObject.SetActive(visivel);
        else if (papelTxt != null) papelTxt.gameObject.SetActive(visivel);
    }

    public void Toast(string msg)
    {
        if (toastTxt == null) return;
        toastTxt.text = msg;
        toastTxt.gameObject.SetActive(true);
        if (toastRoutine != null) StopCoroutine(toastRoutine);
        toastRoutine = StartCoroutine(ToastRoutine());
    }

    IEnumerator ToastRoutine()
    {
        yield return Fofura.Pop(toastTxt.transform, Vector3.one, 0.35f);
        yield return new WaitForSeconds(1.8f);
        toastTxt.gameObject.SetActive(false);
    }
}