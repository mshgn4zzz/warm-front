using UnityEngine;
using UnityEngine.Serialization;
using WarmFront.Domain.Endless;

namespace WarmFront.Endless.Unity
{
    [CreateAssetMenu(menuName = "Warm Front/Fleet part")]
    public class FleetPartAsset : ScriptableObject
    {
        [SerializeField] private string _id;
        [SerializeField] private PartSlot _slot;
        [SerializeField] private string _family;
        [SerializeField] private string _displayName;
        [SerializeField] private string _detail;
        [SerializeField] private string _advantage;
        [SerializeField] private string _tradeoff;
        [SerializeField] private Color32 _swatch = new Color32(100, 194, 215, 255);
        [SerializeField] [Min(0)] private int _price;
        [SerializeField] private FleetAward _award;
        [SerializeField] [Min(0.1f)] private float _mass = 1f;
        [SerializeField] [Min(0.1f)] private float _lift = 1f;
        [SerializeField] [Min(0.1f)] private float _drag = 1f;
        [SerializeField] [Min(0.1f)] private float _roll = 1f;
        [SerializeField] [Min(0.1f)] private float _pitch = 1f;
        [SerializeField] [Min(0.1f)] private float _fold = 1f;
        [FormerlySerializedAs("_yaw")] [SerializeField] [Min(0.1f)] private float _lateral = 1f;
        [SerializeField] [Min(0.1f)] private float _inertia = 1f;
        [SerializeField] [Min(0.1f)] private float _foldedDrag = 1f;
        [SerializeField] private GameObject _model;
        [SerializeField] private Material _paint;

        public string Id => NormalizeIdentifier(_id);
        public PartSlot Slot => _slot;
        public string Family => NormalizeIdentifier(_family);
        public string DisplayName => _displayName;
        public string Detail => _detail;
        public string Advantage => _advantage;
        public string Tradeoff => _tradeoff;
        public Color32 Swatch => _swatch;
        public int Price => _price;
        public FleetAward Award => _award;
        public GameObject Model => _model;
        public Material Paint => _paint;

        public void SetUp(string id, PartSlot slot, string family, string displayName, string detail,
            string advantage, string tradeoff, Color32 swatch, int price, FlightModifiers modifiers,
            GameObject model, Material paint, FleetAward award = FleetAward.None)
        {
            _id = id;
            _slot = slot;
            _family = family;
            _displayName = displayName;
            _detail = detail;
            _advantage = advantage;
            _tradeoff = tradeoff;
            _swatch = swatch;
            _price = price;
            _award = award;
            _mass = modifiers.Mass;
            _lift = modifiers.Lift;
            _drag = modifiers.Drag;
            _roll = modifiers.Roll;
            _pitch = modifiers.Pitch;
            _fold = modifiers.Fold;
            _lateral = modifiers.Lateral;
            _inertia = modifiers.Inertia;
            _foldedDrag = modifiers.FoldedDrag;
            _model = model;
            _paint = paint;
        }

        public FleetPart CreateDefinition()
        {
            FlightModifiers modifiers = new(_mass, _lift, _drag, _roll, _pitch, _fold,
                lateral: _lateral, inertia: _inertia, foldedDrag: _foldedDrag);
            return new FleetPart(Id, _slot, _price, modifiers, Family, _award);
        }

        private static string NormalizeIdentifier(string value)
        {
            if (value == null)
            {
                return string.Empty;
            }

            return value.Trim();
        }
    }
}
