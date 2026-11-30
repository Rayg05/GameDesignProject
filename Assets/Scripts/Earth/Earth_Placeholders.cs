using UnityEngine;

// Placeholder sprites generated at runtime for Earth's attack effects (vines, water droplets, glow).
// Swap these for real art later by giving the effects proper sprites.
public static class Earth_Placeholders {
    static Sprite squareBottomPivot;
    static Sprite squareLeftPivot;
    static Sprite circle;
    static Sprite glow;

    // 1x1 unit white square, pivot at the bottom center (grows upward when scaled on Y).
    public static Sprite SquareBottomPivot {
        get {
            if (squareBottomPivot == null) squareBottomPivot = WhiteSquare(new Vector2(0.5f, 0f));
            return squareBottomPivot;
        }
    }

    // 1x1 unit white square, pivot at the left middle (extends outward when scaled on X).
    public static Sprite SquareLeftPivot {
        get {
            if (squareLeftPivot == null) squareLeftPivot = WhiteSquare(new Vector2(0f, 0.5f));
            return squareLeftPivot;
        }
    }

    // 1 unit diameter white circle with a hard edge, pivot at the center.
    public static Sprite Circle {
        get {
            if (circle == null) circle = RadialSprite(64, d => Mathf.Clamp01(32f - d)); // soft 1px edge
            return circle;
        }
    }

    // 1 unit diameter soft radial glow (bright center fading to transparent), pivot at the center.
    public static Sprite Glow {
        get {
            if (glow == null) glow = RadialSprite(64, d => { float k = Mathf.Clamp01(1f - d / 32f); return k * k; });
            return glow;
        }
    }

    static Sprite WhiteSquare(Vector2 pivot) {
        Texture2D tex = Texture2D.whiteTexture;
        return Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), pivot, tex.width);
    }

    // White texture whose alpha is alphaFromDistance(distance from the center in pixels).
    static Sprite RadialSprite(int size, System.Func<float, float> alphaFromDistance) {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        float r = size * 0.5f;
        for (int y = 0; y < size; y++) {
            for (int x = 0; x < size; x++) {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(r, r));
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, alphaFromDistance(d)));
            }
        }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
    }
}
