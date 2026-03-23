namespace MDS.Device.ACS.Sdk
{
    internal interface IAcsApi : IDisposable
    {
        bool IsConnected { get; }

        // Connection
        void OpenCommEthernet(string address, int port);
        void OpenCommSimulator();
        void CloseComm();

        // Servo control
        void Enable(int axis);
        void Disable(int axis);
        void FaultClear(int axis);

        // Motion commands
        void ToPoint(int flags, int axis, double position);
        void Jog(int flags, int axis, double velocity);
        void Halt(int axis);

        // Speed parameters
        void SetVelocity(int axis, double value);
        void SetAcceleration(int axis, double value);
        void SetDeceleration(int axis, double value);
        void SetJerk(int axis, double value);

        // Position
        double GetFPosition(int axis);
        double GetRPosition(int axis);
        double GetFVelocity(int axis);
        double GetVelocity(int axis);
        void SetFPosition(int axis, double value);
        void SetRPosition(int axis, double value);

        // Status
        int GetMotorState(int axis);
        int GetFault(int axis);
        int GetFaultMask(int axis);
        void SetFaultMask(int axis, int mask);

        // Program buffer
        void RunBuffer(int bufferIndex, string? label);
        void StopBuffer(int bufferIndex);
        void LoadBuffer(int bufferIndex, string code);
        void CompileBuffer(int bufferIndex);

        // Variables
        object ReadVariable(string name, int buffer, int rowFrom, int rowTo, int colFrom, int colTo);
        void WriteVariable(string name, object value, int buffer, int rowFrom, int rowTo, int colFrom, int colTo);

        // Direct command
        void Command(string command);
    }

    [Flags]
    internal enum AcsMotionFlags
    {
        None = 0,
        Relative = 0x00000002,
        Wait = 0x00000008,
    }
}
