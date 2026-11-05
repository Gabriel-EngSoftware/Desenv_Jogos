using System.Collections.Generic;
using UnityEngine;

public class PlayerVisualAnim
{
    static readonly int H_Velocidade = Animator.StringToHash("Velocidade");
    static readonly int H_Speed      = Animator.StringToHash("Speed");
    static readonly int H_NoChao     = Animator.StringToHash("NoChao");
    static readonly int H_IsGrounded = Animator.StringToHash("IsGrounded");
    static readonly int H_Pulo       = Animator.StringToHash("Pulo");
    static readonly int H_Jump       = Animator.StringToHash("Jump");

    readonly Transform modelo;
    readonly Animator animador;
    readonly Transform sombraChao;
    readonly Quaternion rotBaseModelo;
    readonly Vector3 escalaBaseModelo;
    readonly Vector3 posBaseModelo;
    readonly Vector3 escalaBaseSombra;
    readonly HashSet<int> parametrosExistentes = new HashSet<int>();

    Vector3 ultimaPos;
    Vector3 velMedida;

    float cicloPasso;
    bool peEsquerdo;
    float hopY;
    float pesoHop;
    float pitchPasso;
    float rollPasso;

    float inclinacaoBanking;
    float inclinacaoPitchAcel;
    float torsoLagYaw;
    float molaEscala;
    float molaVel;

    public PlayerVisualAnim(Transform raiz, Transform modelo, Animator animador, Transform sombraChao)
    {
        this.modelo = modelo;
        this.animador = animador;
        this.sombraChao = sombraChao;

        rotBaseModelo = modelo != null ? modelo.localRotation : Quaternion.identity;
        escalaBaseModelo = modelo != null ? modelo.localScale : Vector3.one;
        posBaseModelo = modelo != null ? modelo.localPosition : Vector3.zero;
        escalaBaseSombra = sombraChao != null ? sombraChao.localScale : Vector3.one;
        ultimaPos = raiz.position;

        if (animador != null && animador.runtimeAnimatorController != null)
        {
            foreach (var p in animador.parameters)
                parametrosExistentes.Add(p.nameHash);
        }
    }

    public void ResetarPosicao(Vector3 pos) => ultimaPos = pos;

    public void AdicionarImpulsoMola(float impulso)
    {
        molaVel = Mathf.Clamp(molaVel + impulso * 28f, -6f, 6f);
    }

    public void DispararPulo()
    {
        SetTriggerSeguro(H_Pulo);
        SetTriggerSeguro(H_Jump);
    }

    public void AtualizarInclinacoes(float velAngularReal, float velNorm, float aceleracaoFrontal,
                                     float maxBanking, float lagTorsoCurva, float maxPitchAcel, float dt)
    {
        float alvoBanking = Mathf.Clamp(-velAngularReal * 0.016f * maxBanking, -maxBanking, maxBanking) * velNorm;
        inclinacaoBanking = Mathf.Lerp(inclinacaoBanking, alvoBanking, 1f - Mathf.Exp(-12f * dt));

        float alvoTorsoLag = Mathf.Clamp(-velAngularReal * 0.014f * lagTorsoCurva, -lagTorsoCurva, lagTorsoCurva) * velNorm;
        torsoLagYaw = Mathf.Lerp(torsoLagYaw, alvoTorsoLag, 1f - Mathf.Exp(-14f * dt));

        float alvoPitch = Mathf.Clamp(-aceleracaoFrontal * 0.35f, -maxPitchAcel, maxPitchAcel);
        inclinacaoPitchAcel = Mathf.Lerp(inclinacaoPitchAcel, alvoPitch, 1f - Mathf.Exp(-10f * dt));
    }

    public void Atualizar(Vector3 posAtual, bool ccAtivo, bool ccGrounded, bool puloEmAndamento,
                          float velAndar, float velCorrer, float alturaHopAndar, float alturaHopCorrer,
                          float comprimentoPasso, float squashNaPassada)
    {
        float dt = Mathf.Min(Mathf.Max(Time.deltaTime, 0.0001f), 0.05f);

        Vector3 inst = (posAtual - ultimaPos) / dt;
        ultimaPos = posAtual;
        if (inst.sqrMagnitude > 2500f) inst = Vector3.zero;
        velMedida = Vector3.Lerp(velMedida, inst, 1f - Mathf.Exp(-18f * dt));

        float velHoriz = new Vector2(velMedida.x, velMedida.z).magnitude;
        bool noChao = ccAtivo ? ccGrounded : Mathf.Abs(velMedida.y) < 0.6f;

        if (animador != null && animador.runtimeAnimatorController != null)
        {
            SetFloatSeguro(H_Velocidade, velHoriz);
            SetFloatSeguro(H_Speed, velHoriz);
            SetBoolSeguro(H_NoChao, noChao);
            SetBoolSeguro(H_IsGrounded, noChao);

            if (velHoriz > 0.2f && noChao)
            {
                float baseRef = velHoriz > (velAndar + 0.5f) ? velCorrer : velAndar;
                animador.speed = Mathf.Clamp(velHoriz / baseRef, 0.90f, 1.25f);
            }
            else
            {
                animador.speed = 1.0f;
            }
        }

        bool andando = noChao && velHoriz > 0.35f && !puloEmAndamento;
        if (andando)
        {
            float passoReal = Mathf.Lerp(comprimentoPasso, comprimentoPasso * 1.15f, Mathf.Clamp01(velHoriz / velCorrer));
            cicloPasso += (velHoriz * dt) / passoReal;

            if (cicloPasso >= 1f)
            {
                cicloPasso -= 1f;
                peEsquerdo = !peEsquerdo;
                AdicionarImpulsoMola(-squashNaPassada * Mathf.Lerp(0.8f, 1.4f, velHoriz / velCorrer));
            }

            const float duracaoAr = 0.72f;
            float alturaBase = Mathf.Lerp(alturaHopAndar, alturaHopCorrer, Mathf.Clamp01((velHoriz - velAndar * 0.5f) / (velCorrer - velAndar * 0.5f)));

            if (cicloPasso < duracaoAr)
            {
                float tAr = cicloPasso / duracaoAr;
                hopY = 4f * tAr * (1f - tAr) * alturaBase;
                pitchPasso = Mathf.Sin(tAr * Mathf.PI) * 3.5f;
                rollPasso = (peEsquerdo ? 1f : -1f) * Mathf.Sin(tAr * Mathf.PI) * 2.5f;
            }
            else
            {
                hopY = 0f; pitchPasso = 0f; rollPasso = 0f;
            }

            pesoHop = Mathf.MoveTowards(pesoHop, 1f, dt * 10f);
        }
        else
        {
            pesoHop = Mathf.MoveTowards(pesoHop, 0f, dt * 14f);
            hopY = 0f; pitchPasso = 0f; rollPasso = 0f;
        }

        float hopFinalY = hopY * pesoHop;

        const float rigidezMola = 240f;
        const float amortecimentoMola = 18f;
        int passos = Mathf.Max(1, Mathf.CeilToInt(dt / 0.01f));
        float subDt = dt / passos;
        for (int i = 0; i < passos; i++)
        {
            molaVel += (-rigidezMola * molaEscala - amortecimentoMola * molaVel) * subDt;
            molaVel = Mathf.Clamp(molaVel, -6f, 6f);
            molaEscala = Mathf.Clamp(molaEscala + molaVel * subDt, -0.35f, 0.40f);
        }

        float escalaY = 1f + molaEscala;
        float escalaXZ = 1f - molaEscala * 0.45f;

        if (modelo != null)
        {
            modelo.localScale = new Vector3(
                escalaBaseModelo.x * escalaXZ,
                escalaBaseModelo.y * escalaY,
                escalaBaseModelo.z * escalaXZ
            );
            modelo.localRotation = rotBaseModelo * Quaternion.Euler(
                pitchPasso * pesoHop + inclinacaoPitchAcel,
                torsoLagYaw,
                inclinacaoBanking + rollPasso * pesoHop
            );
            modelo.localPosition = posBaseModelo + new Vector3(0f, hopFinalY, 0f);
        }

        if (sombraChao != null)
        {
            float alturaTotal = hopFinalY + (noChao ? 0f : Mathf.Max(0f, velMedida.y * 0.12f));
            float fatorSombra = Mathf.Clamp01(1f - alturaTotal * 0.55f) * Mathf.Lerp(1.15f, 0.90f, escalaY - 1f);
            sombraChao.localScale = new Vector3(escalaBaseSombra.x * fatorSombra, escalaBaseSombra.y * fatorSombra, escalaBaseSombra.z);
        }
    }

    void SetFloatSeguro(int hash, float val) { if (parametrosExistentes.Contains(hash)) animador.SetFloat(hash, val); }
    void SetBoolSeguro(int hash, bool val)  { if (parametrosExistentes.Contains(hash)) animador.SetBool(hash, val); }
    void SetTriggerSeguro(int hash)         { if (parametrosExistentes.Contains(hash)) animador.SetTrigger(hash); }
}
