using TMPro;
using UnityEngine;
using UnityEngine.Serialization;

// Goes on Neptune next to his NPC component. After a boss is beaten for the first time (BossNews), a red
// "!" bobs over his head and talking to him plays his lines about that boss instead of his usual ones.
// Starting that conversation counts as having heard it; after it, he goes back to his normal dialogue
// (or the next boss's news). Earth isn't here: beating her ends the game.
[RequireComponent(typeof(NPC))]
public class NeptuneBossNews : MonoBehaviour
{
    [Header("What Neptune says after each boss is beaten")]
    [Tooltip("After Larissa (her win also unlocks the first loadout).")]
    [FormerlySerializedAs("firstLoadoutDialogue")]
    [SerializeField] NPCDialogue afterLarissa;
    [SerializeField] NPCDialogue afterSaturn;
    [Tooltip("After Uranus (his win also unlocks the second loadout).")]
    [FormerlySerializedAs("secondLoadoutDialogue")]
    [SerializeField] NPCDialogue afterUranus;
    [SerializeField] NPCDialogue afterJupiter;

    static readonly string[] Bosses = { "Larissa", "Saturn", "Uranus", "Jupiter" };

    [Header("Exclamation Mark")]
    [SerializeField] Color markColor = new Color(0.9f, 0.1f, 0.1f);
    [Tooltip("Height of the mark compared to Neptune's sprite.")]
    [SerializeField] float markSize = 0.3f;
    [Tooltip("Gap between the top of Neptune's sprite and the mark, compared to his sprite height.")]
    [SerializeField] float markGap = 0.08f;
    [SerializeField] float bobHeight = 0.15f;   // compared to the mark's height
    [SerializeField] float bobSpeed = 3f;

    NPC npc;
    NPCDialogue normalDialogue;
    string loadedBoss;         // the boss whose news is loaded into the NPC (null = his normal lines)
    TextMeshPro mark;
    Vector3 markBase;
    float markHeight;

    void Awake()
    {
        npc = GetComponent<NPC>();
        normalDialogue = npc.dialogueData;
        BuildMark();
    }

    void Update()
    {
        bool talking = NPC.Talking == npc;
        if (talking)
        {
            // He's telling the player now: the news has been heard. Keep his lines until he's done.
            if (loadedBoss != null) { BossNews.Clear(loadedBoss); loadedBoss = null; }
        }
        else
        {
            loadedBoss = OldestNewsWithLines();
            npc.dialogueData = loadedBoss != null ? DialogueFor(loadedBoss) : normalDialogue;
        }

        bool show = !talking && loadedBoss != null;
        if (mark.gameObject.activeSelf != show) mark.gameObject.SetActive(show);
        if (show)
        {
            float bob = Mathf.Sin(Time.unscaledTime * bobSpeed) * bobHeight * markHeight;
            mark.transform.position = markBase + Vector3.up * bob;
        }
    }

    // Oldest waiting news that has lines set (news for a boss with no lines here is dropped).
    string OldestNewsWithLines()
    {
        while (true)
        {
            string boss = BossNews.OldestPending(Bosses);
            if (boss == null || DialogueFor(boss) != null) return boss;
            BossNews.Clear(boss);
        }
    }

    NPCDialogue DialogueFor(string boss)
    {
        switch (boss)
        {
            case "Larissa": return afterLarissa;
            case "Saturn": return afterSaturn;
            case "Uranus": return afterUranus;
            case "Jupiter": return afterJupiter;
            default: return null;
        }
    }

    // A red, black-outlined "!" floating above his sprite.
    void BuildMark()
    {
        SpriteRenderer body = GetComponent<SpriteRenderer>();
        Bounds b = body != null ? body.bounds : new Bounds(transform.position, Vector3.one * 4f);
        markHeight = b.size.y * markSize;

        GameObject go = new GameObject("Shop Notice Mark");
        go.transform.SetParent(transform, true);
        mark = go.AddComponent<TextMeshPro>();
        mark.text = "!";
        mark.fontStyle = FontStyles.Bold;
        mark.alignment = TextAlignmentOptions.Bottom;
        mark.textWrappingMode = TextWrappingModes.NoWrap;
        mark.fontSize = markHeight * 10f; // TMP 3D text is about 0.1 units tall per point
        mark.color = markColor;
        mark.outlineColor = Color.black;
        mark.outlineWidth = 0.25f;
        mark.rectTransform.sizeDelta = new Vector2(markHeight, markHeight * 1.5f);
        mark.rectTransform.pivot = new Vector2(0.5f, 0f);

        MeshRenderer mr = go.GetComponent<MeshRenderer>();
        if (body != null)
        {
            mr.sortingLayerID = body.sortingLayerID;
            mr.sortingOrder = body.sortingOrder + 10;
        }

        markBase = new Vector3(b.center.x, b.max.y + b.size.y * markGap, transform.position.z);
        go.transform.position = markBase;
        go.SetActive(false);
    }
}
