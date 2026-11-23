using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public enum ModoTouch { Auto = 0, Ligado = 1, Desligado = 2 }

public class ControlesTouch : MonoBehaviour
{
    const string PrefModo = "Cozy_ModoTouch";

    public static ControlesTouch I { get; private set; }
    public static bool Ativos => I != null && I.ativos;
    public static Vector2 Direcao => (Ativos && I.joystick != null) ? I.joystick.Direcao : Vector2.zero;

    [SerializeField] GameObject painelTouch;
    [SerializeField] JoystickTouch joystick;

    [Header("Gameplay")]
    [SerializeField] GameObject grupoGameplay;
    [SerializeField] BotaoTouchSegurar botaoPular;
    [SerializeField] BotaoTouchSegurar botaoInteragir;
    [SerializeField] Image fundoInteragir;
    [SerializeField] TMP_Text textoInteragir;
    [SerializeField] BotaoTouchSegurar botaoRemover;
    [SerializeField] Button botaoConstruir;

    [Header("Construcao")]
    [SerializeField] GameObject grupoConstrucao;
    [SerializeField] BotaoTouchSegurar botaoColocar;
    [SerializeField] Image fundoColocar;
    [SerializeField] BotaoTouchSegurar botaoGirar;
    [SerializeField] Button botaoSairConstruir;

    ModoTouch modo;
    bool detectouToque;
    bool ativos;

    public ModoTouch ModoAtual => modo;

    void Awake()
    {
        I = this;
        modo = (ModoTouch)Mathf.Clamp(PlayerPrefs.GetInt(PrefModo, 0), 0, 2);

        if (botaoConstruir != null)
            botaoConstruir.onClick.AddListener(() =>
            {
                if (ModoConstrucao.Local != null) ModoConstrucao.Local.Ligar();
            });

        if (botaoSairConstruir != null)
            botaoSairConstruir.onClick.AddListener(() =>
            {
                if (ModoConstrucao.Local != null) ModoConstrucao.Local.Desligar();
            });

        AtualizarEstado();
    }

    void OnDestroy()
    {
        if (I == this) I = null;
    }

    void Update()
    {
        if (modo == ModoTouch.Auto)
        {
            var ts = Touchscreen.current;
            if (ts != null && ts.primaryTouch.press.wasPressedThisFrame)
                detectouToque = true;
        }

        AtualizarEstado();
    }

    void AtualizarEstado()
    {
        if (modo == ModoTouch.Ligado) ativos = true;
        else if (modo == ModoTouch.Desligado) ativos = false;
        else ativos = Application.isMobilePlatform || detectouToque;

        bool mostrar = ativos && !EstadoUI.EmModal;
        if (painelTouch != null && painelTouch.activeSelf != mostrar)
            painelTouch.SetActive(mostrar);

        if (!mostrar) return;

        bool construindo = EstadoUI.Atual == TelaUI.Construindo;
        if (grupoGameplay != null && grupoGameplay.activeSelf == construindo)
            grupoGameplay.SetActive(!construindo);
        if (grupoConstrucao != null && grupoConstrucao.activeSelf != construindo)
            grupoConstrucao.SetActive(construindo);
    }

    public void AlternarModo()
    {
        modo = (ModoTouch)(((int)modo + 1) % 3);
        PlayerPrefs.SetInt(PrefModo, (int)modo);
        AtualizarEstado();
    }

    public void AtualizarInteracao(AcaoTipo? acao, bool pode, bool podeRemover)
    {
        if (botaoRemover != null)
        {
            bool mostrarRem = podeRemover && acao != AcaoTipo.Colocar;
            if (botaoRemover.gameObject.activeSelf != mostrarRem)
                botaoRemover.gameObject.SetActive(mostrarRem);
        }

        if (textoInteragir != null)
            textoInteragir.text = (acao.HasValue && !pode) ? (NomeAcao(acao) + "\n(Outro)") : NomeAcao(acao);

        if (fundoInteragir != null)
        {
            if (!acao.HasValue)
                fundoInteragir.color = new Color(0.92f, 0.88f, 0.80f, 0.55f);
            else if (pode)
                fundoInteragir.color = UITema.Folha;
            else
                fundoInteragir.color = new Color(UITema.Amora.r, UITema.Amora.g, UITema.Amora.b, 0.78f);
        }
    }

    public void LimparInteracao()
    {
        AtualizarInteracao(null, false, false);
    }

    public void AtualizarConstrucao(bool temItem, bool lugarOk)
    {
        if (botaoColocar != null && botaoColocar.gameObject.activeSelf != temItem)
            botaoColocar.gameObject.SetActive(temItem);
        if (botaoGirar != null && botaoGirar.gameObject.activeSelf != temItem)
            botaoGirar.gameObject.SetActive(temItem);

        if (fundoColocar != null)
            fundoColocar.color = lugarOk ? UITema.Folha : UITema.CinzaForte;
    }

    static string NomeAcao(AcaoTipo? acao)
    {
        if (!acao.HasValue) return "Usar";
        switch (acao.Value)
        {
            case AcaoTipo.Plantar: return "Plantar";
            case AcaoTipo.Regar:   return "Regar";
            case AcaoTipo.Colher:  return "Colher";
            case AcaoTipo.Vender:  return "Vender";
            case AcaoTipo.Comprar: return "Comprar";
            case AcaoTipo.Colocar: return "Pegar";
            default:               return "Usar";
        }
    }

    public static bool PuloPressionado()      => Ativos && I.botaoPular != null && I.botaoPular.Pressionado;
    public static bool SegurandoPulo()        => Ativos && I.botaoPular != null && I.botaoPular.Segurando;
    public static bool InteragirPressionado() => Ativos && I.botaoInteragir != null && I.botaoInteragir.Pressionado;
    public static bool RemoverPressionado()   => Ativos && I.botaoRemover != null && I.botaoRemover.Pressionado;
    public static bool ColocarPressionado()   => Ativos && I.botaoColocar != null && I.botaoColocar.Pressionado;
    public static bool GirarPressionado()     => Ativos && I.botaoGirar != null && I.botaoGirar.Pressionado;
}
