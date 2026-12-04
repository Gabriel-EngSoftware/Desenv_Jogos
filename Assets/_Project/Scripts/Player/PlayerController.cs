using System.Collections;
using Photon.Pun;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviourPun
{
    [Header("Velocidades")]
    [SerializeField] float velAndar = 5.0f;
    [SerializeField] float velCorrer = 6.0f;
    [SerializeField] float aceleracao = 32f;
    [SerializeField] float frenagem = 42f;
    [SerializeField] float viradaRapida = 50f;
    [SerializeField] float suavidadeGiro = 50f;

    [Header("Pulinho de Passada (Bem Visivel & Fofo)")]
    [SerializeField, Range(0.05f, 0.40f)] float alturaHopAndar = 0.12f;
    [SerializeField, Range(0.10f, 0.50f)] float alturaHopCorrer = 0.28f;
    [SerializeField, Range(0.40f, 1.40f)] float comprimentoPasso = 1.0f;
    [SerializeField, Range(0.02f, 0.30f)] float squashNaPassada = 0.2f;

    [Header("Banking & Inclinacoes (Curvas Vivas)")]
    [SerializeField, Range(0f, 20f)] float maxBanking = 8.5f;
    [SerializeField, Range(0f, 15f)] float maxPitchAcel = 6.0f;
    [SerializeField, Range(0f, 25f)] float lagTorsoCurva = 12.0f;

    [Header("Grande Pulo (Espaco)")]
    [SerializeField] float forcaPulo = 6.2f;
    [SerializeField] float gravidade = 24f;
    [SerializeField] float multiplicadorApex = 0.45f;
    [SerializeField] float velocidadeJanelaApex = 2.0f;
    [SerializeField] float coyoteTime = 0.14f;
    [SerializeField] float bufferPulo = 0.12f;

    [Header("Visual & Charme")]
    [SerializeField] Transform modelo;
    [SerializeField] Animator animador;
    [SerializeField] Transform sombraChao;

    CharacterController cc;
    Camera cam;
    PlayerVisualAnim visualAnim;
    Vector3 velPlano;
    Vector3 dirFiltrada;
    float velY;
    float tempoNoChao;
    float tempoBufferPulo;
    bool estavaNoChao = true;
    bool puloEmAndamento;
    float velGiroYaw;
    float ultimoYaw;

    static float tempoDestrava;
    public static bool EstaTravado => Time.time < tempoDestrava;
    public static void TravarMovimento(float duracao = 0.28f) => tempoDestrava = Time.time + duracao;

    Coroutine rotinaOlhar;

    void Awake()
    {
        cc = GetComponent<CharacterController>();
        if (modelo == null && transform.childCount > 0) modelo = transform.GetChild(0);
        if (animador == null && modelo != null) animador = modelo.GetComponentInChildren<Animator>();
        if (animador == null) animador = GetComponentInChildren<Animator>();
        if (sombraChao == null) sombraChao = transform.Find("BlobShadow");

        visualAnim = new PlayerVisualAnim(transform, modelo, animador, sombraChao);
        cam = Camera.main;
        ultimoYaw = transform.eulerAngles.y;
    }

    void OnEnable()  => GramaCampo.RegistrarJogador(this);
    void OnDisable() => GramaCampo.RemoverJogador(this);

    void Start()
    {
        if (!photonView.IsMine && cc != null) cc.enabled = false;
        visualAnim.ResetarPosicao(transform.position);
        ultimoYaw = transform.eulerAngles.y;
    }

    void Update()
    {
        if (photonView.IsMine) Mover();
        visualAnim.Atualizar(
            transform.position,
            cc != null && cc.enabled,
            cc != null && cc.isGrounded,
            puloEmAndamento,
            velAndar, velCorrer,
            alturaHopAndar, alturaHopCorrer, comprimentoPasso, squashNaPassada
        );
    }

    void Mover()
    {
        if (cam == null) cam = Camera.main;
        float dt = Time.deltaTime;
        if (dt <= 0f) return;

        bool bloqueado = EstadoUI.EmModal || EstaTravado;
        Vector2 rawInput = bloqueado ? Vector2.zero : LerInput();
        float inputMag = Mathf.Clamp01(rawInput.magnitude);
        bool querCorrer = ChecarCorrer();

        Vector3 dirTeclado = Vector3.zero;
        if (inputMag > 0.01f)
        {
            Vector3 camF = cam != null ? cam.transform.forward : Vector3.forward;
            Vector3 camR = cam != null ? cam.transform.right : Vector3.right;
            camF.y = 0f; camF.Normalize();
            camR.y = 0f; camR.Normalize();
            dirTeclado = camF * rawInput.y + camR * rawInput.x;
            if (dirTeclado.sqrMagnitude > 1f) dirTeclado.Normalize();
        }

        if (inputMag > 0.01f)
        {
            float velGiroInput = Mathf.Lerp(450f, 720f, inputMag);
            dirFiltrada = Vector3.RotateTowards(dirFiltrada, dirTeclado, velGiroInput * Mathf.Deg2Rad * dt, 24f * dt);
        }
        else
        {
            dirFiltrada = Vector3.MoveTowards(dirFiltrada, Vector3.zero, 18f * dt);
        }

        float alvoVel = querCorrer ? velCorrer : Mathf.Lerp(velAndar * 0.55f, velAndar, inputMag);
        Vector3 alvoVelPlano = dirFiltrada * (alvoVel * inputMag);

        float taxa;
        if (inputMag < 0.01f) taxa = frenagem;
        else if (Vector3.Dot(velPlano, alvoVelPlano) < -0.1f)
        {
            taxa = viradaRapida;
            if (velPlano.magnitude > velAndar * 0.5f) AdicionarImpulsoMola(-0.14f);
        }
        else taxa = aceleracao;

        velPlano = Vector3.MoveTowards(velPlano, alvoVelPlano, taxa * dt);

        Vector3 dirOlhar = Vector3.zero;
        if (velPlano.sqrMagnitude > 0.12f) dirOlhar = Vector3.Lerp(velPlano.normalized, dirFiltrada, 0.28f);
        else if (inputMag > 0.01f) dirOlhar = dirFiltrada;

        if (dirOlhar.sqrMagnitude > 0.001f)
        {
            float yawAlvo = Mathf.Atan2(dirOlhar.x, dirOlhar.z) * Mathf.Rad2Deg;
            float tempoGiro = Mathf.Clamp(1.6f / Mathf.Max(suavidadeGiro, 10f), 0.065f, 0.14f);
            float yawAtual = Mathf.SmoothDampAngle(transform.eulerAngles.y, yawAlvo, ref velGiroYaw, tempoGiro, 900f, dt);
            transform.rotation = Quaternion.Euler(0f, yawAtual, 0f);
        }

        float yawDelta = Mathf.DeltaAngle(ultimoYaw, transform.eulerAngles.y);
        ultimoYaw = transform.eulerAngles.y;
        visualAnim.AtualizarInclinacoes(
            yawDelta / Mathf.Max(dt, 0.0001f),
            Mathf.Clamp01(velPlano.magnitude / velAndar),
            Vector3.Dot(alvoVelPlano - velPlano, transform.forward),
            maxBanking, lagTorsoCurva, maxPitchAcel, dt
        );

        bool noChao = cc.isGrounded;
        if (noChao)
        {
            tempoNoChao = coyoteTime;
            if (!estavaNoChao && velY < -1.2f)
                AdicionarImpulsoMola(-Mathf.Clamp(-velY * 0.05f, 0.16f, 0.35f));
            if (velY < 0f) velY = -2.5f;
            puloEmAndamento = false;
        }
        else tempoNoChao -= dt;
        estavaNoChao = noChao;

        tempoBufferPulo -= dt;
        if (!bloqueado && PediuPulo()) tempoBufferPulo = bufferPulo;

        if (tempoBufferPulo > 0f && tempoNoChao > 0f)
        {
            velY = forcaPulo;
            tempoBufferPulo = 0f;
            tempoNoChao = 0f;
            puloEmAndamento = true;
            AdicionarImpulsoMola(0.30f);
            SomManager.Tocar(SomTipo.Pulo, 0.38f, 0.08f);
            visualAnim.DispararPulo();
        }

        if (puloEmAndamento && velY > 2.5f && !SegurandoPulo())
            velY = Mathf.MoveTowards(velY, 2.5f, dt * 26f);

        float gravidadeAtual = gravidade;
        if (!noChao)
        {
            if (Mathf.Abs(velY) < velocidadeJanelaApex) gravidadeAtual *= multiplicadorApex;
            else if (velY < -velocidadeJanelaApex) gravidadeAtual *= 1.25f;
        }
        velY -= gravidadeAtual * dt;

        cc.Move((velPlano + Vector3.up * velY) * dt);
    }

    public void AdicionarImpulsoMola(float impulso) => visualAnim?.AdicionarImpulsoMola(impulso);
    public void DarSaltoInteracao() => AdicionarImpulsoMola(0.20f);

    public void OlharPara(Vector3 alvoPos, float duracao = 0.22f)
    {
        if (rotinaOlhar != null) StopCoroutine(rotinaOlhar);
        rotinaOlhar = StartCoroutine(RotinaOlhar(alvoPos, duracao));
    }

    IEnumerator RotinaOlhar(Vector3 alvoPos, float duracao)
    {
        Vector3 dir = alvoPos - transform.position;
        dir.y = 0f;
        if (dir.sqrMagnitude < 0.001f) yield break;
        Quaternion rotAlvo = Quaternion.LookRotation(dir.normalized, Vector3.up);
        Quaternion ini = transform.rotation;
        float t = 0f;
        while (t < duracao)
        {
            t += Time.deltaTime;
            transform.rotation = Quaternion.Slerp(ini, rotAlvo, Mathf.Clamp01(t / duracao));
            yield return null;
        }
        transform.rotation = rotAlvo;
    }

    static Vector2 LerInput()
    {
        Vector2 v = Vector2.zero;
        var kb = Keyboard.current;
        if (kb != null)
        {
            if (kb.wKey.isPressed || kb.upArrowKey.isPressed)    v.y += 1f;
            if (kb.sKey.isPressed || kb.downArrowKey.isPressed)  v.y -= 1f;
            if (kb.aKey.isPressed || kb.leftArrowKey.isPressed)  v.x -= 1f;
            if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) v.x += 1f;
        }
        var pad = Gamepad.current;
        if (pad != null)
        {
            Vector2 stick = pad.leftStick.ReadValue();
            if (stick.sqrMagnitude > 0.02f) v = stick;
        }
        Vector2 touch = ControlesTouch.Direcao;
        if (touch.sqrMagnitude > 0.01f) v = touch;
        return v;
    }

    static bool ChecarCorrer()
    {
        var kb = Keyboard.current;
        if (kb != null && (kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed)) return true;
        var pad = Gamepad.current;
        if (pad != null && (pad.rightTrigger.isPressed || pad.buttonWest.isPressed)) return true;
        return ControlesTouch.Direcao.magnitude >= 0.85f;
    }

    static bool PediuPulo()
    {
        if (ControlesTouch.PuloPressionado()) return true;
        var kb = Keyboard.current;
        if (kb != null && kb.spaceKey.wasPressedThisFrame) return true;
        var pad = Gamepad.current;
        return pad != null && pad.buttonSouth.wasPressedThisFrame;
    }

    static bool SegurandoPulo()
    {
        if (ControlesTouch.SegurandoPulo()) return true;
        var kb = Keyboard.current;
        if (kb != null && kb.spaceKey.isPressed) return true;
        var pad = Gamepad.current;
        return pad != null && pad.buttonSouth.isPressed;
    }
}
