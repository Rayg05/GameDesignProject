using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// On-screen wind for Jupiter's gusts: a red vignette around the screen edges plus animated wind streaks
// that blow across the screen in the wind's direction. Fades in when the wind starts and out when it stops.
// Builds its own overlay canvas the first time it's used, so nothing has to be placed in the scene.
// Art: Assets/Resources/Jupiter/Wind_Vignette.png and Wind_Streaks.png (6 frames, 3 across x 2 down).
//
//   WindScreenEffect.Play(direction);  // +1 = wind blowing right, -1 = left
//   WindScreenEffect.Stop();
public class WindScreenEffect : MonoBehaviour
{
    // Tuning (shared by every gust).
    const float FadeInTime = 0.4f;
    const float FadeOutTime = 0.8f;
    const float VignetteAlpha = 1f;
    const float StreakAlpha = 0.85f;
    const int StreakCount = 5;
    const float StreakFps = 14f;
    const float StreakMinSize = 0.45f, StreakMaxSize = 0.75f; // compared to screen height
    const float StreakMaxGap = 0.25f;                          // random pause between a streak's puffs
    const int SortingOrder = -10;                              // under the HUD and dialogue (they use 0)

    static WindScreenEffect instance;

    CanvasGroup group;
    RectTransform canvasRect;
    Sprite[] streakFrames;
    RectTransform[] streaks;
    Image[] streakImages;
    Coroutine[] streakRoutines;
    float direction = 1f;
    bool playing;

    public static void Play(float direction)
    {
        if (instance == null) instance = Create();
        if (instance == null) return;
        instance.direction = direction >= 0f ? 1f : -1f;
        instance.Begin();
    }

    public static void Stop()
    {
        if (instance != null) instance.playing = false;
    }

    static WindScreenEffect Create()
    {
        Sprite vignette = Resources.Load<Sprite>("Jupiter/Wind_Vignette");
        Sprite[] frames = Resources.LoadAll<Sprite>("Jupiter/Wind_Streaks");
        if (vignette == null || frames == null || frames.Length == 0)
        {
            Debug.LogWarning("WindScreenEffect: wind art not found in Resources/Jupiter.");
            return null;
        }
        System.Array.Sort(frames, (a, b) => FrameIndex(a).CompareTo(FrameIndex(b)));

        GameObject go = new GameObject("Wind Screen Effect");
        Canvas canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = SortingOrder;
        CanvasScaler scaler = go.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 1f; // canvas is always 1080 tall

        WindScreenEffect fx = go.AddComponent<WindScreenEffect>();
        fx.group = go.AddComponent<CanvasGroup>();
        fx.group.alpha = 0f;
        fx.group.interactable = false;
        fx.group.blocksRaycasts = false;
        fx.canvasRect = (RectTransform)go.transform;
        fx.streakFrames = frames;

        // Streaks first so the vignette frames them.
        fx.streaks = new RectTransform[StreakCount];
        fx.streakImages = new Image[StreakCount];
        fx.streakRoutines = new Coroutine[StreakCount];
        for (int i = 0; i < StreakCount; i++)
        {
            Image img = NewImage("Wind Streak " + i, go.transform, frames[0]);
            img.color = new Color(1f, 1f, 1f, StreakAlpha);
            img.preserveAspect = true;
            img.enabled = false;
            fx.streakImages[i] = img;
            fx.streaks[i] = img.rectTransform;
        }

        Image vig = NewImage("Wind Vignette", go.transform, vignette);
        vig.color = new Color(1f, 1f, 1f, VignetteAlpha);
        RectTransform vr = vig.rectTransform;
        vr.anchorMin = Vector2.zero;
        vr.anchorMax = Vector2.one;
        vr.offsetMin = vr.offsetMax = Vector2.zero;

        go.SetActive(false);
        return fx;
    }

    static Image NewImage(string name, Transform parent, Sprite sprite)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        Image img = go.AddComponent<Image>();
        img.sprite = sprite;
        img.raycastTarget = false;
        return img;
    }

    static int FrameIndex(Sprite s)
    {
        int us = s.name.LastIndexOf('_');
        return us >= 0 && int.TryParse(s.name.Substring(us + 1), out int n) ? n : 0;
    }

    void Begin()
    {
        playing = true;
        if (!gameObject.activeSelf) gameObject.SetActive(true);
        for (int i = 0; i < streaks.Length; i++)
            if (streakRoutines[i] == null) streakRoutines[i] = StartCoroutine(StreakLoop(i, Random.value * 0.6f));
    }

    void Update()
    {
        float target = playing ? 1f : 0f;
        float speed = 1f / (playing ? FadeInTime : FadeOutTime);
        group.alpha = Mathf.MoveTowards(group.alpha, target, speed * Time.deltaTime);

        // Fully faded out: switch everything off until the next gust.
        if (!playing && group.alpha <= 0f)
        {
            StopAllCoroutines();
            for (int i = 0; i < streaks.Length; i++) { streakRoutines[i] = null; streakImages[i].enabled = false; }
            gameObject.SetActive(false);
        }
    }

    // One streak: puff at a random spot, play the 6 frames, short pause, repeat.
    IEnumerator StreakLoop(int i, float startDelay)
    {
        yield return new WaitForSeconds(startDelay);
        Image img = streakImages[i];
        RectTransform rt = streaks[i];
        while (true)
        {
            Vector2 half = canvasRect.rect.size * 0.5f;
            float size = canvasRect.rect.height * Random.Range(StreakMinSize, StreakMaxSize);
            rt.sizeDelta = new Vector2(size, size);
            rt.anchoredPosition = new Vector2(Random.Range(-half.x, half.x), Random.Range(-half.y * 0.85f, half.y * 0.85f));
            rt.localScale = new Vector3(direction, 1f, 1f); // the art blows to the right; mirror for left

            img.enabled = true;
            for (int f = 0; f < streakFrames.Length; f++)
            {
                img.sprite = streakFrames[f];
                yield return new WaitForSeconds(1f / StreakFps);
            }
            img.enabled = false;
            yield return new WaitForSeconds(Random.Range(0.05f, StreakMaxGap));
        }
    }

    void OnDestroy()
    {
        if (instance == this) instance = null;
    }
}
