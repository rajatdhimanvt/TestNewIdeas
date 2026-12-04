using UnityEngine;

namespace GeometryBoxMaze
{
    /// <summary>
    /// Shared procedural textures and cached runtime fallback sprites for the
    /// Spiral-Bound Graph-Paper Notebook, Protractor Lucky Wheel, School Ruler Dock,
    /// and Dotted Orbit Halo.
    /// </summary>
    public static class GeometryMazeRuntimeSprites
    {
        private static Sprite cachedGraphPaper;
        private static Sprite cachedSpinWheel;
        private static Sprite cachedWheelPointer;
        private static Sprite cachedPill;
        private static Sprite cachedDottedRing;
        private static Sprite cachedRulerDock;
        private static Sprite cachedSetSquare;

        public static Sprite GetGraphPaperSprite()
        {
            if (cachedGraphPaper != null) return cachedGraphPaper;
            Texture2D tex = CreateGraphPaperTexture(512);
            tex.wrapMode = TextureWrapMode.Repeat;
            tex.filterMode = FilterMode.Bilinear;
            cachedGraphPaper = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
            cachedGraphPaper.name = "Runtime_UI_GraphPaper_Bg";
            return cachedGraphPaper;
        }

        public static Sprite GetSpinWheelSprite()
        {
            if (cachedSpinWheel != null) return cachedSpinWheel;
            Texture2D tex = CreateSpinWheelTexture(512);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            cachedSpinWheel = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
            cachedSpinWheel.name = "Runtime_Geometry_SpinWheel";
            return cachedSpinWheel;
        }

        public static Sprite GetWheelPointerSprite()
        {
            if (cachedWheelPointer != null) return cachedWheelPointer;
            Texture2D tex = CreateWheelPointerTexture(96, 112);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            cachedWheelPointer = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
            cachedWheelPointer.name = "Runtime_Geometry_WheelPointer";
            return cachedWheelPointer;
        }

        public static Sprite GetPillSprite()
        {
            if (cachedPill != null) return cachedPill;
            Texture2D tex = CreatePillTexture(128);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            cachedPill = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(48f, 48f, 48f, 48f));
            cachedPill.name = "Runtime_UI_Pill_9Slice";
            return cachedPill;
        }

        public static Sprite GetDottedRingSprite()
        {
            if (cachedDottedRing != null) return cachedDottedRing;
            Texture2D tex = CreateDottedRingTexture(256);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            cachedDottedRing = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
            cachedDottedRing.name = "Runtime_UI_DottedRing";
            return cachedDottedRing;
        }

        public static Sprite GetRulerDockSprite()
        {
            if (cachedRulerDock != null) return cachedRulerDock;
            Texture2D tex = CreateRulerDockTexture(512, 128);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            cachedRulerDock = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
            cachedRulerDock.name = "Runtime_UI_RulerDock";
            return cachedRulerDock;
        }

        public static Sprite GetSetSquareSprite()
        {
            if (cachedSetSquare != null) return cachedSetSquare;
            Texture2D tex = CreateSetSquareTexture(128);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            cachedSetSquare = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
            cachedSetSquare.name = "Runtime_UI_SetSquare";
            return cachedSetSquare;
        }

        public static Texture2D CreateGraphPaperTexture(int size = 512)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color32[] pixels = new Color32[size * size];
            Color cream = new Color(0.976f, 0.958f, 0.908f, 1f);
            Color minorLine = new Color(0.28f, 0.54f, 0.86f, 0.13f);
            Color majorLine = new Color(0.20f, 0.46f, 0.82f, 0.24f);

            int minorStep = Mathf.Max(8, size / 16);
            int majorStep = Mathf.Max(32, size / 4);

            for (int y = 0; y < size; y++)
            {
                bool yMajor = (y % majorStep) <= 1;
                bool yMinor = (y % minorStep) == 0;
                int row = y * size;
                for (int x = 0; x < size; x++)
                {
                    bool xMajor = (x % majorStep) <= 1;
                    bool xMinor = (x % minorStep) == 0;

                    Color c = cream;
                    if (xMajor || yMajor) c = Color.Lerp(c, majorLine, majorLine.a);
                    else if (xMinor || yMinor) c = Color.Lerp(c, minorLine, minorLine.a);

                    float grain = Mathf.Sin(x * 0.43f + y * 0.29f) * Mathf.Cos(x * 0.19f - y * 0.51f) * 0.007f;
                    c.r = Mathf.Clamp01(c.r + grain);
                    c.g = Mathf.Clamp01(c.g + grain);
                    c.b = Mathf.Clamp01(c.b + grain);
                    c.a = 1f;
                    pixels[row + x] = (Color32)c;
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply(false, false);
            return tex;
        }

        public static Texture2D CreateSpinWheelTexture(int size = 512)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color32[] pixels = new Color32[size * size];
            float half = size * 0.5f;
            float outerR = half - 4f;
            float rimInnerR = outerR * 0.87f;
            float hubR = outerR * 0.16f;

            Color[] sliceColors =
            {
                new Color(0.25f, 0.68f, 0.96f, 1f), // 0 deg: Sky Blue
                new Color(0.20f, 0.80f, 0.55f, 1f), // 60 deg: Mint Emerald
                new Color(0.96f, 0.42f, 0.48f, 1f), // 120 deg: Coral Shield
                new Color(0.54f, 0.42f, 0.92f, 1f), // 180 deg: Indigo
                new Color(0.98f, 0.60f, 0.20f, 1f), // 240 deg: Tangerine
                new Color(0.98f, 0.82f, 0.20f, 1f), // 300 deg: Gold Jackpot
            };

            Color brassDark = new Color(0.18f, 0.24f, 0.36f, 1f);
            Color brassGold = new Color(0.96f, 0.82f, 0.36f, 1f);
            Color creamDivider = new Color(0.99f, 0.97f, 0.92f, 1f);

            for (int y = 0; y < size; y++)
            {
                int row = y * size;
                for (int x = 0; x < size; x++)
                {
                    float dx = x + 0.5f - half;
                    float dy = y + 0.5f - half;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float alpha = Mathf.Clamp01((outerR - dist) * 0.9f + 0.5f);
                    if (alpha <= 0.001f)
                    {
                        pixels[row + x] = new Color32(0, 0, 0, 0);
                        continue;
                    }

                    float cwDeg = Mathf.Repeat(Mathf.Atan2(dx, dy) * Mathf.Rad2Deg, 360f);
                    float shifted = Mathf.Repeat(cwDeg + 30f, 360f);
                    int sliceIdx = Mathf.Clamp(Mathf.FloorToInt(shifted / 60f), 0, 5);
                    float localSliceDeg = shifted - sliceIdx * 60f;
                    float distToDivider = Mathf.Min(localSliceDeg, 60f - localSliceDeg) * Mathf.Deg2Rad * dist;

                    Color col;
                    if (dist > rimInnerR)
                    {
                        float ringNorm = (dist - rimInnerR) / Mathf.Max(1f, outerR - rimInnerR);
                        bool isMajorTick = (Mathf.Repeat(cwDeg, 30f) < 2.2f || Mathf.Repeat(cwDeg, 30f) > 27.8f) && ringNorm < 0.72f;
                        bool isMinorTick = (Mathf.Repeat(cwDeg, 15f) < 1.3f || Mathf.Repeat(cwDeg, 15f) > 13.7f) && ringNorm < 0.42f;
                        if (ringNorm > 0.86f || ringNorm < 0.12f || isMajorTick || isMinorTick)
                            col = brassDark;
                        else
                            col = Color.Lerp(brassGold, Color.white, (1f - ringNorm) * 0.22f);
                    }
                    else if (dist < hubR)
                    {
                        float hubT = dist / hubR;
                        col = hubT > 0.76f ? brassDark : Color.Lerp(Color.white, new Color(0.78f, 0.84f, 0.92f), hubT);
                    }
                    else
                    {
                        float radialGrad = Mathf.Lerp(0.88f, 1.06f, (dist - hubR) / Mathf.Max(1f, rimInnerR - hubR));
                        col = sliceColors[sliceIdx] * radialGrad;
                        col.r = Mathf.Clamp01(col.r);
                        col.g = Mathf.Clamp01(col.g);
                        col.b = Mathf.Clamp01(col.b);
                        col.a = 1f;

                        if (distToDivider < 3.4f)
                        {
                            float divBlend = Mathf.Clamp01(1f - distToDivider / 3.4f);
                            col = Color.Lerp(col, creamDivider, divBlend * 0.95f);
                        }
                    }

                    col.a = alpha;
                    pixels[row + x] = (Color32)col;
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply(false, false);
            return tex;
        }

        public static Texture2D CreateWheelPointerTexture(int width = 96, int height = 112)
        {
            Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            Color32[] pixels = new Color32[width * height];
            float cx = width * 0.5f;
            float tipY = 8f;
            float topY = height - 10f;

            for (int y = 0; y < height; y++)
            {
                int row = y * width;
                for (int x = 0; x < width; x++)
                {
                    float px = x + 0.5f;
                    float py = y + 0.5f;
                    float t = Mathf.Clamp01((py - tipY) / Mathf.Max(1f, topY - tipY));
                    float halfW = Mathf.Lerp(2f, width * 0.38f, t);

                    float dTri = Mathf.Abs(px - cx) - halfW;
                    if (py < tipY) dTri = Mathf.Max(dTri, tipY - py);
                    if (py > topY)
                    {
                        float capDist = Vector2.Distance(new Vector2(px, py), new Vector2(cx, topY - width * 0.14f)) - width * 0.34f;
                        dTri = Mathf.Min(dTri, capDist);
                    }

                    float alpha = Mathf.Clamp01(0.5f - dTri * 0.85f);
                    if (alpha <= 0.001f)
                    {
                        pixels[row + x] = new Color32(0, 0, 0, 0);
                        continue;
                    }

                    Color col = dTri > -5f
                        ? new Color(0.98f, 0.95f, 0.88f, alpha)
                        : (px < cx ? new Color(0.94f, 0.24f, 0.28f, alpha) : new Color(0.76f, 0.16f, 0.20f, alpha));
                    pixels[row + x] = (Color32)col;
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply(false, false);
            return tex;
        }

        public static Texture2D CreatePillTexture(int size = 128)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color32[] pixels = new Color32[size * size];
            float half = size * 0.5f;
            float radius = half - 4f;

            for (int y = 0; y < size; y++)
            {
                float v = y / (float)(size - 1);
                int row = y * size;
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f - half, y + 0.5f - half);
                    float sdf = p.magnitude - radius;
                    float alpha = Mathf.Clamp01(0.5f - sdf * 0.85f);
                    if (alpha <= 0.001f)
                    {
                        pixels[row + x] = new Color32(0, 0, 0, 0);
                        continue;
                    }

                    float shade = v > 0.82f ? 1.0f : (v < 0.16f ? 0.84f : 0.95f);
                    pixels[row + x] = (Color32)new Color(shade, shade, shade, alpha);
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply(false, false);
            return tex;
        }

        public static Texture2D CreateDottedRingTexture(int size = 256)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color32[] pixels = new Color32[size * size];
            float half = size * 0.5f;
            float ringR = half * 0.84f;
            float ringHalfThick = size * 0.032f;
            const int dashCount = 18;
            float stepDeg = 360f / dashCount;

            for (int y = 0; y < size; y++)
            {
                int row = y * size;
                for (int x = 0; x < size; x++)
                {
                    float dx = x + 0.5f - half;
                    float dy = y + 0.5f - half;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float radialDiff = Mathf.Abs(dist - ringR);
                    float radAlpha = Mathf.Clamp01((ringHalfThick - radialDiff) * 0.7f + 0.5f);
                    if (radAlpha <= 0.001f)
                    {
                        pixels[row + x] = new Color32(0, 0, 0, 0);
                        continue;
                    }

                    float ang = Mathf.Repeat(Mathf.Atan2(dy, dx) * Mathf.Rad2Deg, stepDeg);
                    float angDist = Mathf.Min(ang, stepDeg - ang);
                    float gapHalf = stepDeg * 0.22f;
                    float dashAlpha = Mathf.Clamp01((angDist - gapHalf) * 1.1f);
                    float a = radAlpha * dashAlpha;
                    pixels[row + x] = (Color32)new Color(1f, 1f, 1f, a);
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply(false, false);
            return tex;
        }

        public static Texture2D CreateRulerDockTexture(int width = 512, int height = 128)
        {
            Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            Color32[] pixels = new Color32[width * height];
            Color topGold = new Color(0.985f, 0.890f, 0.590f, 1f);
            Color botGold = new Color(0.915f, 0.755f, 0.365f, 1f);
            Color borderBrown = new Color(0.49f, 0.31f, 0.08f, 0.75f);
            Color tickDark = new Color(0.42f, 0.25f, 0.06f, 0.58f);

            for (int y = 0; y < height; y++)
            {
                float v = y / (float)(height - 1);
                Color rowBase = Color.Lerp(botGold, topGold, v);
                bool topBorder = y >= height - 4;
                bool bevelLine = y == height - 5 || y == height - 6;
                int row = y * width;

                for (int x = 0; x < width; x++)
                {
                    Color c = rowBase;
                    if (topBorder)
                    {
                        c = borderBrown;
                    }
                    else if (bevelLine)
                    {
                        c = Color.Lerp(rowBase, Color.white, 0.45f);
                    }
                    else
                    {
                        int mod = x % 32;
                        bool majorTick = mod <= 2 && v > 0.74f;
                        bool midTick = (x % 32) >= 15 && (x % 32) <= 17 && v > 0.82f;
                        bool minorTick = (x % 8) == 0 && v > 0.88f;
                        if (majorTick || midTick || minorTick)
                        {
                            c = Color.Lerp(rowBase, tickDark, majorTick ? 0.75f : 0.48f);
                        }
                    }
                    pixels[row + x] = (Color32)c;
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply(false, false);
            return tex;
        }

        public static Texture2D CreateSetSquareTexture(int size = 128)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color32[] pixels = new Color32[size * size];
            float pad = 10f;
            float span = size - pad * 2f;

            for (int y = 0; y < size; y++)
            {
                int row = y * size;
                for (int x = 0; x < size; x++)
                {
                    float u = (x + 0.5f - pad) / span;
                    float v = (y + 0.5f - pad) / span;
                    bool inOuter = u >= 0f && v >= 0f && (u + v) <= 1f;
                    bool inInner = u >= 0.22f && v >= 0.22f && (u + v) <= 0.72f;
                    if (!inOuter || inInner)
                    {
                        pixels[row + x] = new Color32(0, 0, 0, 0);
                        continue;
                    }

                    bool isEdge = u < 0.04f || v < 0.04f || (u + v) > 0.96f || (u < 0.26f && inOuter) || (v < 0.26f && inOuter) || (u + v) > 0.68f;
                    Color c = isEdge
                        ? new Color(0.10f, 0.48f, 0.78f, 0.48f)
                        : new Color(0.32f, 0.74f, 0.96f, 0.24f);
                    pixels[row + x] = (Color32)c;
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply(false, false);
            return tex;
        }
    }
}
