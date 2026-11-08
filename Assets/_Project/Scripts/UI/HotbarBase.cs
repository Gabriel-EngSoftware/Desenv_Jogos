using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public abstract class HotbarBase<TItem> : MonoBehaviour where TItem : ItemLoja
{
    [SerializeField] protected RectTransform container;
    [SerializeField] protected SlotHotbarUI slotPrefab;

    protected readonly List<string> ids = new List<string>();
    readonly List<SlotHotbarUI> slots = new List<SlotHotbarUI>();
    protected string selecionadaId;

    protected virtual void Awake()
    {
        RemoverFundoDock();
    }

    void RemoverFundoDock()
    {
        var img = GetComponent<Image>();
        if (img != null) img.enabled = false;
        if (transform.parent != null)
        {
            var paiImg = transform.parent.GetComponent<Image>();
            if (paiImg != null) paiImg.enabled = false;
            var s = transform.parent.GetComponent<Shadow>();
            if (s != null) s.enabled = false;
        }
    }

    protected virtual void OnEnable()
    {
        Economia.OnMudou += Reconstruir;
        Reconstruir();
    }

    protected virtual void OnDisable()
    {
        Economia.OnMudou -= Reconstruir;
    }

    protected virtual void Update()
    {
        if (!PodeLerInput()) return;
        var teclado = Keyboard.current;
        if (teclado == null) return;

        for (int d = 1; d <= 9; d++)
        {
            if (teclado[(Key)((int)Key.Digit1 + d - 1)].wasPressedThisFrame)
            {
                if (ids.Count >= d) Selecionar(d - 1);
                return;
            }
        }

        var mouse = Mouse.current;
        if (mouse != null)
        {
            float roda = mouse.scroll.ReadValue().y;
            if (roda > 1f) Ciclar(1);
            else if (roda < -1f) Ciclar(-1);
        }
    }

    void Ciclar(int dir)
    {
        if (ids.Count == 0) return;
        int i = Mathf.Max(0, ids.IndexOf(selecionadaId));
        Selecionar((i + dir + ids.Count) % ids.Count);
    }

    protected void Selecionar(int idx)
    {
        if (idx < 0 || idx >= ids.Count) return;
        if (selecionadaId != ids[idx]) SomManager.Tocar(SomTipo.UISelecionar, 0.45f, 0.07f);
        selecionadaId = ids[idx];
        Reconstruir();
    }

    public void Reconstruir()
    {
        if (container == null || slotPrefab == null || CatalogoLoja.I == null || Economia.I == null) return;

        ids.Clear();
        ColetarIds(ids);

        if (ids.Count == 0 && ManterSeVazio()) return;

        if (selecionadaId == null || !ids.Contains(selecionadaId))
            selecionadaId = ids.Count > 0 ? ids[0] : null;

        while (slots.Count < ids.Count)
        {
            var novo = Instantiate(slotPrefab, container);
            novo.name = PrefixoSlot();
            var btn = novo.GetComponent<Button>();
            if (btn == null) btn = novo.gameObject.AddComponent<Button>();
            int idx = slots.Count;
            btn.onClick.AddListener(() => Selecionar(idx));
            slots.Add(novo);
        }

        for (int i = 0; i < slots.Count; i++)
        {
            bool usavel = i < ids.Count;
            slots[i].gameObject.SetActive(usavel);
            if (usavel)
            {
                var item = ObterItem(ids[i]);
                slots[i].name = PrefixoSlot() + "_" + item.id;
                slots[i].Preencher(item, ObterQuantidade(item.id), ids[i] == selecionadaId, i + 1);
            }
        }

        LayoutRebuilder.ForceRebuildLayoutImmediate(container);
    }

    protected abstract bool PodeLerInput();
    protected abstract void ColetarIds(List<string> destino);
    protected abstract TItem ObterItem(string id);
    protected abstract int ObterQuantidade(string id);
    protected virtual bool ManterSeVazio() => false;
    protected virtual string PrefixoSlot() => "Slot";
}
