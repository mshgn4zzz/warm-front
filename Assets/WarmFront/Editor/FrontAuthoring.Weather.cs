using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using WarmFront.Infrastructure;

namespace WarmFront.Editor
{
    public partial class FrontAuthoring
    {
        private const string CloudAtlasPath = Root + "/Art/Hud/Resources/WarmFrontHud/RouteStamps.png";
        private const string CloudSpritePath = Root + "/Art/World/Print Cloud.asset";

        private static void BuildFarClouds(Transform course, int route, float length)
        {
            Sprite sprite = ReadCloudSprite();
            Material cloud = CreateMaterial("Horizon Cloud Print", "Warm Front/Cloud Print");
            Transform cards = CreateGroup("Distant cloud banks", course, Vector3.zero);
            for (int index = 0; index < 4; index++)
            {
                int side = 1 - index % 2 * 2;
                float x = side * (149f + index * 36f);
                float y = 110f + index * 18f + route * 9f;
                float z = 190f + index * (length / 4.1f);
                Transform bank = CreateGroup("Cloud silhouette", cards, new Vector3(x, y, z));
                bank.localRotation = Quaternion.Euler(0f, side * 13f, 0f);
                bank.localScale = Vector3.one * ((82f + index * 12f) / sprite.bounds.size.x);
                SpriteRenderer renderer = bank.gameObject.AddComponent<SpriteRenderer>();
                renderer.sprite = sprite;
                renderer.sharedMaterial = cloud;
                renderer.flipX = index % 2 == 0;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
            }
        }

        private static Sprite ReadCloudSprite()
        {
            Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>(CloudAtlasPath);
            if (texture == null)
            {
                throw new System.InvalidOperationException("The generated route and cloud atlas is missing.");
            }

            Rect region = Rect.MinMaxRect(texture.width * 0.499f, texture.height * 0.106f,
                texture.width * 0.996f, texture.height * 0.407f);
            Sprite saved = AssetDatabase.LoadAssetAtPath<Sprite>(CloudSpritePath);
            if (saved != null && saved.rect == region && saved.texture == texture)
            {
                return saved;
            }

            Sprite cloud = Sprite.Create(texture, region, Vector2.one * 0.5f, 100f, 0, SpriteMeshType.FullRect);
            cloud.name = "Print Cloud";
            if (saved == null)
            {
                AssetDatabase.CreateAsset(cloud, CloudSpritePath);
                return cloud;
            }

            EditorUtility.CopySerialized(cloud, saved);
            Object.DestroyImmediate(cloud);
            return saved;
        }

        private static void BuildAirSeeds(Transform course, LiftDefinition[] lifts)
        {
            Material material = CreateMaterial("Updraft Indicator Seeds", "Warm Front/Air Seed");
            for (int index = 0; index < lifts.Length; index++)
            {
                LiftDefinition lift = lifts[index];
                Vector3 center = lift.Center - Vector3.up * (lift.HalfExtents.y * 0.64f);
                Transform anchor = CreateGroup("Air markers", course, center);
                anchor.localRotation = Quaternion.Euler(-90f, 0f, 0f);
                ParticleSystem seeds = anchor.gameObject.AddComponent<ParticleSystem>();
                ConfigureSeeds(seeds, lift, index);

                ParticleSystemRenderer renderer = seeds.GetComponent<ParticleSystemRenderer>();
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
            }
        }

        private static void ConfigureSeeds(ParticleSystem seeds, LiftDefinition lift, int index)
        {
            const float SeedLifetime = 3.5f;
            seeds.useAutoRandomSeed = false;
            seeds.randomSeed = (uint)(1543 + index);
            ParticleSystem.MainModule main = seeds.main;
            main.duration = 7f;
            main.loop = true;
            main.prewarm = true;
            main.cullingMode = ParticleSystemCullingMode.Pause;
            main.maxParticles = 24;
            main.startLifetime = new ParticleSystem.MinMaxCurve(SeedLifetime * 0.77f, SeedLifetime);
            main.startSpeed = new ParticleSystem.MinMaxCurve(9f + lift.Strength * 4f, 17f);
            main.startSize = new ParticleSystem.MinMaxCurve(1.4f, 3.4f);

            ParticleSystem.EmissionModule emission = seeds.emission;
            emission.rateOverTime = 3f + 2.2f * lift.Strength;
            ParticleSystem.ShapeModule shape = seeds.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(lift.HalfExtents.x * 1.18f, lift.HalfExtents.z * 1.15f, 5f);

            ParticleSystem.ColorOverLifetimeModule colors = seeds.colorOverLifetime;
            colors.enabled = true;
            Gradient tint = new Gradient();
            tint.SetKeys(new[]
            {
                new GradientColorKey(Swatch("fff1ba"), 0f),
                new GradientColorKey(Swatch("defff3"), 1f)
            }, new[]
            {
                new GradientAlphaKey(0f, 0f),
                new GradientAlphaKey(0.55f, 0.35f),
                new GradientAlphaKey(0f, 1f)
            });
            colors.color = tint;
        }
    }
}
