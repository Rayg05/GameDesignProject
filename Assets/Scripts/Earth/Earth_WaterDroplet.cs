using System.Collections;
using UnityEngine;

// A water droplet from Earth's water attack: flies to its target, condenses into a cloud
// (cloudScale times the droplet's size), lingers, then fades away and destroys itself.
// Built entirely in code (placeholder art), so no prefab is needed.
public class Earth_WaterDroplet : MonoBehaviour {
    static readonly Color dropletColor = new Color(0.3f, 0.6f, 1f);
    static readonly Color cloudColor = new Color(0.88f, 0.92f, 0.97f, 0.9f);

    Vector2 start, target;
    float travelTime, dropletSize, cloudScale, condenseTime, lifetime, dissipateTime, cloudDamage;
    SpriteRenderer[] renderers;

    // Every droplet/cloud currently in the arena, so new ones can be placed without overlapping.
    static readonly System.Collections.Generic.List<Earth_WaterDroplet> active =
        new System.Collections.Generic.List<Earth_WaterDroplet>();
    float CloudRadius => dropletSize * cloudScale * 0.5f;

    // True if a cloud of `radius` at `spot` would be at least `gap` away from every other cloud
    // (including droplets still flying to their spot).
    public static bool IsSpotFree(Vector2 spot, float radius, float gap) {
        active.RemoveAll(d => d == null); // e.g. left over from a previous play session
        foreach (Earth_WaterDroplet d in active) {
            if (Vector2.Distance(spot, d.target) < radius + d.CloudRadius + gap) return false;
        }
        return true;
    }

    void OnDestroy() {
        active.Remove(this);
    }

    public static Earth_WaterDroplet Spawn(Vector2 origin, Vector2 target, float travelTime, float dropletSize,
                                           float cloudScale, float condenseTime, float lifetime, float dissipateTime,
                                           float dropletDamage, float cloudDamage) {
        GameObject go = new GameObject("EarthWaterDroplet");
        go.transform.position = origin;
        go.transform.localScale = Vector3.one * dropletSize;

        Earth_WaterDroplet d = go.AddComponent<Earth_WaterDroplet>();
        d.start = origin;
        d.target = target;
        d.travelTime = travelTime;
        d.dropletSize = dropletSize;
        d.cloudScale = cloudScale;
        d.condenseTime = condenseTime;
        d.lifetime = lifetime;
        d.dissipateTime = dissipateTime;
        d.cloudDamage = cloudDamage;
        active.Add(d);

        // Main body plus two smaller puffs (hidden until it turns into a cloud) so the cloud looks lumpy.
        SpriteRenderer main = go.AddComponent<SpriteRenderer>();
        main.sprite = Earth_Placeholders.Circle;
        main.color = dropletColor;
        main.sortingOrder = 2;
        SpriteRenderer left = AddPuff(go.transform, new Vector2(-0.38f, -0.12f), 0.65f);
        SpriteRenderer right = AddPuff(go.transform, new Vector2(0.38f, -0.1f), 0.7f);
        d.renderers = new[] { main, left, right };

        CircleCollider2D col = go.AddComponent<CircleCollider2D>();
        col.isTrigger = true;
        col.radius = 0.5f; // scales with the transform, so it always matches the visible size

        BossDamage.Apply(go, dropletDamage); // Player_Hurtbox reads this on contact
        return d;
    }

    static SpriteRenderer AddPuff(Transform parent, Vector2 localPos, float size) {
        GameObject puff = new GameObject("Puff");
        puff.transform.SetParent(parent, false);
        puff.transform.localPosition = localPos;
        puff.transform.localScale = Vector3.one * size;
        SpriteRenderer sr = puff.AddComponent<SpriteRenderer>();
        sr.sprite = Earth_Placeholders.Circle;
        sr.color = new Color(1f, 1f, 1f, 0f);
        sr.sortingOrder = 2;
        return sr;
    }

    IEnumerator Start() {
        // Fly out, slowing down as it arrives.
        for (float t = 0f; t < travelTime; t += Time.deltaTime) {
            float k = 1f - Mathf.Pow(1f - t / travelTime, 2f);
            transform.position = Vector2.Lerp(start, target, k);
            yield return null;
        }
        transform.position = target;

        // Condense into a cloud: grow to cloudScale and turn white, puffs fade in.
        BossDamage.Apply(gameObject, cloudDamage);
        float cloudSize = dropletSize * cloudScale;
        for (float t = 0f; t < condenseTime; t += Time.deltaTime) {
            float k = t / condenseTime;
            transform.localScale = Vector3.one * Mathf.Lerp(dropletSize, cloudSize, k);
            renderers[0].color = Color.Lerp(dropletColor, cloudColor, k);
            Color puff = cloudColor;
            puff.a *= k;
            renderers[1].color = puff;
            renderers[2].color = puff;
            yield return null;
        }
        transform.localScale = Vector3.one * cloudSize;
        foreach (SpriteRenderer sr in renderers) sr.color = cloudColor;

        // Linger, bobbing gently.
        Vector2 home = transform.position;
        float phase = Random.value * 10f;
        for (float t = 0f; t < lifetime; t += Time.deltaTime) {
            transform.position = home + new Vector2(0f, Mathf.Sin((t + phase) * 1.5f) * 0.15f);
            yield return null;
        }

        // Dissipate: fade out (stop hurting right away so a fading cloud doesn't surprise the player).
        GetComponent<Collider2D>().enabled = false;
        for (float t = 0f; t < dissipateTime; t += Time.deltaTime) {
            Color c = cloudColor;
            c.a *= 1f - t / dissipateTime;
            foreach (SpriteRenderer sr in renderers) sr.color = c;
            yield return null;
        }
        Destroy(gameObject);
    }
}
