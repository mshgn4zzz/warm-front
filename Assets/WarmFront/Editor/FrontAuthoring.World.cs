using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using WarmFront.Infrastructure;

namespace WarmFront.Editor
{
    public partial class FrontAuthoring
    {
        private const string CanyonAssetFolder = Root + "/Art/World";
        private const float CanyonFloor = -8.5f;
        private const float PassHalfWidth = 5.4f;
        private const float PassHalfDepth = 16f;
        private const float PassOuterEdge = 118f;
        private const int MesaRows = 5;
        private const float CanyonSectionLength = 420f;
        private const int RibbonStrands = 5;
        private const int RibbonSegments = 18;

        private static Color ReadCanyonColor(string htmlColor)
        {
            if (ColorUtility.TryParseHtmlString(htmlColor, out Color color) == false)
            {
                throw new ArgumentException("Invalid canyon color.", nameof(htmlColor));
            }

            return color;
        }

        private static T SaveCanyonAsset<T>(T asset, string file, string extension) where T : UnityEngine.Object
        {
            string path = CanyonAssetFolder + "/" + file + "." + extension;
            T existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (existing == null)
            {
                AssetDatabase.CreateAsset(asset, path);
                return asset;
            }

            EditorUtility.CopySerialized(asset, existing);
            UnityEngine.Object.DestroyImmediate(asset);
            EditorUtility.SetDirty(existing);
            return existing;
        }

        private static Material CreateCanyonMaterial(string shaderName, string name)
        {
            Shader shader = Shader.Find(shaderName);
            if (shader == null)
            {
                throw new InvalidOperationException("The canyon shader is missing: " + shaderName);
            }

            Material material = new(shader);
            material.name = name;
            return material;
        }

        private static Vector3 PointOnMesa(Vector3 origin, Vector3 size, float angle, float radius, float height)
        {
            float shift = Mathf.Sin(angle * 2f + origin.z * 0.051f) * 0.11f;
            float offset = height * (Mathf.PerlinNoise(origin.z * 0.028f, origin.x * 0.13f + 2f) - 0.5f);
            return origin + new Vector3(
                Mathf.Cos(angle) * size.x * (radius + shift) + offset * 9f,
                size.y * height,
                Mathf.Sin(angle) * size.z * (radius + shift) + offset * 4f);
        }

        private static void AppendFacet(List<Vector3> faces, Vector3 first, Vector3 second, Vector3 third)
        {
            faces.Add(first);
            faces.Add(second);
            faces.Add(third);
        }

        private static void AppendMesa(List<Vector3> faces, Vector3 origin, Vector3 size, int sides,
            float profile, float turn)
        {
            float[] heights = { 0f, 0.12f, 0.44f, 0.86f, 1f };
            float[] widths = { 1f, 0.94f, 0.78f, profile, profile * 0.93f };
            for (int side = 0; side < sides; side++)
            {
                float startAngle = turn + side * Mathf.PI * 2f / sides;
                float endAngle = turn + (side + 1) * Mathf.PI * 2f / sides;
                for (int row = 0; row < MesaRows - 1; row++)
                {
                    Vector3 lowerLeft = PointOnMesa(origin, size, startAngle, widths[row], heights[row]);
                    Vector3 lowerRight = PointOnMesa(origin, size, endAngle, widths[row], heights[row]);
                    Vector3 upperLeft = PointOnMesa(origin, size, startAngle, widths[row + 1], heights[row + 1]);
                    Vector3 upperRight = PointOnMesa(origin, size, endAngle, widths[row + 1], heights[row + 1]);
                    AppendFacet(faces, lowerLeft, upperLeft, upperRight);
                    AppendFacet(faces, lowerLeft, upperRight, lowerRight);
                }

                Vector3 crestLeft = PointOnMesa(origin, size, startAngle, widths[4], heights[4]);
                Vector3 crestRight = PointOnMesa(origin, size, endAngle, widths[4], heights[4]);
                Vector3 crestCenter = origin + Vector3.up * size.y;
                AppendFacet(faces, crestCenter, crestRight, crestLeft);

                Vector3 footLeft = PointOnMesa(origin, size, startAngle, widths[0], heights[0]);
                Vector3 footRight = PointOnMesa(origin, size, endAngle, widths[0], heights[0]);
                AppendFacet(faces, origin, footLeft, footRight);
            }
        }

        private static void AppendFlatQuad(List<Vector3> faces, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            AppendFacet(faces, a, b, c);
            AppendFacet(faces, a, c, d);
        }

        private static void AppendBox(List<Vector3> faces, Vector3 lo, Vector3 hi)
        {
            Vector3 a = new(lo.x, lo.y, lo.z);
            Vector3 b = new(hi.x, lo.y, lo.z);
            Vector3 c = new(hi.x, hi.y, lo.z);
            Vector3 d = new(lo.x, hi.y, lo.z);
            Vector3 e = new(lo.x, lo.y, hi.z);
            Vector3 f = new(hi.x, lo.y, hi.z);
            Vector3 g = new(hi.x, hi.y, hi.z);
            Vector3 h = new(lo.x, hi.y, hi.z);
            AppendFlatQuad(faces, a, d, c, b);
            AppendFlatQuad(faces, e, f, g, h);
            AppendFlatQuad(faces, a, e, h, d);
            AppendFlatQuad(faces, b, c, g, f);
            AppendFlatQuad(faces, d, h, g, c);
            AppendFlatQuad(faces, a, b, f, e);
        }

        private static void PlaceCanyonMesh(Transform parent, string name, Mesh mesh, Material material)
        {
            GameObject terrain = new(name);
            terrain.transform.SetParent(parent, false);
            terrain.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer renderer = terrain.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        private static void PlaceCanyonSections(Transform parent, string name, List<Vector3> faces, Material material)
        {
            Transform range = CreateGroup(name, parent, Vector3.zero);
            SortedDictionary<int, List<Vector3>> sections = new();
            for (int first = 0; first < faces.Count; first += 3)
            {
                float depth = (faces[first].z + faces[first + 1].z + faces[first + 2].z) / 3f;
                int sector = Mathf.FloorToInt(depth / CanyonSectionLength);
                if (sections.TryGetValue(sector, out List<Vector3> slice) == false)
                {
                    slice = new List<Vector3>();
                    sections.Add(sector, slice);
                }

                AppendFacet(slice, faces[first], faces[first + 1], faces[first + 2]);
            }

            foreach (KeyValuePair<int, List<Vector3>> section in sections)
            {
                string assetName = $"{name} {section.Key + 1:00}";
                Mesh mesh = SaveCanyonAsset(MakeCanyonMesh(assetName, section.Value), assetName, "asset");
                PlaceCanyonMesh(range, assetName, mesh, material);
            }
        }

        private static void PlaceCanyonCollider(Transform parent, string name, List<Vector3> faces)
        {
            Transform collision = CreateGroup(name, parent, Vector3.zero);
            Mesh mesh = MakeCanyonMesh(name, faces, false);
            collision.gameObject.AddComponent<MeshCollider>().sharedMesh = SaveCanyonAsset(mesh, name, "asset");
        }

        private static Mesh MakeCanyonMesh(string name, List<Vector3> faces, bool isVisible = true)
        {
            Mesh mesh = new();
            mesh.name = name;
            if (faces.Count > ushort.MaxValue)
            {
                mesh.indexFormat = IndexFormat.UInt32;
            }

            int[] indices = new int[faces.Count];
            for (int index = 0; index < indices.Length; index++)
            {
                indices[index] = index;
            }

            mesh.SetVertices(faces);
            mesh.SetTriangles(indices, 0);
            if (isVisible)
            {
                mesh.SetColors(ShadeFacets(faces));
                mesh.RecalculateNormals();
            }

            mesh.RecalculateBounds();
            return mesh;
        }

        private static Color32[] ShadeFacets(List<Vector3> faces)
        {
            Color32[] colors = new Color32[faces.Count];
            for (int index = 0; index < faces.Count; index += 3)
            {
                Vector3 midpoint = (faces[index] + faces[index + 1] + faces[index + 2]) / 3f;
                float tint = Mathf.PerlinNoise(midpoint.x * 0.071f + 5.8f, midpoint.z * 0.018f);
                float bed = Mathf.PerlinNoise(midpoint.x * 0.033f + 0.5f, midpoint.z * 0.015f + 0.7f);
                byte ink = (byte)Mathf.RoundToInt(Mathf.Clamp01(tint) * 255f);
                byte sediment = (byte)Mathf.RoundToInt(Mathf.Clamp01(bed) * 255f);
                Color32 color = new(ink, sediment, 0, 255);
                colors[index] = color;
                colors[index + 1] = color;
                colors[index + 2] = color;
            }

            return colors;
        }

        private static void AppendSideTerrain(List<Vector3> faces, int courseIndex, float length)
        {
            System.Random random = new(8701 + courseIndex * 317);
            float interval = 73f - courseIndex * 3f;
            int sideCount = Mathf.CeilToInt((length + 285f) / interval);
            for (int side = -1; side <= 1; side += 2)
            {
                for (int index = 0; index < sideCount; index++)
                {
                    float depth = -71f + interval * index + (float)random.NextDouble() * 22f;
                    float undulation = Mathf.Sin(index * 0.77f + side + courseIndex * 2f) * 14f;
                    float width = 70f + (float)random.NextDouble() * 34f;
                    float edge = 61f + courseIndex * 3f + Mathf.Abs(undulation) * 0.75f;
                    float mesaCenter = edge + width * 1.10f;
                    float altitude = 55f + courseIndex * 6f + (float)random.NextDouble() * 56f;
                    float top = 0.54f + (float)random.NextDouble() * 0.23f;
                    Vector3 origin = new(side * mesaCenter, CanyonFloor - 3.1f, depth);
                    Vector3 size = new(width, altitude, interval * (0.82f + (float)random.NextDouble() * 0.43f));
                    AppendMesa(faces, origin, size, 6 + random.Next(3), top, (float)random.NextDouble() * 2.8f);
                }
            }
        }

        private static void AppendFarTerrain(List<Vector3> faces, int courseIndex, float length)
        {
            System.Random random = new(3727 + 233 * courseIndex);
            for (int side = -1; side <= 1; side += 2)
            {
                for (int index = 0; index < 19; index++)
                {
                    float width = 43f + (float)random.NextDouble() * 105f;
                    float altitude = 100f + (float)random.NextDouble() * 100f;
                    float x = side * (246f + (float)random.NextDouble() * 251f);
                    float z = 142f + index * (length / 14f) + (float)random.NextDouble() * 135f;
                    Vector3 origin = new(x, CanyonFloor - 7f, z);
                    Vector3 size = new(width, altitude, 30f + width * 0.68f);
                    AppendMesa(faces, origin, size, 7, 0.62f, (float)random.NextDouble() * 2.8f);
                }
            }
        }

        private static void AppendShoreSculpture(List<Vector3> faces, int courseIndex, float length)
        {
            System.Random random = new(3181 + courseIndex * 191);
            for (float depth = 114f; depth < length; depth += 155f)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    float shore = 58f + (float)random.NextDouble() * 14f;
                    float spread = 26f + (float)random.NextDouble() * 16f;
                    float offset = (float)random.NextDouble() * 47f;
                    Vector3 origin = new(side * shore, CanyonFloor - 0.18f, depth + offset);
                    Vector3 size = new(spread, 1.10f, spread * 0.81f);
                    AppendMesa(faces, origin, size, 5, 0.49f, offset * 0.075f);
                }
            }
        }

        private static void AppendCoralNeedles(List<Vector3> faces, int courseIndex)
        {
            if (courseIndex == 0)
            {
                AppendMesa(faces, new Vector3(-108f, CanyonFloor, 126f), new Vector3(34f, 81f, 56f), 7, 0.77f, 0.4f);
                AppendMesa(faces, new Vector3(101f, CanyonFloor, 310f), new Vector3(32f, 63f, 67f), 6, 0.71f, 0.1f);
                return;
            }

            if (courseIndex == 1)
            {
                AppendMesa(faces, new Vector3(-126f, CanyonFloor, 255f), new Vector3(60f, 91f, 112f), 8, 0.79f, 0.3f);
                AppendMesa(faces, new Vector3(103f, CanyonFloor, 479f), new Vector3(34f, 55f, 72f), 7, 0.72f, 0.4f);
                AppendMesa(faces, new Vector3(128f, CanyonFloor, 1169f), new Vector3(51f, 113f, 78f), 7, 0.81f, 0.5f);
                AppendMesa(faces, new Vector3(-130f, CanyonFloor, 1877f), new Vector3(64f, 114f, 92f), 8, 0.61f, 0.3f);
                return;
            }

            for (int fin = 0; fin < 4; fin++)
            {
                float z = 255f + fin * 49f;
                AppendMesa(faces, new Vector3(112f, CanyonFloor, z), new Vector3(32f, 100f + fin * 4f, 27f),
                    6, 0.55f, 0.75f);
                AppendMesa(faces, new Vector3(-114f, CanyonFloor, z + 659f), new Vector3(39f, 108f - fin * 10f, 37f),
                    6, 0.59f, 0.68f);
            }

            AppendMesa(faces, new Vector3(108f, CanyonFloor, 1520f), new Vector3(37f, 109f, 78f), 7, 0.63f, 0.3f);
            AppendMesa(faces, new Vector3(-125f, CanyonFloor, 2056f), new Vector3(59f, 95f, 88f), 7, 0.73f, 0.5f);
        }

        private static void AppendCrossing(List<Vector3> stone, List<Vector3> coral, float centerX, float centerZ,
            float lower, float upper, float summit)
        {
            float left = centerX - PassHalfWidth;
            float right = centerX + PassHalfWidth;
            float near = centerZ - PassHalfDepth;
            float far = centerZ + PassHalfDepth;
            AppendBox(stone, new Vector3(-PassOuterEdge, CanyonFloor, near),
                new Vector3(left, summit - 2f, far));
            AppendBox(stone, new Vector3(right, CanyonFloor, near),
                new Vector3(PassOuterEdge, summit - 2f, far));
            AppendBox(stone, new Vector3(left, CanyonFloor, near), new Vector3(right, lower, far));
            AppendBox(stone, new Vector3(left, upper, near), new Vector3(right, summit - 5f, far));

            AppendMesa(stone, new Vector3(left - 40f, summit - 8f, centerZ), new Vector3(43f, 8f, 22f),
                7, 0.77f, 0.50f);
            AppendMesa(stone, new Vector3(right + 44f, summit - 8f, centerZ), new Vector3(44f, 8f, 23f),
                7, 0.72f, 0.35f);

            AppendBox(coral, new Vector3(left - 3.2f, lower, near - 1.95f),
                new Vector3(left, upper + 1.6f, near));
            AppendBox(coral, new Vector3(right, lower, near - 1.95f),
                new Vector3(right + 3.2f, upper + 1.6f, near));
            AppendBox(coral, new Vector3(left, upper, near - 1.95f),
                new Vector3(right, upper + 1.6f, near));
            AppendBox(coral, new Vector3(left, lower - 2f, near - 1.95f),
                new Vector3(right, lower, near));
        }

        private static void AppendRouteCrossings(List<Vector3> stone, List<Vector3> coral, int courseIndex)
        {
            switch (courseIndex)
            {
                case 0:
                    AppendCrossing(stone, coral, 5f, 430f, 16f, 38f, 51f);
                    break;

                case 1:
                    AppendCrossing(stone, coral, 22f, 790f, 18f, 44f, 58f);
                    AppendCrossing(stone, coral, -8f, 1605f, 20f, 46f, 60f);
                    break;

                case 2:
                    AppendCrossing(stone, coral, -22f, 760f, 23f, 46f, 64f);
                    AppendCrossing(stone, coral, 24f, 1310f, 29f, 51f, 69f);
                    AppendCrossing(stone, coral, -27f, 1870f, 22f, 45f, 63f);
                    break;

                default:
                    throw new ArgumentOutOfRangeException(nameof(courseIndex));
            }
        }

        private static float GetCanyonLength(int courseIndex)
        {
            switch (courseIndex)
            {
                case 0:
                    return 650f;

                case 1:
                    return 2050f;

                default:
                    return 2160f;
            }
        }

        private void BuildCourseWorld(Transform parent, int courseIndex)
        {
            if (parent == null || courseIndex < 0 || courseIndex > 2)
            {
                throw new ArgumentException("The canyon requires a course root and a valid course index.");
            }

            float length = GetCanyonLength(courseIndex);
            string prefix = "Course " + (courseIndex + 1) + " ";
            List<Vector3> stone = new();
            List<Vector3> coral = new();
            List<Vector3> distance = new();
            AppendSideTerrain(stone, courseIndex, length);
            AppendCoralNeedles(coral, courseIndex);
            AppendRouteCrossings(stone, coral, courseIndex);
            AppendFarTerrain(distance, courseIndex, length);
            Material cliffs = BuildCliffMaterial(courseIndex, prefix + "Terraces");
            Material markers = BuildCoralMaterial(courseIndex, prefix + "Coral outcrops");
            Material distantStone = BuildDistantMaterial(prefix + "Distant stone");

            PlaceCanyonCollider(parent, prefix + "Cliff mesh", stone);
            PlaceCanyonCollider(parent, prefix + "Coral mesh", coral);
            AppendShoreSculpture(stone, courseIndex, length);
            PlaceCanyonSections(parent, prefix + "Cliff section", stone, cliffs);
            PlaceCanyonSections(parent, prefix + "Coral section", coral, markers);
            PlaceCanyonSections(parent, prefix + "Horizon section", distance, distantStone);
            BuildCanyonFloor(parent, prefix, courseIndex, length);
            BuildCanyonClouds(parent, prefix, courseIndex, length);
            BuildThermalRibbons(parent, prefix, GetLifts(courseIndex));
        }

        private Material BuildCanyonSky()
        {
            Material material = CreateCanyonMaterial("WarmFront/Canyon Sky", "Canyon sky");
            material.SetColor("_Zenith", ReadCanyonColor("#58B8D5"));
            material.SetColor("_Horizon", ReadCanyonColor("#C4DEC9"));
            material.SetColor("_Apricot", ReadCanyonColor("#FFDCA1"));
            return SaveCanyonAsset(material, "Canyon sky", "mat");
        }

        private Material BuildCliffMaterial(int courseIndex, string name)
        {
            switch (courseIndex)
            {
                case 0:
                    return BuildCanyonStone(name, "#66AE9A", "#2B676C", "#C9DFB0", "#E0AA79", 0.57f, 0.00117f);

                case 1:
                    return BuildCanyonStone(name, "#4D9C93", "#255366", "#BDD8A7", "#DC9B6C", 0.56f, 0.00120f);

                default:
                    return BuildCanyonStone(name, "#527F88", "#293F62", "#D1DFCE", "#E2C794", 0.64f, 0.00113f);
            }
        }

        private Material BuildCoralMaterial(int courseIndex, string name)
        {
            if (courseIndex == 2)
            {
                return BuildCanyonStone(name, "#D58177", "#8A4F60", "#F3C593", "#F6D6A4", 0.55f, 0.00113f);
            }

            return BuildCanyonStone(name, "#E48A64", "#9C4F54", "#F9CD9A", "#F3BD80", 0.50f, 0.00120f);
        }

        private Material BuildDistantMaterial(string name)
        {
            return BuildCanyonStone(name, "#77AEA5", "#548497", "#A7C9B3", "#C8B795", 0.29f, 0.00151f);
        }

        private Material BuildCanyonStone(string name, string face, string shadow, string crest, string sediment,
            float strata, float density)
        {
            Material material = CreateCanyonMaterial("WarmFront/Canyon Stone", name);
            material.SetColor("_BaseColor", ReadCanyonColor(face));
            material.SetColor("_ShadeColor", ReadCanyonColor(shadow));
            material.SetColor("_CrestColor", ReadCanyonColor(crest));
            material.SetColor("_SedimentColor", ReadCanyonColor(sediment));
            material.SetColor("_HazeColor", ReadCanyonColor("#AFCFC4"));
            material.SetFloat("_Strata", strata);
            material.SetFloat("_HazeDensity", density);
            return SaveCanyonAsset(material, name, "mat");
        }

        private void BuildCanyonFloor(Transform parent, string prefix, int courseIndex, float length)
        {
            string name = prefix + "Basin";
            List<Vector3> surface = new();
            AppendFlatQuad(surface, new Vector3(-960f, CanyonFloor, -530f),
                new Vector3(-960f, CanyonFloor, length + 1300f),
                new Vector3(960f, CanyonFloor, length + 1300f), new Vector3(960f, CanyonFloor, -530f));
            Material material = CreateCanyonMaterial("WarmFront/Canyon Water", name);
            if (courseIndex == 2)
            {
                material.SetColor("_DeepColor", ReadCanyonColor("#69988F"));
                material.SetColor("_ShelfColor", ReadCanyonColor("#A4B79B"));
                material.SetColor("_GlintColor", ReadCanyonColor("#CFD3AD"));
                material.SetFloat("_Water", 0f);
            }
            else
            {
                material.SetColor("_DeepColor", ReadCanyonColor("#3A8397"));
                material.SetColor("_ShelfColor", ReadCanyonColor("#68B7AA"));
                material.SetColor("_GlintColor", ReadCanyonColor("#D5E9CE"));
            }

            material.SetColor("_HazeColor", ReadCanyonColor("#AACFC8"));
            material.SetFloat("_HazeDensity", 0.00115f);
            PlaceCanyonMesh(parent, "Basin and shoreline",
                SaveCanyonAsset(MakeCanyonMesh(name, surface), name, "asset"),
                SaveCanyonAsset(material, name, "mat"));
        }

        private void BuildCanyonClouds(Transform parent, string prefix, int courseIndex, float length)
        {
            string name = prefix + "Clouds";
            List<Vector3> faces = new();
            System.Random random = new(981 + courseIndex * 787);
            int cloudCount = 8 + courseIndex * 3;
            for (int index = 0; index < cloudCount; index++)
            {
                float z = 145f + index * (length / cloudCount) + (float)random.NextDouble() * 98f;
                float x = (float)random.NextDouble() * 560f - 280f;
                float y = 110f + (float)random.NextDouble() * 77f;
                Vector3 origin = new(x, y, z);
                AppendMesa(faces, origin, new Vector3(35f, 8.5f, 16f), 8, 0.75f, 0.46f);
                AppendMesa(faces, origin + new Vector3(19f, 5.3f, 1.5f), new Vector3(20f, 11f, 11f),
                    7, 0.70f, 0.1f);
                AppendMesa(faces, origin + new Vector3(-20f, 4f, 1.9f), new Vector3(24f, 9.5f, 13f),
                    7, 0.82f, 0.7f);
            }

            Material material = BuildCanyonStone(name, "#FFF1DC", "#AFCDC6", "#FFF8E9", "#EBF4E9", 0f, 0.00072f);
            PlaceCanyonMesh(parent, "Paper clouds",
                SaveCanyonAsset(MakeCanyonMesh(name, faces), name, "asset"), material);
        }

        private void BuildThermalRibbons(Transform parent, string prefix, LiftDefinition[] lifts)
        {
            if (lifts.Length == 0)
            {
                return;
            }

            List<Vector3> points = new();
            List<Vector2> coordinates = new();
            List<Color> phases = new();
            List<int> triangles = new();
            foreach (LiftDefinition lift in lifts)
            {
                for (int strand = 0; strand < RibbonStrands; strand++)
                {
                    AppendRibbon(points, coordinates, phases, triangles, lift, strand);
                }
            }

            string name = prefix + "Rising ribbons";
            Mesh ribbons = new();
            ribbons.name = name;
            ribbons.SetVertices(points);
            ribbons.SetUVs(0, coordinates);
            ribbons.SetColors(phases);
            ribbons.SetTriangles(triangles, 0);
            ribbons.RecalculateBounds();

            Material material = CreateCanyonMaterial("WarmFront/Canyon Current", name);
            material.SetColor("_RibbonColor", ReadCanyonColor("#D8F3BE"));
            material.SetFloat("_Strength", 0.66f);
            PlaceCanyonMesh(parent, "Drawable updrafts",
                SaveCanyonAsset(ribbons, name, "asset"), SaveCanyonAsset(material, name, "mat"));
        }

        private void AppendRibbon(List<Vector3> meshPoints, List<Vector2> uv, List<Color> phases, List<int> indices,
            LiftDefinition lift, int strand)
        {
            Vector3 extent = lift.HalfExtents;
            Vector3 center = lift.Center;
            float baseAngle = strand * Mathf.PI * 2f / RibbonStrands;
            float halfWidth = Mathf.Clamp(extent.x * 0.037f, 0.55f, 1.45f);
            float radius = 0.64f + (strand % 3) * 0.105f;
            float strength = Mathf.Lerp(0.68f, 1f, lift.Strength);
            Color phase = new(strand / (float)RibbonStrands, strength, 0f, 1f);
            int first = meshPoints.Count;
            for (int ring = 0; ring <= RibbonSegments; ring++)
            {
                float height = ring / (float)RibbonSegments;
                float angle = baseAngle + height * 3.1f;
                float axisX = Mathf.Cos(angle);
                float axisZ = Mathf.Sin(angle);
                float lateral = extent.x * (radius * 0.88f + height * 0.14f);
                Vector3 ringCenter = center + new Vector3(
                    axisX * lateral, (height * 2f - 1f) * extent.y, axisZ * extent.z * radius);
                Vector3 across = new Vector3(-axisZ, 0f, axisX) * halfWidth;
                meshPoints.Add(ringCenter - across);
                meshPoints.Add(ringCenter + across);
                uv.Add(new Vector2(0f, height));
                uv.Add(new Vector2(1f, height));
                phases.Add(phase);
                phases.Add(phase);

                if (ring == RibbonSegments)
                {
                    continue;
                }

                int a = first + ring * 2;
                indices.Add(a);
                indices.Add(a + 2);
                indices.Add(a + 1);
                indices.Add(a + 1);
                indices.Add(a + 2);
                indices.Add(a + 3);
            }
        }
    }
}
