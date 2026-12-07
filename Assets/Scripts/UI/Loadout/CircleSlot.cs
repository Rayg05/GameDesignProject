using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class CircleSlot : MonoBehaviour
{
    [SerializeField] private SlotType slotType;
    [SerializeField] private Image iconImage;

    private KeybindLabel keybindLabel;
    private Image cooldownOverlay; // white circle that wipes away radially as the item cools down
    private EquipmentData current;
    private TextMeshProUGUI ammoText; // weapon slot only: "12 / 15" above the slot while the gun is equipped
    private bool ammoOutlineSet;

    private void OnEnable()
    {
        // keys are only shown on the in-game side panel, not on the slots inside the inventory window
        bool onHud = GetComponentInParent<InventoryWindow>(true) == null;
        if (keybindLabel == null && onHud)
            keybindLabel = KeybindLabel.Create((RectTransform)transform, null);
        if (ammoText == null && onHud && slotType == SlotType.Weapon) BuildAmmoText();
        if (cooldownOverlay == null) BuildCooldownOverlay();
        //references OnLoadoutChanged to add to subscriber list
        Loadout.Changed += OnLoadoutChanged;
        Refresh(Loadout.Get(slotType)); // show the current gear
    }

    private void OnDisable()
    {
        Loadout.Changed -= OnLoadoutChanged;
    }

    //redraw when gear in this slot's type changes
    private void OnLoadoutChanged(SlotType type, EquipmentData data)
    {
        if (type == slotType) Refresh(data);
    }

    //shows the icon of equipment if there or not
    private void Refresh(EquipmentData data)
    {
        current = data;
        bool hasIcon = data != null && data.icon != null;
        iconImage.sprite = hasIcon ? data.icon : null;
        iconImage.preserveAspect = true;
        iconImage.enabled = hasIcon;
        if (keybindLabel != null) keybindLabel.SetKey(data != null ? data.keybind : null); // key to use whatever is equipped here
    }

    private void Update()
    {
        float fraction = ItemTimers.CooldownFraction(current);
        bool show = fraction > 0f;
        if (cooldownOverlay.enabled != show) cooldownOverlay.enabled = show;
        if (show) cooldownOverlay.fillAmount = fraction;

        if (ammoText != null) UpdateAmmoText();
    }

    // Shows the gun's ammo while it's the equipped weapon; red at 0 while it reloads.
    private void UpdateAmmoText()
    {
        Projectile_Weapon gun = Projectile_Weapon.Active;
        bool showAmmo = gun != null && current != null && current == gun.Data;
        if (ammoText.gameObject.activeSelf != showAmmo) ammoText.gameObject.SetActive(showAmmo);
        if (!showAmmo) return;

        if (!ammoOutlineSet && ammoText.gameObject.activeInHierarchy)
        {
            // TMP's material only exists once the text is active, so set the outline the first time it shows
            ammoText.outlineWidth = 0.25f;
            ammoText.outlineColor = Color.black;
            ammoOutlineSet = true;
        }

        ammoText.text = gun.CurrentAmmo + " / " + gun.MaxAmmo;
        ammoText.color = gun.IsReloading ? new Color(1f, 0.3f, 0.3f) : Color.white;
    }

    // Text just above the slot, centered. Not clipped by the slot's circle mask.
    private void BuildAmmoText()
    {
        GameObject go = new GameObject("Ammo", typeof(RectTransform));
        go.transform.SetParent(transform, false);
        RectTransform rect = (RectTransform)go.transform;
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1f);
        rect.pivot = new Vector2(0.5f, 0f);
        rect.anchoredPosition = new Vector2(0f, 6f);
        rect.sizeDelta = new Vector2(160f, 40f);

        // undo any scale on the slot so the text is the same size everywhere
        Canvas parentCanvas = GetComponentInParent<Canvas>();
        if (parentCanvas != null)
        {
            float relativeScale = Mathf.Abs(transform.lossyScale.x / parentCanvas.rootCanvas.transform.lossyScale.x);
            if (relativeScale > 0f) rect.localScale = Vector3.one / relativeScale;
        }

        // own sorting so other HUD elements can't draw over it
        Canvas canvas = go.AddComponent<Canvas>();
        canvas.overrideSorting = true;
        canvas.sortingOrder = 50;

        ammoText = go.AddComponent<TextMeshProUGUI>();
        ammoText.fontSize = 32f;
        ammoText.fontStyle = FontStyles.Bold;
        ammoText.alignment = TextAlignmentOptions.Bottom;
        ammoText.textWrappingMode = TextWrappingModes.NoWrap;
        ammoText.maskable = false;
        ammoText.raycastTarget = false;
        go.SetActive(false);
    }

    // sits over the icon, inside the slot's circle mask
    private void BuildCooldownOverlay()
    {
        GameObject go = new GameObject("Cooldown", typeof(RectTransform));
        go.transform.SetParent(transform, false);
        go.transform.SetSiblingIndex(iconImage.transform.GetSiblingIndex() + 1);
        RectTransform rect = (RectTransform)go.transform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;

        cooldownOverlay = go.AddComponent<Image>();
        Image circle = GetComponent<Image>(); // the slot's own circle sprite
        if (circle != null) cooldownOverlay.sprite = circle.sprite;
        cooldownOverlay.color = new Color(1f, 1f, 1f, 0.4f);
        cooldownOverlay.type = Image.Type.Filled;
        cooldownOverlay.fillMethod = Image.FillMethod.Radial360;
        cooldownOverlay.fillOrigin = (int)Image.Origin360.Top;
        cooldownOverlay.fillClockwise = false; // shrinks clockwise from the top as fillAmount drops
        cooldownOverlay.raycastTarget = false;
        cooldownOverlay.enabled = false;
    }
}
