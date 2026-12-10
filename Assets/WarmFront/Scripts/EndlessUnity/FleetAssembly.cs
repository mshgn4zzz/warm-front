namespace WarmFront.Endless.Unity
{
    public readonly struct FleetAssembly
    {
        public FleetAssembly(FleetPartAsset airframe, FleetPartAsset coating, FleetPartAsset wing, FleetPartAsset canopy)
        {
            Airframe = airframe;
            Coating = coating;
            Wing = wing;
            Canopy = canopy;
        }

        public FleetPartAsset Airframe { get; }
        public FleetPartAsset Coating { get; }
        public FleetPartAsset Wing { get; }
        public FleetPartAsset Canopy { get; }
    }
}
