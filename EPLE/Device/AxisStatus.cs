namespace EPLE.Device
{
    public class AxisStatus
    {
        public int Index { get; set; }
        public string Name { get; set; } = string.Empty;
        public bool IsEnabled { get; set; }
        public bool IsBusy { get; set; }
        public bool IsHomeDone { get; set; }
        public bool IsInPosition { get; set; }
        public bool IsAlarm { get; set; }
        public bool IsPositiveLimit { get; set; }
        public bool IsNegativeLimit { get; set; }
        public double FeedbackPosition { get; set; }
        public double CommandPosition { get; set; }
        public double ActualVelocity { get; set; }
        public double FollowingError { get; set; }
    }
}
