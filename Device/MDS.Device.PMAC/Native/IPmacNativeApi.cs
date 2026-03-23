namespace MDS.Device.PMAC.Native
{
    internal interface IPmacNativeApi
    {
        bool Initialize(string ipAddress);
        void Release();
        bool IsConnected { get; }
        string SendCommand(string command);
    }
}
