using Photon.Pun;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

public class ModoConstrucao : MonoBehaviourPun
{
    public static ModoConstrucao Local { get; private set; }
    public static bool Ativo => EstadoUI.Atual == TelaUI.Construindo;

    public const float ParedeX = 9.0f, ParedeZMax = 8.0f, ParedeZMin = -6.0f;

    static readonly Color CorOk = new Color(0.45f, 0.95f, 0.55f, 0.55f);
    static readonly Color CorErro = new Color(1f, 0.35f, 0.35f, 0.6f);
    static readonly Collider[] buffer = new Collider[16];

    GameObject ghost;
    ItemLoja itemGhost;
    ItemLoja item;
    Vector3 posGhost;
    Vector3 posAlvoTouch;
    bool temAlvoTouch;
    float rotY;

    void Awake()
    {
        if (photonView.IsMine) Local = this;
    }

    void OnDestroy()
    {
        if (Local == this) Local = null;
    }

    void Update()
    {
        if (!photonView.IsMine) return;
        var teclado = Keyboard.current;

        if (EstadoUI.EmModal) { if (Ativo) Desligar(); return; }

        if (teclado != null && teclado.gKey.wasPressedThisFrame)
        {
            if (Ativo) Desligar(); else Ligar();
            return;
        }
        if (!Ativo) return;

        if (teclado != null && teclado.escapeKey.wasPressedThisFrame) { Desligar(); return; }
        var mouse = Mouse.current;
        if (!ControlesTouch.Ativos && mouse != null && mouse.rightButton.wasPressedThisFrame) { Desligar(); return; }

        bool girar = (teclado != null && teclado.rKey.wasPressedThisFrame) || ControlesTouch.GirarPressionado();
        var controle = Gamepad.current;
        if (controle != null && (controle.rightShoulder.wasPressedThisFrame || controle.leftShoulder.wasPressedThisFrame))
            girar = true;

        if (girar)
        {
            rotY = (rotY + 90f) % 360f;
            SomManager.Tocar(SomTipo.Girar, 0.45f, 0.08f);
        }

        item = HotbarColocar.ItemSelecionado;

        bool lugarOk = false;
        if (item != null)
        {
            var metade = MetadeComRotacao(item, rotY);
            posGhost = Arredondar(NoLimite(LerPosicaoAlvo(), metade));
            if (ghost == null || itemGhost != item) RecriarGhost();
            if (ghost != null)
            {
                ghost.transform.position = posGhost;
                ghost.transform.rotation = Quaternion.Euler(0f, rotY, 0f);
            }
            lugarOk = PosicaoLivre(posGhost, metade);
            FabricaVisual.TinturarGhost(ghost, lugarOk ? CorOk : CorErro);

            if (ControlesTouch.Ativos)
            {
                if (ControlesTouch.ColocarPressionado())
                {
                    if (lugarOk) TentarColocar(item.id, posGhost, rotY);
                    else SomManager.Tocar(SomTipo.ConstrucaoErro, 0.55f);
                }
            }
            else if (mouse != null && mouse.leftButton.wasPressedThisFrame && !SobreUI())
            {
                if (lugarOk) TentarColocar(item.id, posGhost, rotY);
                else SomManager.Tocar(SomTipo.ConstrucaoErro, 0.55f);
            }
        }
        else if (ghost != null)
        {
            Destroy(ghost);
            ghost = null; itemGhost = null;
        }

        if (ControlesTouch.I != null)
            ControlesTouch.I.AtualizarConstrucao(item != null, lugarOk);

        if (HUDManager.I != null)
        {
            if (item != null)
            {
                string infoRot = ControlesTouch.Ativos
                    ? " | Girar (" + Mathf.RoundToInt(rotY) + "°)"
                    : " | [R] Girar (" + Mathf.RoundToInt(rotY) + "°)";
                HUDManager.I.MostrarPrompt("COLOCAR " + item.nome + " x" + Economia.I.QuantasEstoque(item.id) + infoRot,
                                           lugarOk ? Color.white : new Color(1f, 0.5f, 0.5f));
            }
            else
            {
                HUDManager.I.MostrarPrompt("Estoque vazio - compre na loja", new Color(1f, 1f, 1f, 0.7f));
            }
        }
    }

    public void Ligar()
    {
        if (EstadoUI.Atual != TelaUI.Jogando) return;
        EstadoUI.Definir(TelaUI.Construindo);
        SomManager.Tocar(SomTipo.ConstrucaoAbrir, 0.55f);
        rotY = 0f;
        item = null;
        temAlvoTouch = false;
        if (HUDManager.I != null)
        {
            string msg = ControlesTouch.Ativos
                ? "Modo construir: toque no chao para mirar, use Colocar e Girar"
                : "Modo construir: selecione o item, clique coloca, R gira, ESC sai";
            HUDManager.I.Toast(msg);
        }
    }

    public void Desligar()
    {
        if (!Ativo) return;
        SomManager.Tocar(SomTipo.ConstrucaoFechar, 0.50f);
        if (ghost != null) Destroy(ghost);
        ghost = null; itemGhost = null; item = null;
        EstadoUI.Definir(TelaUI.Jogando);
    }

    void OnDisable()
    {
        if (photonView != null && photonView.IsMine && Ativo) Desligar();
    }

    void RecriarGhost()
    {
        if (ghost != null) Destroy(ghost);
        itemGhost = item;
        ghost = item != null ? FabricaVisual.CriarGhost(item, CorOk) : null;
    }

    Vector3 LerPosicaoAlvo()
    {
        if (ControlesTouch.Ativos)
        {
            var ts = Touchscreen.current;
            if (ts != null)
            {
                foreach (var t in ts.touches)
                {
                    if (!t.press.isPressed) continue;
                    int id = t.touchId.ReadValue();
                    if (SobreUI(id)) continue;
                    posAlvoTouch = ProjetarNoChao(t.position.ReadValue());
                    temAlvoTouch = true;
                    break;
                }
            }
            return temAlvoTouch ? posAlvoTouch : transform.position + transform.forward * 1.6f;
        }

        var mouse = Mouse.current;
        return mouse != null ? ProjetarNoChao(mouse.position.ReadValue()) : transform.position;
    }

    Vector3 ProjetarNoChao(Vector2 telaPos)
    {
        var cam = Camera.main;
        if (cam == null) return transform.position;
        Ray raio = cam.ScreenPointToRay(telaPos);
        if (Mathf.Abs(raio.direction.y) < 0.0001f) return transform.position;
        float t = -raio.origin.y / raio.direction.y;
        if (t < 0f) return transform.position;
        return raio.origin + raio.direction * t;
    }

    static Vector3 NoLimite(Vector3 p, Vector2 metade)
    {
        float mx = ParedeX - 0.2f - metade.x;
        float zMin = ParedeZMin + 0.2f + metade.y;
        float zMax = ParedeZMax - 0.2f - metade.y;
        return new Vector3(Mathf.Clamp(p.x, -mx, mx), 0f, Mathf.Clamp(p.z, zMin, zMax));
    }

    static Vector3 Arredondar(Vector3 p)
    {
        return new Vector3(Mathf.Round(p.x * 2f) * 0.5f, 0f, Mathf.Round(p.z * 2f) * 0.5f);
    }

    public static Vector2 MetadeComRotacao(ItemLoja item, float anguloY)
    {
        var m = FabricaVisual.MeiaPegada(item);
        bool invertido = Mathf.Abs(Mathf.Sin(anguloY * Mathf.Deg2Rad)) > 0.5f;
        return invertido ? new Vector2(m.y, m.x) : m;
    }

    public static bool PosicaoLivre(Vector3 pos, Vector2 metade)
    {
        if (Mathf.Abs(pos.x) + metade.x > ParedeX - 0.1f) return false;
        if (pos.z + metade.y > ParedeZMax - 0.1f || pos.z - metade.y < ParedeZMin + 0.1f) return false;
        var centro = pos + new Vector3(0f, 0.8f, 0f);
        var meio = new Vector3(metade.x, 0.55f, metade.y);
        int n = Physics.OverlapBoxNonAlloc(centro, meio, buffer, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < n; i++)
        {
            if (buffer[i] == null) continue;
            if (buffer[i].GetComponentInParent<PlayerController>() != null) continue;
            return false;
        }
        return true;
    }

    public bool TentarColocar(string id, Vector3 pos, float rot)
    {
        if (id == null || Economia.I == null || CatalogoLoja.I == null) return false;
        var it = CatalogoLoja.I.Posicionavel(id);
        if (it == null || Economia.I.QuantasEstoque(id) <= 0) return false;
        if (!PosicaoLivre(pos, MetadeComRotacao(it, rot))) return false;
        Economia.I.PedirColocar(id, pos, rot);
        SomManager.Tocar(SomTipo.Colocar, 0.72f);
        return true;
    }

    static bool SobreUI(int pointerId = -1)
    {
        var es = EventSystem.current;
        if (es == null) return false;
        return pointerId >= 0 ? es.IsPointerOverGameObject(pointerId) : es.IsPointerOverGameObject();
    }
}
