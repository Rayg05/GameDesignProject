using System.Collections;
using UnityEngine;

// The hitbox of one spike from Earth's teleport burst. It has no art of its own: the spikes are drawn
// by her TPAttack animation, and this invisible box grows, holds and shrinks in time with them.
// warnTime is an optional delay before it grows (0 = right away; the clip's wind-up is the warning).
public class Earth_RadialVine : MonoBehaviour {
    float length, width, warnTime, extendTime, holdTime;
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

        // The box starts at Earth and reaches outward, so scaling X extends it.
        vine.col = go.AddComponent<BoxCollider2D>();
        vine.col.isTrigger = true;
        vine.col.size = Vector2.one;
        vine.col.offset = new Vector2(0.5f, 0f);
        vine.col.enabled = false;

        BossDamage.Apply(go, damage); // Player_Hurtbox reads this on contact
        return vine;
    }

    IEnumerator Start() {
        if (warnTime > 0f) yield return new WaitForSeconds(warnTime);

        // Extend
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
