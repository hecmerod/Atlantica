using System;
using System.IO;
using UnityEditor;
using UnityEngine;

public static class BattleTerrainBuilder {
    const string TerrainPath = "Assets/Assets/Terrain/BattleTerrain.asset";
    const string TextureFolder = "Assets/Assets/Terrain/Textures";
    const string LayerFolder = "Assets/Assets/Terrain/Layers";
    const int TextureSize = 256;
    const int HeightmapResolution = 129;
    const float WorldSize = 40f;
    const float BoardHalfWidth = 3.6f;
    const float BoardHalfDepth = 7.6f;

    const int PeakCount = 8;
    const float PeakRingRadius = 14f;
    const float PeakBaseHeight = 6.4f;
    const float PeakRadius = 5.2f;

    [MenuItem("Atlantica/Rebuild Battle Terrain")]
    public static void Build() {
        TerrainData data = AssetDatabase.LoadAssetAtPath<TerrainData>(TerrainPath);
        if (data == null) {
            throw new InvalidOperationException($"Missing terrain data at {TerrainPath}");
        }

        EnsureFolder(TextureFolder);
        EnsureFolder(LayerFolder);

        Texture2D grassTexture = CreateTexture("Grass", 11, TileGrass);
        Texture2D rockTexture = CreateTexture("MountainRock", 23, TileRock);
        Texture2D snowTexture = CreateTexture("MountainSnow", 37, TileSnow);

        TerrainLayer grassLayer = CreateLayer("Grass", grassTexture, 2.4f);
        TerrainLayer rockLayer = CreateLayer("MountainRock", rockTexture, 3.6f);
        TerrainLayer snowLayer = CreateLayer("MountainSnow", snowTexture, 3.6f);
        data.terrainLayers = new[] { grassLayer, rockLayer, snowLayer };

        data.heightmapResolution = HeightmapResolution;
        data.size = new Vector3(WorldSize, 8f, WorldSize);
        data.alphamapResolution = 512;

        float heightScale = data.size.y;
        float[,] heights = new float[HeightmapResolution, HeightmapResolution];
        for (int z = 0; z < HeightmapResolution; z++) {
            float worldZ = -WorldSize * 0.5f + z / (HeightmapResolution - 1f) * WorldSize;
            for (int x = 0; x < HeightmapResolution; x++) {
                float worldX = -WorldSize * 0.5f + x / (HeightmapResolution - 1f) * WorldSize;
                heights[z, x] = HeightAt(worldX, worldZ) / heightScale;
            }
        }
        data.SetHeights(0, 0, heights);

        int alphaRes = data.alphamapResolution;
        float[,,] alphamaps = new float[alphaRes, alphaRes, 3];
        for (int z = 0; z < alphaRes; z++) {
            float worldZ = -WorldSize * 0.5f + z / (alphaRes - 1f) * WorldSize;
            for (int x = 0; x < alphaRes; x++) {
                float worldX = -WorldSize * 0.5f + x / (alphaRes - 1f) * WorldSize;
                float height = HeightAt(worldX, worldZ);
                float slope = SlopeAt(worldX, worldZ);
                float variation = (ValueNoise(worldX * 0.35f, worldZ * 0.35f, 51) - 0.5f) * 0.7f;

                float rock = Mathf.Max(
                    Smoothstep(1.2f + variation, 2.8f + variation, height),
                    Smoothstep(0.35f, 0.85f, slope)
                );
                float snow = Smoothstep(4.6f + variation, 6.0f + variation, height)
                    * (1f - Smoothstep(0.7f, 1.2f, slope));
                float grass = Mathf.Max(0f, 1f - rock - snow);
                float total = grass + rock + snow;

                alphamaps[z, x, 0] = grass / total;
                alphamaps[z, x, 1] = rock / total;
                alphamaps[z, x, 2] = snow / total;
            }
        }
        data.SetAlphamaps(0, 0, alphamaps);

        EditorUtility.SetDirty(data);
        AssetDatabase.SaveAssets();
        Debug.Log("Rebuilt BattleTerrain: grass meadow with a surrounding mountain ring.");
    }

    static float HeightAt(float x, float z) {
        float dx = Mathf.Max(Mathf.Abs(x) - BoardHalfWidth, 0f);
        float dz = Mathf.Max(Mathf.Abs(z) - BoardHalfDepth, 0f);
        float distance = Mathf.Sqrt(dx * dx + dz * dz);

        float meadow = (0.08f + 0.24f * ValueNoise(x * 0.22f, z * 0.22f, 13))
            * Smoothstep(0f, 2.5f, distance);

        float ridge = 1f - Mathf.Abs(2f * ValueNoise(x * 0.16f, z * 0.16f, 29) - 1f);
        float detail = (ValueNoise(x * 0.65f, z * 0.65f, 41) - 0.5f) * 0.9f;
        float mountain = RingMountain(x, z);

        for (int i = 0; i < PeakCount; i++) {
            float angle = i / (float)PeakCount * Mathf.PI * 2f;
            float px = Mathf.Cos(angle) * PeakRingRadius;
            float pz = Mathf.Sin(angle) * PeakRingRadius;
            float peakHeight = PeakBaseHeight
                + (ValueNoise(i * 3.7f, 0f, 60 + i) - 0.5f) * 1.4f;

            float offsetX = x - px;
            float offsetZ = z - pz;
            float sigma = PeakRadius * (0.85f + 0.3f * ValueNoise(x * 0.1f, z * 0.1f, 70 + i));
            float bump = Mathf.Exp(-(offsetX * offsetX + offsetZ * offsetZ) / (2f * sigma * sigma));
            mountain = Mathf.Max(mountain, peakHeight * bump);
        }

        mountain *= 0.78f + 0.34f * ridge;
        mountain += detail * Smoothstep(0.3f, 2f, mountain);

        // Keep a grassy meadow around the board; mountains rise outside that ring on all sides.
        mountain *= Smoothstep(1.5f, 7.5f, distance);

        return Mathf.Clamp(meadow + mountain, 0f, 7.6f);
    }

    static float RingMountain(float x, float z) {
        float radial = Mathf.Sqrt(x * x + z * z);
        float ring = Smoothstep(10.5f, 13.5f, radial) * (1f - Smoothstep(17.5f, 19.5f, radial));
        if (ring <= 0f) {
            return 0f;
        }

        float angle = Mathf.Atan2(z, x);
        float variation = ValueNoise(angle * 2.6f, radial * 0.22f, 88);
        return ring * (4.6f + 2.4f * variation);
    }

    static float SlopeAt(float x, float z) {
        const float step = 0.3f;
        float dx = (HeightAt(x + step, z) - HeightAt(x - step, z)) / (2f * step);
        float dz = (HeightAt(x, z + step) - HeightAt(x, z - step)) / (2f * step);
        return Mathf.Sqrt(dx * dx + dz * dz);
    }

    static Color TileGrass(float u, float v) {
        float patch = TileFbm(u, v, 11);
        float blades = TileNoise(u, v, 64, 17);
        float shade = Mathf.Clamp01(patch * 0.8f + blades * 0.2f);
        Color dark = new(0.28f, 0.50f, 0.22f);
        Color light = new(0.46f, 0.66f, 0.29f);
        return Color.Lerp(dark, light, shade);
    }

    static Color TileRock(float u, float v) {
        float strata = TileNoise(u, v + TileFbm(u, v, 23) * 0.15f, 12, 29);
        float grain = TileFbm(u, v, 23);
        float shade = Mathf.Clamp01(strata * 0.65f + grain * 0.35f);
        Color dark = new(0.34f, 0.33f, 0.31f);
        Color light = new(0.62f, 0.60f, 0.56f);
        Color color = Color.Lerp(dark, light, shade);
        float crack = Smoothstep(0.46f, 0.50f, Mathf.Abs(TileNoise(u, v, 16, 73) - 0.5f));
        return color * Mathf.Lerp(0.78f, 1f, crack);
    }

    static Color TileSnow(float u, float v) {
        float shade = TileFbm(u, v, 37);
        Color shadow = new(0.78f, 0.84f, 0.91f);
        Color bright = new(0.97f, 0.98f, 1f);
        return Color.Lerp(shadow, bright, shade);
    }

    static Texture2D CreateTexture(string name, int seed, Func<float, float, Color> sample) {
        string path = $"{TextureFolder}/{name}.png";
        Texture2D texture = new(TextureSize, TextureSize, TextureFormat.RGB24, true);
        for (int y = 0; y < TextureSize; y++) {
            for (int x = 0; x < TextureSize; x++) {
                texture.SetPixel(x, y, sample(x / (float)TextureSize, y / (float)TextureSize));
            }
        }
        texture.Apply();

        File.WriteAllBytes(path, texture.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(texture);
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);

        TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.wrapMode = TextureWrapMode.Repeat;
        importer.sRGBTexture = true;
        importer.SaveAndReimport();

        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    static TerrainLayer CreateLayer(string name, Texture2D texture, float tileSize) {
        string path = $"{LayerFolder}/{name}.terrainlayer";
        TerrainLayer layer = AssetDatabase.LoadAssetAtPath<TerrainLayer>(path);
        if (layer == null) {
            layer = new TerrainLayer();
            AssetDatabase.CreateAsset(layer, path);
        }

        layer.diffuseTexture = texture;
        layer.tileSize = new Vector2(tileSize, tileSize);
        EditorUtility.SetDirty(layer);
        return layer;
    }

    static void EnsureFolder(string path) {
        if (AssetDatabase.IsValidFolder(path)) {
            return;
        }

        string parent = Path.GetDirectoryName(path)?.Replace('\\', '/');
        if (!string.IsNullOrEmpty(parent)) {
            EnsureFolder(parent);
        }

        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }

    static float TileFbm(float u, float v, int seed) {
        float sum = 0f;
        float amplitude = 0.5f;
        float weight = 0f;
        int frequency = 4;
        for (int octave = 0; octave < 5; octave++) {
            sum += TileNoise(u, v, frequency, seed + octave * 7) * amplitude;
            weight += amplitude;
            amplitude *= 0.5f;
            frequency *= 2;
        }
        return sum / weight;
    }

    static float TileNoise(float u, float v, int frequency, int seed) {
        float fx = u * frequency;
        float fy = v * frequency;
        int x0 = Mathf.FloorToInt(fx);
        int y0 = Mathf.FloorToInt(fy);
        float tx = Smooth(fx - x0);
        float ty = Smooth(fy - y0);

        int x1 = Mod(x0 + 1, frequency);
        int y1 = Mod(y0 + 1, frequency);
        x0 = Mod(x0, frequency);
        y0 = Mod(y0, frequency);

        return Mathf.Lerp(
            Mathf.Lerp(Hash(x0, y0, seed), Hash(x1, y0, seed), tx),
            Mathf.Lerp(Hash(x0, y1, seed), Hash(x1, y1, seed), tx),
            ty
        );
    }

    static float ValueNoise(float x, float z, int seed) {
        int x0 = Mathf.FloorToInt(x);
        int z0 = Mathf.FloorToInt(z);
        float tx = Smooth(x - x0);
        float tz = Smooth(z - z0);

        return Mathf.Lerp(
            Mathf.Lerp(Hash(x0, z0, seed), Hash(x0 + 1, z0, seed), tx),
            Mathf.Lerp(Hash(x0, z0 + 1, seed), Hash(x0 + 1, z0 + 1, seed), tx),
            tz
        );
    }

    static float Hash(int x, int y, int seed) {
        unchecked {
            uint h = (uint)(x * 374761393 + y * 668265263 + seed * 1442695041);
            h = (h ^ (h >> 13)) * 1274126177u;
            return ((h ^ (h >> 16)) & 0x00FFFFFFu) / (float)0x01000000u;
        }
    }

    static float Smooth(float t) => t * t * (3f - 2f * t);

    static float Smoothstep(float edge0, float edge1, float value) =>
        Smooth(Mathf.Clamp01((value - edge0) / (edge1 - edge0)));

    static int Mod(int value, int period) => (value % period + period) % period;
}
