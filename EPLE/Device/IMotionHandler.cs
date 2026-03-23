namespace EPLE.Device
{
    public interface IMotionHandler : IDisposable
    {
        bool Connect(string connectionString);
        bool Disconnect();
        void Init();
        bool Reset();
        DeviceStatus GetDeviceStatus();
        bool IsSimulationMode { get; }
    }
}
