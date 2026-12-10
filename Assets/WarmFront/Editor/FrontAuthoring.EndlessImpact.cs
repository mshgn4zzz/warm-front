using UnityEngine;
using UnityEngine.Rendering;
using WarmFront.Endless.Unity;

namespace WarmFront.Editor
{
    public partial class FrontAuthoring
    {
        private static FlightImpact BuildImpact(Transform parent)
        {
            Transform root = CreateGroup("Impact burst", parent, Vector3.zero);
            Material flash = CreateMaterial("Flight Impact Sparks", "WarmFront/Impact Particles");
            Material smoke = CreateMaterial("Flight Impact Dust", "WarmFront/Impact Particles");
            flash.SetColor("_Tint", new Color(2.4f, 1.25f, 0.42f, 1f));
            smoke.SetColor("_Tint", new Color(0.65f, 0.53f, 0.46f, 0.62f));

            ParticleSystem sparks = AddImpactParticles(root, "Scattered sparks", flash, 0.48f, 28f, 1.9f);
            ParticleSystem dust = AddImpactParticles(root, "Dispersing dust", smoke, 1.42f, 7f, 4.8f);
            Mesh shard = MakeSurface("Airframe Shard", new[]
            {
                new Vector3(-0.4f, 0.02f, -0.5f), new Vector3(0.37f, 0f, -0.30f),
                new Vector3(0.47f, 0.4f, 0.42f), new Vector3(-0.05f, 0.11f, 0.55f)
            }, Vector3.up);
            Material placeholder = CreatePaint("Canvas Ivory", "fffae8", "a0b7bc", 0.30f);
            MeshRenderer[] fragments = new MeshRenderer[16];
            for (int index = 0; index < fragments.Length; index++)
            {
                fragments[index] = CreateModel("Airframe piece " + (index + 1), root, Vector3.zero, shard, placeholder);
                fragments[index].gameObject.SetActive(false);
            }

            FlightImpact impact = root.gameObject.AddComponent<FlightImpact>();
            impact.SetUp(sparks, dust, fragments);
            return impact;
        }

        private static ParticleSystem AddAirSpeedTraces(Transform parent)
        {
            Material trace = CreateMaterial("Flight air streaks", "WarmFront/Impact Particles");
            trace.SetColor("_Tint", Color.white);
            ParticleSystem particles = AddImpactParticles(parent, "Air speed traces", trace, 0.32f, 0f, 0.26f);
            ParticleSystem.MainModule main = particles.main;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.loop = true;
            main.maxParticles = 24;
            ParticleSystem.ShapeModule shape = particles.shape;
            shape.enabled = false;
            ParticleSystemRenderer renderer = particles.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.lengthScale = 1.8f;
            renderer.velocityScale = 0.18f;
            return particles;
        }

        private static ParticleSystem AddImpactParticles(Transform parent, string name, Material material,
            float lifetime, float velocity, float size)
        {
            ParticleSystem particles = CreateGroup(name, parent, Vector3.zero).gameObject
                .AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = particles.main;
            main.playOnAwake = false;
            main.loop = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(lifetime * 0.55f, lifetime);
            main.startSpeed = new ParticleSystem.MinMaxCurve(velocity * 0.28f, velocity);
            main.startSize = new ParticleSystem.MinMaxCurve(size * 0.42f, size);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.scalingMode = ParticleSystemScalingMode.Local;
            main.maxParticles = 48;

            ParticleSystem.EmissionModule emission = particles.emission;
            emission.enabled = false;
            ParticleSystem.ShapeModule shape = particles.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 1.3f;

            ParticleSystem.ColorOverLifetimeModule color = particles.colorOverLifetime;
            color.enabled = true;
            Gradient tint = new();
            tint.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
            color.color = tint;

            ParticleSystemRenderer renderer = particles.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return particles;
        }
    }
}
