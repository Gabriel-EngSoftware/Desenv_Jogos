using Photon.Pun;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MenuPausa : MonoBehaviourPunCallbacks
{
    public static bool Aberto => EstadoUI.Atual == TelaUI.Pausa;

    const string PrefVolume = "Cozy_Volume";

    [SerializeField] GameObject raizModal;
    [SerializeField] GameObject painel;
    [SerializeField] Button botaoContinuar;
    [SerializeField] Button botaoFechar;
    [SerializeField] Button botaoTelaCheia;
    [SerializeField] Button botaoLobby;
    [SerializeField] Button botaoAbrirHUD;
    [SerializeField] Button botaoModoTouch;
    [SerializeField] Slider sliderVolume;
    [SerializeField] TMP_Text volumeValorTxt;
    [SerializeField] TMP_Text infoSalaTxt;

    bool saindoParaLobby;

    void Awake()
    {
        if (raizModal != null) raizModal.SetActive(false);
        EstadoUI.Definir(TelaUI.Jogando);

        float vol = PlayerPrefs.GetFloat(PrefVolume, 1f);
        AudioListener.volume = vol;
        if (sliderVolume != null)
        {
            sliderVolume.SetValueWithoutNotify(vol);
            sliderVolume.onValueChanged.AddListener(MudarVolume);
        }
        AtualizarTextoVolume(vol);

        if (botaoContinuar != null) botaoContinuar.onClick.AddListener(Fechar);
        if (botaoFechar != null) botaoFechar.onClick.AddListener(Fechar);
        if (botaoTelaCheia != null) botaoTelaCheia.onClick.AddListener(AlternarTelaCheia);
        if (botaoLobby != null) botaoLobby.onClick.AddListener(VoltarAoLobby);
        if (botaoAbrirHUD != null) botaoAbrirHUD.onClick.AddListener(Alternar);
        if (botaoModoTouch != null) botaoModoTouch.onClick.AddListener(AlternarModoTouch);
    }

    void OnDestroy()
    {
        if (EstadoUI.Atual == TelaUI.Pausa) EstadoUI.Definir(TelaUI.Jogando);
    }

    void Update()
    {
        if (Time.frameCount == EstadoUI.FrameMudanca) return;
        var kb = Keyboard.current;
        if (kb == null || !kb.escapeKey.wasPressedThisFrame) return;

        if (EstadoUI.Atual == TelaUI.Pausa) Fechar();
        else if (EstadoUI.Atual == TelaUI.Jogando) Abrir();
    }

    public void Alternar()
    {
        if (Aberto) Fechar();
        else if (EstadoUI.Atual == TelaUI.Jogando) Abrir();
    }

    public void Abrir()
    {
        if (EstadoUI.Atual != TelaUI.Jogando) return;
        EstadoUI.Definir(TelaUI.Pausa);
        SomManager.Tocar(SomTipo.UIConfirmar, 0.50f);
        if (raizModal != null) raizModal.SetActive(true);
        AtualizarInfo();
        if (painel != null) StartCoroutine(Fofura.Pop(painel.transform, Vector3.one, 0.30f));
    }

    public void Fechar()
    {
        if (!Aberto) return;
        SomManager.Tocar(SomTipo.UICancelar, 0.45f);
        if (raizModal != null) raizModal.SetActive(false);
        EstadoUI.Definir(TelaUI.Jogando);
    }

    void AtualizarInfo()
    {
        if (infoSalaTxt != null)
        {
            if (PhotonNetwork.OfflineMode)
                infoSalaTxt.text = "Modo Offline (Teste)";
            else if (PhotonNetwork.InRoom && PhotonNetwork.CurrentRoom != null)
                infoSalaTxt.text = $"Sala: {PhotonNetwork.CurrentRoom.Name}  |  Regiao: {PhotonNetwork.CloudRegion}";
            else
                infoSalaTxt.text = "Estufa";
        }
        AtualizarTextoTelaCheia();
        AtualizarTextoTouch();
    }

    void MudarVolume(float v)
    {
        AudioListener.volume = v;
        PlayerPrefs.SetFloat(PrefVolume, v);
        AtualizarTextoVolume(v);
    }

    void AtualizarTextoVolume(float v)
    {
        if (volumeValorTxt != null) volumeValorTxt.text = Mathf.RoundToInt(v * 100f) + "%";
    }

    void AlternarTelaCheia()
    {
        SomManager.Tocar(SomTipo.UISelecionar, 0.50f);
        Screen.fullScreen = !Screen.fullScreen;
        AtualizarTextoTelaCheia();
    }

    void AtualizarTextoTelaCheia()
    {
        if (botaoTelaCheia == null) return;
        var t = botaoTelaCheia.GetComponentInChildren<TMP_Text>(true);
        if (t != null) t.text = Screen.fullScreen ? "SAIR TELA CHEIA" : "TELA CHEIA";
    }

    void AlternarModoTouch()
    {
        SomManager.Tocar(SomTipo.UISelecionar, 0.50f);
        if (ControlesTouch.I != null) ControlesTouch.I.AlternarModo();
        AtualizarTextoTouch();
    }

    void AtualizarTextoTouch()
    {
        if (botaoModoTouch == null) return;
        var t = botaoModoTouch.GetComponentInChildren<TMP_Text>(true);
        if (t == null) return;
        string estado = "AUTO";
        if (ControlesTouch.I != null)
        {
            if (ControlesTouch.I.ModoAtual == ModoTouch.Ligado) estado = "LIGADO";
            else if (ControlesTouch.I.ModoAtual == ModoTouch.Desligado) estado = "DESLIGADO";
        }
        t.text = "CONTROLES TOUCH: " + estado;
    }

    void VoltarAoLobby()
    {
        if (saindoParaLobby) return;
        saindoParaLobby = true;
        SomManager.Tocar(SomTipo.UICancelar, 0.55f);
        if (botaoLobby != null) botaoLobby.interactable = false;
        var t = botaoLobby != null ? botaoLobby.GetComponentInChildren<TMP_Text>(true) : null;
        if (t != null) t.text = "Saindo...";

        EstadoUI.Definir(TelaUI.Jogando);
        if (PhotonNetwork.InRoom)
            PhotonNetwork.LeaveRoom();
        else
            SceneManager.LoadScene("00_Lobby");
    }

    public override void OnLeftRoom()
    {
        if (!saindoParaLobby) return;
        SceneManager.LoadScene("00_Lobby");
    }
}
