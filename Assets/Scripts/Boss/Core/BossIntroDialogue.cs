using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Boss dialogue: the intro before a fight (Boss.cs starts it; when the last line is dismissed the fight
// begins) and the defeat dialogue after the boss is beaten (BossHealth plays it over a black screen). The game is paused while it plays (same as the inventory), and it builds its own
// dialogue box, so boss scenes don't need any UI set up.
//
// Uses the same NPCDialogue assets as NPCs: name, portrait, dialogue box art, lines, typing speed.
// Advance with E (like NPC dialogue) or Enter. Pressing while a line is typing shows the whole line.
//
// Meetings are counted per boss only while the game is running: the first fight after launch plays intro
// [0], the next [1], and so on. Restarting the game (or entering Play Mode again in the editor) starts the
// count over. To restart it mid-session while testing: Tools > Reset Boss Intro Dialogue, or set
// "Test Intro Index" on the boss.
public class BossIntroDialogue : MonoBehaviour
{
    public static bool IsPlaying { get; private set; }

    // ---------------- Meetings (this launch only) ----------------

    static readonly Dictionary<string, int> meetings = new Dictionary<string, int>();

    // Static fields can survive between Play Mode sessions in the editor (when domain reload is off),
    // so clear the counts every time the game starts.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ClearOnLaunch() => meetings.Clear();

    // Counts a new meeting with this boss and returns its index: 0 the first time, 1 the second, ...
    public static int RecordMeeting(string bossId)
    {
        meetings.TryGetValue(bossId, out int count);
        meetings[bossId] = count + 1;
        return count;
    }

    public static void ResetAll()
    {
        meetings.Clear();

        // Older versions saved "seen" in PlayerPrefs; clear those leftovers too.
        const string legacyPrefix = "BossIntroSeen_";
        const string legacyListKey = "BossIntroSeen__list";
        foreach (string id in PlayerPrefs.GetString(legacyListKey, "").Split('|'))
            if (id.Length > 0) PlayerPrefs.DeleteKey(legacyPrefix + id);
        PlayerPrefs.DeleteKey(legacyListKey);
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
