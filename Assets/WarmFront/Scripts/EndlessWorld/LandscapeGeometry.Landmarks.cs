using UnityEngine;

namespace WarmFront.EndlessWorld
{
    public partial class LandscapeGeometry
    {
        public static void AddCoastalLight(LandscapeGeometry section, LandscapeMesh sky, WeatherMesh particles)
        {
            Vector3 lens = section.GetLightStation() + Vector3.up * 76f;
            particles.AddBeacon(lens, 156f, new Color32(255, 227, 151, 255));
        }

        private Vector3 GetLightStation()
        {
            float z = _start + Mathf.Lerp(132f, 308f, Sample(0, 1002));
            float side = Mathf.Sign(Sample(0, 1001) - 0.5f);
            float x = _layout.GetRoute(z).x + side * 81f;
            return new Vector3(x, -3f, z);
        }

        private void AddCoast(LandscapeMesh land)
        {
            Color chalk = new Color32(255, 242, 207, 255);
            Color red = new Color32(255, 66, 49, 255);
            Color slate = new Color32(29, 61, 89, 255);
            Vector3 foot = GetLightStation();
            AddRock(land, foot, new Vector3(27f, 16f, 23f), slate, slate, chalk, 221);
            AddSurf(land, foot + Vector3.up * 3.1f, 25f, 23f, chalk);
            for (int band = 0; band < 5; band++)
            {
                Color color = chalk;
                if (band % 2 == 1)
                {
                    color = red;
                }

                Vector3 center = foot + Vector3.up * (15f + band * 12f);
                AddDrum(land, center, 10f - band * 0.84f, 9.16f - band * 0.84f, 12f, color);
            }

            Color pane = new Color32(255, 214, 86, 255);
            AddBox(land, foot + new Vector3(0f, 17f, -8.1f), new Vector3(4.4f, 8.3f, 1.8f), slate);
            for (int i = 0; i < 3; i++)
            {
                Vector3 window = foot + new Vector3(0f, 31f + 12f * i, -7.5f + 0.8f * i);
                AddBox(land, window, new Vector3(2.5f, 4.7f, 1.24f), slate);
                AddBox(land, window + Vector3.back * 0.61f, new Vector3(1.48f, 3.4f, 0.4f), pane,
                    LandscapeMesh.Lamp);
            }

            AddDrum(land, foot + Vector3.up * 70f, 6f, 10f, 3f, slate);
            AddDrum(land, foot + Vector3.up * 76f, 5f, 5f, 9f, pane, LandscapeMesh.Lamp);
            for (int i = 0; i < 6; i++)
            {
                Vector3 post = foot + Polar(i, 5.2f) + Vector3.up * 76f;
                AddBox(land, post, new Vector3(0.82f, 10f, 0.82f), slate);
                Vector3 start = foot + Polar(i, 9.5f) + Vector3.up * 74f;
                Vector3 end = foot + Polar(i + 1, 9.5f) + Vector3.up * 74f;
                AddBox(land, start - Vector3.up * 1.3f, new Vector3(0.61f, 3.1f, 0.61f), slate);
                Vector3 edge = Vector3.up * 0.61f;
                land.AddTwoSidedQuad(start, start + edge, end + edge, end, slate, LandscapeMesh.Stone);
            }

            AddDrum(land, foot + Vector3.up * 80.4f, 8.1f, 8.1f, 1.2f, slate);
            AddDrum(land, foot + Vector3.up * 84.4f, 8f, 0.7f, 7f, red);
            AddBox(land, foot + Vector3.up * 89f, new Vector3(0.9f, 6f, 0.9f), slate);

            for (int i = 0; i < 6; i++)
            {
                float along = _start + 36f + i * 70f;
                float across = _layout.GetRoute(along).x + GetSide(i) * Mathf.Lerp(27f, 84f, Sample(i, 1003));
                if (Mathf.Abs(foot.z - along) < 40f && Mathf.Abs(foot.x - across) < 42f)
                {
                    continue;
                }

                Vector3 boat = new Vector3(across, 0.72f, along);
                float size = Mathf.Lerp(0.6f, 1.16f, Sample(i, 1004));
                AddBox(land, boat, new Vector3(14f, 2f, 4f) * size, slate);
                Vector3 mast = boat + Vector3.up * (size * 2f);
                Vector3 peak = mast + Vector3.up * (18f * size);
                AddBox(land, (mast + peak) * 0.5f, new Vector3(0.44f, size * 19f, 0.44f), slate);
                Vector3 sail = mast + Vector3.right * (size * 8f);
                land.AddTriangle(mast, peak, sail, chalk, LandscapeMesh.Stone);
                land.AddTriangle(mast, sail, peak, chalk, LandscapeMesh.Stone);
                Vector3 jib = mast - Vector3.right * (size * 6f);
                Color silk = Color.Lerp(red, new Color32(255, 190, 38, 255), Sample(i, 1006));
                land.AddTriangle(mast, jib, peak - Vector3.up * 3f, silk, LandscapeMesh.Stone);
                land.AddTriangle(mast, peak - Vector3.up * 3f, jib, silk, LandscapeMesh.Stone);
            }
        }

        private void AddHamlets(LandscapeMesh land)
        {
            Color brick = new Color32(222, 69, 46, 255);
            Color straw = new Color32(252, 186, 55, 255);
            Color ivory = new Color32(255, 238, 196, 255);
            Color blue = new Color32(35, 83, 110, 255);
            for (int i = 0; i < 5; i++)
            {
                float z = _start + 45f + i * 87f;
                float offset = Mathf.Lerp(78f, 227f, Sample(i, 1101));
                float x = _layout.GetRoute(z).x + GetSide(i) * offset;
                for (int row = 0; row < 3; row++)
                {
                    float plot = x + row * 26f * GetSide(i);
                    float lane = z + Sample(row + i * 3, 1102) * 18f;
                    Vector3 roof = new Vector3(plot, _layout.GetHeight(plot, lane) + 10f, lane);
                    AddBox(land, roof - Vector3.up * 8f, new Vector3(17f, 16f, 20f), ivory);
                    Color tile = Color.Lerp(brick, straw, Sample(row + i * 3, 1103));
                    Vector3 ridge = roof + Vector3.up * 7f;
                    Vector3 front = Vector3.back * 11f;
                    Vector3 edge = Vector3.right * 10f;
                    land.AddTriangle(roof - edge + front, ridge + front, roof + edge + front, tile,
                        LandscapeMesh.Stone);
                    land.AddTriangle(roof - edge - front, roof + edge - front, ridge - front, tile,
                        LandscapeMesh.Stone);
                    land.AddQuad(roof - edge + front, roof - edge - front, ridge - front, ridge + front, tile,
                        LandscapeMesh.Stone);
                    land.AddQuad(ridge + front, ridge - front, roof + edge - front, roof + edge + front, tile,
                        LandscapeMesh.Stone);
                    AddBox(land, roof + new Vector3(0f, -5f, -10f), new Vector3(5f, 10f, 1f), blue);
                    AddBox(land, roof + new Vector3(-5f, -3f, -10f), new Vector3(3f, 3f, 1f), straw,
                        LandscapeMesh.Lamp);
                    if (row == 0)
                    {
                        Vector3 silo = roof + Vector3.right * (GetSide(i) * -16f);
                        AddDrum(land, silo, 5f, 5f, 32f, straw);
                        AddDrum(land, silo + Vector3.up * 19f, 6f, 0.3f, 6f, brick);
                    }
                }
            }
        }

        private void AddNeedles(LandscapeMesh land, Color stem, Color rim, Color cap)
        {
            for (int i = 0; i < 23; i++)
            {
                float z = _start + Mathf.Lerp(24f, 426f, Sample(i, 1201));
                float x = _layout.GetRoute(z).x + GetSide(i) * Mathf.Lerp(118f, 415f, Sample(i, 1202));
                float height = Mathf.Lerp(24f, 91f, Sample(i, 1203));
                float radius = Mathf.Lerp(6f, 19f, Sample(i, 1204));
                x = _layout.ReserveFault(x, z, radius * 1.2f, radius * 1.2f, GetSide(i));
                Vector3 center = new Vector3(x, _layout.GetHeight(x, z) - 7f + height * 0.5f, z);
                AddDrum(land, center, radius, radius * 0.63f, height, stem);
                Vector3 top = center + Vector3.up * (height * 0.5f);
                AddDrum(land, top, radius * 0.65f, radius * 1.15f, 8f, rim);
                AddDrum(land, top + Vector3.up * 6f, radius * 1.19f, radius * 1.12f, 5f, cap);
            }
        }

        private static void AddDrum(LandscapeMesh land, Vector3 center, float bottom, float top, float height,
            Color color, float surface = LandscapeMesh.Stone)
        {
            int first = land.VertexCount;
            Vector3 upper = center + Vector3.up * (height * 0.5f);
            Vector3 lower = center - Vector3.up * (height * 0.5f);
            for (int i = 0; i < 6; i++)
            {
                Vector3 a = Polar(i, 1f);
                Vector3 b = Polar(i + 1, 1f);
                land.AddQuad(lower + a * bottom, upper + a * top, upper + b * top, lower + b * bottom,
                    color, surface);
                land.AddTriangle(upper, upper + b * top, upper + a * top, color, surface);
                land.AddTriangle(lower, lower + a * bottom, lower + b * bottom, color, surface);
            }

            land.MarkObstacle(first, surface);
        }
    }
}
