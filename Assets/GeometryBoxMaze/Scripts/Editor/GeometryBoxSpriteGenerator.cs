#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

namespace GeometryBoxMaze.Editor
{
    /// <summary>
    /// Generates nostalgic childhood Geometry-Box sprites (chrome steel ball, molded plastic
    /// walls, sunken pit holes, finish dimple cup, ruler markings, obstacles, and 9-sliced UI).
    /// All outputs live under Assets/GeometryBoxMaze/Sprites/.
    /// </summary>
    public static class GeometryBoxSpriteGenerator
    {
        public const string SPRITES_FOLDER = "Assets/GeometryBoxMaze/Sprites";

        public static void GenerateAllSprites()
        {
            Directory.CreateDirectory(SPRITES_FOLDER);

            WriteAndConfigure("Chrome_Steel_Ball.png", CreateChromeBallTexture(128), Vector4.zero, FilterMode.Bilinear, spriteMeshType: SpriteMeshType.FullRect);
            WriteAndConfigure("Chrome_Ball_Glint.png", CreateBallGlintTexture(96), Vector4.zero, FilterMode.Bilinear);
            WriteAndConfigure("Ball_Shadow.png", CreateShadowTexture(96), Vector4.zero, FilterMode.Bilinear);
            WriteAndConfigure("Desk_Wood_Bg.png", CreateWoodDeskTexture(512), Vector4.zero, FilterMode.Bilinear);
            WriteAndConfigure("Tray_Plastic_Base.png", CreateTrayTexture(256), new Vector4(28, 28, 28, 28), FilterMode.Bilinear, spriteMeshType: SpriteMeshType.FullRect);
            WriteAndConfigure("Maze_Wall_Segment.png", CreateWallTexture(128), new Vector4(22, 22, 22, 22), FilterMode.Bilinear, spriteMeshType: SpriteMeshType.FullRect);
            WriteAndConfigure("Hole_Pit.png", CreateHoleTexture(192), Vector4.zero, FilterMode.Bilinear);
            WriteAndConfigure("Goal_Pocket.png", CreateGoalTexture(160), Vector4.zero, FilterMode.Bilinear);
            WriteAndConfigure("Obstacle_Bar.png", CreateObstacleTexture(128), new Vector4(20, 20, 20, 20), FilterMode.Bilinear, spriteMeshType: SpriteMeshType.FullRect);
            WriteAndConfigure("Eraser_Bumper.png", CreateEraserTexture(192, 96), new Vector4(22, 22, 22, 22), FilterMode.Bilinear, spriteMeshType: SpriteMeshType.FullRect);
            WriteAndConfigure("Gold_Pin.png", CreateGoldPinTexture(128), Vector4.zero, FilterMode.Bilinear);
            WriteAndConfigure("Switch_Plate.png", CreateSwitchTexture(96), Vector4.zero, FilterMode.Bilinear);
            WriteAndConfigure("Locked_Gate.png", CreateLockedGateTexture(128), new Vector4(20, 20, 20, 20), FilterMode.Bilinear, spriteMeshType: SpriteMeshType.FullRect);
            WriteAndConfigure("Box_Hinge.png", CreateHingeTexture(96, 64), Vector4.zero, FilterMode.Bilinear);
            WriteAndConfigure("Box_Clasp.png", CreateClaspTexture(64, 112), Vector4.zero, FilterMode.Bilinear);
            WriteAndConfigure("Protractor_Watermark.png", CreateProtractorTexture(256), Vector4.zero, FilterMode.Bilinear);
            WriteAndConfigure("Ruler_Edge.png", CreateRulerTexture(512, 64), Vector4.zero, FilterMode.Bilinear);
            WriteAndConfigure("Star_Icon.png", CreateStarTexture(64), Vector4.zero, FilterMode.Bilinear);
            WriteAndConfigure("Circle_Soft.png", CreateCircleTexture(128), Vector4.zero, FilterMode.Bilinear);
            WriteAndConfigure("UI_Card_9Slice.png", CreateUICardTexture(128, 26f, false), new Vector4(28, 28, 28, 28), FilterMode.Bilinear, spriteMeshType: SpriteMeshType.FullRect);
            WriteAndConfigure("UI_Button_9Slice.png", CreateUICardTexture(128, 26f, true), new Vector4(26, 26, 26, 26), FilterMode.Bilinear, spriteMeshType: SpriteMeshType.FullRect);
            WriteAndConfigure("Acrylic_Lid_Glare.png", CreateAcrylicLidTexture(512), Vector4.zero, FilterMode.Bilinear, spriteMeshType: SpriteMeshType.FullRect);
            WriteAndConfigure("Magnet_Tile.png", CreateMagnetTexture(128), Vector4.zero, FilterMode.Bilinear);
            WriteAndConfigure("Compass_Pendulum.png", CreateCompassPendulumTexture(128, 320), Vector4.zero, FilterMode.Bilinear);
            WriteAndConfigure("Speed_Strip.png", CreateSpeedStripTexture(128), new Vector4(18, 18, 18, 18), FilterMode.Bilinear, spriteMeshType: SpriteMeshType.FullRect);
            WriteAndConfigure("Sticky_Strip.png", CreateStickyStripTexture(128), new Vector4(18, 18, 18, 18), FilterMode.Bilinear, spriteMeshType: SpriteMeshType.FullRect);

            // Spiral-Notebook Zigzag Map & Protractor Spinner UI Sprites
            WriteAndConfigure("UI_GraphPaper_Bg.png", GeometryMazeRuntimeSprites.CreateGraphPaperTexture(512), Vector4.zero, FilterMode.Bilinear, TextureWrapMode.Repeat, SpriteMeshType.FullRect);
            WriteAndConfigure("UI_CyberGraphPaper_Bg.png", GeometryMazeRuntimeSprites.CreateCyberGraphPaperTexture(512), Vector4.zero, FilterMode.Bilinear, TextureWrapMode.Repeat, SpriteMeshType.FullRect);
            WriteAndConfigure("Geometry_SpinWheel.png", GeometryMazeRuntimeSprites.CreateSpinWheelTexture(512), Vector4.zero, FilterMode.Bilinear);
            WriteAndConfigure("Geometry_WheelPointer.png", GeometryMazeRuntimeSprites.CreateWheelPointerTexture(96, 112), Vector4.zero, FilterMode.Bilinear);
            WriteAndConfigure("UI_Pill_9Slice.png", GeometryMazeRuntimeSprites.CreatePillTexture(128), new Vector4(63, 63, 63, 63), FilterMode.Bilinear, spriteMeshType: SpriteMeshType.FullRect);
            WriteAndConfigure("UI_DottedRing.png", GeometryMazeRuntimeSprites.CreateDottedRingTexture(256), Vector4.zero, FilterMode.Bilinear);
            WriteAndConfigure("UI_RulerDock.png", GeometryMazeRuntimeSprites.CreateRulerDockTexture(512, 128), Vector4.zero, FilterMode.Bilinear);
            WriteAndConfigure("UI_SetSquare.png", GeometryMazeRuntimeSprites.CreateSetSquareTexture(128), Vector4.zero, FilterMode.Bilinear);
            WriteAndConfigure("Breakable_Chalk_Wall.png", GeometryMazeRuntimeSprites.CreateBreakableChalkTexture(128), new Vector4(18, 18, 18, 18), FilterMode.Bilinear, spriteMeshType: SpriteMeshType.FullRect);
            WriteAndConfigure("OneWay_Valve_Gate.png", GeometryMazeRuntimeSprites.CreateOneWayGateTexture(128), new Vector4(16, 16, 16, 16), FilterMode.Bilinear, spriteMeshType: SpriteMeshType.FullRect);
            WriteAndConfigure("Phone_Tilt_Icon.png", GeometryMazeRuntimeSprites.CreatePhoneTiltTexture(128, 192), Vector4.zero, FilterMode.Bilinear);
            WriteAndConfigure("Hand_Pointer_Icon.png", GeometryMazeRuntimeSprites.CreateHandPointerTexture(128), Vector4.zero, FilterMode.Bilinear);
            WriteAndConfigure("UI_DashedGuide_Tile.png", GeometryMazeRuntimeSprites.CreateDashedGuideTexture(64, 32), Vector4.zero, FilterMode.Bilinear, TextureWrapMode.Repeat, SpriteMeshType.FullRect);
            WriteAndConfigure("UI_PitShield_Icon.png", GeometryMazeRuntimeSprites.CreatePitShieldIconTexture(128), Vector4.zero, FilterMode.Bilinear);
            WriteAndConfigure("School_Pencil.png", GeometryMazeRuntimeSprites.CreateSchoolPencilTexture(256, 48), Vector4.zero, FilterMode.Bilinear);
            WriteAndConfigure("School_Sharpener.png", GeometryMazeRuntimeSprites.CreateSchoolSharpenerTexture(96, 64), Vector4.zero, FilterMode.Bilinear);

            AssetDatabase.Refresh();
        }

        public static Sprite LoadSprite(string fileName)
        {
            string path = $"{SPRITES_FOLDER}/{fileName}";
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static void WriteAndConfigure(
            string fileName,
            Texture2D tex,
            Vector4 border,
            FilterMode filter,
            TextureWrapMode wrapMode = TextureWrapMode.Clamp,
            SpriteMeshType spriteMeshType = SpriteMeshType.Tight)
        {
            string assetPath = $"{SPRITES_FOLDER}/{fileName}";
            byte[] png = tex.EncodeToPNG();
            Object.DestroyImmediate(tex);
            File.WriteAllBytes(assetPath, png);

            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
            TextureImporter ti = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (ti != null)
            {
                ti.textureType = TextureImporterType.Sprite;
                ti.spriteImportMode = SpriteImportMode.Single;
                ti.spritePixelsPerUnit = 100f;
                ti.spriteBorder = border;
                ti.filterMode = filter;
                ti.wrapMode = wrapMode;
                ti.alphaIsTransparency = true;
                ti.mipmapEnabled = false;
                TextureImporterSettings tis = new TextureImporterSettings();
                ti.ReadTextureSettings(tis);
                tis.spriteMeshType = spriteMeshType;
                ti.SetTextureSettings(tis);
                ti.SaveAndReimport();
            }
        }

        private static Texture2D CreateChromeBallTexture(int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float half = size * 0.5f;
            float r = half - 2f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f - half) / r;
                    float dy = (y + 0.5f - half) / r;
                    float d2 = dx * dx + dy * dy;
                    float dist = Mathf.Sqrt(d2) * r;
                    float alpha = Mathf.Clamp01((r - dist) * 0.9f + 0.5f);
                    if (alpha <= 0.001f)
                    {
                        tex.SetPixel(x, y, Color.clear);
                        continue;
                    }

                    // 3D sphere normal approximation for bright polished liquid-chrome steel ball bearing
                    float nz = Mathf.Sqrt(Mathf.Max(0f, 1f - d2));
                    Vector3 n = new Vector3(dx, dy, nz).normalized;
                    Vector3 lightDir = new Vector3(-0.48f, 0.58f, 0.65f).normalized;
                    float ndl = Mathf.Clamp01(Vector3.Dot(n, lightDir));

                    // Crisp high-key silver platinum studio gradient so marble pops sharply from dark pit holes
                    float envBand = Mathf.Lerp(0.62f, 0.98f, Mathf.SmoothStep(-0.40f, 0.55f, n.y));
                    float fresnelRim = Mathf.Pow(1f - nz, 2.0f) * 0.24f;

                    Vector3 viewDir = Vector3.forward;
                    Vector3 halfVec = (lightDir + viewDir).normalized;
                    float spec = Mathf.Pow(Mathf.Clamp01(Vector3.Dot(n, halfVec)), 28f) * 1.0f;
                    float softSpec = Mathf.Pow(Mathf.Clamp01(Vector3.Dot(n, halfVec)), 5f) * 0.30f;

                    float lum = Mathf.Clamp01(envBand * 0.72f + ndl * 0.26f + softSpec + fresnelRim);
                    float swirl = Mathf.Sin(dx * 5.2f + dy * 3.8f) * 0.03f;
                    lum = Mathf.Clamp01(lum + swirl);

                    Color baseCol = new Color(lum * 0.96f, lum * 0.98f, Mathf.Min(1f, lum * 1.04f), 1f);
                    baseCol = Color.Lerp(baseCol, Color.white, Mathf.Clamp01(spec * 0.78f));
                    // Subtle thin silver outline rim so ball edges read crisply on light trays too
                    if (dist > r - 2.2f)
                    {
                        baseCol = Color.Lerp(baseCol, new Color(0.56f, 0.64f, 0.76f, 1f), 0.35f);
                    }
                    baseCol.a = alpha;
                    tex.SetPixel(x, y, baseCol);
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D CreateBallGlintTexture(int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float half = size * 0.5f;
            float r = half - 2f;
            Vector2 specCenter = new Vector2(half - r * 0.34f, half + r * 0.34f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float centerDist = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(half, half));
                    if (centerDist > r)
                    {
                        tex.SetPixel(x, y, Color.clear);
                        continue;
                    }

                    float dSpec = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), specCenter) / (r * 0.34f);
                    float mainGlow = Mathf.Clamp01(1f - dSpec);
                    mainGlow = mainGlow * mainGlow * 0.92f;

                    // Crisp bottom-right bounce rim highlight
                    float rimT = Mathf.Clamp01((centerDist / r - 0.78f) / 0.20f);
                    Vector2 dir = (new Vector2(x + 0.5f - half, y + 0.5f - half)).normalized;
                    float rimBounce = rimT * Mathf.Clamp01(Vector2.Dot(dir, new Vector2(0.55f, -0.65f))) * 0.38f;

                    float a = Mathf.Clamp01(mainGlow + rimBounce);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D CreateWoodDeskTexture(int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)size;
                    float v = y / (float)size;

                    int plank = Mathf.FloorToInt(u * 4f);
                    float localU = (u * 4f) - plank;
                    float seamDist = Mathf.Min(localU, 1f - localU);
                    float plankBevel = seamDist < 0.025f ? Mathf.Lerp(0.56f, 0.96f, seamDist / 0.025f) : (seamDist < 0.045f ? 1.03f : 1f);
                    float plankVar = 0.94f + 0.08f * Mathf.Sin(plank * 2.3f + 0.6f);

                    // Knot center per plank + organic wood ring distortion
                    float knotX = 0.35f + 0.30f * Mathf.Abs(Mathf.Sin(plank * 3.1f));
                    float knotY = 0.25f + 0.50f * Mathf.Abs(Mathf.Cos(plank * 1.9f));
                    float knotDist = Vector2.Distance(new Vector2(localU, v), new Vector2(knotX, knotY));
                    float knotWarp = Mathf.Exp(-knotDist * knotDist * 28f) * 0.42f;

                    float wave = Mathf.Sin(v * 11f + plank * 2.1f) * 0.08f + Mathf.Sin(v * 29f + u * 18f) * 0.04f + knotWarp;
                    float grain = Mathf.Sin((u * 36f + plank * 4.3f + wave * 11f) * Mathf.PI);
                    float fineFiber = Mathf.Sin((u * 140f + v * 9f + wave * 16f) * Mathf.PI) * 0.035f;
                    float microNoise = (Mathf.PerlinNoise(u * 64f, v * 12f) - 0.5f) * 0.06f;

                    float lampGlow = 1.06f - 0.30f * Vector2.Distance(new Vector2(u, v), new Vector2(0.46f, 0.56f));
                    float shade = (0.86f + grain * 0.075f + fineFiber + microNoise) * plankBevel * plankVar * lampGlow;

                    // Rich classroom walnut/oak study desk warmth
                    Color col = new Color(
                        Mathf.Clamp01(0.32f * shade),
                        Mathf.Clamp01(0.21f * shade),
                        Mathf.Clamp01(0.135f * shade),
                        1f);
                    tex.SetPixel(x, y, col);
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D CreateEraserTexture(int width, int height)
        {
            Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            float r = Mathf.Min(width, height) * 0.16f;
            Vector2 ext = new Vector2(width * 0.5f - r - 2f, height * 0.5f - r - 2f);
            Vector2 center = new Vector2(width * 0.5f, height * 0.5f);

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f) - center;
                    Vector2 q = new Vector2(Mathf.Abs(p.x), Mathf.Abs(p.y)) - ext;
                    float sdf = Mathf.Sqrt(Mathf.Max(q.x, 0f) * Mathf.Max(q.x, 0f) + Mathf.Max(q.y, 0f) * Mathf.Max(q.y, 0f))
                                + Mathf.Min(Mathf.Max(q.x, q.y), 0f) - r;
                    float alpha = Mathf.Clamp01(0.5f - sdf * 0.9f);
                    if (alpha <= 0.001f)
                    {
                        tex.SetPixel(x, y, Color.clear);
                        continue;
                    }

                    // Two-tone Coral-Pink & Sapphire-Blue classic rubber eraser with matte stipple grain & slanted ink border
                    float u = x / (float)(width - 1);
                    float v = y / (float)(height - 1);
                    float splitU = 0.62f + (v - 0.5f) * 0.12f;
                    Color baseCol = u < splitU ? new Color(0.95f, 0.40f, 0.48f, 1f) : new Color(0.20f, 0.48f, 0.88f, 1f);
                    if (Mathf.Abs(u - splitU) < 0.022f) baseCol = new Color(0.96f, 0.96f, 0.98f, 1f);

                    float rubberGrain = (Mathf.PerlinNoise(u * 42f, v * 24f) - 0.5f) * 0.09f;
                    float topRim = Mathf.SmoothStep(0.72f, 0.96f, v) * 0.16f;
                    float botBevel = Mathf.SmoothStep(0.24f, 0.02f, v) * 0.24f;
                    float sideRim = sdf > -4.5f ? 0.90f : 1f;
                    float light = Mathf.Clamp01((1f + topRim - botBevel + rubberGrain) * sideRim);

                    baseCol.r = Mathf.Clamp01(baseCol.r * light);
                    baseCol.g = Mathf.Clamp01(baseCol.g * light);
                    baseCol.b = Mathf.Clamp01(baseCol.b * light);
                    baseCol.a = alpha;
                    tex.SetPixel(x, y, baseCol);
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D CreateGoldPinTexture(int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float half = size * 0.5f;
            float r = half - 3f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x + 0.5f - half;
                    float dy = y + 0.5f - half;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float alpha = Mathf.Clamp01((r - dist) * 0.9f + 0.5f);
                    if (alpha <= 0.001f)
                    {
                        tex.SetPixel(x, y, Color.clear);
                        continue;
                    }

                    float t = dist / r;
                    float light = Mathf.Clamp01((-dx + dy) / r * 0.4f + 0.65f);
                    Color col;
                    if (t > 0.74f)
                        col = new Color(0.88f * light, 0.62f * light, 0.10f * light, alpha);
                    else if (t > 0.60f)
                        col = new Color(1f, 0.94f, 0.55f, alpha);
                    else
                        col = new Color(1f * light, 0.84f * light, 0.18f * light, alpha);

                    // Top-left specular glint
                    if (Vector2.Distance(new Vector2(dx, dy), new Vector2(-r * 0.30f, r * 0.30f)) < r * 0.22f)
                    {
                        col = Color.Lerp(col, Color.white, 0.75f);
                        col.a = alpha;
                    }
                    tex.SetPixel(x, y, col);
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D CreateSwitchTexture(int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float half = size * 0.5f;
            float r = half - 3f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dist = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(half, half));
                    float alpha = Mathf.Clamp01((r - dist) * 0.9f + 0.5f);
                    if (alpha <= 0.001f)
                    {
                        tex.SetPixel(x, y, Color.clear);
                        continue;
                    }

                    float t = dist / r;
                    Color col = t > 0.76f
                        ? new Color(0.14f, 0.24f, 0.36f, alpha)
                        : (t > 0.65f ? new Color(0.75f, 0.95f, 1f, alpha) : new Color(0.14f, 0.86f, 0.95f, alpha));
                    tex.SetPixel(x, y, col);
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D CreateLockedGateTexture(int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)(size - 1);
                    float v = y / (float)(size - 1);
                    float edge = Mathf.Min(Mathf.Min(u, 1f - u), Mathf.Min(v, 1f - v));
                    bool band = ((x - y) / 14) % 2 == 0;
                    Color col = band ? new Color(0.12f, 0.76f, 0.92f, 1f) : new Color(0.08f, 0.45f, 0.65f, 1f);
                    if (edge < 0.08f) col = new Color(0.8f, 0.97f, 1f, 1f);
                    tex.SetPixel(x, y, col);
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D CreateHingeTexture(int width, int height)
        {
            Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    float u = x / (float)(width - 1);
                    float v = y / (float)(height - 1);
                    float cyl = Mathf.Sin(v * Mathf.PI) * 0.45f + 0.52f;
                    float seam = Mathf.Abs(u - 0.5f) < 0.04f ? 0.6f : 1f;
                    float rim = (u < 0.06f || u > 0.94f || v < 0.08f || v > 0.92f) ? 0.65f : 1f;
                    float l = Mathf.Clamp01(cyl * seam * rim);
                    tex.SetPixel(x, y, new Color(l * 0.86f, l * 0.90f, l * 0.96f, 1f));
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D CreateClaspTexture(int width, int height)
        {
            Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    float u = x / (float)(width - 1);
                    float v = y / (float)(height - 1);
                    float edge = Mathf.Min(Mathf.Min(u, 1f - u), Mathf.Min(v, 1f - v));
                    if (edge < 0.06f)
                    {
                        tex.SetPixel(x, y, new Color(0.32f, 0.36f, 0.44f, 1f));
                        continue;
                    }
                    float metal = 0.66f + Mathf.Sin(u * Mathf.PI) * 0.28f;
                    bool groove = Mathf.Abs(v - 0.3f) < 0.04f || Mathf.Abs(v - 0.7f) < 0.04f;
                    if (groove) metal *= 0.72f;
                    tex.SetPixel(x, y, new Color(metal * 0.90f, metal * 0.93f, metal * 0.98f, 1f));
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D CreateProtractorTexture(int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Vector2 c = new Vector2(size * 0.5f, size * 0.22f);
            float outerR = size * 0.44f;
            float innerR = size * 0.25f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 d = new Vector2(x + 0.5f, y + 0.5f) - c;
                    float dist = d.magnitude;
                    float a = 0f;

                    if (d.y >= 0f && dist <= outerR + 1.5f && dist >= innerR - 1.5f)
                    {
                        float angle = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
                        bool onOuterArc = Mathf.Abs(dist - outerR) < 2.2f;
                        bool onInnerArc = Mathf.Abs(dist - innerR) < 2.0f;
                        bool majorTick = (Mathf.Abs((angle % 15f)) < 1.8f || Mathf.Abs((angle % 15f) - 15f) < 1.8f) && dist > outerR - 18f;
                        bool centerCross = (Mathf.Abs(d.x) < 1.5f || Mathf.Abs(d.y) < 1.8f);
                        if (onOuterArc || onInnerArc || majorTick || centerCross) a = 0.26f;
                        else a = 0.05f;
                    }
                    else if (Mathf.Abs(d.y) < 2.2f && Mathf.Abs(d.x) <= outerR)
                    {
                        a = 0.22f;
                    }
                    else if (Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), c) < 5f)
                    {
                        a = 0.24f;
                    }

                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D CreateShadowTexture(int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float half = size * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(half, half)) / (half - 2f);
                    float a = Mathf.Clamp01(1f - d);
                    a = a * a * 0.45f;
                    tex.SetPixel(x, y, new Color(0.03f, 0.05f, 0.1f, a));
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D CreateTrayTexture(int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)(size - 1);
                    float v = y / (float)(size - 1);
                    float edge = Mathf.Min(Mathf.Min(u, 1f - u), Mathf.Min(v, 1f - v));

                    // Faint molded grid + Camlin brushed anodized sheen + outer tin chamfered rim
                    float gridX = (x % 32 == 0) ? 0.022f : 0f;
                    float gridY = (y % 32 == 0) ? 0.022f : 0f;
                    float brush = (Mathf.PerlinNoise(u * 6f, v * 110f) - 0.5f) * 0.032f;
                    float diagHighlight = Mathf.Clamp01(1f - Mathf.Abs((u + v) - 1.12f) * 1.4f) * 0.055f;
                    float bevel = edge < 0.055f ? Mathf.Lerp(0.80f, 1.05f, edge / 0.055f) : (edge < 0.075f ? 0.96f : 1f);
                    float centerSheen = 1f - 0.08f * Vector2.Distance(new Vector2(u, v), new Vector2(0.42f, 0.62f));

                    float shade = Mathf.Clamp01((0.91f + gridX + gridY + brush + diagHighlight) * bevel * centerSheen);
                    float alpha = edge < 0.008f ? 0f : 1f;
                    tex.SetPixel(x, y, new Color(shade, shade, shade, alpha));
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D CreateWallTexture(int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)(size - 1);
                    float v = y / (float)(size - 1);
                    float edge = Mathf.Min(Mathf.Min(u, 1f - u), Mathf.Min(v, 1f - v));

                    // Molded plastic rib: specular bevel lip + brushed grain + lower AO seam
                    float topLight = Mathf.SmoothStep(0.66f, 0.98f, v) * 0.16f + Mathf.SmoothStep(0.35f, 0.02f, u) * 0.07f;
                    float botShade = Mathf.SmoothStep(0.30f, 0f, v) * 0.26f + Mathf.SmoothStep(0.75f, 1f, u) * 0.11f;
                    float centerRib = Mathf.Abs(v - 0.5f) < 0.10f ? 0.03f : 0f;
                    float rimDark = edge < 0.06f ? 0.84f : 1f;

                    float lum = Mathf.Clamp01((0.88f + topLight + centerRib - botShade) * rimDark);
                    tex.SetPixel(x, y, new Color(lum, lum, lum, 1f));
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D CreateHoleTexture(int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float half = size * 0.5f;
            float outerR = half - 2f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x + 0.5f - half;
                    float dy = y + 0.5f - half;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float alpha = Mathf.Clamp01((outerR - dist) * 0.9f + 0.5f);
                    if (alpha <= 0.001f)
                    {
                        tex.SetPixel(x, y, Color.clear);
                        continue;
                    }

                    float t = dist / outerR;
                    float ang = Mathf.Atan2(dy, dx) * Mathf.Rad2Deg;
                    // Light comes from upper-left (-1, +1), so inner bottom-right crater wall catches soft bounced light while top-left wall casts deep AO shadow
                    float innerWallLight = Mathf.Clamp01((dx - dy) / outerR * 0.52f + 0.36f);
                    Color col;
                    if (t < 0.56f)
                    {
                        // Deep sunken pitch-black pit void
                        float depthAO = Mathf.SmoothStep(0.36f, 0.56f, t);
                        float d = Mathf.Lerp(0.015f, 0.065f, depthAO * innerWallLight);
                        col = new Color(d, d * 0.86f, d * 0.94f, alpha);
                    }
                    else if (t < 0.78f)
                    {
                        // Sloped conical inner wall with 3D rim depth gradient
                        float wallU = (t - 0.56f) / 0.22f;
                        float grad = Mathf.Lerp(0.07f, 0.28f, wallU) * (0.55f + 0.70f * innerWallLight);
                        col = new Color(grad, grad * 0.72f, grad * 0.76f, alpha);
                    }
                    else if (t < 0.93f)
                    {
                        // Distinct crimson hazard collar with beveled 8-notch ring
                        bool cautionNotch = Mathf.Repeat(ang + 360f, 45f) < 16f;
                        float rimLit = 0.82f + 0.22f * Mathf.Clamp01((-dx + dy) / outerR);
                        col = cautionNotch
                            ? new Color(Mathf.Clamp01(0.95f * rimLit), Mathf.Clamp01(0.30f * rimLit), Mathf.Clamp01(0.22f * rimLit), alpha)
                            : new Color(Mathf.Clamp01(0.66f * rimLit), Mathf.Clamp01(0.12f * rimLit), Mathf.Clamp01(0.14f * rimLit), alpha);
                    }
                    else
                    {
                        // Subtle dark contact AO shadow on tray floor
                        col = new Color(0.16f, 0.05f, 0.07f, alpha * 0.82f);
                    }
                    tex.SetPixel(x, y, col);
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D CreateGoalTexture(int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float half = size * 0.5f;
            float outerR = half - 2f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x + 0.5f - half;
                    float dy = y + 0.5f - half;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float alpha = Mathf.Clamp01((outerR - dist) * 0.9f + 0.5f);
                    if (alpha <= 0.001f)
                    {
                        tex.SetPixel(x, y, Color.clear);
                        continue;
                    }

                    float t = dist / outerR;
                    // Zebra-crossing / checkered racing finish grid inside the cup
                    int cx = Mathf.FloorToInt(x / (size / 7f));
                    int cy = Mathf.FloorToInt(y / (size / 7f));
                    bool checkerWhite = ((cx + cy) & 1) == 0;
                    Color zebra = checkerWhite ? new Color(0.98f, 0.99f, 1.0f, alpha) : new Color(0.08f, 0.11f, 0.14f, alpha);

                    Color col;
                    if (t < 0.32f)
                    {
                        // Crisp emerald-tinted checkered finish bullseye core
                        col = Color.Lerp(zebra, new Color(0.12f, 0.88f, 0.48f, alpha), 0.35f);
                        col.a = alpha;
                    }
                    else if (t < 0.74f)
                    {
                        // Unmistakable Black & White Checkered Zebra Finish pattern!
                        col = zebra;
                    }
                    else if (t < 0.88f)
                    {
                        // Vivid emerald green goal ring framing the zebra checkers
                        col = new Color(0.12f, 0.86f, 0.46f, alpha);
                    }
                    else
                    {
                        // Metallic Gold finish trophy rim
                        col = new Color(1f, 0.85f, 0.24f, alpha);
                    }
                    tex.SetPixel(x, y, col);
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D CreateObstacleTexture(int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)(size - 1);
                    float v = y / (float)(size - 1);
                    float edge = Mathf.Min(Mathf.Min(u, 1f - u), Mathf.Min(v, 1f - v));

                    // Crisp molded chevron warning stripe pattern
                    bool stripe = (((x + y) / 14) % 2) == 0;
                    float bevel = v > 0.75f ? 1.12f : (v < 0.22f ? 0.78f : 1f);
                    if (edge < 0.06f) bevel *= 0.82f;

                    Color baseCol = stripe ? new Color(1f, 0.52f, 0.16f, 1f) : new Color(0.96f, 0.74f, 0.18f, 1f);
                    baseCol.r = Mathf.Clamp01(baseCol.r * bevel);
                    baseCol.g = Mathf.Clamp01(baseCol.g * bevel);
                    baseCol.b = Mathf.Clamp01(baseCol.b * bevel);
                    tex.SetPixel(x, y, baseCol);
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D CreateRulerTexture(int width, int height)
        {
            Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    bool isBorder = y == 0 || y == height - 1;
                    int pxMod = x % 32;
                    bool isMajorTick = (x % 64) <= 2 && y < height * 0.55f;
                    bool isMinorTick = (pxMod <= 1) && y < height * 0.34f;
                    bool isMidTick = ((x % 32) == 16) && y < height * 0.22f;

                    if (isBorder)
                        tex.SetPixel(x, y, new Color(0.16f, 0.28f, 0.44f, 0.62f));
                    else if (isMajorTick)
                        tex.SetPixel(x, y, new Color(0.14f, 0.24f, 0.40f, 0.90f));
                    else if (isMinorTick || isMidTick)
                        tex.SetPixel(x, y, new Color(0.18f, 0.30f, 0.46f, 0.56f));
                    else
                    {
                        float specBand = 0.14f + Mathf.Clamp01(1f - Mathf.Abs((x / (float)width) - 0.38f) * 3.2f) * 0.14f;
                        tex.SetPixel(x, y, new Color(0.88f, 0.94f, 1f, specBand));
                    }
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D CreateCircleTexture(int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float half = size * 0.5f;
            float r = half - 1.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(half, half));
                    float a = Mathf.Clamp01((r - d) * 0.75f + 0.5f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D CreateStarTexture(int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Vector2[] poly = new Vector2[10];
            Vector2 c = new Vector2(size * 0.5f, size * 0.48f);
            float outer = size * 0.44f;
            float inner = size * 0.19f;
            for (int i = 0; i < 10; i++)
            {
                float ang = Mathf.Deg2Rad * (90f + i * 36f);
                float r = (i % 2 == 0) ? outer : inner;
                poly[i] = c + new Vector2(Mathf.Cos(ang) * r, Mathf.Sin(ang) * r);
            }

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                    bool inside = PointInPolygon(p, poly);
                    float d = DistToEdges(p, poly);
                    float a = Mathf.Clamp01((inside ? d : -d) * 0.85f + 0.5f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D CreateUICardTexture(int size, float cornerRadius, bool glossLip)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float half = size * 0.5f;
            Vector2 boxExtents = new Vector2(half - cornerRadius - 2f, half - cornerRadius - 2f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f - half, y + 0.5f - half);
                    Vector2 q = new Vector2(Mathf.Abs(p.x), Mathf.Abs(p.y)) - boxExtents;
                    float sdf = Mathf.Sqrt(Mathf.Max(q.x, 0f) * Mathf.Max(q.x, 0f) + Mathf.Max(q.y, 0f) * Mathf.Max(q.y, 0f))
                                + Mathf.Min(Mathf.Max(q.x, q.y), 0f) - cornerRadius;

                    float alpha = Mathf.Clamp01(0.5f - sdf * 0.85f);
                    if (alpha <= 0.001f)
                    {
                        tex.SetPixel(x, y, Color.clear);
                        continue;
                    }

                    float lum = 1f;
                    if (glossLip)
                    {
                        float v = y / (float)(size - 1);
                        if (v < 0.14f) lum = 0.78f;
                        else if (v > 0.86f) lum = 1.0f;
                        else if (v > 0.55f) lum = 0.98f;
                        else lum = 0.92f;
                    }
                    else if (sdf > -3.5f)
                    {
                        lum = 1.0f;
                    }
                    else
                    {
                        lum = 0.93f;
                    }

                    tex.SetPixel(x, y, new Color(lum, lum, lum, alpha));
                }
            }
            tex.Apply();
            return tex;
        }

        private static bool PointInPolygon(Vector2 p, Vector2[] poly)
        {
            bool inside = false;
            for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
            {
                if (((poly[i].y > p.y) != (poly[j].y > p.y)) &&
                    (p.x < (poly[j].x - poly[i].x) * (p.y - poly[i].y) / (poly[j].y - poly[i].y + 1e-6f) + poly[i].x))
                {
                    inside = !inside;
                }
            }
            return inside;
        }

        private static float DistToEdges(Vector2 p, Vector2[] poly)
        {
            float minD = float.MaxValue;
            for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
            {
                Vector2 a = poly[j];
                Vector2 b = poly[i];
                Vector2 ab = b - a;
                float lenSq = ab.sqrMagnitude;
                float t = lenSq > 1e-6f ? Mathf.Clamp01(Vector2.Dot(p - a, ab) / lenSq) : 0f;
                float d = Vector2.Distance(p, a + ab * t);
                if (d < minD) minD = d;
            }
            return minD;
        }

        private static Texture2D CreateAcrylicLidTexture(int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
            {
                float v = y / (float)(size - 1);
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)(size - 1);
                    float diag = u * 0.78f + (1f - v) * 0.62f;

                    // Two soft diagonal plastic reflections like a real transparent geometry-box lid
                    float band1 = Mathf.Exp(-Mathf.Pow((diag - 0.56f) / 0.085f, 2f)) * 0.17f;
                    float band2 = Mathf.Exp(-Mathf.Pow((diag - 0.78f) / 0.036f, 2f)) * 0.13f;

                    // Crisp inner plastic bevel rim highlight
                    float edge = Mathf.Min(Mathf.Min(u, 1f - u), Mathf.Min(v, 1f - v));
                    float rim = (edge < 0.025f) ? Mathf.SmoothStep(0.025f, 0f, edge) * 0.24f : 0f;

                    float corner = Mathf.Exp(-((u - 0.14f) * (u - 0.14f) + (1f - v - 0.14f) * (1f - v - 0.14f)) / 0.03f) * 0.12f;
                    float a = Mathf.Clamp01(band1 + band2 + rim + corner);
                    tex.SetPixel(x, y, new Color(0.94f, 0.98f, 1f, a));
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D CreateMagnetTexture(int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float half = size * 0.5f;
            float outerR = size * 0.36f;
            float innerR = size * 0.17f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float px = x + 0.5f - half;
                    float py = y + 0.5f - half;

                    // U-shape horseshoe magnet opening upward (+Y)
                    float dArc = Mathf.Abs(new Vector2(px, py).magnitude - (outerR + innerR) * 0.5f) - (outerR - innerR) * 0.5f;
                    bool inLowerArc = py <= 0f;
                    float dLeftLeg = Mathf.Max(Mathf.Abs(px + (outerR + innerR) * 0.5f) - (outerR - innerR) * 0.5f, Mathf.Abs(py - size * 0.14f) - size * 0.16f);
                    float dRightLeg = Mathf.Max(Mathf.Abs(px - (outerR + innerR) * 0.5f) - (outerR - innerR) * 0.5f, Mathf.Abs(py - size * 0.14f) - size * 0.16f);
                    float sdf = inLowerArc ? dArc : Mathf.Min(dLeftLeg, dRightLeg);

                    float alpha = Mathf.Clamp01(0.5f - sdf * 0.8f);
                    if (alpha <= 0.001f)
                    {
                        tex.SetPixel(x, y, Color.clear);
                        continue;
                    }

                    Color col;
                    if (py > size * 0.14f)
                    {
                        // Silver-steel pole tips
                        col = new Color(0.84f, 0.90f, 0.96f, alpha);
                    }
                    else
                    {
                        bool isBlueSide = px > 0f && py > -size * 0.12f;
                        col = isBlueSide
                            ? new Color(0.18f, 0.46f, 0.92f, alpha)
                            : new Color(0.88f, 0.20f, 0.22f, alpha);
                    }

                    float ridge = Mathf.Clamp01(1f - Mathf.Abs(sdf + 5f) * 0.12f);
                    col = Color.Lerp(col, Color.white, ridge * 0.24f);
                    col.a = alpha;
                    tex.SetPixel(x, y, col);
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D CreateCompassPendulumTexture(int w, int h)
        {
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            float cx = w * 0.5f;

            for (int y = 0; y < h; y++)
            {
                float v = y / (float)(h - 1); // 1 = pivot top, 0 = tip bottom
                for (int x = 0; x < w; x++)
                {
                    float dx = Mathf.Abs(x + 0.5f - cx);
                    Color px = Color.clear;

                    if (v > 0.78f)
                    {
                        float r = w * 0.31f;
                        float dist = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, h * 0.88f));
                        float a = Mathf.Clamp01(0.5f - (dist - r) * 0.85f);
                        if (a > 0.001f)
                        {
                            float hi = Mathf.Clamp01(1f - ((x + 0.5f) - (cx - r * 0.4f)) / w);
                            px = Color.Lerp(new Color(0.10f, 0.42f, 0.82f, a), new Color(0.45f, 0.84f, 1f, a), hi * 0.58f);
                            if (dist < w * 0.13f && dist > w * 0.09f) px = new Color(0.95f, 0.82f, 0.34f, a); // brass collar
                            else if (dist <= w * 0.09f) px = new Color(0.88f, 0.92f, 0.97f, a);
                            px.a = a;
                        }
                    }
                    else if (v < 0.17f)
                    {
                        float r = w * 0.25f;
                        float dist = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, h * 0.10f));
                        float a = Mathf.Clamp01(0.5f - (dist - r) * 0.85f);
                        if (a > 0.001f)
                        {
                            float hi = Mathf.Clamp01(1f - (dx / r) * 0.5f);
                            px = new Color(Mathf.Clamp01(1f * hi), Mathf.Clamp01(0.48f * hi + 0.12f), 0.14f, a);
                        }
                    }
                    else
                    {
                        float halfLeg = Mathf.Lerp(w * 0.13f, w * 0.21f, (v - 0.17f) / 0.61f);
                        float a = Mathf.Clamp01(0.5f - (dx - halfLeg) * 0.85f);
                        if (a > 0.001f)
                        {
                            float flute = Mathf.Abs((x + 0.5f) - cx) < halfLeg * 0.28f ? 0.82f : 1f;
                            float spec = Mathf.Clamp01(1f - Mathf.Abs((x + 0.5f) - (cx - halfLeg * 0.38f)) / (halfLeg + 1f));
                            float brush = (Mathf.PerlinNoise((x + 0.5f) * 0.25f, v * 50f) - 0.5f) * 0.06f;
                            px = Color.Lerp(new Color(0.56f * flute, 0.64f * flute, 0.74f * flute, a), new Color(0.96f, 0.99f, 1f, a), Mathf.Clamp01(spec * 0.75f + brush));
                            px.a = a;
                        }
                    }

                    tex.SetPixel(x, y, px);
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D CreateSpeedStripTexture(int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float half = size * 0.5f;
            float corner = 16f;
            Vector2 ext = new Vector2(half - corner - 2f, half - corner - 2f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f - half, y + 0.5f - half);
                    Vector2 q = new Vector2(Mathf.Abs(p.x), Mathf.Abs(p.y)) - ext;
                    float sdf = Mathf.Sqrt(Mathf.Max(q.x, 0f) * Mathf.Max(q.x, 0f) + Mathf.Max(q.y, 0f) * Mathf.Max(q.y, 0f))
                                + Mathf.Min(Mathf.Max(q.x, q.y), 0f) - corner;
                    float alpha = Mathf.Clamp01(0.5f - sdf * 0.85f);
                    if (alpha <= 0.001f)
                    {
                        tex.SetPixel(x, y, Color.clear);
                        continue;
                    }

                    float u = x / (float)(size - 1);
                    float v = Mathf.Abs(y / (float)(size - 1) - 0.5f) * 2f;
                    float chevPhase = Mathf.Repeat((u - 0.10f) * 3.0f - v * 0.65f, 1f);
                    bool inChev = u > 0.14f && u < 0.88f && v < 0.65f && chevPhase < 0.28f;

                    Color baseCol = new Color(0.14f, 0.78f, 0.98f, 0.42f);
                    if (sdf > -4f) baseCol = new Color(0.45f, 0.94f, 1f, 0.82f);
                    else if (inChev) baseCol = new Color(0.76f, 0.98f, 1f, 0.86f);
                    baseCol.a *= alpha;
                    tex.SetPixel(x, y, baseCol);
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D CreateStickyStripTexture(int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float half = size * 0.5f;
            float corner = 18f;
            Vector2 ext = new Vector2(half - corner - 2f, half - corner - 2f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f - half, y + 0.5f - half);
                    Vector2 q = new Vector2(Mathf.Abs(p.x), Mathf.Abs(p.y)) - ext;
                    float sdf = Mathf.Sqrt(Mathf.Max(q.x, 0f) * Mathf.Max(q.x, 0f) + Mathf.Max(q.y, 0f) * Mathf.Max(q.y, 0f))
                                + Mathf.Min(Mathf.Max(q.x, q.y), 0f) - corner;
                    float alpha = Mathf.Clamp01(0.5f - sdf * 0.85f);
                    if (alpha <= 0.001f)
                    {
                        tex.SetPixel(x, y, Color.clear);
                        continue;
                    }

                    float wave = Mathf.Sin(x * 0.34f) * Mathf.Cos(y * 0.34f);
                    Color baseCol = new Color(0.96f, 0.68f, 0.14f, 0.48f);
                    if (sdf > -4f) baseCol = new Color(1f, 0.84f, 0.35f, 0.82f);
                    else if (wave > 0.45f) baseCol = new Color(0.82f, 0.46f, 0.06f, 0.66f);
                    baseCol.a *= alpha;
                    tex.SetPixel(x, y, baseCol);
                }
            }
            tex.Apply();
            return tex;
        }
    }
}
#endif
