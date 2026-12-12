using System.Collections.Generic;
using UnityEngine;

namespace WarmFront.Editor
{
    public class AirframeDraft
    {
        public AirframeDraft(string name, float tail, Material coat, Material trim)
        {
            if (string.IsNullOrWhiteSpace(name) || coat == null || trim == null)
            {
                throw new System.ArgumentException("A fuselage requires its name, paint and trim.");
            }

            Name = name;
            Root = new GameObject(name + " airframe").transform;
            Tail = tail;
            Coat = coat;
            Trim = trim;
        }

        public string Name { get; }
        public Transform Root { get; }
        public float Tail { get; }
        public Material Coat { get; }
        public Material Trim { get; }
        public List<MeshRenderer> Panels { get; } = new List<MeshRenderer>();
    }
}
