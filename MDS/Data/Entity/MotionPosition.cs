using System.ComponentModel.DataAnnotations;

namespace MDS.Data.Entity
{
    public class MotionPosition : EPLE.Base.Entity
    {
        [Required]
        public string Name { get; set; } = "";

        public double Speed { get; set; } = 0.0;

        public double Position { get; set; } = 0.0;

        public int AxisId { get; set; }

        public Axis? Axis { get; set; }
    }
}
