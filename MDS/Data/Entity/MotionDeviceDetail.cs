using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace MDS.Data.Entity
{
    public class MotionDeviceDetail
    {
        [Key]
        [ForeignKey(nameof(Device))]
        public int DeviceId { get; set; }

        [MaxLength(50)]
        public string Ip { get; set; } = "";

        public int Port { get; set; }

        public MotionDeviceType MotionDeviceType { get; set; }

        public Device? Device { get; set; }

        public ICollection<Axis> Axes { get; set; } = new List<Axis>();
    }
}
