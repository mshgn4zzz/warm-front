using UnityEngine;

namespace WarmFront.EndlessWorld
{
    public partial class LandscapeGeometry
    {
        private const int GroundColumns = 40;
        private const int GroundRows = 18;
        private const int RockSides = 8;

        private readonly LandscapeLayout _layout;
        private readonly int _chunk;
        private readonly FlightBiome _biome;
        private readonly float _start;

        public LandscapeGeometry(LandscapeLayout layout, int chunk)
        {
            _layout = layout;
            _chunk = chunk;
            _start = chunk * LandscapeLayout.ChunkLength;
            _biome = LandscapeLayout.GetBiome(chunk);
        }

        public static Mesh CreateOcean()
        {
            const float SeaWidth = 3500f;
            Color sea = new Color32(32, 132, 160, 255);
            LandscapeMesh water = new LandscapeMesh();
            water.AddQuad(new Vector3(-SeaWidth, 0f, -SeaWidth), new Vector3(-SeaWidth, 0f, SeaWidth),
                new Vector3(SeaWidth, 0f, SeaWidth), new Vector3(SeaWidth, 0f, -SeaWidth), sea, LandscapeMesh.Water);
            return water.CreateMesh("Open ocean");
        }

        public void BuildSolid(LandscapeMesh land)
        {
            AddGround(land);
            if (LandscapeLayout.HasWindFarm(_chunk))
            {
                AddTurbineTowers(land);
            }

            switch (_biome)
            {
                case FlightBiome.Fields:
                    AddGroves(land);
                    break;

                case FlightBiome.Ocean:
                    AddIslands(land);
                    break;

                case FlightBiome.Glacier:
                    AddGlacier(land);
                    break;

                case FlightBiome.Mesa:
                    AddMesa(land);
                    break;

                case FlightBiome.Harbor:
                    AddHarbor(land);
                    break;

                default:
                    AddMountains(land);
                    AddArch(land);
                    AddFaultPass(land);
                    break;
            }
        }

        public void BuildClouds(LandscapeMesh sky)
        {
            for (int cloud = 0; cloud < 7; cloud++)
            {
                float x = Mathf.Lerp(-570f, 570f, Sample(cloud, 191));
                float y = Mathf.Lerp(175f, 310f, Sample(cloud, 203));
                float z = _start + Mathf.Lerp(16f, 430f, Sample(cloud, 211));
                float width = Mathf.Lerp(20f, 84f, Sample(cloud, 223));
                AddCloud(sky, new Vector3(x, y, z), width, cloud);
            }
        }

        public void BuildBalloon(LandscapeMesh draft, int index)
        {
            Color linen = new Color32(249, 216, 131, 255);
            Color vermilion = new Color32(221, 78, 70, 255);
            const int Meridians = 12;
            const int Bands = 7;
            for (int column = 0; column < Meridians; column++)
            {
                Color panel = linen;
                if (column % 3 != 1)
                {
                    panel = vermilion;
                }

                for (int row = 0; row < Bands; row++)
                {
                    Vector3 a = GetBalloonPoint(column, row, Meridians, Bands);
                    Vector3 b = GetBalloonPoint(column, row + 1, Meridians, Bands);
                    Vector3 c = GetBalloonPoint(column + 1, row + 1, Meridians, Bands);
                    Vector3 d = GetBalloonPoint(column + 1, row, Meridians, Bands);
                    draft.AddQuad(a, d, c, b, panel, LandscapeMesh.Cloud);
                }
            }

            Color wood = new Color32(139, 87, 67, 255);
            AddBox(draft, new Vector3(0f, -19.2f, 0f), new Vector3(6f, 3.2f, 5f), wood);
            Color rope = new Color32(83, 80, 83, 255);
            for (int edge = -1; edge <= 1; edge += 2)
            {
                AddBox(draft, new Vector3(edge * 2.5f, -16f, 1.8f), new Vector3(0.35f, 7f, 0.35f), rope);
                AddBox(draft, new Vector3(edge * 2.5f, -16f, -1.8f), new Vector3(0.35f, 7f, 0.35f), rope);
            }

            float banner = Mathf.Lerp(3f, 6f, Sample(index, 240));
            draft.AddTwoSidedQuad(new Vector3(13f, 0f, 0f), new Vector3(13f + banner, -1f, 0f),
                new Vector3(13f + banner, -3f, 0f), new Vector3(13f, -2f, 0f), linen, LandscapeMesh.Beacon);
        }

        private static Vector3 GetBalloonPoint(int column, int row, int meridians, int bands)
        {
            float angle = column * (2f * Mathf.PI / meridians);
            float polar = row * (Mathf.PI / bands);
            float radius = Mathf.Sin(polar) * Mathf.Lerp(0.76f, 1f, 0.5f + 0.5f * Mathf.Cos(polar));
            return new Vector3(Mathf.Cos(angle) * radius * 14f, Mathf.Cos(polar) * 15f,
                Mathf.Sin(angle) * radius * 14f);
        }

        private void AddGround(LandscapeMesh land)
        {
            Vector3[,] samples = new Vector3[GroundColumns + 1, GroundRows + 1];
            for (int row = 0; row <= GroundRows; row++)
            {
                float z = _start + LandscapeLayout.ChunkLength * row / GroundRows;
                for (int column = 0; column <= GroundColumns; column++)
                {
                    float x = Mathf.Lerp(-LandscapeLayout.GroundHalfWidth, LandscapeLayout.GroundHalfWidth,
                        (float)column / GroundColumns);
                    samples[column, row] = new Vector3(x, _layout.GetHeight(x, z), z);
                }
            }

            for (int row = 0; row < GroundRows; row++)
            {
                for (int column = 0; column < GroundColumns; column++)
                {
                    Vector3 a = samples[column, row];
                    Vector3 b = samples[column, row + 1];
                    Vector3 c = samples[column + 1, row + 1];
                    Vector3 d = samples[column + 1, row];
                    Color color = GetGroundColor((a + b + c + d) * 0.25f, column, row);
                    land.AddTriangle(a, b, c, color, LandscapeMesh.Stone);
                    land.AddTriangle(a, c, d, color * 0.96f, LandscapeMesh.Stone);
                }
            }
        }

        private Color GetGroundColor(Vector3 position, int column, int row)
        {
            float sample = _layout.Sample(Mathf.FloorToInt(position.z * 0.021f), column / 3 + 102);
            switch (_biome)
            {
                case FlightBiome.Fields:
                    Color sage = new Color32(115, 163, 91, 255);
                    Color heather = new Color32(244, 186, 98, 255);
                    Color moss = new Color32(54, 133, 95, 255);
                    float patch = _layout.Sample(_chunk * 9 + row / 3, 300 + column / 2);
                    if (patch > 0.69f)
                    {
                        return Color.Lerp(sage, heather, sample * 0.45f + 0.40f);
                    }

                    return Color.Lerp(moss, sage, sample);

                case FlightBiome.Glacier:
                    return Color.Lerp(new Color32(92, 176, 213, 255), new Color32(236, 252, 255, 255), sample);

                case FlightBiome.Mesa:
                    return Color.Lerp(new Color32(207, 99, 50, 255), new Color32(255, 208, 112, 255), sample);

                case FlightBiome.Harbor:
                case FlightBiome.Ocean:
                    return Color.Lerp(new Color32(39, 114, 132, 255), new Color32(67, 161, 159, 255), sample);

                default:
                    Color canyon = Color.Lerp(new Color32(53, 144, 130, 255),
                        new Color32(149, 187, 130, 255), sample);
                    float elevation = Mathf.InverseLerp(30f, 165f, position.y);
                    return Color.Lerp(canyon, new Color32(224, 138, 104, 255), elevation);
            }
        }

        private void AddMountains(LandscapeMesh land)
        {
            for (int rock = 0; rock < 13; rock++)
            {
                int side = 1;
                if (rock % 2 == 0)
                {
                    side = -1;
                }

                float z = _start + Mathf.Lerp(28f, 423f, Sample(rock, 301));
                if (_chunk == 0 && rock < 4)
                {
                    z = 99f + rock * 34f;
                }

                float x = _layout.GetRoute(z).x + side * Mathf.Lerp(91f, 390f, Sample(rock, 311));
                if (_chunk == 0 && rock < 4)
                {
                    x = side * (96f + 20f * rock);
                }

                float width = Mathf.Lerp(28f, 84f, Sample(rock, 317));
                float depth = Mathf.Lerp(26f, 75f, Sample(rock, 331));
                x = KeepClearOfRoute(x, z, width, depth, side);
                float y = _layout.GetHeight(x, z) - 14f;
                Vector3 center = new Vector3(x, y, z);
                float height = Mathf.Lerp(67f, 208f, Sample(rock, 337));
                Color low = new Color32(124, 77, 97, 255);
                Color high = new Color32(218, 112, 78, 255);
                Color crown = new Color32(239, 177, 108, 255);
                if (rock % 3 == 2)
                {
                    low = new Color32(53, 104, 111, 255);
                    high = new Color32(71, 156, 142, 255);
                    crown = new Color32(183, 210, 156, 255);
                }

                AddRock(land, center, new Vector3(width, height, depth), low, high, crown, rock);
            }
        }

        private void AddArch(LandscapeMesh land)
        {
            int anchor = _chunk * LandscapeLayout.AnchorsPerChunk + 1;
            Vector3 position = _layout.GetRouteAnchor(anchor);
            float clearance = Mathf.Lerp(21.75f, 30.55f, _layout.Sample(anchor, 809));
            const float PillarWidth = 24f;
            float pillarOffset = clearance + PillarWidth * 1.22f;
            Color deep = new Color32(111, 71, 86, 255);
            Color higher = new Color32(188, 94, 72, 255);
            Color cap = new Color32(239, 165, 102, 255);
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 foot = new Vector3(position.x + side * pillarOffset, -2f, position.z + 7f);
                Vector3 extent = new Vector3(PillarWidth, position.y + clearance + 22f, 38f);
                AddRock(land, foot, extent, deep, higher, cap, 60 + side);
            }

            Vector3 upper = new Vector3(position.x, position.y + clearance, position.z + 7f);
            AddRock(land, upper, new Vector3(pillarOffset + 14f, 39f, 36f), higher, cap, cap, 87);
        }

        private void AddFaultPass(LandscapeMesh land)
        {
            const float InnerHalfWidth = 4.45f;
            const float TunnelDepth = 23f;
            const float WallWidth = 11f;
            const float CeilingHeight = 7.8f;
            Vector3 center = _layout.GetFaultPass(_chunk);
            Color basalt = new Color32(98, 70, 96, 255);
            Color strata = new Color32(191, 102, 80, 255);
            Color copper = new Color32(238, 150, 88, 255);
            float wallSpan = WallWidth + InnerHalfWidth * 2f;

            for (int side = -1; side <= 1; side += 2)
            {
                float x = center.x + side * (InnerHalfWidth + WallWidth * 0.5f);
                float bottom = _layout.GetHeight(x, center.z) - 13f;
                float top = center.y + CeilingHeight + 4f;
                Vector3 wall = new Vector3(x, (top + bottom) * 0.5f, center.z);
                AddBox(land, wall, new Vector3(WallWidth, top - bottom, TunnelDepth), basalt);

                Vector3 shoulder = new Vector3(x + side * 4f, bottom, center.z + 2f);
                AddRock(land, shoulder, new Vector3(7.4f, top - bottom + 7f, 16.5f),
                    basalt, strata, copper, 124 + side);
                AddFaultPaint(land, center, side, InnerHalfWidth, TunnelDepth);
            }

            Vector3 roof = center + Vector3.up * (CeilingHeight + 4.9f);
            AddBox(land, roof, new Vector3(wallSpan + WallWidth, 9.8f, TunnelDepth), strata);
            AddRock(land, roof, new Vector3(wallSpan * 0.65f, 18f, 15f), strata, copper, copper, 127);
            Vector3 floor = center - Vector3.up * 9.4f;
            AddBox(land, floor, new Vector3(wallSpan, 2.8f, TunnelDepth), strata);
        }

        private static void AddFaultPaint(LandscapeMesh land, Vector3 center, int side, float width, float depth)
        {
            Color chalk = new Color32(255, 223, 150, 255);
            Vector3 marker = center + new Vector3(side * (width + 1.7f), 0f, -depth * 0.5f - 0.04f);
            Vector3 tip = marker + Vector3.left * (side * 0.78f);
            Vector3 outside = marker + Vector3.right * (side * 0.64f);
            land.AddTwoSidedQuad(tip, outside + Vector3.up * 1.7f, outside + Vector3.right * side,
                outside - Vector3.up * 1.7f, chalk, LandscapeMesh.Beacon);
        }

        private void AddGroves(LandscapeMesh land)
        {
            for (int grove = 0; grove < 14; grove++)
            {
                float z = _start + Mathf.Lerp(28f, 426f, Sample(grove, 401));
                float route = _layout.GetRoute(z).x;
                float x = route + Mathf.Lerp(57f, 420f, Sample(grove, 407)) * GetSide(grove);
                for (int tree = 0; tree < 5; tree++)
                {
                    int slot = tree + grove * 5;
                    float treeX = x + Mathf.Lerp(-24f, 24f, Sample(slot, 408));
                    float treeZ = z + Mathf.Lerp(-17f, 17f, Sample(slot, 409));
                    float height = Mathf.Lerp(10f, 29f, Sample(slot, 411));
                    float ground = _layout.GetHeight(treeX, treeZ);
                    Vector3 root = new Vector3(treeX, ground - 1f, treeZ);
                    AddTree(land, root, height, slot);
                }
            }
        }

        private void AddTree(LandscapeMesh land, Vector3 root, float height, int slot)
        {
            Color trunk = new Color32(126, 99, 73, 255);
            AddBox(land, root + Vector3.up * height * 0.23f, new Vector3(1.7f, height * 0.46f, 1.7f), trunk);
            Color leaf = Color.Lerp(new Color32(24, 102, 83, 255), new Color32(95, 168, 97, 255), Sample(slot, 415));
            Vector3 crown = root + Vector3.up * height * 0.35f;
            AddRock(land, crown, new Vector3(height * 0.24f, height * 0.66f, height * 0.23f), leaf, leaf, leaf, slot);
        }

        private void AddIslands(LandscapeMesh land)
        {
            for (int island = 0; island < 9; island++)
            {
                float z = _start + Mathf.Lerp(36f, 423f, Sample(island, 507));
                float route = _layout.GetRoute(z).x;
                float x = route + Mathf.Lerp(86f, 465f, Sample(island, 508)) * GetSide(island);
                float width = Mathf.Lerp(22f, 77f, Sample(island, 509));
                float depth = Mathf.Lerp(25f, 65f, Sample(island, 521));
                float height = Mathf.Lerp(32f, 160f, Sample(island, 523));
                x = KeepClearOfRoute(x, z, width, depth, GetSide(island));
                Vector3 root = new Vector3(x, -6f, z);
                AddRock(land, root, new Vector3(width, height, depth), new Color32(242, 192, 109, 255),
                    new Color32(64, 144, 122, 255), new Color32(147, 195, 106, 255), island + 91);
                Color surf = new Color32(137, 213, 203, 255);
                AddSurf(land, new Vector3(x, 0.055f, z), width * 0.93f, depth * 0.93f, surf);
            }
        }

        private static void AddSurf(LandscapeMesh draft, Vector3 center, float width, float depth, Color color)
        {
            const int Count = 16;
            for (int segment = 0; segment < Count; segment++)
            {
                float theta = segment * (2f * Mathf.PI / Count);
                float nextTheta = (segment + 1) * (2f * Mathf.PI / Count);
                Vector3 a = new Vector3(Mathf.Cos(theta) * width, 0f, Mathf.Sin(theta) * depth);
                Vector3 b = new Vector3(Mathf.Cos(nextTheta) * width, 0f, Mathf.Sin(nextTheta) * depth);
                draft.AddQuad(center + a, center + b, center + b * 1.13f, center + a * 1.13f, color,
                    LandscapeMesh.Water);
            }
        }

        private void AddCloud(LandscapeMesh sky, Vector3 center, float width, int slot)
        {
            Color shadow = new Color32(175, 207, 220, 255);
            Color light = new Color32(255, 247, 213, 255);
            Color crest = new Color32(255, 252, 235, 255);
            for (int lobe = -1; lobe <= 1; lobe++)
            {
                Vector3 offset = new Vector3(width * lobe * 0.56f, 0f, width * lobe * 0.14f);
                float height = Mathf.Lerp(width * 0.11f, width * 0.37f, Sample(slot, 625 + lobe));
                float spread = Mathf.Lerp(width * 0.42f, width * 0.61f, Sample(slot, 633 + lobe));
                AddRock(sky, center + offset, new Vector3(spread, height, width * 0.47f), shadow,
                    light, crest, 98 + slot + lobe, LandscapeMesh.Cloud);
            }
        }

        private void AddRock(LandscapeMesh draft, Vector3 start, Vector3 size, Color low, Color high, Color top,
            int index, float surface = LandscapeMesh.Stone)
        {
            Vector3[] baseRing = new Vector3[RockSides];
            Vector3[] middle = new Vector3[RockSides];
            Vector3[] shoulder = new Vector3[RockSides];
            Vector3[] crown = new Vector3[RockSides];
            Vector3 shift = new Vector3((Sample(index, 717) - 0.5f) * size.x * 0.67f, 0f,
                (Sample(index, 724) - 0.5f) * size.z * 0.62f);
            float yaw = Sample(index, 729) * 0.58f;
            for (int segment = 0; segment < RockSides; segment++)
            {
                float theta = segment * (2f * Mathf.PI / RockSides) + yaw;
                float energy = Mathf.Lerp(0.77f, 1.12f, Sample(index * RockSides + segment, 731));
                Vector3 radial = new Vector3(Mathf.Cos(theta) * size.x * energy, 0f,
                    Mathf.Sin(theta) * size.z * energy);
                baseRing[segment] = start + radial;
                middle[segment] = start + radial * 0.89f + shift * 0.34f + Vector3.up * size.y * 0.38f;
                shoulder[segment] = start + radial * 0.72f + shift * 0.72f + Vector3.up * size.y * 0.76f;
                crown[segment] = start + radial * 0.49f + shift + Vector3.up * size.y * 0.96f;
            }

            Vector3 upper = start + shift + Vector3.up * size.y;
            for (int segment = 0; segment < RockSides; segment++)
            {
                int next = (segment + 1) % RockSides;
                Color seams = Color.Lerp(low, high, 0.24f + 0.20f * Sample(index * 9 + segment, 683));
                draft.AddQuad(baseRing[segment], middle[segment], middle[next], baseRing[next], seams, surface);
                draft.AddQuad(middle[segment], shoulder[segment], shoulder[next], middle[next], high, surface);
                draft.AddQuad(shoulder[segment], crown[segment], crown[next], shoulder[next], top * 0.94f, surface);
                draft.AddTriangle(crown[segment], upper, crown[next], top, surface);
                draft.AddTriangle(baseRing[segment], baseRing[next], start, low, surface);
            }
        }

        private static void AddBox(LandscapeMesh mesh, Vector3 center, Vector3 size, Color color)
        {
            Vector3 d = size * 0.5f;
            Vector3 a = center + new Vector3(-d.x, -d.y, -d.z);
            Vector3 b = center + new Vector3(d.x, -d.y, -d.z);
            Vector3 c = center + new Vector3(d.x, d.y, -d.z);
            Vector3 e = center + new Vector3(-d.x, d.y, -d.z);
            Vector3 f = a + Vector3.forward * size.z;
            Vector3 g = b + Vector3.forward * size.z;
            Vector3 h = c + Vector3.forward * size.z;
            Vector3 j = e + Vector3.forward * size.z;
            mesh.AddQuad(a, e, c, b, color, LandscapeMesh.Stone);
            mesh.AddQuad(g, h, j, f, color, LandscapeMesh.Stone);
            mesh.AddQuad(f, j, e, a, color, LandscapeMesh.Stone);
            mesh.AddQuad(b, c, h, g, color, LandscapeMesh.Stone);
            mesh.AddQuad(e, j, h, c, color, LandscapeMesh.Stone);
            mesh.AddQuad(a, b, g, f, color, LandscapeMesh.Stone);
        }

        private static int GetSide(int value)
        {
            if (value % 2 == 0)
            {
                return -1;
            }

            return 1;
        }

        private float KeepClearOfRoute(float x, float z, float width, float depth, int side)
        {
            const float FlightCorridor = 34f;
            float margin = width * 1.16f + FlightCorridor;
            float stretch = depth * 1.18f;
            for (int sample = -2; sample <= 2; sample++)
            {
                float edge = _layout.GetRoute(z + stretch * sample * 0.5f).x;
                if (side > 0)
                {
                    x = Mathf.Max(x, edge + margin);
                }
                else
                {
                    x = Mathf.Min(x, edge - margin);
                }
            }

            return x;
        }

        private float Sample(int index, int salt)
        {
            return _layout.Sample(_chunk * 157 + index, salt);
        }
    }
}
