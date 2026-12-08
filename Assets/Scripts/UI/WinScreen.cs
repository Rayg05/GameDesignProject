using System.Collections;
using System.IO;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// The end-of-game screen, shown after the final boss (Earth) is beaten.
// BossHealth calls WinScreen.Show() instead of going back to the hub. Everything fades to black, then the
// win art (Resources/WinScreen.png) fades in with two buttons:
//   Replay - wipes all progress (unlocks, boss intros seen, loadout) and starts again from the first scene.
//   Quit   - closes the game (stops Play mode in the editor).
// It builds its own UI, so no scene needs anything set up for it.
public class WinScreen : MonoBehaviour
{
    const float FadeToBlackTime = 1.5f;
    const float ArtFadeInTime = 1f;
    const string ArtResource = "WinScreen";

    static WinScreen instance;

    Image blackout;
    CanvasGroup content;
    bool chosen;

    public static void Show()
    {
        if (instance != null) return;
        GameObject go = new GameObject("WinScreen");
        instance = go.AddComponent<WinScreen>();
        MusicPlayer.PlayWin(); // plays once
        instance.Build();
        instance.StartCoroutine(instance.Play());
    }

    void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    // ---------------- Building the UI ----------------

    void Build()
    {
        Canvas canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = short.MaxValue - 1; // above everything except SceneFader's fade
        CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        gameObject.AddComponent<GraphicRaycaster>();

        // Buttons need an EventSystem to be clickable.
        if (EventSystem.current == null && FindObjectOfType<EventSystem>() == null)
        {
            GameObject es = new GameObject("EventSystem");
            es.transform.SetParent(transform, false);
            es.AddComponent<EventSystem>();
            es.AddComponent<StandaloneInputModule>();
        }

        // Black overlay that fades in over the frozen boss scene, and stays behind the art.
        blackout = NewUI<Image>("Blackout", transform);
        Stretch(blackout.rectTransform);
        blackout.color = new Color(0f, 0f, 0f, 0f);
        blackout.raycastTarget = true; // block clicks to anything underneath

        // Everything that fades in after the black: art and buttons.
        RectTransform contentRect = NewUI<RectTransform>("Content", transform);
        Stretch(contentRect);
        content = contentRect.gameObject.AddComponent<CanvasGroup>();
        content.alpha = 0f;
        content.interactable = false;
        content.blocksRaycasts = false;

        Texture2D art = Resources.Load<Texture2D>(ArtResource);
        if (art != null)
        {
            RawImage image = NewUI<RawImage>("Art", contentRect);
            image.texture = art;
            image.raycastTarget = false;
            // Cover the whole screen, keeping the art's proportions (crops a little on non-16:9 screens).
            AspectRatioFitter fitter = image.gameObject.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fitter.aspectRatio = (float)art.width / art.height;
        }
        else
        {
            Debug.LogWarning($"WinScreen: no Resources/{ArtResource} image found, showing a plain message.");
            TextMeshProUGUI fallback = NewUI<TextMeshProUGUI>("Message", contentRect);
            Stretch(fallback.rectTransform);
            fallback.text = "Pluto is a planet again.";
            fallback.fontSize = 96f;
            fallback.alignment = TextAlignmentOptions.Center;
            fallback.color = Color.white;
        }

        // Buttons sit in the empty space bottom-centre/right, clear of the logo and the handwritten text.
        RectTransform row = NewUI<RectTransform>("Buttons", contentRect);
        row.anchorMin = row.anchorMax = new Vector2(0.5f, 0f);
        row.pivot = new Vector2(0.5f, 0f);
        row.anchoredPosition = new Vector2(0f, 70f);
        row.sizeDelta = new Vector2(700f, 100f);
        HorizontalLayoutGroup layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
        layout.spacing = 60f;
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlWidth = layout.childControlHeight = true;
        layout.childForceExpandWidth = layout.childForceExpandHeight = true;

        Button replay = MakeButton("Replay", row, OnReplay);
        MakeButton("Quit", row, OnQuit);

        // Keyboard / controller: start with Replay selected so Enter and the arrow keys work too.
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(replay.gameObject);
    }

    Button MakeButton(string label, Transform parent, UnityEngine.Events.UnityAction onClick)
    {
        Image background = NewUI<Image>(label + " Button", parent);
        background.color = Color.white; // tinted by the button's colour states below

        Button button = background.gameObject.AddComponent<Button>();
        ColorBlock colors = button.colors;
        colors.normalColor = new Color(0.08f, 0.05f, 0.14f, 0.8f);
        colors.highlightedColor = new Color(0.35f, 0.28f, 0.5f, 0.95f);
        colors.selectedColor = new Color(0.25f, 0.2f, 0.38f, 0.9f);
        colors.pressedColor = new Color(0.55f, 0.45f, 0.75f, 1f);
        colors.disabledColor = new Color(0.08f, 0.05f, 0.14f, 0.5f);
        button.colors = colors;
        button.onClick.AddListener(onClick);

        Outline outline = background.gameObject.AddComponent<Outline>();
        outline.effectColor = new Color(1f, 1f, 1f, 0.85f);
        outline.effectDistance = new Vector2(3f, -3f);

        TextMeshProUGUI text = NewUI<TextMeshProUGUI>("Label", background.transform);
        Stretch(text.rectTransform);
        text.text = label;
        text.fontSize = 48f;
        text.fontStyle = FontStyles.Bold;
        text.alignment = TextAlignmentOptions.Center;
        text.color = Color.white;
        text.raycastTarget = false;
        return button;
    }

    // ---------------- Sequence ----------------

    // Uses unscaled time: the game is frozen (timeScale 0) from the boss's death onward.
    IEnumerator Play()
    {
        for (float t = 0f; t < FadeToBlackTime; t += Time.unscaledDeltaTime)
        {
            blackout.color = new Color(0f, 0f, 0f, t / FadeToBlackTime);
            yield return null;
        }
        blackout.color = Color.black;

        for (float t = 0f; t < ArtFadeInTime; t += Time.unscaledDeltaTime)
        {
            content.alpha = t / ArtFadeInTime;
            yield return null;
        }
        content.alpha = 1f;
        content.interactable = true;
        content.blocksRaycasts = true;
    }

    void OnReplay()
    {
        if (chosen) return;
        chosen = true;
        content.interactable = false;

        GameProgress.ResetAll();
        Time.timeScale = 1f;
        SceneFader.LoadScene(FirstSceneName());
    }

    void OnQuit()
    {
        if (chosen) return;
        chosen = true;
        content.interactable = false;

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    // "From the beginning" = the first scene in Build Settings (the main menu).
    static string FirstSceneName()
    {
        string path = SceneUtility.GetScenePathByBuildIndex(0);
        return string.IsNullOrEmpty(path) ? "MainMenu" : Path.GetFileNameWithoutExtension(path);
    }

    // ---------------- Helpers ----------------

    static T NewUI<T>(string name, Transform parent) where T : Component
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        T existing = go.GetComponent<T>(); // RectTransform already exists; Unity's fake-null breaks ??
        return existing != null ? existing : go.AddComponent<T>();
    }

    static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }
}
