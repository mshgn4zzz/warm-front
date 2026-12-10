using System;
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
            float clearRadius = _layout.GetGateClearRadius(gate);
            float rim = clearRadius + LandscapeLayout.GateRimWidth;
            Color dark = new Color32(16, 29, 34, 255);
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
            const int Segments = 56;
            Span<Vector3> circle = stackalloc Vector3[Segments];
            BuildCircle(circle, horizontal, vertical);
            _geometry.AddBeaconBand(center, circle, clearRadius, clearRadius + 0.30f, dark);
            _geometry.AddBeaconBand(center, circle, clearRadius + 0.30f, clearRadius + 0.60f, ivory);
            _geometry.AddBeaconBand(center, circle, clearRadius + 0.60f, rim - 0.34f, bright);
            _geometry.AddBeaconBand(center, circle, rim - 0.34f, rim, dark);

            Color brass = new Color32(255, 215, 143, 255);
            for (int index = 0; index < 4; index++)
            {
                Vector3 outward = GetRadial(horizontal, vertical, index, 4);
                Vector3 across = Vector3.Cross(normal, outward);
                AddChevron(center + outward * rim, outward, across, dark, brass);
            }

            _tokens.Add(new RouteToken(center, normal, clearRadius, true, first, _geometry.IndexCount - first));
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
            Color ink = new Color32(47, 33, 37, 255);
            Color rim = new Color32(240, 171, 75, 255);
            Color face = new Color32(255, 223, 141, 255);
            Color stamp = new Color32(113, 62, 41, 255);
            int first = _geometry.IndexCount;
            const int Sides = 28;
            Span<Vector3> circle = stackalloc Vector3[Sides];
            BuildCircle(circle, horizontal, vertical);
            _geometry.AddBeaconBand(center, circle, 2.34f, 2.59f, ink);
            _geometry.AddBeaconBand(center, circle, 1.97f, 2.34f, rim);
            _geometry.AddBeaconDisc(center, circle, 1.97f, face);

            AddCoinMark(center + normal * 0.045f, horizontal, vertical, stamp);
            AddCoinMark(center - normal * 0.045f, horizontal, vertical, stamp);
            _tokens.Add(new RouteToken(center, normal, 4.65f, false, first, _geometry.IndexCount - first));
        }

        private void AddCoinMark(Vector3 center, Vector3 across, Vector3 up, Color color)
        {
            Vector3 nose = center + up * 1.51f;
            Vector3 tail = center - up * 1.38f;
            Vector3 mid = center + up * 0.18f;
            _geometry.AddTwoSidedQuad(nose, mid + across * 0.24f, tail, mid - across * 0.24f,
                color, LandscapeMesh.Beacon);

            Vector3 wing = across * 1.45f;
            Vector3 tip = center - up * 0.46f;
            _geometry.AddTwoSidedQuad(mid + up * 0.32f, tip + wing, tip, tip - wing, color, LandscapeMesh.Beacon);

            Vector3 stabilizer = across * 0.56f;
            Vector3 fin = tail + up * 0.40f;
            _geometry.AddTwoSidedQuad(fin + up * 0.35f, fin + stabilizer, tail, fin - stabilizer,
                color, LandscapeMesh.Beacon);
        }

        private void AddChevron(Vector3 edge, Vector3 outward, Vector3 across, Color border, Color highlight)
        {
            Vector3 normal = Vector3.Cross(outward, across).normalized;
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 face = edge + normal * (side * 0.14f);
                Vector3 faceAcross = across * side;
                _geometry.AddQuad(face + outward * LandscapeLayout.GateMarkerHeight, face + faceAcross * 1.45f,
                    face - outward * 1.22f, face - faceAcross * 1.45f, border, LandscapeMesh.Beacon);

                Vector3 light = face + outward * 0.17f + normal * (side * 0.047f);
                _geometry.AddQuad(light + outward * 0.92f, light + faceAcross * 0.92f,
                    light - outward * 0.85f, light - faceAcross * 0.92f, highlight, LandscapeMesh.Beacon);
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

        private static void BuildCircle(Span<Vector3> circle, Vector3 horizontal, Vector3 vertical)
        {
            for (int index = 0; index < circle.Length; index++)
            {
                circle[index] = GetRadial(horizontal, vertical, index, circle.Length);
            }
        }

        private static Vector3 GetRadial(Vector3 horizontal, Vector3 vertical, int index, int count)
        {
            float angle = index * (2f * Mathf.PI / count);
            return horizontal * Mathf.Cos(angle) + vertical * Mathf.Sin(angle);
        }
    }
}
