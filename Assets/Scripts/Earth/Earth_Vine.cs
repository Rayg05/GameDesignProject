using System.Collections;
using UnityEngine;

public class Earth_Vine : MonoBehaviour
{
    static readonly Color glowColor = new Color(0.6f, 1f, 0.3f);

    const float SpriteNativeHeight = 19.5f;   // Vine.png: art is 19.5 units tall at ppu 100, pivot set at its base
    const float SpawnYOffset = 0f;            // pivot is at the vine's base, so it sits right on the floor
    const float ColliderHeightTrim = 1.5f;    // leave the thin tip out of the hitbox
    static float ColliderHeight { get { return Mathf.Max(0.05f, SpriteNativeHeight - ColliderHeightTrim); } }

    float width, height, warnTime, growTime, holdTime;
    float localWidth;      // collider width in sprite-local units (so it's `width` in the world)
    Vector2 groundPos;     // where the glow sits (unshifted)
    SpriteRenderer sr;
    BoxCollider2D col;
    Animator anim;
    static RuntimeAnimatorController controller;

    public static Earth_Vine Spawn(Vector2 basePosition, float width, float height, float damage,
                                   float warnTime, float growTime, float holdTime)
    {
        GameObject go = new GameObject("EarthVine");
        go.transform.position = basePosition + Vector2.up * SpawnYOffset;

        // Uniform scale so the pixel art isn't stretched. `height` is the vine's height in the world.
        float s = height / SpriteNativeHeight;
        go.transform.localScale = new Vector3(s, s, 1f);

        Earth_Vine vine = go.AddComponent<Earth_Vine>();
        vine.width = width;
        vine.height = height;
        vine.warnTime = warnTime;
        vine.growTime = growTime;
        vine.holdTime = holdTime;
        vine.groundPos = basePosition;
        vine.localWidth = width / s;

        // Sprite pivot is at the bottom, so the vine grows upward from the spawn point.
        vine.sr = go.AddComponent<SpriteRenderer>();
        vine.sr.sprite = Earth_Placeholders.SquareBottomPivot; // shown only until the animation takes over
        vine.sr.color = Color.white;
        vine.sr.sortingOrder = 2;
        vine.sr.enabled = false;

        vine.col = go.AddComponent<BoxCollider2D>();
        vine.col.isTrigger = true;
        vine.SetColliderHeight(ColliderHeight);
        vine.col.enabled = false;

        BossDamage.Apply(go, damage); // Player_Hurtbox reads this on contact

        if (controller == null)
            controller = Resources.Load<RuntimeAnimatorController>("Vines");
        if (controller == null)
            Debug.LogError("Vines controller not found at Resources/Vines");

        vine.anim = go.AddComponent<Animator>();
        vine.anim.runtimeAnimatorController = controller;
        vine.anim.enabled = false; // don't start until the warning is over
        return vine;
    }

    IEnumerator Start()
    {
        GameObject glow = new GameObject("EarthVineGlow");
        glow.transform.position = groundPos;
        glow.transform.localScale = new Vector3(width * 2f, 2.5f, 1f);
        SpriteRenderer glowSr = glow.AddComponent<SpriteRenderer>();
        glowSr.sprite = Earth_Placeholders.Glow;
        glowSr.sortingOrder = 3;

        for (float t = 0f; t < warnTime; t += Time.deltaTime)
        {
            float pulse = 0.5f + 0.5f * Mathf.Sin(t * 18f);
            float build = t / warnTime;
            Color c = glowColor;
            c.a = Mathf.Lerp(0.25f, 0.9f, build) * (0.7f + 0.3f * pulse);
            glowSr.color = c;
            yield return null;
        }
        Destroy(glow);

        // Grow (animation plays, hitbox is active at its trimmed size)
        sr.enabled = true;
        col.enabled = true;
        anim.enabled = true;
        anim.speed = 1f;
        anim.Play("Grow", 0, 0f);
        SetColliderHeight(ColliderHeight);
        yield return new WaitForSeconds(growTime);

        // Hold: a non-looping clip stays on its last frame
        yield return new WaitForSeconds(holdTime);

        // Retract: play Grow backwards
        anim.speed = -1f;
        anim.Play("Grow", 0, 1f);
        yield return new WaitForSeconds(growTime);

        Destroy(gameObject);
    }

    // Size/offset are in sprite-local units (the transform scale is applied on top).
    void SetColliderHeight(float h)
    {
        col.size = new Vector2(localWidth, h);
        col.offset = new Vector2(0f, h * 0.5f);
    }
}