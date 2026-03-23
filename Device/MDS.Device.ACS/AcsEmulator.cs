using MDS.Device.ACS.Sdk;

namespace MDS.Device.ACS
{
    internal class AcsEmulator : IAcsApi
    {
        private bool _connected;
        private readonly Dictionary<int, EmulatedAxis> _axes = new();
        private readonly Timer _timer;

        public bool IsConnected => _connected;

        public AcsEmulator()
        {
            _timer = new Timer(UpdateCallback, null, Timeout.Infinite, 10);
        }

        internal void AddAxis(int index)
        {
            _axes[index] = new EmulatedAxis { Index = index };
        }

        public void OpenCommEthernet(string address, int port)
        {
            _connected = true;
            _timer.Change(0, 10);
        }

        public void OpenCommSimulator()
        {
            _connected = true;
            _timer.Change(0, 10);
        }

        public void CloseComm()
        {
            _connected = false;
            _timer.Change(Timeout.Infinite, Timeout.Infinite);
        }

        public void Enable(int axis)
        {
            if (_axes.TryGetValue(axis, out var ax)) ax.IsEnabled = true;
        }

        public void Disable(int axis)
        {
            if (_axes.TryGetValue(axis, out var ax))
            {
                ax.IsEnabled = false;
                ax.Velocity = 0;
            }
        }

        public void FaultClear(int axis)
        {
            if (_axes.TryGetValue(axis, out var ax)) ax.IsAlarm = false;
        }

        public void ToPoint(int flags, int axis, double position)
        {
            if (!_axes.TryGetValue(axis, out var ax)) return;
            bool relative = (flags & (int)AcsMotionFlags.Relative) != 0;
            ax.TargetPosition = relative ? ax.ActualPosition + position : position;
            ax.IsBusy = true;
            ax.IsJogging = false;
            ax.Velocity = ax.SetVelocity > 0 ? ax.SetVelocity : 10.0;
        }

        public void Jog(int flags, int axis, double velocity)
        {
            if (!_axes.TryGetValue(axis, out var ax)) return;
            ax.Velocity = velocity;
            ax.IsBusy = true;
            ax.IsJogging = true;
        }

        public void Halt(int axis)
        {
            if (!_axes.TryGetValue(axis, out var ax)) return;
            ax.Velocity = 0;
            ax.IsBusy = false;
            ax.IsJogging = false;
        }

        public void SetVelocity(int axis, double value)
        {
            if (_axes.TryGetValue(axis, out var ax)) ax.SetVelocity = value;
        }

        public void SetAcceleration(int axis, double value) { }
        public void SetDeceleration(int axis, double value) { }
        public void SetJerk(int axis, double value) { }

        public double GetFPosition(int axis) =>
            _axes.TryGetValue(axis, out var ax) ? ax.ActualPosition : 0;

        public double GetRPosition(int axis) =>
            _axes.TryGetValue(axis, out var ax) ? ax.TargetPosition : 0;

        public double GetFVelocity(int axis) =>
            _axes.TryGetValue(axis, out var ax) ? ax.Velocity : 0;

        public double GetVelocity(int axis) =>
            _axes.TryGetValue(axis, out var ax) ? ax.SetVelocity : 0;

        public void SetFPosition(int axis, double value)
        {
            if (_axes.TryGetValue(axis, out var ax)) ax.ActualPosition = value;
        }

        public void SetRPosition(int axis, double value)
        {
            if (_axes.TryGetValue(axis, out var ax)) ax.TargetPosition = value;
        }

        // Motor state bits: bit0=Moving, bit5=Enabled
        public int GetMotorState(int axis)
        {
            if (!_axes.TryGetValue(axis, out var ax)) return 0;
            int state = 0;
            if (ax.IsBusy) state |= 0x01;
            if (ax.IsEnabled) state |= 0x20;
            return state;
        }

        public int GetFault(int axis) =>
            _axes.TryGetValue(axis, out var ax) && ax.IsAlarm ? 1 : 0;

        public int GetFaultMask(int axis) => 0;
        public void SetFaultMask(int axis, int mask) { }

        public void RunBuffer(int bufferIndex, string? label)
        {
            // Simulate home completion
            Task.Run(async () =>
            {
                await Task.Delay(500);
                foreach (var ax in _axes.Values)
                {
                    ax.IsHomeDone = true;
                    ax.ActualPosition = 0;
                    ax.TargetPosition = 0;
                }
            });
        }

        public void StopBuffer(int bufferIndex) { }
        public void LoadBuffer(int bufferIndex, string code) { }
        public void CompileBuffer(int bufferIndex) { }

        public object ReadVariable(string name, int buffer, int rowFrom, int rowTo, int colFrom, int colTo)
        {
            // Return home done flag for home check variables
            return 1;
        }

        public void WriteVariable(string name, object value, int buffer, int rowFrom, int rowTo, int colFrom, int colTo) { }

        public void Command(string command) { }

        public void Dispose()
        {
            _timer.Dispose();
            _connected = false;
        }

        private void UpdateCallback(object? state)
        {
            foreach (var ax in _axes.Values)
            {
                if (!ax.IsBusy) continue;

                if (ax.IsJogging)
                {
                    ax.ActualPosition += ax.Velocity * 0.01;
                    continue;
                }

                var distance = ax.TargetPosition - ax.ActualPosition;
                var step = ax.Velocity * 0.01;

                if (Math.Abs(distance) <= Math.Abs(step))
                {
                    ax.ActualPosition = ax.TargetPosition;
                    ax.Velocity = 0;
                    ax.IsBusy = false;
                    ax.IsInPosition = true;
                }
                else
                {
                    ax.ActualPosition += Math.Sign(distance) * Math.Abs(step);
                    ax.IsInPosition = false;
                }
            }
        }

        internal EmulatedAxis? GetAxis(int index) =>
            _axes.TryGetValue(index, out var ax) ? ax : null;

        internal class EmulatedAxis
        {
            public int Index { get; set; }
            public bool IsEnabled { get; set; }
            public double ActualPosition { get; set; }
            public double TargetPosition { get; set; }
            public double Velocity { get; set; }
            public double SetVelocity { get; set; } = 10.0;
            public bool IsBusy { get; set; }
            public bool IsInPosition { get; set; } = true;
            public bool IsHomeDone { get; set; }
            public bool IsJogging { get; set; }
            public bool IsAlarm { get; set; }
        }
    }
}
