namespace MDS.Device.ACS.Options
{
    public class AcsAxisParameter
    {
        public string Name { get; set; } = string.Empty;
        public int HomeBufferNumber { get; set; }
        public double HomeSearchVelocity { get; set; }
        public double HomeOffset { get; set; }
        public int HomeTimeout { get; set; } = 600;
        public int HomeCompleteCheckNumber { get; set; }

        // Jog speed preset
        public double JogVelocity { get; set; } = 1.0;
        public double JogAcceleration { get; set; } = 10.0;
        public double JogDeceleration { get; set; } = 10.0;

        // Maintenance speed preset
        public double MaintVelocity { get; set; } = 100.0;
        public double MaintAcceleration { get; set; } = 100.0;
        public double MaintDeceleration { get; set; } = 100.0;

        // Run speed preset
        public double RunVelocity { get; set; } = 50.0;
        public double RunAcceleration { get; set; } = 500.0;
        public double RunDeceleration { get; set; } = 500.0;

        // Unit conversion: 1 user unit = UnitFactor encoder counts
        public double UnitFactor { get; set; } = 1000.0;

        // Soft limits
        public double? SoftPositiveLimit { get; set; }
        public double? SoftNegativeLimit { get; set; }
    }
}
