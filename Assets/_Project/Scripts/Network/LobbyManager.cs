using Photon.Pun;
using Photon.Realtime;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// Cena 00_Lobby: conecta, entra na sala por codigo e o Master inicia o jogo.
public class LobbyManager : MonoBehaviourPunCallbacks
{
    const string PrefNick = "Cozy_Nick";

    [SerializeField] TMP_InputField nomeInput, salaInput;
    [SerializeField] TMP_Text status, jogadoresTxt;
    [SerializeField] Button botaoEntrar, botaoIniciar;
    [SerializeField] string cenaJogo = "01_Estufa";

    [Header("UI Aprimorada")]
    [SerializeField] GameObject painelConectar, painelSala;
    [SerializeField] Button botaoSair;
    [SerializeField] TMP_Text salaTituloTxt, dicaAguardandoTxt;

    bool entrarPendente;
    string salaPendente;
    int tentativasReconexao;

    void Awake()
    {
        Application.runInBackground = true;
        PhotonNetwork.AutomaticallySyncScene = true;
        PhotonNetwork.KeepAliveInBackground = 60f;
        PhotonNetwork.NetworkingClient.LoadBalancingPeer.DisconnectTimeout = 30000;

        if (botaoSair != null) botaoSair.onClick.AddListener(BotaoSair);
        if (nomeInput != null)
        {
            string salvo = PlayerPrefs.GetString(PrefNick, "");
            if (!string.IsNullOrEmpty(salvo)) nomeInput.text = salvo;
            nomeInput.onSubmit.AddListener(_ => BotaoEntrar());
        }
        if (salaInput != null)
            salaInput.onSubmit.AddListener(_ => BotaoEntrar());
    }

    void Start()
    {
        if (PhotonNetwork.OfflineMode) PhotonNetwork.OfflineMode = false;
        if (botaoIniciar != null) botaoIniciar.gameObject.SetActive(false);

        if (PhotonNetwork.InRoom)
        {
            AtualizarSala();
            return;
        }

        MostrarModoConectar();

        if (PhotonNetwork.IsConnectedAndReady)
        {
            DefinirStatus($"Conectado ({PhotonNetwork.CloudRegion})! Escolha nome e sala.", UITema.Folha);
            if (botaoEntrar != null) botaoEntrar.interactable = true;
        }
        else
        {
            if (botaoEntrar != null) botaoEntrar.interactable = false;
            DefinirStatus("Conectando ao servidor...", UITema.Mel);
            if (!PhotonNetwork.IsConnected)
                PhotonNetwork.ConnectUsingSettings();
        }
    }

    public override void OnConnectedToMaster()
    {
        tentativasReconexao = 0;
        Debug.Log($"[Lobby] OnConnectedToMaster! Regiao: {PhotonNetwork.CloudRegion}");

        if (entrarPendente)
        {
            entrarPendente = false;
            EntrarNaSala(salaPendente);
            return;
        }

        DefinirStatus($"Conectado ({PhotonNetwork.CloudRegion})! Escolha nome e sala.", UITema.Folha);
        if (botaoEntrar != null) botaoEntrar.interactable = true;
    }

    public override void OnDisconnected(DisconnectCause cause)
    {
        Debug.LogWarning("[Lobby] OnDisconnected: " + cause);
        MostrarModoConectar();

        if (cause == DisconnectCause.DisconnectByClientLogic || cause == DisconnectCause.ApplicationQuit)
        {
            DefinirStatus("Desconectado: " + cause, UITema.TintaSuave);
            if (botaoEntrar != null) botaoEntrar.interactable = true;
            return;
        }

        if (tentativasReconexao < 3)
        {
            tentativasReconexao++;
            if (botaoEntrar != null) botaoEntrar.interactable = false;
            DefinirStatus($"Conexao perdida ({cause}). Reconectando...", UITema.Mel);
            PhotonNetwork.ConnectUsingSettings();
        }
        else
        {
            entrarPendente = false;
            if (botaoEntrar != null) botaoEntrar.interactable = true;
            DefinirStatus($"Desconectado ({cause}). Clique Entrar para reconectar.", UITema.Amora);
        }
    }

    public void BotaoEntrar()
    {
        SomManager.Tocar(SomTipo.UIConfirmar, 0.55f);
        string nick = (nomeInput != null && !string.IsNullOrWhiteSpace(nomeInput.text))
            ? nomeInput.text.Trim()
            : "Jogador" + Random.Range(100, 999);

        PhotonNetwork.NickName = nick;
        PlayerPrefs.SetString(PrefNick, nick);

        string sala = (salaInput != null && !string.IsNullOrWhiteSpace(salaInput.text))
            ? salaInput.text.Trim()
            : "estufa";

        Debug.Log($"[Lobby] BotaoEntrar clicado. Nome='{nick}', Sala='{sala}', Ready={PhotonNetwork.IsConnectedAndReady}, State={PhotonNetwork.NetworkClientState}");

        if (!PhotonNetwork.IsConnectedAndReady)
        {
            entrarPendente = true;
            salaPendente = sala;
            if (botaoEntrar != null) botaoEntrar.interactable = false;
            DefinirStatus("Reconectando ao servidor...", UITema.Mel);
            if (!PhotonNetwork.IsConnected)
                PhotonNetwork.ConnectUsingSettings();
            return;
        }

        EntrarNaSala(sala);
    }

    void EntrarNaSala(string sala)
    {
        if (botaoEntrar != null) botaoEntrar.interactable = false;
        DefinirStatus($"Entrando na sala '{sala}'...", UITema.Mel);
        bool ok = PhotonNetwork.JoinOrCreateRoom(sala, new RoomOptions { MaxPlayers = 4 }, TypedLobby.Default);
        Debug.Log($"[Lobby] JoinOrCreateRoom('{sala}') -> {ok} (State={PhotonNetwork.NetworkClientState})");
        if (!ok)
        {
            if (botaoEntrar != null) botaoEntrar.interactable = true;
            DefinirStatus("Nao foi possivel enviar pedido. Tente novamente.", UITema.Amora);
        }
    }

    public void BotaoIniciar()
    {
        if (!PhotonNetwork.InRoom || !PhotonNetwork.IsMasterClient) return;
        SomManager.Tocar(SomTipo.SalaEntrar, 0.75f);
        Debug.Log("[Lobby] BotaoIniciar clicado. Carregando " + cenaJogo);
        PhotonNetwork.LoadLevel(cenaJogo);
    }

    public void BotaoSair()
    {
        if (!PhotonNetwork.InRoom) return;
        SomManager.Tocar(SomTipo.UICancelar, 0.50f);
        if (botaoSair != null) botaoSair.interactable = false;
        DefinirStatus("Saindo da sala...", UITema.Mel);
        PhotonNetwork.LeaveRoom();
    }

    public override void OnLeftRoom()
    {
        MostrarModoConectar();
        if (botaoSair != null) botaoSair.interactable = true;
        DefinirStatus("Voce saiu da sala.", UITema.TintaSuave);
    }

    public override void OnJoinedRoom()
    {
        SomManager.Tocar(SomTipo.UINotificacao, 0.60f);
        Debug.Log($"[Lobby] OnJoinedRoom: '{PhotonNetwork.CurrentRoom.Name}' ({PhotonNetwork.CurrentRoom.PlayerCount} jogadores)");
        DefinirStatus($"Conectado na sala ({PhotonNetwork.CloudRegion})", UITema.Folha);
        AtualizarSala();
    }

    public override void OnCreateRoomFailed(short code, string msg)
    {
        SomManager.Tocar(SomTipo.UIErro, 0.60f);
        Debug.LogWarning($"[Lobby] OnCreateRoomFailed ({code}): {msg}");
        DefinirStatus($"Erro ao criar sala ({code}): {msg}", UITema.Amora);
        if (botaoEntrar != null) botaoEntrar.interactable = true;
    }

    public override void OnJoinRoomFailed(short code, string msg)
    {
        SomManager.Tocar(SomTipo.UIErro, 0.60f);
        Debug.LogWarning($"[Lobby] OnJoinRoomFailed ({code}): {msg}");
        DefinirStatus($"Nao deu para entrar ({code}): {msg}", UITema.Amora);
        if (botaoEntrar != null) botaoEntrar.interactable = true;
    }

    public override void OnPlayerEnteredRoom(Player p) { SomManager.Tocar(SomTipo.UINotificacao, 0.50f); AtualizarSala(); }
    public override void OnPlayerLeftRoom(Player p) { AtualizarSala(); }
    public override void OnMasterClientSwitched(Player p) { AtualizarSala(); }

    void MostrarModoConectar()
    {
        if (painelConectar != null) painelConectar.SetActive(true);
        if (painelSala != null) painelSala.SetActive(false);
        if (botaoIniciar != null) botaoIniciar.gameObject.SetActive(false);
    }

    void AtualizarSala()
    {
        if (painelConectar != null) painelConectar.SetActive(false);
        if (painelSala != null) painelSala.SetActive(true);

        bool souMaster = PhotonNetwork.IsMasterClient;
        if (botaoIniciar != null) botaoIniciar.gameObject.SetActive(souMaster);
        if (dicaAguardandoTxt != null) dicaAguardandoTxt.gameObject.SetActive(!souMaster);

        if (salaTituloTxt != null && PhotonNetwork.CurrentRoom != null)
            salaTituloTxt.text = $"Sala: {PhotonNetwork.CurrentRoom.Name} ({PhotonNetwork.CloudRegion})";

        string[] coresHex = { "#FFA859", "#6EB8FF", "#6EE08E", "#FF85B3" };
        var ordenados = Roles.Ordenados();
        var sb = new System.Text.StringBuilder();
        sb.AppendLine($"<b>Jogadores ({ordenados.Length}/4)</b>");
        for (int idx = 0; idx < 4; idx++)
        {
            if (idx < ordenados.Length)
            {
                var p = ordenados[idx];
                string tag = p.IsMasterClient ? " <color=#8A7A82>(Host)</color>" : "";
                string voce = p.IsLocal ? " <b>[voce]</b>" : "";
                sb.AppendLine($"<color={coresHex[idx]}>●</color>  {p.NickName}{voce}{tag}");
            }
            else
            {
                sb.AppendLine("<color=#B8AEB3>○  Aguardando jogador...</color>");
            }
        }
        if (jogadoresTxt != null) jogadoresTxt.text = sb.ToString();
    }

    void DefinirStatus(string msg, Color cor)
    {
        if (status == null) return;
        status.text = msg;
        status.color = cor;
    }
}
