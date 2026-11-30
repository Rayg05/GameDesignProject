using System.Collections;
using UnityEngine;

// A ground vine for the eruption attack: a pulsing glow on the floor shows where it will spawn,
// then it shoots up, holds, retracts, and destroys itself.
// Built entirely in code (placeholder art), so no prefab is needed.
public class Earth_Vine : MonoBehaviour {
    static readonly Color glowColor = new Color(0.6f, 1f, 0.3f);
    static readonly Color vineColor = new Color(0.2f, 0.75f, 0.25f);

    float width, height, warnTime, growTime, holdTime;
    SpriteRenderer sr;
    BoxCollider2D col;

    public static Earth_Vine Spawn(Vector2 basePosition, float width, float height, float damage,
                                   float warnTime, float growTime, float holdTime) {
        GameObject go = new GameObject("EarthVine");
        go.transform.position = basePosition;

        Earth_Vine vine = go.AddComponent<Earth_Vine>();
        vine.width = width;
        vine.height = height;
        vine.warnTime = warnTime;
        vine.growTime = growTime;
        vine.holdTime = holdTime;

        // Sprite pivot is at the bottom, so scaling Y grows the vine upward from the floor.
        vine.sr = go.AddComponent<SpriteRenderer>();
        vine.sr.sprite = Earth_Placeholders.SquareBottomPivot;
        vine.sr.color = vineColor;
        vine.sr.sortingOrder = 2;
        vine.sr.enabled = false;

        vine.col = go.AddComponent<BoxCollider2D>();
        vine.col.isTrigger = true;
        vine.col.size = Vector2.one;
        vine.col.offset = new Vector2(0f, 0.5f);
        vine.col.enabled = false;

        BossDamage.Apply(go, damage); // Player_Hurtbox reads this on contact
        return vine;
    }

    IEnumerator Start() {
        // Telegraph: a pulsing glow on the ground where the vine will come out. Its own object, so the
        // vine's scaling doesn't stretch it.
        GameObject glow = new GameObject("EarthVineGlow");
        glow.transform.position = transform.position;
        glow.transform.localScale = new Vector3(width * 2f, 2.5f, 1f);
        SpriteRenderer glowSr = glow.AddComponent<SpriteRenderer>();
        glowSr.sprite = Earth_Placeholders.Glow;
        glowSr.sortingOrder = 3;

        for (float t = 0f; t < warnTime; t += Time.deltaTime) {
            float pulse = 0.5f + 0.5f * Mathf.Sin(t * 18f);
            float build = t / warnTime; // gets brighter as the spawn gets closer
            Color c = glowColor;
            c.a = Mathf.Lerp(0.25f, 0.9f, build) * (0.7f + 0.3f * pulse);
            glowSr.color = c;
            yield return null;
        }
        Destroy(glow);

        // Shoot up
        sr.enabled = true;
        col.enabled = true;
        for (float t = 0f; t < growTime; t += Time.deltaTime) {
            SetHeight(Mathf.Lerp(0.05f, height, t / growTime));
            yield return null;
        }
        SetHeight(height);

        yield return new WaitForSeconds(holdTime);

        // Retract
        for (float t = 0f; t < growTime; t += Time.deltaTime) {
            SetHeight(Mathf.Lerp(height, 0.05f, t / growTime));
            yield return null;
        }
        Destroy(gameObject);
    }

    void SetHeight(float h) {
        transform.localScale = new Vector3(width, h, 1f);
    }
}
