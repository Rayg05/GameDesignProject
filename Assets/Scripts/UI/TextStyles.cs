using TMPro;
using UnityEngine;

// One place to tweak how each kind of text looks.
// Edit the asset at Assets/Resources/TextStyles.asset (select it, change values in the Inspector).
//   Name     - NPC name in the dialogue box, item name in the inventory tooltip
//   Dialogue - NPC dialogue lines
//   Flavor   - item description in the inventory tooltip
[CreateAssetMenu(fileName = "TextStyles", menuName = "UI/Text Styles")]
public class TextStyles : ScriptableObject
{
    public enum Kind { Name, Dialogue, Flavor }

    [System.Serializable]
    public class Style
    {
        [Tooltip("Leave empty to keep the text's own font.")]
        public TMP_FontAsset font;
        [Tooltip("0 = keep the text's own size.")]
        public float fontSize = 0f;
        public FontStyles fontStyle = FontStyles.Normal;
        public Color color = Color.white;
        [Range(0f, 1f)] public float outlineWidth = 0f;
        public Color outlineColor = Color.black;
        [Tooltip("Extra space between letters (0 = normal).")]
        public float characterSpacing = 0f;
    }

    public Style nameStyle = new Style { fontStyle = FontStyles.Bold, color = Color.white };
    public Style dialogueStyle = new Style { color = new Color(0.66f, 0.66f, 0.66f) };
    public Style flavorStyle = new Style { color = new Color(0.8f, 0.8f, 0.85f) };

    static TextStyles instance;

    static TextStyles Instance
    {
        get
        {
            if (instance == null)
            {
                instance = Resources.Load<TextStyles>("TextStyles");
                if (instance == null) instance = CreateInstance<TextStyles>(); // no asset: use the defaults above
            }
            return instance;
        }
    }

    public static Style Get(Kind kind)
    {
        TextStyles s = Instance;
        switch (kind)
        {
            case Kind.Name: return s.nameStyle;
            case Kind.Dialogue: return s.dialogueStyle;
            default: return s.flavorStyle;
        }
    }

    // Call once the text is active: TMP only has a material to put the outline on then.
    public static void Apply(TMP_Text text, Kind kind)
    {
        if (text == null) return;
        Style style = Get(kind);

        if (style.font != null) text.font = style.font;
        if (style.fontSize > 0f) text.fontSize = style.fontSize;
        text.fontStyle = style.fontStyle;
        text.color = style.color;
        text.characterSpacing = style.characterSpacing;

        // Only touch the outline when one is wanted or one is already there, so plain text keeps
        // sharing the font's material instead of each getting its own copy.
        if (style.outlineWidth > 0f || text.outlineWidth > 0f)
        {
            text.outlineWidth = style.outlineWidth;
            text.outlineColor = style.outlineColor;
        }
    }
}
