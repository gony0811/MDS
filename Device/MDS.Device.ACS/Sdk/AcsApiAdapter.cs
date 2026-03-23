using System.Reflection;

namespace MDS.Device.ACS.Sdk
{
    /// <summary>
    /// Wraps ACS.SPiiPlusNET.Api via reflection for runtime loading.
    /// The ACS SDK DLL is not required at build time.
    /// </summary>
    internal class AcsApiAdapter : IAcsApi
    {
        private object? _api;
        private Type? _apiType;
        private bool _isConnected;

        public bool IsConnected => _isConnected;

        public AcsApiAdapter()
        {
            try
            {
                var assembly = Assembly.Load("ACS.SPiiPlusNET");
                _apiType = assembly.GetType("ACS.SPiiPlusNET.Api");
                _api = Activator.CreateInstance(_apiType!);
            }
            catch
            {
                throw new InvalidOperationException(
                    "ACS.SPiiPlusNET.dll not found. Install the ACS SDK or use Simulator mode.");
            }
        }

        public void OpenCommEthernet(string address, int port)
        {
            Invoke("OpenCommEthernet", address, port);
            _isConnected = true;
        }

        public void OpenCommSimulator()
        {
            Invoke("OpenCommSimulator");
            _isConnected = true;
        }

        public void CloseComm()
        {
            Invoke("CloseComm");
            _isConnected = false;
        }

        public void Enable(int axis) => Invoke("Enable", axis);
        public void Disable(int axis) => Invoke("Disable", axis);
        public void FaultClear(int axis) => Invoke("FaultClear", axis);

        public void ToPoint(int flags, int axis, double position)
            => Invoke("ToPoint", flags, axis, position);

        public void Jog(int flags, int axis, double velocity)
            => Invoke("Jog", flags, axis, velocity);

        public void Halt(int axis) => Invoke("Halt", axis);

        public void SetVelocity(int axis, double value) => Invoke("SetVelocity", axis, value);
        public void SetAcceleration(int axis, double value) => Invoke("SetAcceleration", axis, value);
        public void SetDeceleration(int axis, double value) => Invoke("SetDeceleration", axis, value);
        public void SetJerk(int axis, double value) => Invoke("SetJerk", axis, value);

        public double GetFPosition(int axis) => (double)Invoke("GetFPosition", axis)!;
        public double GetRPosition(int axis) => (double)Invoke("GetRPosition", axis)!;
        public double GetFVelocity(int axis) => (double)Invoke("GetFVelocity", axis)!;
        public double GetVelocity(int axis) => (double)Invoke("GetVelocity", axis)!;
        public void SetFPosition(int axis, double value) => Invoke("SetFPosition", axis, value);
        public void SetRPosition(int axis, double value) => Invoke("SetRPosition", axis, value);

        public int GetMotorState(int axis) => (int)Invoke("GetMotorState", axis)!;
        public int GetFault(int axis) => (int)Invoke("GetFault", axis)!;
        public int GetFaultMask(int axis) => (int)Invoke("GetFaultMask", axis)!;
        public void SetFaultMask(int axis, int mask) => Invoke("SetFaultMask", axis, mask);

        public void RunBuffer(int bufferIndex, string? label) => Invoke("RunBuffer", bufferIndex, label);
        public void StopBuffer(int bufferIndex) => Invoke("StopBuffer", bufferIndex);
        public void LoadBuffer(int bufferIndex, string code) => Invoke("LoadBuffer", bufferIndex, code);
        public void CompileBuffer(int bufferIndex) => Invoke("CompileBuffer", bufferIndex);

        public object ReadVariable(string name, int buffer, int rowFrom, int rowTo, int colFrom, int colTo)
            => Invoke("ReadVariable", name, buffer, rowFrom, rowTo, colFrom, colTo)!;

        public void WriteVariable(string name, object value, int buffer, int rowFrom, int rowTo, int colFrom, int colTo)
            => Invoke("WriteVariable", value, name, buffer, rowFrom, rowTo, colFrom, colTo);

        public void Command(string command) => Invoke("Command", command);

        public void Dispose()
        {
            if (_isConnected)
                CloseComm();
            (_api as IDisposable)?.Dispose();
        }

        private object? Invoke(string methodName, params object?[] args)
        {
            var method = _apiType?.GetMethod(methodName);
            if (method == null)
                throw new InvalidOperationException($"Method {methodName} not found in ACS API.");
            return method.Invoke(_api, args);
        }
    }
}
