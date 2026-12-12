using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using WarmFront.Domain.Endless;
using WarmFront.Endless.Unity;
using Object = UnityEngine.Object;

namespace WarmFront.Editor
{
    public class FleetThumbnailBaker
    {
        private const string DirectoryPath = "Assets/WarmFront/Art/Hud/Fleet/Resources/WarmFrontFleet/Profiles";
        private const int Width = 256;
        private const int Height = 96;
        private const int Border = 6;

        private readonly Color32[] _pixels = new Color32[Width * Height];
        private readonly float[] _depth = new float[Width * Height];

        public static void Bake(FleetCatalogAsset catalog)
        {
            if (catalog == null)
            {
                throw new ArgumentNullException(nameof(catalog));
            }

            ValidateOutput(catalog);
            Directory.CreateDirectory(DirectoryPath);
            AssetDatabase.Refresh();
            FleetThumbnailBaker baker = new FleetThumbnailBaker();
            foreach (FleetPartAsset part in catalog.Parts)
            {
                if (part.Slot == PartSlot.Coating)
                {
                    baker.RenderSwatch(part);
                }
                else if (part.Model != null)
                {
                    baker.Render(catalog, part);
                }
            }
        }

        private static void ValidateOutput(FleetCatalogAsset catalog)
        {
            FleetCatalog definitions = catalog.CreateCatalog();
            HashSet<string> files = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            char[] invalid = Path.GetInvalidFileNameChars();
            foreach (FleetPart part in definitions.Parts)
            {
                string id = part.Id;
                if (id.Contains('/') || id.Contains('\\') || id.IndexOfAny(invalid) >= 0)
                {
                    throw new InvalidDataException("The preview name must be a file name: " + id);
                }

                if (files.Add(id) == false)
                {
                    throw new InvalidDataException("Conflicting preview names for " + id);
                }
            }
        }

        private void RenderSwatch(FleetPartAsset part)
        {
            if (part.Paint == null || part.Paint.HasProperty("_Livery") == false)
            {
                return;
            }

            Texture print = part.Paint.GetTexture("_Livery");
            if (print == null)
            {
                return;
            }

            Texture2D texture = new Texture2D(2, 2, TextureFormat.RGBA32, false, true);
            try
            {
                string path = AssetDatabase.GetAssetPath(print);
                if (texture.LoadImage(File.ReadAllBytes(path)) == false)
                {
                    throw new InvalidDataException("Unable to decode livery " + path);
                }

                Array.Clear(_pixels, 0, _pixels.Length);
                Array.Fill(_depth, float.NegativeInfinity);
                const int Top = 82;
                const int Bottom = 14;
                const int Span = 176;
                for (int y = Bottom; y < Top; y++)
                {
                    float t = (y - Bottom) / (float)(Top - Bottom);
                    int left = 25 + Mathf.RoundToInt(30f * t);
                    for (int x = 0; x < Span; x++)
                    {
                        int index = left + x + y * Width;
                        float u = (x + 0.5f) / Span;
                        _pixels[index] = texture.GetPixelBilinear(u, Mathf.Lerp(0.39f, 0.98f, t));
                        _depth[index] = 0f;
                    }
                }

                AddContour();
                Save(DirectoryPath + "/" + part.Id + ".png");
            }
            finally
            {
                Object.DestroyImmediate(texture);
            }
        }

        private void Render(FleetCatalogAsset catalog, FleetPartAsset part)
        {
            Array.Clear(_pixels, 0, _pixels.Length);
            Array.Fill(_depth, float.NegativeInfinity);
            GameObject model = Object.Instantiate(part.Model);
            try
            {
                switch (part.Slot)
                {
                    case PartSlot.Airframe:
                        AirframeMounts mounts = model.GetComponent<AirframeMounts>();
                        Object.Instantiate(catalog.ReadDefault(PartSlot.Wing).Model, mounts.Wing);
                        Object.Instantiate(catalog.ReadDefault(PartSlot.Canopy).Model, mounts.Canopy);
                        model.transform.rotation = Quaternion.Euler(30f, 122f, -6f);
                        break;

                    case PartSlot.Wing:
                        model.transform.rotation = Quaternion.Euler(56f, 0f, 0f);
                        break;

                    case PartSlot.Canopy:
                        model.transform.rotation = Quaternion.Euler(8f, 90f, -3f);
                        break;
                }

                MeshFilter[] pieces = model.GetComponentsInChildren<MeshFilter>();
                Bounds bounds = pieces[0].GetComponent<Renderer>().bounds;
                foreach (MeshFilter piece in pieces)
                {
                    bounds.Encapsulate(piece.GetComponent<Renderer>().bounds);
                }

                float scale = Mathf.Min((Width - 2f * Border) / bounds.size.x, (Height - 2f * Border) / bounds.size.y);
                foreach (MeshFilter piece in pieces)
                {
                    DrawMesh(piece, bounds.center, scale, part.Swatch);
                }

                AddContour();
                Save(DirectoryPath + "/" + part.Id + ".png");
            }
            finally
            {
                Object.DestroyImmediate(model);
            }
        }

        private void DrawMesh(MeshFilter piece, Vector3 center, float scale, Color swatch)
        {
            Material material = piece.GetComponent<Renderer>().sharedMaterial;
            Color paint = material.GetColor("_BaseColor");
            if (material.name == "Fleet primer")
            {
                paint = swatch;
            }

            Vector3[] points = piece.sharedMesh.vertices;
            for (int i = 0; i < points.Length; i++)
            {
                Vector3 world = piece.transform.TransformPoint(points[i]);
                points[i] = (world - center) * scale + new Vector3(Width * 0.5f, Height * 0.5f, 0f);
            }

            int[] indices = piece.sharedMesh.triangles;
            for (int i = 0; i < indices.Length; i += 3)
            {
                Triangle(points[indices[i]], points[indices[i + 1]], points[indices[i + 2]], paint);
            }
        }

        private void Triangle(Vector3 a, Vector3 b, Vector3 c, Color paint)
        {
            Vector3 normal = Vector3.Cross(b - a, c - a);
            if (Mathf.Abs(normal.z) < 0.0001f)
            {
                return;
            }

            float lighting = Vector3.Dot(normal.normalized, new Vector3(-0.2f, 0.8f, -0.5f));
            Color tone = Color.Lerp(paint * 0.54f, paint, Mathf.Clamp01(0.5f + lighting));
            tone.a = 1f;
            Vector3 min = Vector3.Min(a, Vector3.Min(b, c));
            Vector3 max = Vector3.Max(a, Vector3.Max(b, c));
            for (int y = Mathf.CeilToInt(min.y); y <= max.y; y++)
            {
                for (int x = Mathf.CeilToInt(min.x); x <= max.x; x++)
                {
                    float u = ((x - a.x) * (c.y - a.y) - (y - a.y) * (c.x - a.x)) / normal.z;
                    float v = ((y - a.y) * (b.x - a.x) - (x - a.x) * (b.y - a.y)) / normal.z;
                    if (u < 0f || v < 0f || u + v > 1f)
                    {
                        continue;
                    }

                    float depth = -a.z - (b.z - a.z) * u - (c.z - a.z) * v;
                    int pixel = x + y * Width;
                    if (_depth[pixel] < depth)
                    {
                        _depth[pixel] = depth;
                        _pixels[pixel] = tone;
                    }
                }
            }
        }

        private void AddContour()
        {
            for (int i = 2 * Width; i < _depth.Length - 2 * Width; i++)
            {
                if (float.IsNegativeInfinity(_depth[i]) && (float.IsFinite(_depth[i - 2]) ||
                    float.IsFinite(_depth[i + 2]) || float.IsFinite(_depth[i - 2 * Width]) ||
                    float.IsFinite(_depth[i + 2 * Width])))
                {
                    _pixels[i] = new Color32(23, 48, 62, 255);
                }
            }
        }

        private void Save(string path)
        {
            Texture2D texture = new Texture2D(Width, Height, TextureFormat.RGBA32, false);
            try
            {
                texture.SetPixels32(_pixels);
                texture.Apply();
                byte[] encoded = texture.EncodeToPNG();
                if (File.Exists(path) == false || encoded.AsSpan().SequenceEqual(File.ReadAllBytes(path)) == false)
                {
                    File.WriteAllBytes(path, encoded);
                    AssetDatabase.ImportAsset(path);
                }
            }
            finally
            {
                Object.DestroyImmediate(texture);
            }

            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
            {
                throw new InvalidDataException("Unable to import preview " + path);
            }

            if (importer.textureType == TextureImporterType.Sprite &&
                importer.spriteImportMode == SpriteImportMode.Single && importer.mipmapEnabled == false &&
                importer.alphaIsTransparency &&
                importer.textureCompression == TextureImporterCompression.Uncompressed)
            {
                return;
            }

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
        }
    }
}
