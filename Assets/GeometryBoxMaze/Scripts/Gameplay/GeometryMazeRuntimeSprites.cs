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
        private static Sprite cachedCyberGraphPaper;
        private static Sprite cachedSpinWheel;
        private static Sprite cachedWheelPointer;
        private static Sprite cachedPill;
        private static Sprite cachedDottedRing;
        private static Sprite cachedRulerDock;
        private static Sprite cachedSetSquare;
        private static Sprite cachedBreakableChalk;
        private static Sprite cachedOneWayGate;
        private static Sprite cachedPhoneTilt;
        private static Sprite cachedHandPointer;
        private static Sprite cachedCircle;
        private static Sprite cachedConfettiSlip;
        private static Sprite cachedSparkStar;
        private static Texture2D cachedDashedGuideTex;
        private static Sprite cachedPitShieldIcon;
        private static Sprite cachedSchoolPencil;
        private static Sprite cachedSchoolSharpener;
        private static Sprite cachedCrownIcon;
        private static Sprite cachedPinIcon;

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

        public static Sprite GetCyberGraphPaperSprite()
        {
            if (cachedCyberGraphPaper != null) return cachedCyberGraphPaper;
            Texture2D tex = CreateCyberGraphPaperTexture(512);
            tex.wrapMode = TextureWrapMode.Repeat;
            tex.filterMode = FilterMode.Bilinear;
            cachedCyberGraphPaper = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
            cachedCyberGraphPaper.name = "Runtime_UI_CyberGraphPaper_Bg";
            return cachedCyberGraphPaper;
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
            cachedPill = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(63f, 63f, 63f, 63f));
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

        public static Sprite GetBreakableChalkSprite()
        {
            if (cachedBreakableChalk != null) return cachedBreakableChalk;
            Texture2D tex = CreateBreakableChalkTexture(128);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            cachedBreakableChalk = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(18f, 18f, 18f, 18f));
            cachedBreakableChalk.name = "Runtime_Breakable_Chalk_Wall";
            return cachedBreakableChalk;
        }

        public static Sprite GetOneWayGateSprite()
        {
            if (cachedOneWayGate != null) return cachedOneWayGate;
            Texture2D tex = CreateOneWayGateTexture(128);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            cachedOneWayGate = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(16f, 16f, 16f, 16f));
            cachedOneWayGate.name = "Runtime_OneWay_Valve_Gate";
            return cachedOneWayGate;
        }

        public static Sprite GetPhoneTiltSprite()
        {
            if (cachedPhoneTilt != null) return cachedPhoneTilt;
            Texture2D tex = CreatePhoneTiltTexture(128, 192);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            cachedPhoneTilt = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
            cachedPhoneTilt.name = "Runtime_Phone_Tilt_Icon";
            return cachedPhoneTilt;
        }

        public static Sprite GetHandPointerSprite()
        {
            if (cachedHandPointer != null) return cachedHandPointer;
            Texture2D tex = CreateHandPointerTexture(128);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            cachedHandPointer = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.36f, 0.86f), 100f);
            cachedHandPointer.name = "Runtime_Hand_Pointer_Icon";
            return cachedHandPointer;
        }

        public static Sprite GetCircleSprite()
        {
            if (cachedCircle != null) return cachedCircle;
            const int size = 64;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color32[] pixels = new Color32[size * size];
            float half = (size - 1) * 0.5f;
            float radius = size * 0.46f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Mathf.Sqrt((x - half) * (x - half) + (y - half) * (y - half));
                    float a = 1f - Mathf.SmoothStep(radius - 1.5f, radius, d);
                    pixels[y * size + x] = new Color(1f, 1f, 1f, a);
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            cachedCircle = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
            cachedCircle.name = "Runtime_Circle_Soft";
            return cachedCircle;
        }

        public static Sprite GetConfettiSlipSprite()
        {
            if (cachedConfettiSlip != null) return cachedConfettiSlip;
            const int w = 24;
            const int h = 12;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            Color32[] pixels = new Color32[w * h];
            for (int y = 0; y < h; y++)
            {
                float ny = (y + 0.5f) / h;
                float shade = Mathf.Lerp(0.84f, 1.0f, ny);
                for (int x = 0; x < w; x++)
                {
                    float dx = Mathf.Abs((x + 0.5f) / w - 0.5f) * 2f;
                    float dy = Mathf.Abs(ny - 0.5f) * 2f;
                    float edge = Mathf.Max(dx, dy);
                    float alpha = 1f - Mathf.SmoothStep(0.76f, 0.98f, edge);
                    pixels[y * w + x] = new Color(shade, shade, shade, alpha);
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            cachedConfettiSlip = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 32f, 0, SpriteMeshType.FullRect);
            cachedConfettiSlip.name = "Runtime_Confetti_Slip";
            return cachedConfettiSlip;
        }

        public static Sprite GetSparkStarSprite()
        {
            if (cachedSparkStar != null) return cachedSparkStar;
            const int size = 32;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color32[] pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                float py = ((y + 0.5f) / size - 0.5f) * 2f;
                for (int x = 0; x < size; x++)
                {
                    float px = ((x + 0.5f) / size - 0.5f) * 2f;
                    float ax = Mathf.Abs(px);
                    float ay = Mathf.Abs(py);
                    float r = Mathf.Sqrt(px * px + py * py);
                    float starDist = Mathf.Pow(ax, 0.55f) + Mathf.Pow(ay, 0.55f);
                    float star = 1f - Mathf.SmoothStep(0.52f, 0.92f, starDist);
                    float core = 1f - Mathf.SmoothStep(0.05f, 0.48f, r);
                    float alpha = Mathf.Clamp01(Mathf.Max(star, core * 0.90f));
                    pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            cachedSparkStar = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 32f, 0, SpriteMeshType.FullRect);
            cachedSparkStar.name = "Runtime_Victory_SparkStar";
            return cachedSparkStar;
        }

        public static Texture2D GetDashedGuideTexture()
        {
            if (cachedDashedGuideTex != null) return cachedDashedGuideTex;
            cachedDashedGuideTex = CreateDashedGuideTexture(64, 32);
            cachedDashedGuideTex.name = "Runtime_DashedGuide_Tile";
            return cachedDashedGuideTex;
        }

        public static Sprite GetPitShieldIconSprite()
        {
            if (cachedPitShieldIcon != null) return cachedPitShieldIcon;
            Texture2D tex = CreatePitShieldIconTexture(128);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            cachedPitShieldIcon = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
            cachedPitShieldIcon.name = "Runtime_UI_PitShield_Icon";
            return cachedPitShieldIcon;
        }

        public static Sprite GetSchoolPencilSprite()
        {
            if (cachedSchoolPencil != null) return cachedSchoolPencil;
            Texture2D tex = CreateSchoolPencilTexture(256, 48);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            cachedSchoolPencil = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
            cachedSchoolPencil.name = "Runtime_School_Pencil";
            return cachedSchoolPencil;
        }

        public static Sprite GetSchoolSharpenerSprite()
        {
            if (cachedSchoolSharpener != null) return cachedSchoolSharpener;
            Texture2D tex = CreateSchoolSharpenerTexture(96, 64);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            cachedSchoolSharpener = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
            cachedSchoolSharpener.name = "Runtime_School_Sharpener";
            return cachedSchoolSharpener;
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

        public static Texture2D CreateCyberGraphPaperTexture(int size = 512)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Repeat;
            tex.filterMode = FilterMode.Bilinear;
            Color32[] pixels = new Color32[size * size];

            Color deepNavy = new Color(0.055f, 0.114f, 0.212f, 1f); // #0e1d36
            Color minorCyan = new Color(0.282f, 0.698f, 1.0f, 0.15f); // rgba(72, 178, 255, 0.15)
            Color majorCyan = new Color(0.282f, 0.698f, 1.0f, 0.29f); // rgba(72, 178, 255, 0.29)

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

                    Color c = deepNavy;
                    if (xMajor && yMajor) c = Color.Lerp(c, new Color(0.45f, 0.88f, 1f, 1f), 0.36f);
                    else if (xMajor || yMajor) c = Color.Lerp(c, majorCyan, majorCyan.a);
                    else if (xMinor || yMinor) c = Color.Lerp(c, minorCyan, minorCyan.a);

                    float grain = Mathf.Sin(x * 0.31f + y * 0.23f) * Mathf.Cos(x * 0.17f - y * 0.41f) * 0.005f;
                    c.r = Mathf.Clamp01(c.r + grain);
                    c.g = Mathf.Clamp01(c.g + grain);
                    c.b = Mathf.Clamp01(c.b + grain * 1.3f);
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

        public static Texture2D CreateBreakableChalkTexture(int size = 128)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color32[] pixels = new Color32[size * size];

            for (int y = 0; y < size; y++)
            {
                float v = y / (float)(size - 1);
                int row = y * size;
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)(size - 1);
                    float edge = Mathf.Min(Mathf.Min(u, 1f - u), Mathf.Min(v, 1f - v));

                    // Warm chalk-terracotta block with crisp fracture cracks
                    float grain = Mathf.Sin(x * 0.45f) * Mathf.Cos(y * 0.37f) * 0.04f;
                    Color baseCol = new Color(0.96f + grain, 0.72f + grain, 0.50f + grain, 1f);
                    if (v > 0.78f) baseCol = Color.Lerp(baseCol, new Color(1f, 0.92f, 0.80f, 1f), 0.45f);
                    else if (v < 0.18f) baseCol = Color.Lerp(baseCol, new Color(0.68f, 0.38f, 0.22f, 1f), 0.45f);

                    // Jagged diagonal crack seams across block
                    float crackA = Mathf.Abs((v - 0.5f) - (u - 0.25f) * 0.85f + Mathf.Sin(u * 26f) * 0.035f);
                    float crackB = Mathf.Abs((v - 0.5f) + (u - 0.68f) * 0.90f + Mathf.Cos(u * 22f) * 0.030f);
                    bool inCrack = (u > 0.12f && u < 0.88f) && (crackA < 0.028f || crackB < 0.024f);
                    if (inCrack)
                    {
                        baseCol = new Color(0.38f, 0.18f, 0.10f, 1f);
                    }
                    else if (edge < 0.06f)
                    {
                        baseCol = Color.Lerp(baseCol, new Color(1f, 0.94f, 0.86f, 1f), 0.5f);
                    }

                    baseCol.r = Mathf.Clamp01(baseCol.r);
                    baseCol.g = Mathf.Clamp01(baseCol.g);
                    baseCol.b = Mathf.Clamp01(baseCol.b);
                    baseCol.a = 1f;
                    pixels[row + x] = (Color32)baseCol;
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply(false, false);
            return tex;
        }

        public static Texture2D CreateOneWayGateTexture(int size = 128)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color32[] pixels = new Color32[size * size];

            for (int y = 0; y < size; y++)
            {
                float v = y / (float)(size - 1);
                float dy = Mathf.Abs(v - 0.5f) * 2f; // 0 center .. 1 top/bottom
                int row = y * size;
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)(size - 1);
                    float edge = Mathf.Min(Mathf.Min(u, 1f - u), Mathf.Min(v, 1f - v));

                    // Three bright chevrons pointing strictly right (+X / transform.right)
                    float phase = Mathf.Repeat(u * 2.6f - dy * 0.52f, 1f);
                    bool inChevron = u > 0.10f && u < 0.92f && dy < 0.72f && phase < 0.30f;

                    Color c = new Color(0.18f, 0.86f, 0.58f, 0.42f);
                    if (edge < 0.06f)
                    {
                        c = new Color(0.45f, 0.98f, 0.78f, 0.85f);
                    }
                    else if (inChevron)
                    {
                        c = new Color(0.92f, 1f, 0.95f, 0.96f);
                    }
                    pixels[row + x] = (Color32)c;
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply(false, false);
            return tex;
        }

        public static Texture2D CreatePhoneTiltTexture(int w = 128, int h = 192)
        {
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            Color32[] pixels = new Color32[w * h];
            float halfW = w * 0.5f;
            float halfH = h * 0.5f;
            float corner = 18f;
            Vector2 ext = new Vector2(halfW - corner - 6f, halfH - corner - 6f);
            Vector2 screenExt = new Vector2(halfW - 18f, halfH - 22f);

            for (int y = 0; y < h; y++)
            {
                int row = y * w;
                for (int x = 0; x < w; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f - halfW, y + 0.5f - halfH);
                    Vector2 q = new Vector2(Mathf.Abs(p.x), Mathf.Abs(p.y)) - ext;
                    float sdf = Mathf.Sqrt(Mathf.Max(q.x, 0f) * Mathf.Max(q.x, 0f) + Mathf.Max(q.y, 0f) * Mathf.Max(q.y, 0f))
                                + Mathf.Min(Mathf.Max(q.x, q.y), 0f) - corner;
                    float alpha = Mathf.Clamp01(0.5f - sdf * 0.9f);
                    if (alpha <= 0.001f)
                    {
                        pixels[row + x] = new Color32(0, 0, 0, 0);
                        continue;
                    }

                    bool onRim = sdf > -4.5f;
                    bool inScreen = Mathf.Abs(p.x) < screenExt.x && Mathf.Abs(p.y) < screenExt.y;
                    bool isSpeaker = Mathf.Abs(p.x) < 16f && Mathf.Abs(p.y - (halfH - 13f)) < 2.2f;
                    bool isMiniBall = Vector2.Distance(p, Vector2.zero) < 12f;

                    Color col;
                    if (onRim) col = new Color(0.42f, 0.84f, 1f, alpha);
                    else if (isSpeaker) col = new Color(0.68f, 0.78f, 0.90f, alpha);
                    else if (isMiniBall) col = new Color(0.95f, 0.98f, 1f, alpha);
                    else if (inScreen) col = new Color(0.14f, 0.34f, 0.58f, alpha);
                    else col = new Color(0.10f, 0.15f, 0.24f, alpha);

                    pixels[row + x] = (Color32)col;
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply(false, false);
            return tex;
        }

        private static float SdfCapsule(Vector2 p, Vector2 a, Vector2 b, float r)
        {
            Vector2 pa = p - a;
            Vector2 ba = b - a;
            float denom = Mathf.Max(0.0001f, Vector2.Dot(ba, ba));
            float h = Mathf.Clamp01(Vector2.Dot(pa, ba) / denom);
            return (pa - ba * h).magnitude - r;
        }

        public static Texture2D CreateHandPointerTexture(int size = 128)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color32[] pixels = new Color32[size * size];

            for (int y = 0; y < size; y++)
            {
                float ny = y / (float)(size - 1);
                int row = y * size;
                for (int x = 0; x < size; x++)
                {
                    float nx = x / (float)(size - 1);
                    Vector2 p = new Vector2(nx, ny);

                    // Cartoon gloved pointing hand (index finger points near (0.36, 0.88))
                    float dIndex = SdfCapsule(p, new Vector2(0.37f, 0.52f), new Vector2(0.36f, 0.87f), 0.072f);
                    float dMid = SdfCapsule(p, new Vector2(0.50f, 0.48f), new Vector2(0.50f, 0.64f), 0.068f);
                    float dRing = SdfCapsule(p, new Vector2(0.62f, 0.45f), new Vector2(0.62f, 0.59f), 0.064f);
                    float dPinky = SdfCapsule(p, new Vector2(0.73f, 0.42f), new Vector2(0.73f, 0.53f), 0.058f);
                    float dThumb = SdfCapsule(p, new Vector2(0.36f, 0.36f), new Vector2(0.20f, 0.52f), 0.066f);
                    float dPalm = SdfCapsule(p, new Vector2(0.45f, 0.33f), new Vector2(0.62f, 0.35f), 0.165f);
                    float dWrist = SdfCapsule(p, new Vector2(0.48f, 0.15f), new Vector2(0.60f, 0.25f), 0.115f);

                    float sdf = Mathf.Min(dIndex, Mathf.Min(dMid, Mathf.Min(dRing, Mathf.Min(dPinky, Mathf.Min(dThumb, Mathf.Min(dPalm, dWrist))))));
                    float outlineWidth = 0.036f;

                    float alpha = Mathf.Clamp01(0.5f - (sdf - outlineWidth) * size * 0.85f);
                    if (alpha <= 0.001f)
                    {
                        pixels[row + x] = new Color32(0, 0, 0, 0);
                        continue;
                    }

                    bool isOutline = sdf > 0.002f;
                    bool isWristBand = ny < 0.23f && sdf <= 0.002f;
                    Color fill = Color.Lerp(new Color(0.95f, 0.96f, 0.99f, 1f), Color.white, ny);
                    if (isOutline)
                    {
                        fill = new Color(0.08f, 0.13f, 0.24f, 1f);
                    }
                    else if (isWristBand)
                    {
                        fill = new Color(0.24f, 0.66f, 0.98f, 1f);
                    }
                    else if (ny < 0.36f)
                    {
                        fill = new Color(0.88f, 0.92f, 0.98f, 1f);
                    }

                    fill.a *= alpha;
                    pixels[row + x] = (Color32)fill;
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply(false, false);
            return tex;
        }

        public static Texture2D CreateDashedGuideTexture(int w = 64, int h = 32)
        {
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Repeat;
            tex.filterMode = FilterMode.Bilinear;
            Color32[] pixels = new Color32[w * h];

            for (int y = 0; y < h; y++)
            {
                float v = (y + 0.5f) / h * 2f - 1f;
                int row = y * w;
                for (int x = 0; x < w; x++)
                {
                    float u = (x + 0.5f) / w;
                    // Smooth glowing dash pill across u=[0.10..0.66], transparent gap in [0.66..1.0]
                    float dashEnv = SdfCapsule(new Vector2(u, v * 0.5f), new Vector2(0.18f, 0f), new Vector2(0.56f, 0f), 0.14f);
                    float dashA = Mathf.Clamp01(0.5f - dashEnv * w * 0.55f);
                    float coreMask = Mathf.Clamp01(1f - Mathf.Abs(v) / 0.34f);
                    float glowEnv = Mathf.Exp(-v * v * 4.2f) * Mathf.Clamp01(1f - Mathf.Abs(u - 0.37f) * 1.45f) * 0.28f;

                    float alpha = Mathf.Clamp01(Mathf.Max(dashA, glowEnv));
                    Color c = Color.Lerp(new Color(0.55f, 0.94f, 1f, alpha), new Color(1f, 1f, 1f, alpha), coreMask * dashA * 0.82f);
                    c.a = alpha;
                    pixels[row + x] = (Color32)c;
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply(false, false);
            return tex;
        }

        public static Texture2D CreatePitShieldIconTexture(int size = 128)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color32[] pixels = new Color32[size * size];

            for (int y = 0; y < size; y++)
            {
                float ny = (y + 0.5f) / size;
                float py = ny - 0.5f;
                int row = y * size;
                for (int x = 0; x < size; x++)
                {
                    float nx = (x + 0.5f) / size;
                    float px = Mathf.Abs(nx - 0.5f);

                    // Shield crest half-width narrows smoothly toward pointed bottom tip
                    float halfW = py >= 0.10f
                        ? Mathf.Lerp(0.37f, 0.35f, (py - 0.10f) / 0.30f)
                        : 0.37f * Mathf.Pow(Mathf.Clamp01((ny - 0.08f) / 0.52f), 0.72f);
                    float topDome = 0.40f + 0.04f * Mathf.Cos(px * 4.2f);
                    float distTop = py - (topDome - 0.48f);
                    float distBot = (0.08f + px * 0.88f) - ny;
                    float distSide = px - halfW;
                    float sdf = Mathf.Max(distSide, Mathf.Max(distTop, distBot));

                    float alpha = Mathf.Clamp01(0.5f - sdf * size * 0.95f);
                    if (alpha <= 0.001f)
                    {
                        pixels[row + x] = new Color32(0, 0, 0, 0);
                        continue;
                    }

                    bool isRim = sdf > -0.055f;
                    bool isInnerBevel = sdf > -0.082f && sdf <= -0.055f;

                    Color col = Color.Lerp(new Color(0.06f, 0.42f, 0.86f, 1f), new Color(0.24f, 0.82f, 1f, 1f), ny);
                    if (px < 0.01f || nx < 0.5f) col = Color.Lerp(col, new Color(0.55f, 0.94f, 1f, 1f), 0.14f);

                    if (isRim)
                    {
                        col = Color.Lerp(new Color(0.86f, 0.94f, 1f, 1f), new Color(1f, 0.88f, 0.40f, 1f), ny * 0.5f);
                    }
                    else if (isInnerBevel)
                    {
                        col = new Color(0.05f, 0.25f, 0.56f, 1f);
                    }
                    else
                    {
                        // Pit-hole crescent at bottom of crest + silver ball safely hovered above
                        float pitDist = Vector2.Distance(new Vector2((nx - 0.5f) * 1.15f, ny - 0.35f), Vector2.zero);
                        if (pitDist < 0.16f && ny < 0.42f)
                        {
                            float ring = Mathf.Clamp01((pitDist - 0.11f) * 25f);
                            col = Color.Lerp(new Color(0.08f, 0.09f, 0.14f, 1f), new Color(0.92f, 0.32f, 0.36f, 1f), ring * 0.7f);
                        }

                        // Rescued chrome marble floating inside shield
                        Vector2 ballCenter = new Vector2(0.50f, 0.57f);
                        float ballDist = Vector2.Distance(new Vector2(nx, ny), ballCenter);
                        if (ballDist < 0.125f)
                        {
                            float spec = Vector2.Distance(new Vector2(nx, ny), ballCenter + new Vector2(-0.04f, 0.045f));
                            col = Color.Lerp(new Color(0.54f, 0.66f, 0.82f, 1f), Color.white, Mathf.Clamp01(1f - spec * 11f));
                        }
                        else if (Mathf.Abs(ballDist - 0.165f) < 0.018f && ny > 0.42f)
                        {
                            col = Color.Lerp(col, new Color(0.95f, 1f, 0.65f, 1f), 0.72f);
                        }
                    }

                    col.a *= alpha;
                    pixels[row + x] = (Color32)col;
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply(false, false);
            return tex;
        }

        public static Texture2D CreateSchoolPencilTexture(int w = 256, int h = 48)
        {
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            Color32[] pixels = new Color32[w * h];

            for (int y = 0; y < h; y++)
            {
                float ny = (y + 0.5f) / h;
                float dy = Mathf.Abs(ny - 0.5f) * 2f;
                int row = y * w;
                for (int x = 0; x < w; x++)
                {
                    float nx = (x + 0.5f) / w;
                    float halfThick = nx <= 0.80f ? 0.72f : Mathf.Lerp(0.72f, 0.04f, (nx - 0.80f) / 0.19f);
                    if (nx < 0.04f) halfThick *= Mathf.Sqrt(Mathf.Clamp01(nx / 0.04f));
                    if (nx > 0.99f) halfThick = 0f;

                    float alpha = Mathf.Clamp01((halfThick - dy) * h * 0.45f);
                    if (alpha <= 0.001f)
                    {
                        pixels[row + x] = new Color32(0, 0, 0, 0);
                        continue;
                    }

                    Color col;
                    if (nx < 0.095f)
                    {
                        // Pink eraser rubber tail
                        col = Color.Lerp(new Color(0.95f, 0.46f, 0.54f, 1f), new Color(1f, 0.70f, 0.76f, 1f), 1f - dy * 0.7f);
                    }
                    else if (nx < 0.155f)
                    {
                        // Brushed silver crimp ferrule
                        float rib = Mathf.Sin(nx * 240f) * 0.12f;
                        col = Color.Lerp(new Color(0.56f, 0.62f, 0.70f, 1f), new Color(0.92f, 0.96f, 1f, 1f), Mathf.Clamp01(0.7f - dy * 0.5f + rib));
                    }
                    else if (nx < 0.80f)
                    {
                        // Yellow wooden HB hexagonal barrel with facet ribs
                        Color baseYellow = ny < 0.34f
                            ? new Color(0.86f, 0.58f, 0.08f, 1f)
                            : (ny < 0.66f ? new Color(0.99f, 0.80f, 0.18f, 1f) : new Color(0.96f, 0.70f, 0.12f, 1f));
                        if (Mathf.Abs(ny - 0.34f) < 0.03f || Mathf.Abs(ny - 0.66f) < 0.03f)
                        {
                            baseYellow *= 0.86f;
                        }
                        col = baseYellow;
                    }
                    else if (nx < 0.935f)
                    {
                        // Shaved pale wood cone
                        col = Color.Lerp(new Color(0.82f, 0.64f, 0.42f, 1f), new Color(0.96f, 0.85f, 0.66f, 1f), 1f - dy * 0.5f);
                    }
                    else
                    {
                        // Graphite tip
                        col = new Color(0.18f, 0.20f, 0.24f, 1f);
                    }

                    // Crisp cartoon outline on rim
                    if ((halfThick - dy) * h < 2.2f)
                    {
                        col = Color.Lerp(col, new Color(0.16f, 0.14f, 0.12f, 1f), 0.55f);
                    }
                    col.a = alpha;
                    pixels[row + x] = (Color32)col;
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply(false, false);
            return tex;
        }

        public static Texture2D CreateSchoolSharpenerTexture(int w = 96, int h = 64)
        {
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            Color32[] pixels = new Color32[w * h];

            for (int y = 0; y < h; y++)
            {
                float ny = (y + 0.5f) / h;
                int row = y * w;
                for (int x = 0; x < w; x++)
                {
                    float nx = (x + 0.5f) / w;
                    Vector2 p = new Vector2(nx - 0.5f, ny - 0.5f);

                    // Sculpted wedge body with slight waist curve on top & bottom grips
                    float indent = Mathf.Exp(-p.x * p.x * 16f) * 0.055f;
                    float halfH = 0.38f - indent;
                    float sdf = Mathf.Max(Mathf.Abs(p.x) - 0.42f, Mathf.Abs(p.y) - halfH);
                    float alpha = Mathf.Clamp01(0.5f - sdf * w * 0.42f);
                    if (alpha <= 0.001f)
                    {
                        pixels[row + x] = new Color32(0, 0, 0, 0);
                        continue;
                    }

                    Color col = Color.Lerp(new Color(0.10f, 0.40f, 0.78f, 1f), new Color(0.24f, 0.66f, 0.96f, 1f), ny);
                    if (sdf > -0.045f) col *= 0.72f;

                    // Diagonal brushed steel razor blade plate + brass screw
                    if (Mathf.Abs(p.x) < 0.24f && Mathf.Abs(p.y) < 0.19f)
                    {
                        float screw = Vector2.Distance(p, new Vector2(-0.10f, 0f));
                        if (screw < 0.075f)
                        {
                            col = new Color(0.92f, 0.76f, 0.30f, 1f);
                        }
                        else if (Mathf.Abs(p.y - (p.x * 0.16f + 0.06f)) < 0.04f)
                        {
                            col = new Color(0.18f, 0.24f, 0.32f, 1f);
                        }
                        else
                        {
                            col = Color.Lerp(new Color(0.76f, 0.82f, 0.88f, 1f), Color.white, ny * 0.4f);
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

        public static Sprite GetCrownIconSprite()
        {
            if (cachedCrownIcon != null) return cachedCrownIcon;
            const int s = 64;
            Texture2D tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            for (int y = 0; y < s; y++)
            {
                float v = y / (float)(s - 1);
                for (int x = 0; x < s; x++)
                {
                    float u = x / (float)(s - 1);
                    bool inside = false;
                    // Base band (v: 0.18..0.34, u: 0.14..0.86)
                    if (v >= 0.18f && v <= 0.34f && u >= 0.14f && u <= 0.86f)
                    {
                        inside = true;
                    }
                    // Three crown spikes peaking at u = 0.22, 0.50, 0.78
                    else if (v > 0.34f && v <= 0.78f && u >= 0.14f && u <= 0.86f)
                    {
                        float hLeft = 0.70f - Mathf.Abs(u - 0.22f) * 2.1f;
                        float hMid = 0.78f - Mathf.Abs(u - 0.50f) * 2.1f;
                        float hRight = 0.70f - Mathf.Abs(u - 0.78f) * 2.1f;
                        float ridge = Mathf.Max(hLeft, Mathf.Max(hMid, hRight));
                        inside = v <= ridge;
                    }

                    // Crown top jewel spheres
                    float j1 = Vector2.Distance(new Vector2(u, v), new Vector2(0.22f, 0.74f));
                    float j2 = Vector2.Distance(new Vector2(u, v), new Vector2(0.50f, 0.82f));
                    float j3 = Vector2.Distance(new Vector2(u, v), new Vector2(0.78f, 0.74f));
                    if (j1 < 0.065f || j2 < 0.072f || j3 < 0.065f) inside = true;

                    if (!inside)
                    {
                        tex.SetPixel(x, y, Color.clear);
                    }
                    else
                    {
                        bool centerGem = Vector2.Distance(new Vector2(u, v), new Vector2(0.50f, 0.40f)) < 0.065f;
                        Color c = centerGem
                            ? new Color(0.18f, 0.90f, 1f, 1f)
                            : Color.Lerp(new Color(0.92f, 0.62f, 0.08f, 1f), new Color(1f, 0.92f, 0.42f, 1f), v);
                        tex.SetPixel(x, y, c);
                    }
                }
            }
            tex.Apply();
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            cachedCrownIcon = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 100f);
            cachedCrownIcon.name = "Runtime_CrownIcon";
            return cachedCrownIcon;
        }

        public static Sprite GetPinIconSprite()
        {
            if (cachedPinIcon != null) return cachedPinIcon;
            const int s = 64;
            Texture2D tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            Vector2 c = new Vector2(0.5f, 0.5f);
            for (int y = 0; y < s; y++)
            {
                float v = (y + 0.5f) / s;
                for (int x = 0; x < s; x++)
                {
                    float u = (x + 0.5f) / s;
                    Vector2 p = new Vector2(u, v);
                    float headDist = Vector2.Distance(p, new Vector2(0.50f, 0.64f));
                    float rimDist = Vector2.Distance(p, new Vector2(0.50f, 0.46f));
                    bool inNeedle = v >= 0.12f && v < 0.44f && Mathf.Abs(u - 0.50f) < Mathf.Lerp(0.018f, 0.055f, (v - 0.12f) / 0.32f);
                    bool inRim = rimDist < 0.20f && v >= 0.42f && v <= 0.56f;
                    bool inCap = headDist < 0.17f;

                    if (inCap || inRim)
                    {
                        float spec = Mathf.Clamp01(1f - Vector2.Distance(p, new Vector2(0.43f, 0.70f)) * 4f);
                        Color col = Color.Lerp(new Color(0.96f, 0.68f, 0.10f, 1f), new Color(1f, 0.96f, 0.62f, 1f), spec);
                        tex.SetPixel(x, y, col);
                    }
                    else if (inNeedle)
                    {
                        tex.SetPixel(x, y, new Color(0.84f, 0.88f, 0.95f, 1f));
                    }
                    else
                    {
                        tex.SetPixel(x, y, Color.clear);
                    }
                }
            }
            tex.Apply();
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            cachedPinIcon = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 100f);
            cachedPinIcon.name = "Runtime_PinIcon";
            return cachedPinIcon;
        }
    }
}
