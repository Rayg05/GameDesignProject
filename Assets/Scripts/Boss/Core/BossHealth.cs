using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class BossHealth : MonoBehaviour, IDamageable
{
    [SerializeField] private float health = 100f;
    [SerializeField] private float maxHP = 100f;
    [SerializeField] private float regen = 1f;       // regen per second
    [SerializeField] private float regenDelay = 5f;  // delay after damage before regen starts

    public bool invincible = false;
    private float itimer = 1f;
    private float imax = .4f; // Amount of time the boss will be invincible.
    public event Action<float, float> HealthChanged;
    public event Action<float> Damaged; // damage amount
    public float Current => health;
    public float Max => maxHP;
    private float startRegenTime = 0.0f;
    private bool needsRegen = false;
    private bool regenAllowed => Time.time > startRegenTime;

    private bool defeated = false;

    [Header("After Defeat")]
    [SerializeField] private string returnSceneName = "HubWorld";
    [SerializeField] private float returnDelay = 5f;        // how long the red screen holds
    [SerializeField] private float fadeToBlackTime = 1f;    // red screen -> black, before the defeat dialogue
    [Tooltip("Final boss: show the win screen instead of returning to the hub. Earth turns this on itself.")]
    public bool winGameOnDefeat = false;

    // Sound effects to be played when boss is hit.
    private AudioClip[] sfx_hits;
    private int numHitSounds = 3;
    private AudioClip sfx_finalhit;
    private AudioSource source;

    private void Awake()
    {
        // Hit flash + damage numbers for every boss
        if (GetComponent<BossHitFeedback>() == null) gameObject.AddComponent<BossHitFeedback>();

        // Sound effects
        GameObject child = new GameObject("hitsoundeffects");
        child.transform.SetParent(transform);
        source = child.AddComponent<AudioSource>();

        sfx_hits = new AudioClip[numHitSounds];
        sfx_hits[0] = Resources.Load<AudioClip>("Sounds/hit1");
        sfx_hits[1] = Resources.Load<AudioClip>("Sounds/hit2");
        sfx_hits[2] = Resources.Load<AudioClip>("Sounds/hit3");

        sfx_finalhit = Resources.Load<AudioClip>("Sounds/finalhit");
    }

    private void OnTakeDamage()
    {
        needsRegen = true;
        startRegenTime = Time.time + regenDelay;
    }

    public void Damage(float amount)
    {
        if (defeated || invincible) { return; }

        // Play hit sound effect
        int hitsnd = (int)Mathf.Floor(UnityEngine.Random.Range(0, numHitSounds));
        source.pitch = UnityEngine.Random.Range(0.5f, 1.2f);
        source.PlayOneShot(sfx_hits[hitsnd]);

        // Deal damage if not invincible.
        health -= amount;
        HealthChanged?.Invoke(Mathf.Max(health, 0f), maxHP);
        Damaged?.Invoke(amount);
        if (health <= 0)
        {
            StartCoroutine(Death());
            return;
        }
        // Start/restart the regen delay.
        OnTakeDamage();
        // Reset invincible timer.
        itimer = 0.0f;
        invincible = true;
    }

    // On boss death: freeze on a red screen, fade to black, play the boss's defeat dialogue (if any),
    // then return to the hub (or show the win screen for the final boss).
    private IEnumerator Death()
    {
        defeated = true;
        // Neptune has something to say about it back in the hub (first win only; not after the final boss).
        if (!winGameOnDefeat) BossNews.Post(BossNews.KeyFor(GetComponent<Boss>()));
        Time.timeScale = 0f;
        GameObject player = GameObject.FindGameObjectWithTag("Player");

        RedOut();
        MusicPlayer.PlayBossDefeat(); // plays once over the red screen

        // Final hit audio.
        source.pitch = 1f;
        source.PlayOneShot(sfx_finalhit);

        StopAllButDeath(gameObject);
        Silhouette(gameObject);
        if(player != null)
        {
            StopAllButDeath(player);
            Silhouette(player);
        }

        yield return new WaitForSecondsRealtime(returnDelay);

        yield return FadeToBlack();

        // Defeat dialogue over the black screen. Wait until the last line is dismissed.
        Boss boss = GetComponent<Boss>();
        if (boss != null && boss.defeatDialogue != null)
        {
            bool done = false;
            BossIntroDialogue.Play(boss.defeatDialogue, () => done = true);
            while (!done) yield return null;
            Time.timeScale = 0f; // the dialogue unpauses when it ends; stay frozen until we leave
        }

        if (winGameOnDefeat)
        {
            // Game stays frozen behind the win screen; Replay unfreezes it.
            WinScreen.Show();
            yield break;
        }

        Time.timeScale = 1f;
        SceneFader.LoadScene(returnSceneName, 0f);
    }

    private void StopAllButDeath(GameObject target) //freezes anims and other actions when the boss dies
    {
        foreach(MonoBehaviour script in target.GetComponentsInChildren<MonoBehaviour>())
        {
            if(script == this) continue;
            script.StopAllCoroutines();
            script.enabled = false;
        }

        foreach(Animator anim in target.GetComponentsInChildren<Animator>())
        {
            anim.enabled = false;
        } 
    }
    // Fades a black screen in over everything (below the dialogue box, the win screen and the scene fader).
    // It stays up until the scene changes.
    private IEnumerator FadeToBlack()
    {
        GameObject go = new GameObject("DefeatBlackout");
        Canvas canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 400; // BossIntroDialogue's box is 500

        GameObject imageObject = new GameObject("Black");
        imageObject.transform.SetParent(go.transform, false);
        Image black = imageObject.AddComponent<Image>();
        black.color = new Color(0f, 0f, 0f, 0f);
        RectTransform rect = black.rectTransform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        for (float t = 0f; t < fadeToBlackTime; t += Time.unscaledDeltaTime)
        {
            black.color = new Color(0f, 0f, 0f, t / fadeToBlackTime);
            yield return null;
        }
        black.color = Color.black;
    }

    //creates red screen
    private void RedOut()
    {
        Camera cam = Camera.main;
        Texture2D tex = new Texture2D(1,1);

        tex.SetPixel(0,0, Color.white);
        tex.Apply();

        GameObject screen = new GameObject ("DefeatScreen");
        SpriteRenderer sr = screen.AddComponent<SpriteRenderer>();
        sr.sprite = Sprite.Create(tex, new Rect(0,0,1,1), new Vector2(0.5f, 0.5f), 1f);
        sr.material = new Material(Shader.Find("Sprites/Default"));
        sr.color = Color.red;
        sr.sortingLayerID = TopLayer();
        sr.sortingOrder = 30000;

        // Height of the view at the distance the red quad sits: orthographic cameras see the same
        // height at any distance, perspective ones (all the boss scenes) see more the farther out it is.
        const float distance = 10f;
        float height = cam.orthographic
            ? cam.orthographicSize * 2f
            : 2f * distance * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
        screen.transform.SetParent(cam.transform, false);
        screen.transform.localPosition = new Vector3(0f, 0f, distance);
        screen.transform.localRotation = Quaternion.identity;
        // 1.5x margin so a camera shake or an odd aspect never shows an edge; divide out any camera scale.
        Vector3 camScale = cam.transform.lossyScale;
        screen.transform.localScale = new Vector3(height * cam.aspect * 1.5f / camScale.x, height * 1.5f / camScale.y, 1f);

    }

    //draws sihlouette
    private void Silhouette(GameObject target)
    {
        foreach(SpriteRenderer sr in target.GetComponentsInChildren<SpriteRenderer>())
        {
            sr.color = Color.black;
            sr.sortingLayerID = TopLayer();
            sr.sortingOrder = 31000 + sr.sortingOrder;
        }
    }

    //sends to top layer
    private int TopLayer()
    {
        SortingLayer[] layers = SortingLayer.layers;
        return layers[layers.Length - 1].id;
    }

    private void Regenerate()
    {
        health += regen * Time.deltaTime;
        if (health >= maxHP)
        {
            health = maxHP;
            needsRegen = false;
        }
        HealthChanged?.Invoke(health, maxHP);
    }

    void Update()
    {
        // Increase timer when necessary.
        if (itimer < imax)
        {
            itimer += Time.deltaTime;
            // If timer is done, set invincible to be false.
            if (itimer >= imax) { invincible = false; }
        }

        // Regenerate after the delay has passed.
        if (needsRegen && regenAllowed)
        {
            Regenerate();
        }
    }
}