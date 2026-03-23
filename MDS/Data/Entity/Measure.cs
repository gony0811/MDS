using System.Runtime.Serialization;
using EPLE.Base;

namespace MDS.Data.Entity
{
    public enum MeasureResult
    {
        [EnumMember(Value = "NONE")]
        NONE,
        [EnumMember(Value = "OK")]
        OK,
        [EnumMember(Value = "NG")]
        NG
    }

    public class Measure : EPLE.Base.Entity
    {
        public Measure()
        {

        }

        public string Name { get; set; }
        public int XPos { get; set; }
        public int YPos { get; set; }
        public bool IsMeasurePoint { get; set; }
        public double ErrorX { get; set; }
        public double ErrorY { get; set; }

        public MeasureResult MeasureResult { get; set; }

        public string MeasureResultString
        {
            get => MeasureResult.ToString();
            set => MeasureResult = (MeasureResult)Enum.Parse(typeof(MeasureResult), value);
        }

        public DateTime UpdateTime { get; set; }
    }
}
