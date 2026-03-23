namespace MDS.Device.ACS.Options
{
    public class AcsSettings
    {
        public int AxisCount { get; set; }
        public string Communication { get; set; } = "Simulator";
        public bool Simulation { get; set; } = true;
        public List<AcsAxisParameter> AxisParameters { get; set; } = new();
    }
}
