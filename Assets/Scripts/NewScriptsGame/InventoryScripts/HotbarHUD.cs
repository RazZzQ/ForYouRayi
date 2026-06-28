using UnityEngine;

public class HotbarHUD : MonoBehaviour
{
    [SerializeField] private HotbarController hotbar;
    [SerializeField] private HotbarSlotView[] slots = new HotbarSlotView[HotbarController.SlotCount];

    private void Awake()
    {
        if (hotbar == null)
            hotbar = FindFirstObjectByType<HotbarController>();

        BindSlots();
    }

    private void OnEnable()
    {
        if (hotbar != null)
            hotbar.OnHotbarChanged += Refresh;
        Refresh();
    }

    private void OnDisable()
    {
        if (hotbar != null)
            hotbar.OnHotbarChanged -= Refresh;
    }

    private void BindSlots()
    {
        if (slots == null)
            return;

        for (int i = 0; i < slots.Length && i < HotbarController.SlotCount; i++)
            if (slots[i] != null)
                slots[i].Bind(hotbar, i);
    }

    public void Refresh()
    {
        if (hotbar == null || slots == null)
            return;

        for (int i = 0; i < slots.Length && i < HotbarController.SlotCount; i++)
        {
            if (slots[i] == null)
                continue;

            slots[i].Refresh(
                hotbar.GetDefinitionForSlot(i),
                hotbar.GetAmountForSlot(i),
                hotbar.SelectedSlot == i
            );
        }
    }
}
