using System.Collections.Generic;
using UnityEngine;

namespace WarmFront.EndlessWorld
{
    public class LandscapePickups
    {
        public const float DepthPadding = 24f;

        private readonly LandscapeLayout _layout;
        private readonly LandscapeMesh _geometry = new LandscapeMesh();
        private readonly List<RouteToken> _tokens = new List<RouteToken>(32);
        private readonly List<int> _visibleIndices = new List<int>();
        private ulong _collected;

        public LandscapePickups(LandscapeLayout layout, int chunk, ulong collected)
        {
            _layout = layout;
            _collected = collected;
            int first = chunk * LandscapeLayout.GatesPerChunk;
            for (int gate = first; gate < first + LandscapeLayout.GatesPerChunk; gate++)
            {
                AddGate(gate);
                AddCoinTrail(gate);
                if (gate != 0 && _layout.Sample(gate, 827) > 0.67f)
                {
                    AddCoinBranch(gate);
                }
            }

            if (LandscapeLayout.GetBiome(chunk) == FlightBiome.Mountains)
            {
                AddFaultTrail(chunk);
            }

            Mesh = _geometry.CreateMesh("Navigation rings and stamps");
            Mesh.MarkDynamic();
            if (_collected != 0)
            {
                UpdateVisibleIndices();
            }
        }

        public Mesh Mesh { get; }
        public ulong Collected => _collected;

        public bool Collect(Vector3 start, Vector3 end, out int coins, out int gates)
        {
            coins = 0;
            gates = 0;
            for (int index = 0; index < _tokens.Count; index++)
            {
                ulong mask = 1UL << index;
                if ((_collected & mask) != 0 || _tokens[index].Contains(start, end) == false)
                {
                    continue;
                }

                _collected |= mask;
                if (_tokens[index].IsGate)
                {
                    gates++;
                }
                else
                {
                    coins++;
                }
            }

            if (coins == 0 && gates == 0)
            {
                return false;
            }

            UpdateVisibleIndices();
            return true;
        }

        public void ReadGuide(Vector3 position, Vector3 forward, ref float best, ref Vector3 guide)
        {
            for (int index = 0; index < _tokens.Count; index++)
            {
                RouteToken token = _tokens[index];
                if (token.IsGate == false || (_collected & (1UL << index)) != 0)
                {
                    continue;
                }

                Vector3 offset = token.Center - position;
                float alignment = Vector3.Dot(forward, offset.normalized);
                if (alignment < 0.13f)
                {
                    continue;
                }

                float score = offset.sqrMagnitude * Mathf.Lerp(1.65f, 1f, alignment);
                if (score < best)
                {
                    best = score;
                    guide = token.Center;
                }
            }
        }

        private void AddGate(int gate)
        {
            Vector3 center = _layout.GetGate(gate);
            Vector3 normal = _layout.GetRouteDirection(center.z);
            GetAxes(normal, out Vector3 horizontal, out Vector3 vertical);
            float outerRadius = Mathf.Lerp(14f, 21f, _layout.Sample(gate, 809));
            if (gate == 0)
            {
                outerRadius = 21f;
            }

            Color dark = new Color32(17, 36, 76, 255);
            Color ivory = new Color32(255, 254, 211, 255);
            Color bright = new Color32(83, 255, 222, 255);
            switch (LandscapeLayout.GetBiome(LandscapeLayout.GetChunk(center.z)))
            {
                case FlightBiome.Fields:
                    bright = new Color32(255, 135, 174, 255);
                    break;

                case FlightBiome.Ocean:
                    bright = new Color32(255, 164, 87, 255);
                    break;
            }

            int first = _geometry.IndexCount;
            const int Segments = 44;
            for (int segment = 0; segment < Segments; segment++)
            {
                Vector3 edge = GetRadial(horizontal, vertical, segment, Segments);
                Vector3 next = GetRadial(horizontal, vertical, segment + 1, Segments);
                AddRingBand(center, edge, next, outerRadius, outerRadius + 0.92f, dark);
                AddRingBand(center, edge, next, outerRadius - 2.45f, outerRadius, bright);
                AddRingBand(center, edge, next, outerRadius - 3.28f, outerRadius - 2.45f, ivory);
                AddRingBand(center, edge, next, outerRadius - 3.82f, outerRadius - 3.28f, dark);
            }

            for (int index = 0; index < 4; index++)
            {
                Vector3 outward = GetRadial(horizontal, vertical, index, 4);
                Vector3 across = Vector3.Cross(normal, outward);
                Vector3 edge = center + outward * outerRadius;
                AddChevron(edge, outward, across, dark, ivory);
            }

            _tokens.Add(new RouteToken(center, normal, outerRadius - 3.2f, true, first, _geometry.IndexCount - first));
        }

        private void AddCoinTrail(int gate)
        {
            Vector3 center = _layout.GetGate(gate);
            float offset = Mathf.Lerp(7f, 11f, _layout.Sample(gate, 821));
            for (int coin = 0; coin < 4; coin++)
            {
                float z = center.z - 10f - offset * coin;
                AddCoin(_layout.GetRoute(z), _layout.GetRouteDirection(z));
            }
        }

        private void AddCoinBranch(int gate)
        {
            Vector3 center = _layout.GetGate(gate);
            float side = Mathf.Sign(_layout.Sample(gate, 823) - 0.5f);
            float breadth = Mathf.Lerp(36f, 68f, _layout.Sample(gate, 829)) * side;
            float climb = Mathf.Lerp(-43f, 34f, _layout.Sample(gate, 839));
            for (int coin = 0; coin < 7; coin++)
            {
                float z = center.z - 83f + coin * 11f;
                Vector3 position = _layout.GetRoute(z);
                float arch = Mathf.Sin(coin / 7f * Mathf.PI);
                position.x += breadth * arch;
                position.y = Mathf.Max(position.y + climb * arch, _layout.GetHeight(position.x, z) + 10f);
                AddCoin(position, _layout.GetRouteDirection(z));
            }
        }

        private void AddFaultTrail(int chunk)
        {
            Vector3 pass = _layout.GetFaultPass(chunk);
            Vector3 entrance = _layout.GetRoute(pass.z - 81f);
            for (int index = 0; index < 7; index++)
            {
                float t = Mathf.SmoothStep(0f, 1f, (index + 1) / 5f);
                Vector3 position = Vector3.Lerp(entrance, pass, t);
                position.z = pass.z - 69f + index * 14f;
                AddCoin(position, Vector3.forward);
            }
        }

        private void AddCoin(Vector3 center, Vector3 normal)
        {
            GetAxes(normal, out Vector3 horizontal, out Vector3 vertical);
            Color dark = new Color32(109, 55, 34, 255);
            Color gold = new Color32(255, 191, 55, 255);
            Color face = new Color32(255, 227, 125, 255);
            Color shade = new Color32(172, 91, 40, 255);
            int first = _geometry.IndexCount;
            const int Sides = 8;
            for (int side = 0; side < Sides; side++)
            {
                Vector3 radial = GetRadial(horizontal, vertical, side, Sides);
                Vector3 next = GetRadial(horizontal, vertical, side + 1, Sides);
                AddRingBand(center, radial, next, 2.22f, 2.60f, dark);
                AddRingBand(center, radial, next, 1.73f, 2.22f, gold);
                Vector3 a = center + radial * 1.73f;
                Vector3 b = center + next * 1.73f;
                _geometry.AddTriangle(center, a, b, face, LandscapeMesh.Beacon);
                _geometry.AddTriangle(center, b, a, face, LandscapeMesh.Beacon);
            }

            AddCoinMark(center + normal * 0.03f, horizontal, vertical, shade);
            AddCoinMark(center - normal * 0.03f, horizontal, vertical, shade);
            _tokens.Add(new RouteToken(center, normal, 4.65f, false, first, _geometry.IndexCount - first));
        }

        private void AddCoinMark(Vector3 center, Vector3 across, Vector3 up, Color color)
        {
            _geometry.AddTwoSidedQuad(center + up * 1.43f, center + across * 0.61f, center - up * 1.43f,
                center - across * 0.61f, color, LandscapeMesh.Beacon);
        }

        private void AddRingBand(Vector3 center, Vector3 a, Vector3 b, float inner, float outer, Color color)
        {
            _geometry.AddTwoSidedQuad(center + a * inner, center + a * outer, center + b * outer,
                center + b * inner, color, LandscapeMesh.Beacon);
        }

        private void AddChevron(Vector3 edge, Vector3 outward, Vector3 across, Color border, Color highlight)
        {
            Vector3 normal = Vector3.Cross(outward, across).normalized;
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 face = edge + normal * (side * 0.14f);
                Vector3 faceAcross = across * side;
                _geometry.AddQuad(face + outward * 4.7f, face + faceAcross * 3.15f,
                    face - outward * 2.8f, face - faceAcross * 3.15f, border, LandscapeMesh.Beacon);

                Vector3 light = face + outward * 0.50f + normal * (side * 0.047f);
                _geometry.AddQuad(light + outward * 2.8f, light + faceAcross * 1.85f,
                    light - outward * 2.65f, light - faceAcross * 1.85f, highlight, LandscapeMesh.Beacon);
            }
        }

        private void UpdateVisibleIndices()
        {
            _visibleIndices.Clear();
            for (int index = 0; index < _tokens.Count; index++)
            {
                if ((_collected & (1UL << index)) == 0)
                {
                    RouteToken token = _tokens[index];
                    _geometry.CopyIndexRange(token.FirstIndex, token.IndexCount, _visibleIndices);
                }
            }

            Mesh.SetTriangles(_visibleIndices, 0, false);
        }

        private static void GetAxes(Vector3 normal, out Vector3 horizontal, out Vector3 vertical)
        {
            horizontal = Vector3.Cross(Vector3.up, normal).normalized;
            vertical = Vector3.Cross(normal, horizontal);
        }

        private static Vector3 GetRadial(Vector3 horizontal, Vector3 vertical, int index, int count)
        {
            float angle = index * (2f * Mathf.PI / count);
            return horizontal * Mathf.Cos(angle) + vertical * Mathf.Sin(angle);
        }
    }
}
