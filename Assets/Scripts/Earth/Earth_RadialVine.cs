using System.Collections;
using UnityEngine;

// A vine shot straight out from Earth in one direction (teleport attack): a faint line shows its path,
// then it extends, holds, retracts, and destroys itself.
// Built entirely in code (placeholder art), so no prefab is needed.
public class Earth_RadialVine : MonoBehaviour {
    static readonly Color warnColor = new Color(0.6f, 1f, 0.3f);
    static readonly Color vineColor = new Color(0.2f, 0.75f, 0.25f);

    float length, width, warnTime, extendTime, holdTime;
    SpriteRenderer sr;
    BoxCollider2D col;

    public static Earth_RadialVine Spawn(Vector2 origin, float angleDegrees, float length, float width, float damage,
                                         float warnTime, float extendTime, float holdTime) {
        GameObject go = new GameObject("EarthRadialVine");
        go.transform.position = origin;
        go.transform.rotation = Quaternion.Euler(0f, 0f, angleDegrees);

        Earth_RadialVine vine = go.AddComponent<Earth_RadialVine>();
        vine.length = length;
        vine.width = width;
        vine.warnTime = warnTime;
        vine.extendTime = extendTime;
        vine.holdTime = holdTime;

        // Sprite pivot is at the left edge, so scaling X extends the vine outward from Earth.
        vine.sr = go.AddComponent<SpriteRenderer>();
        vine.sr.sprite = Earth_Placeholders.SquareLeftPivot;
        vine.sr.sortingOrder = 2;

        vine.col = go.AddComponent<BoxCollider2D>();
        vine.col.isTrigger = true;
        vine.col.size = Vector2.one;
        vine.col.offset = new Vector2(0.5f, 0f);
        vine.col.enabled = false;

        BossDamage.Apply(go, damage); // Player_Hurtbox reads this on contact
        return vine;
    }

    IEnumerator Start() {
        // Telegraph: a thin, faint, flickering line along the full path.
        for (float t = 0f; t < warnTime; t += Time.deltaTime) {
            Color c = warnColor;
            c.a = 0.25f + 0.2f * Mathf.Sin(t * 30f);
            sr.color = c;
            SetSize(length, width * 0.25f);
            yield return null;
        }

        // Extend
        sr.color = vineColor;
        col.enabled = true;
        for (float t = 0f; t < extendTime; t += Time.deltaTime) {
            SetSize(Mathf.Lerp(0.05f, length, t / extendTime), width);
            yield return null;
        }
        SetSize(length, width);

        yield return new WaitForSeconds(holdTime);

        // Retract
        for (float t = 0f; t < extendTime; t += Time.deltaTime) {
            SetSize(Mathf.Lerp(length, 0.05f, t / extendTime), width);
            yield return null;
        }
        Destroy(gameObject);
    }

    void SetSize(float l, float w) {
        transform.localScale = new Vector3(l, w, 1f);
    }
}
