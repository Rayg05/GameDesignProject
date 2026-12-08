using System.Collections;
using UnityEngine;

// A water droplet from Earth's water attack: flies to its target, condenses into a cloud
// (cloudScale times the droplet's size), lingers, then fades away and destroys itself.
// Built in code, so no prefab is needed. Art: Resources/Earth/Earth_Teardrop and Earth_Cloud
// (falls back to a plain dot if they're missing).
public class Earth_WaterDroplet : MonoBehaviour {
    static readonly Color dropletColor = new Color(0.3f, 0.6f, 1f); // only used for the fallback dot
    static readonly Color cloudColor = Color.white;

    // How big the art is drawn compared to the hitbox (1 = the hitbox circle's diameter).
    const float DropletArtHeight = 1.1f; // teardrop, tip to bottom
    const float CloudArtWidth = 1.25f;   // cloud, side to side (a little wider than its hitbox)

    static Sprite teardropSprite, cloudSprite;
    static bool spritesLoaded;

    Vector2 start, target;
    float travelTime, dropletSize, cloudScale, condenseTime, lifetime, dissipateTime, cloudDamage;
    SpriteRenderer dropletArt, cloudArt;

    // Every droplet/cloud currently in the arena, so new ones can be placed without overlapping.
    static readonly System.Collections.Generic.List<Earth_WaterDroplet> active =
        new System.Collections.Generic.List<Earth_WaterDroplet>();
    float CloudRadius => dropletSize * cloudScale * 0.5f;

    // How many droplets/clouds are in the arena right now (Earth won't start another water attack until it's 0).
    public static int ActiveCount {
        get {
            active.RemoveAll(d => d == null);
            return active.Count;
        }
    }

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

        LoadSprites();
        Vector2 dir = target - origin;
        if (dir.sqrMagnitude < 0.0001f) dir = Vector2.left;

        if (teardropSprite != null) {
            // Teardrop flies tip-last (its tip points back the way it came).
            d.dropletArt = NewArt(go.transform, "Droplet", teardropSprite, DropletArtHeight / ArtBounds(teardropSprite).size.y);
            float angle = Mathf.Atan2(-dir.y, -dir.x) * Mathf.Rad2Deg - 90f;
            d.dropletArt.transform.localRotation = Quaternion.Euler(0f, 0f, angle);
        } else {
            d.dropletArt = NewArt(go.transform, "Droplet", Earth_Placeholders.Circle, 1f);
            d.dropletArt.color = dropletColor;
        }

        if (cloudSprite != null) {
            d.cloudArt = NewArt(go.transform, "Cloud", cloudSprite, CloudArtWidth / ArtBounds(cloudSprite).size.x);
        } else {
            d.cloudArt = NewArt(go.transform, "Cloud", Earth_Placeholders.Circle, 1f);
        }
        d.cloudArt.color = new Color(1f, 1f, 1f, 0f); // fades in as the droplet condenses

        CircleCollider2D col = go.AddComponent<CircleCollider2D>();
        col.isTrigger = true;
        col.radius = 0.5f; // scales with the transform, so it always matches the visible size

        BossDamage.Apply(go, dropletDamage); // Player_Hurtbox reads this on contact
        return d;
    }

    static void LoadSprites() {
        if (spritesLoaded) return;
        spritesLoaded = true;
        teardropSprite = Resources.Load<Sprite>("Earth/Earth_Teardrop");
        cloudSprite = Resources.Load<Sprite>("Earth/Earth_Cloud");
    }

    // Area the sprite's visible pixels cover (its mesh hugs the art; bounds can include empty margins).
    static Bounds ArtBounds(Sprite sprite) {
        Vector2[] v = sprite.vertices;
        if (v == null || v.Length == 0) return sprite.bounds;
        Vector2 min = v[0], max = v[0];
        foreach (Vector2 p in v) { min = Vector2.Min(min, p); max = Vector2.Max(max, p); }
        return new Bounds((min + max) * 0.5f, max - min);
    }

    // A child sprite scaled by `scale` and shifted so the visible art (not the image's empty margins)
    // is centered on the droplet.
    static SpriteRenderer NewArt(Transform parent, string name, Sprite sprite, float scale) {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localScale = Vector3.one * scale;
        go.transform.localPosition = -(Vector3)ArtBounds(sprite).center * scale;
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = 2;
        return sr;
    }

    bool popped;

    // Burst by the player's bullets or a grenade: stops hurting at once and puffs away.
    public void Pop() {
        if (popped) return;
        popped = true;
        StopAllCoroutines(); // ends the fly/condense/linger routine
        GetComponent<Collider2D>().enabled = false;
        StartCoroutine(Burst());
    }

    IEnumerator Burst() {
        const float time = 0.2f;
        Vector3 startScale = transform.localScale;
        Color drop = dropletArt.color, cloud = cloudArt.color;
        for (float t = 0f; t < time; t += Time.deltaTime) {
            float k = t / time;
            transform.localScale = startScale * (1f + 0.3f * k);
            dropletArt.color = new Color(drop.r, drop.g, drop.b, drop.a * (1f - k));
            cloudArt.color = new Color(cloud.r, cloud.g, cloud.b, cloud.a * (1f - k));
            yield return null;
        }
        Destroy(gameObject);
    }

    IEnumerator Start() {
        // Fly out, slowing down as it arrives.
        for (float t = 0f; t < travelTime; t += Time.deltaTime) {
            float k = 1f - Mathf.Pow(1f - t / travelTime, 2f);
            transform.position = Vector2.Lerp(start, target, k);
            yield return null;
        }
        transform.position = target;

        // Condense into a cloud: grow to cloudScale and turn white.
        BossDamage.Apply(gameObject, cloudDamage);
        float cloudSize = dropletSize * cloudScale;
        Color dropletStart = dropletArt.color;
        for (float t = 0f; t < condenseTime; t += Time.deltaTime) {
            float k = t / condenseTime;
            transform.localScale = Vector3.one * Mathf.Lerp(dropletSize, cloudSize, k);
            dropletArt.color = new Color(dropletStart.r, dropletStart.g, dropletStart.b, 1f - k); // teardrop fades out...
            cloudArt.color = new Color(1f, 1f, 1f, k);                                            // ...as the cloud fades in
            yield return null;
        }
        transform.localScale = Vector3.one * cloudSize;
        dropletArt.enabled = false;
        cloudArt.color = cloudColor;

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
            cloudArt.color = c;
            yield return null;
        }
        Destroy(gameObject);
    }
}
