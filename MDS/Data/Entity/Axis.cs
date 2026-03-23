using System.ComponentModel.DataAnnotations;

namespace MDS.Data.Entity
{
    public class Axis : EPLE.Base.Entity
    {
        [Required]
        public string Name { get; set; } = "";

        public int MotorNo { get; set; }

        public UnitType Unit { get; set; }

        public bool IsEnabled { get; set; } = true;

        public double MinSpeed { get; set; } = 1;

        public double MaxSpeed { get; set; } = 100;

        public double MinPosition { get; set; }

        public double MaxPosition { get; set; }

        public double EncoderCountsPerUnit { get; set; } = 1.0;

        public int HomingProgramNumber { get; set; }

        public int ParentDeviceId { get; set; }

        public MotionDeviceDetail? ParentDevice { get; set; }

        public ICollection<MotionPosition> Positions { get; set; } = new List<MotionPosition>();
    }
}
