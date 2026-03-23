using System.Net;
using System.Runtime.InteropServices;
using System.Text;

namespace MDS.Device.PMAC.Native
{
    internal class PmacNativeApi : IPmacNativeApi
    {
        private const int MaxResponseLength = 10240;
        private uint _deviceId = 0xFFFFFFFF;
        private bool _isConnected;

        public bool IsConnected => _isConnected;

        #region P/Invoke - 64bit

        [DllImport("PowerPmac64.dll", EntryPoint = "DTKPowerPmacOpen")]
        private static extern uint DTKPowerPmacOpen64(uint dwIPAddress, uint uMode);

        [DllImport("PowerPmac64.dll", EntryPoint = "DTKPowerPmacClose")]
        private static extern uint DTKPowerPmacClose64(uint uDeviceID);

        [DllImport("PowerPmac64.dll", EntryPoint = "DTKConnect")]
        private static extern uint DTKConnect64(uint uDeviceID);

        [DllImport("PowerPmac64.dll", EntryPoint = "DTKDisconnect")]
        private static extern uint DTKDisconnect64(uint uDeviceID);

        [DllImport("PowerPmac64.dll", EntryPoint = "DTKIsConnected")]
        private static extern uint DTKIsConnected64(uint uDeviceID, out int pbConnected);

        [DllImport("PowerPmac64.dll", EntryPoint = "DTKGetResponseA")]
        private static extern uint DTKGetResponseA64(uint uDeviceID, byte[] lpCommand, byte[] lpResponse, int nLength);

        [DllImport("PowerPmac64.dll", EntryPoint = "DTKSendCommandA")]
        private static extern uint DTKSendCommandA64(uint uDeviceID, byte[] lpCommand);

        #endregion

        #region P/Invoke - 32bit

        [DllImport("PowerPmac32.dll", EntryPoint = "DTKPowerPmacOpen")]
        private static extern uint DTKPowerPmacOpen32(uint dwIPAddress, uint uMode);

        [DllImport("PowerPmac32.dll", EntryPoint = "DTKPowerPmacClose")]
        private static extern uint DTKPowerPmacClose32(uint uDeviceID);

        [DllImport("PowerPmac32.dll", EntryPoint = "DTKConnect")]
        private static extern uint DTKConnect32(uint uDeviceID);

        [DllImport("PowerPmac32.dll", EntryPoint = "DTKDisconnect")]
        private static extern uint DTKDisconnect32(uint uDeviceID);

        [DllImport("PowerPmac32.dll", EntryPoint = "DTKIsConnected")]
        private static extern uint DTKIsConnected32(uint uDeviceID, out int pbConnected);

        [DllImport("PowerPmac32.dll", EntryPoint = "DTKGetResponseA")]
        private static extern uint DTKGetResponseA32(uint uDeviceID, byte[] lpCommand, byte[] lpResponse, int nLength);

        [DllImport("PowerPmac32.dll", EntryPoint = "DTKSendCommandA")]
        private static extern uint DTKSendCommandA32(uint uDeviceID, byte[] lpCommand);

        #endregion

        public bool Initialize(string ipAddress)
        {
            try
            {
                var ip = IPAddress.Parse(ipAddress);
                var ipBytes = ip.GetAddressBytes();
                uint dwIp = BitConverter.ToUInt32(ipBytes, 0);

                _deviceId = Environment.Is64BitProcess
                    ? DTKPowerPmacOpen64(dwIp, (uint)DtkModeType.DM_GPASCII)
                    : DTKPowerPmacOpen32(dwIp, (uint)DtkModeType.DM_GPASCII);

                var status = Environment.Is64BitProcess
                    ? DTKConnect64(_deviceId)
                    : DTKConnect32(_deviceId);

                if ((DtkStatus)status != DtkStatus.DS_Ok)
                    return false;

                // Verify connection
                var response = SendCommand("echo 3");
                _isConnected = response.Contains("3");
                return _isConnected;
            }
            catch
            {
                _isConnected = false;
                return false;
            }
        }

        public void Release()
        {
            if (_deviceId != 0xFFFFFFFF)
            {
                if (Environment.Is64BitProcess)
                    DTKPowerPmacClose64(_deviceId);
                else
                    DTKPowerPmacClose32(_deviceId);

                _deviceId = 0xFFFFFFFF;
                _isConnected = false;
            }
        }

        public string SendCommand(string command)
        {
            if (_deviceId == 0xFFFFFFFF) return string.Empty;

            var encoding = Encoding.GetEncoding(51949); // EUC-KR
            var cmdBytes = encoding.GetBytes(command + "\r");
            var responseBytes = new byte[MaxResponseLength];

            var status = Environment.Is64BitProcess
                ? DTKGetResponseA64(_deviceId, cmdBytes, responseBytes, MaxResponseLength)
                : DTKGetResponseA32(_deviceId, cmdBytes, responseBytes, MaxResponseLength);

            if ((DtkStatus)status != DtkStatus.DS_Ok)
                return string.Empty;

            var response = encoding.GetString(responseBytes).TrimEnd('\0');
            var crIndex = response.IndexOf('\r');
            return crIndex >= 0 ? response[..crIndex] : response;
        }
    }
}
