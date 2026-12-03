using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// The dialogue a boss says before the first fight. Boss.cs starts it; when the last line is dismissed
// the fight begins. The game is paused while it plays (same as the inventory), and it builds its own
// dialogue box, so boss scenes don't need any UI set up.
//
// Uses the same NPCDialogue assets as NPCs: name, portrait, dialogue box art, lines, typing speed.
// Advance with E (like NPC dialogue) or Enter. Pressing while a line is typing shows the whole line.
//
// "Seen" is saved in PlayerPrefs per boss, so it only plays the first time. To see intros again while
// testing: Tools > Reset Boss Intro Dialogue, or tick "Always Play Intro" on the boss.
public class BossIntroDialogue : MonoBehaviour
{
    public static bool IsPlaying { get; private set; }

    // ---------------- Seen / not seen (saved between play sessions) ----------------

    const string SeenPrefix = "BossIntroSeen_";
    const string SeenListKey = "BossIntroSeen__list"; // PlayerPrefs can't list keys, so remember which ones we set

    public static bool HasSeen(string bossId) => PlayerPrefs.GetInt(SeenPrefix + bossId, 0) == 1;

    public static void MarkSeen(string bossId)
    {
        PlayerPrefs.SetInt(SeenPrefix + bossId, 1);
        string list = PlayerPrefs.GetString(SeenListKey, "");
        if (!("|" + list + "|").Contains("|" + bossId + "|"))
            PlayerPrefs.SetString(SeenListKey, list.Length == 0 ? bossId : list + "|" + bossId);
        PlayerPrefs.Save();
    }

    public static void ResetAll()
    {
        foreach (string id in PlayerPrefs.GetString(SeenListKey, "").Split('|'))
            if (id.Length > 0) PlayerPrefs.DeleteKey(SeenPrefix + id);
        PlayerPrefs.DeleteKey(SeenListKey);
        PlayerPrefs.Save();
    }

    // ---------------- Playing the dialogue ----------------

    public static void Play(NPCDialogue dialogue, Action onFinished)
    {
        GameObject go = new GameObject("BossIntroDialogue");
        go.AddComponent<BossIntroDialogue>().Begin(dialogue, onFinished);
    }

    NPCDialogue data;
    Action onFinished;
    int index;
    bool typing;
    Coroutine typer;
    float timeScaleBefore;
    TMP_Text lineText;

    void Begin(NPCDialogue dialogue, Action finished)
    {
        data = dialogue;
        onFinished = finished;

        if (data.dialogueLines == null || data.dialogueLines.Length == 0)
        {
            Finish();
            return;
        }

        BuildUI();
        timeScaleBefore = Time.timeScale > 0f ? Time.timeScale : 1f;
        Time.timeScale = 0f; // freeze the player and boss while talking
        IsPlaying = true;

        index = 0;
        typer = StartCoroutine(TypeLine());
    }

    void Update()
    {
        if (!IsPlaying) return;
        // Not Space (that's jump) or mouse (that's attack), so nothing fires the moment the fight starts.
        if (Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
            Advance();
    }

    void Advance()
    {
        if (typing)
        {
            // Skip the typing animation and show the full line.
            StopCoroutine(typer);
            lineText.SetText(data.dialogueLines[index]);
            typing = false;
        }
        else if (++index < data.dialogueLines.Length)
        {
            typer = StartCoroutine(TypeLine());
        }
        else
        {
            Finish();
        }
    }

    IEnumerator TypeLine()
    {
        typing = true;
        string line = data.dialogueLines[index];
        lineText.SetText("");
        for (int i = 1; i <= line.Length; i++)
        {
            lineText.SetText(line.Substring(0, i));
            yield return new WaitForSecondsRealtime(data.typingSpeed); // realtime: the game is paused
        }
        typing = false;
    }

    void Finish()
    {
        if (IsPlaying)
        {
            IsPlaying = false;
            Time.timeScale = timeScaleBefore;
        }
        Destroy(gameObject);
        onFinished?.Invoke();
    }

    void OnDestroy()
    {
        // e.g. the scene unloads mid-dialogue: never leave the game paused
        if (IsPlaying)
        {
            IsPlaying = false;
            Time.timeScale = timeScaleBefore;
        }
    }

    // ---------------- UI (built in code) ----------------

    void BuildUI()
    {
        Canvas canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 500; // above the HUD
        CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        // Box along the bottom of the screen; uses the dialogue's box art if it has one.
        Image box = NewUI<Image>("Box", transform);
        Place(box.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 40f), new Vector2(1500f, 300f));
        if (data.dialogueBox != null) box.sprite = data.dialogueBox;
        else box.color = new Color(0f, 0f, 0f, 0.82f);

        float textLeft = 50f;
        if (data.npcPortrait != null)
        {
            Image portrait = NewUI<Image>("Portrait", box.transform);
            portrait.sprite = data.npcPortrait;
            portrait.preserveAspect = true;
            Place(portrait.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(40f, 0f), new Vector2(230f, 230f), new Vector2(0f, 0.5f));
            textLeft = 300f;
        }

        TMP_Text nameText = NewUI<TextMeshProUGUI>("Name", box.transform);
        nameText.SetText(data.npcName);
        nameText.fontSize = 42f;
        nameText.fontStyle = FontStyles.Bold;
        Stretch(nameText.rectTransform, textLeft, 40f, 25f, 215f);

        lineText = NewUI<TextMeshProUGUI>("Line", box.transform);
        lineText.fontSize = 34f;
        lineText.textWrappingMode = TextWrappingModes.Normal;
        Stretch(lineText.rectTransform, textLeft, 40f, 85f, 45f);

        TMP_Text hint = NewUI<TextMeshProUGUI>("Hint", box.transform);
        hint.SetText("[E] Continue");
        hint.fontSize = 24f;
        hint.alignment = TextAlignmentOptions.BottomRight;
        hint.color = new Color(1f, 1f, 1f, 0.6f);
        Stretch(hint.rectTransform, textLeft, 30f, 250f, 15f);
    }

    static T NewUI<T>(string name, Transform parent) where T : Component
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return go.AddComponent<T>();
    }

    static void Place(RectTransform rt, Vector2 anchorMin, Vector2 anchorMax, Vector2 position, Vector2 size, Vector2? pivot = null)
    {
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.pivot = pivot ?? new Vector2(0.5f, 0f);
        rt.anchoredPosition = position;
        rt.sizeDelta = size;
    }

    // Fill the parent, inset by the given margins.
    static void Stretch(RectTransform rt, float left, float right, float top, float bottom)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(left, bottom);
        rt.offsetMax = new Vector2(-right, -top);
    }
}
