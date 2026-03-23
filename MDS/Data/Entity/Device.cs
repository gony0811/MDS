using System.ComponentModel.DataAnnotations;

namespace MDS.Data.Entity
{
    public class Device : EPLE.Base.Entity
    {
        [Required]
        public string Name { get; set; } = "";

        public DeviceType DeviceType { get; set; }

        public bool IsEnabled { get; set; } = true;

        public string? Description { get; set; }

        public MotionDeviceDetail? MotionDeviceDetail { get; set; }
    }
}
