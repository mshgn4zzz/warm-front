using UnityEngine;

namespace WarmFront.EndlessWorld
{
    public partial class LandscapeGeometry
    {
        private const int GroundColumns = 40;
        private const int GroundRows = 18;
        private const int RockSides = 8;
        private const float PassDepth = 18f;
        private const float JambRecess = 0.6f;
        private const float JambDepth = PassDepth - JambRecess * 2f;

        private readonly LandscapeLayout _layout;
        private readonly int _chunk;
        private readonly FlightBiome _biome;
        private readonly float _start;
        private readonly Vector3[,] _ground = new Vector3[GroundColumns + 1, GroundRows + 1];
        private readonly Vector3[] _baseRing = new Vector3[RockSides];
        private readonly Vector3[] _middle = new Vector3[RockSides];
        private readonly Vector3[] _shoulder = new Vector3[RockSides];
        private readonly Vector3[] _crown = new Vector3[RockSides];

        public LandscapeGeometry(LandscapeLayout layout, int chunk)
        {
            _layout = layout;
            _chunk = chunk;
            _start = chunk * LandscapeLayout.ChunkLength;
            _biome = layout.GetBiome(chunk);
        }

        public static Mesh CreateOcean()
        {
            const float SeaWidth = 3500f;
            Color sea = new Color32(11, 144, 178, 255);
            LandscapeMesh water = new LandscapeMesh();
            water.AddQuad(new Vector3(-SeaWidth, 0f, -SeaWidth), new Vector3(-SeaWidth, 0f, SeaWidth),
                new Vector3(SeaWidth, 0f, SeaWidth), new Vector3(SeaWidth, 0f, -SeaWidth), sea, LandscapeMesh.Water);
            return water.CreateMesh("Open ocean");
        }

        public void BuildSolid(LandscapeMesh land)
        {
            AddGround(land);
            if (_layout.HasWindFarm(_chunk))
            {
                AddTurbineTowers(land);
            }

            _biome.Populate(this, land);
            if (_chunk >= 0 && (_chunk + 1) % LandscapeLayout.ChunksPerRegion == 0)
            {
                AddPostalStation(land);
            }
        }

        public float ReadSurface(float x, float z)
        {
            float u = Mathf.InverseLerp(-LandscapeLayout.GroundHalfWidth, LandscapeLayout.GroundHalfWidth, x);
            float v = Mathf.Clamp01((z - _start) / LandscapeLayout.ChunkLength);
            int column = Mathf.Min(Mathf.FloorToInt(u * GroundColumns), GroundColumns - 1);
            int row = Mathf.Min(Mathf.FloorToInt(v * GroundRows), GroundRows - 1);
            float across = u * GroundColumns - column;
            float along = v * GroundRows - row;
            float a = _ground[column, row].y;
            float c = _ground[column + 1, row + 1].y;
            float height;
            if (along > across)
            {
                float b = _ground[column, row + 1].y;
                height = a + along * (b - a) + across * (c - b);
            }
            else
            {
                float d = _ground[column + 1, row].y;
                height = a + across * (d - a) + along * (c - d);
            }

            return Mathf.Max(0f, height);
        }

        public void BuildClouds(LandscapeMesh sky, WeatherMesh particles)
        {
            for (int cloud = 0; cloud < 7; cloud++)
            {
                float x = Mathf.Lerp(-570f, 570f, Sample(cloud, 191));
                float y = Mathf.Lerp(175f, 310f, Sample(cloud, 203));
                float z = _start + Mathf.Lerp(16f, 430f, Sample(cloud, 211));
                float width = Mathf.Lerp(20f, 84f, Sample(cloud, 223));
                AddCloud(sky, new Vector3(x, y, z), width, cloud);
            }

            _biome.PopulateSky(this, sky, particles);
        }

        public void BuildBalloon(LandscapeMesh draft, int index)
        {
            Color linen = new Color32(249, 216, 131, 255);
            Color vermilion = new Color32(242, 65, 53, 255);
            if (Sample(index, 1178) > 0.54f)
            {
                vermilion = new Color32(61, 87, 190, 255);
                linen = new Color32(137, 253, 213, 255);
            }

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
            for (int row = 0; row <= GroundRows; row++)
            {
                float z = _start + LandscapeLayout.ChunkLength * row / GroundRows;
                float center = _layout.GetRoute(z).x;
                for (int column = 0; column <= GroundColumns; column++)
                {
                    float x = Mathf.Lerp(-LandscapeLayout.GroundHalfWidth, LandscapeLayout.GroundHalfWidth,
                        (float)column / GroundColumns);
                    _ground[column, row] = new Vector3(x, _layout.GetHeight(x, z, center), z);
                }
            }

            for (int row = 0; row < GroundRows; row++)
            {
                for (int column = 0; column < GroundColumns; column++)
                {
                    Vector3 a = _ground[column, row];
                    Vector3 b = _ground[column, row + 1];
                    Vector3 c = _ground[column + 1, row + 1];
                    Vector3 d = _ground[column + 1, row];
                    Color color = GetGroundColor((a + b + c + d) * 0.25f, column, row);
                    land.AddTriangle(a, b, c, color, LandscapeMesh.Stone);
                    land.AddTriangle(a, c, d, color * 0.96f, LandscapeMesh.Stone);
                }
            }
        }

        private Color GetGroundColor(Vector3 position, int column, int row)
        {
            float sample = _layout.Sample(Mathf.FloorToInt(position.z * 0.021f), column / 3 + 102);
            float patch = _layout.Sample(_chunk * 9 + row / 3, 300 + column / 2);
            return _layout.ReadGroundColor(position, _chunk, sample, patch);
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
                Color high = new Color32(240, 97, 63, 255);
                Color crown = new Color32(255, 182, 84, 255);
                if (rock % 3 == 2)
                {
                    low = new Color32(53, 104, 111, 255);
                    high = new Color32(39, 174, 154, 255);
                    crown = new Color32(183, 210, 156, 255);
                }

                AddRock(land, center, new Vector3(width, height, depth), low, high, crown, rock);
            }
        }

        private void AddArch(LandscapeMesh land)
        {
            int anchor = _chunk * LandscapeLayout.AnchorsPerChunk + 1;
            Vector3 position = _layout.GetRouteAnchor(anchor);
            float clearance = Mathf.Lerp(35f, 44f, _layout.Sample(anchor, 809));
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

            Vector3 upper = new Vector3(position.x, position.y + clearance + 4f, position.z + 7f);
            AddRock(land, upper, new Vector3(pillarOffset + 14f, 39f, 36f), higher, cap, cap, 87);
        }

        private void AddFaultPass(LandscapeMesh land)
        {
            const float WallWidth = 11f;
            const float CeilingHeight = 14.5f;
            Vector3 center = _layout.GetFaultPass(_chunk);
            Color basalt = new Color32(98, 70, 96, 255);
            Color strata = new Color32(191, 102, 80, 255);
            Color copper = new Color32(238, 150, 88, 255);
            float wallSpan = WallWidth + LandscapeLayout.FaultHalfWidth * 2f;
            float roofWidth = wallSpan + WallWidth - 2f * JambRecess;

            for (int side = -1; side <= 1; side += 2)
            {
                float x = center.x + side * (LandscapeLayout.FaultHalfWidth + WallWidth * 0.5f);
                float bottom = _layout.GetHeight(x, center.z) - 13f;
                float top = center.y + CeilingHeight + 4f;
                Vector3 wall = new Vector3(x, (top + bottom) * 0.5f, center.z);
                AddBox(land, wall, new Vector3(WallWidth, top - bottom, JambDepth), basalt);

                Vector3 shoulder = new Vector3(x + side * 4f, bottom, center.z + 2f);
                AddRock(land, shoulder, new Vector3(7.4f, top - bottom + 7f, 16.5f),
                    basalt, strata, copper, 124 + side);
                AddFaultPaint(land, center, side);
            }

            Vector3 roof = center + Vector3.up * (CeilingHeight + 4.9f);
            AddBox(land, roof, new Vector3(roofWidth, 9.8f, PassDepth), strata);
            AddRock(land, roof, new Vector3(wallSpan * 0.65f, 18f, 15f), strata, copper, copper, 127);
            Vector3 floor = center - Vector3.up * 15.9f;
            AddBox(land, floor, new Vector3(wallSpan, 2.8f, PassDepth), strata);
        }

        private static void AddFaultPaint(LandscapeMesh land, Vector3 center, int side)
        {
            const float PaintOffset = 0.08f;
            const float StripeInset = 0.45f;
            Color ivory = new Color32(255, 246, 192, 255);
            Color amber = new Color32(255, 155, 44, 255);
            float x = side * (LandscapeLayout.FaultHalfWidth + StripeInset);
            Vector3 jamb = center + new Vector3(x, -12.9f, -JambDepth * 0.5f - PaintOffset);
            Vector3 stripe = Vector3.right * (side * 1.65f);
            for (int band = 0; band < 5; band++)
            {
                Vector3 foot = jamb + Vector3.up * (band * 5.3f);
                Vector3 top = foot + Vector3.up * 4.55f;
                Color ink = amber;
                if (band % 2 == 0)
                {
                    ink = ivory;
                }

                land.AddTwoSidedQuad(foot, top, top + stripe, foot + stripe, ink, LandscapeMesh.Beacon);
            }

            Vector3 corner = center + new Vector3(x, 15.2f, -PassDepth * 0.5f - PaintOffset);
            Vector3 lintel = corner - Vector3.right * (side * 6.1f);
            Vector3 rise = Vector3.up * 1.4f;
            land.AddTwoSidedQuad(corner + stripe, lintel, lintel + rise, corner + stripe + rise,
                ivory, LandscapeMesh.Beacon);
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
            Vector3 station = GetLightStation();
            for (int island = 0; island < 9; island++)
            {
                float z = _start + Mathf.Lerp(36f, 423f, Sample(island, 507));
                float route = _layout.GetRoute(z).x;
                float x = route + Mathf.Lerp(86f, 465f, Sample(island, 508)) * GetSide(island);
                float width = Mathf.Lerp(22f, 77f, Sample(island, 509));
                float depth = Mathf.Lerp(25f, 65f, Sample(island, 521));
                float height = Mathf.Lerp(32f, 160f, Sample(island, 523));
                int side = GetSide(island);
                x = KeepClearOfRoute(x, z, width, depth, side);
                float berth = width * 1.21f + 34f;
                if (Mathf.Abs(z - station.z) < depth * 1.21f + 32f && Mathf.Abs(x - station.x) < berth)
                {
                    x = station.x + side * berth;
                }

                Vector3 root = new Vector3(x, -6f, z);
                AddRock(land, root, new Vector3(width, height, depth), new Color32(242, 192, 109, 255),
                    new Color32(64, 144, 122, 255), new Color32(140, 212, 67, 255), island + 91);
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
                    light, crest, 98 + slot + lobe, LandscapeMesh.Vapor);
            }
        }

        private void AddRock(LandscapeMesh draft, Vector3 start, Vector3 size, Color low, Color high, Color top,
            int index, float surface = LandscapeMesh.Stone)
        {
            int first = draft.VertexCount;
            Vector3 shift = new Vector3((Sample(index, 717) - 0.5f) * size.x * 0.67f, 0f,
                (Sample(index, 724) - 0.5f) * size.z * 0.62f);
            float yaw = Sample(index, 729) * 0.58f;
            for (int segment = 0; segment < RockSides; segment++)
            {
                float theta = segment * (2f * Mathf.PI / RockSides) + yaw;
                float energy = Mathf.Lerp(0.77f, 1.12f, Sample(index * RockSides + segment, 731));
                Vector3 radial = new Vector3(Mathf.Cos(theta) * size.x * energy, 0f,
                    Mathf.Sin(theta) * size.z * energy);
                _baseRing[segment] = start + radial;
                _middle[segment] = start + radial * 0.89f + shift * 0.34f + Vector3.up * size.y * 0.38f;
                _shoulder[segment] = start + radial * 0.72f + shift * 0.72f + Vector3.up * size.y * 0.76f;
                _crown[segment] = start + radial * 0.49f + shift + Vector3.up * size.y * 0.96f;
            }

            Vector3 upper = start + shift + Vector3.up * size.y;
            for (int segment = 0; segment < RockSides; segment++)
            {
                int next = (segment + 1) % RockSides;
                Color seams = Color.Lerp(low, high, 0.24f + 0.20f * Sample(index * 9 + segment, 683));
                draft.AddQuad(_baseRing[segment], _middle[segment], _middle[next], _baseRing[next], seams, surface);
                draft.AddQuad(_middle[segment], _shoulder[segment], _shoulder[next], _middle[next], high, surface);
                draft.AddQuad(_shoulder[segment], _crown[segment], _crown[next], _shoulder[next], top * 0.94f, surface);
                draft.AddTriangle(_crown[segment], upper, _crown[next], top, surface);
                draft.AddTriangle(_baseRing[segment], _baseRing[next], start, low, surface);
            }

            draft.MarkObstacle(first, surface);
        }

        private static void AddBox(LandscapeMesh mesh, Vector3 center, Vector3 size, Color color,
            float surface = LandscapeMesh.Stone)
        {
            int first = mesh.VertexCount;
            Vector3 d = size * 0.5f;
            Vector3 a = center + new Vector3(-d.x, -d.y, -d.z);
            Vector3 b = center + new Vector3(d.x, -d.y, -d.z);
            Vector3 c = center + new Vector3(d.x, d.y, -d.z);
            Vector3 e = center + new Vector3(-d.x, d.y, -d.z);
            Vector3 f = a + Vector3.forward * size.z;
            Vector3 g = b + Vector3.forward * size.z;
            Vector3 h = c + Vector3.forward * size.z;
            Vector3 j = e + Vector3.forward * size.z;
            mesh.AddQuad(a, e, c, b, color, surface);
            mesh.AddQuad(g, h, j, f, color, surface);
            mesh.AddQuad(f, j, e, a, color, surface);
            mesh.AddQuad(b, c, h, g, color, surface);
            mesh.AddQuad(e, j, h, c, color, surface);
            mesh.AddQuad(a, b, g, f, color, surface);

            mesh.MarkObstacle(first, surface);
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

            return _layout.ReserveFault(x, z, width * 1.21f, stretch, side);
        }

        private float Sample(int index, int salt)
        {
            return _layout.Sample(_chunk * 157 + index, salt);
        }
    }
}
