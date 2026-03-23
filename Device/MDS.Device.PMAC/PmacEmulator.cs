using MDS.Device.PMAC.Native;

namespace MDS.Device.PMAC
{
    internal class PmacEmulator : IPmacNativeApi
    {
        private readonly Dictionary<int, EmulatedAxis> _axes = new();
        private readonly Timer _timer;
        private bool _connected;

        public bool IsConnected => _connected;

        public PmacEmulator()
        {
            _timer = new Timer(UpdateCallback, null, Timeout.Infinite, 10);
        }

        public bool Initialize(string ipAddress)
        {
            _connected = true;
            _timer.Change(0, 10);
            return true;
        }

        public void Release()
        {
            _connected = false;
            _timer.Change(Timeout.Infinite, Timeout.Infinite);
        }

        public void AddAxis(int index, string name)
        {
            _axes[index] = new EmulatedAxis { Index = index, Name = name };
        }

        public EmulatedAxis? GetAxis(int index) =>
            _axes.TryGetValue(index, out var axis) ? axis : null;

        public string SendCommand(string command)
        {
            if (!_connected) return string.Empty;

            // Parse motor status query: Motor[n].ActPos
            if (command.StartsWith("Motor["))
            {
                return HandleMotorQuery(command);
            }

            // Parse enable: #nJ/
            if (command.StartsWith("#") && command.Contains("J/"))
            {
                if (int.TryParse(command[1..command.IndexOf('J')], out var idx))
                    if (_axes.TryGetValue(idx, out var ax)) ax.IsEnabled = true;
                return string.Empty;
            }

            // Parse kill: #nK
            if (command.StartsWith("#") && command.EndsWith("K"))
            {
                if (int.TryParse(command[1..^1], out var idx))
                    if (_axes.TryGetValue(idx, out var ax))
                    {
                        ax.IsEnabled = false;
                        ax.Velocity = 0;
                    }
                return string.Empty;
            }

            // Parse move absolute: #nJ=pos
            if (command.Contains("J="))
            {
                var parts = command.Split("J=");
                if (parts.Length == 2 && int.TryParse(parts[0].TrimStart('#'), out var idx))
                    if (_axes.TryGetValue(idx, out var ax) && double.TryParse(parts[1], out var pos))
                    {
                        ax.TargetPosition = pos;
                        ax.IsBusy = true;
                        ax.Velocity = ax.SetVelocity > 0 ? ax.SetVelocity : 10.0;
                    }
                return string.Empty;
            }

            // Parse move relative: #nJ:dist
            if (command.Contains("J:"))
            {
                var parts = command.Split("J:");
                if (parts.Length == 2 && int.TryParse(parts[0].TrimStart('#'), out var idx))
                    if (_axes.TryGetValue(idx, out var ax) && double.TryParse(parts[1], out var dist))
                    {
                        ax.TargetPosition = ax.ActualPosition + dist;
                        ax.IsBusy = true;
                        ax.Velocity = ax.SetVelocity > 0 ? ax.SetVelocity : 10.0;
                    }
                return string.Empty;
            }

            // Parse jog: #nJ+ or #nJ-
            if (command.Contains("J+") || command.Contains("J-"))
            {
                var jogIdx = command.IndexOf('J');
                if (int.TryParse(command[1..jogIdx], out var idx))
                    if (_axes.TryGetValue(idx, out var ax))
                    {
                        var dir = command[jogIdx + 1] == '+' ? 1.0 : -1.0;
                        ax.Velocity = (ax.SetVelocity > 0 ? ax.SetVelocity : 10.0) * dir;
                        ax.IsBusy = true;
                        ax.IsJogging = true;
                    }
                return string.Empty;
            }

            // Parse ENABLE PLC (home)
            if (command.StartsWith("ENABLE PLC"))
            {
                // Simulate home completion after a short delay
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
                return string.Empty;
            }

            // Parse echo
            if (command.StartsWith("echo"))
            {
                return command.Replace("echo ", "");
            }

            return "0";
        }

        private string HandleMotorQuery(string command)
        {
            // Motor[n].ActPos, Motor[n].Status[0], etc.
            var bracketStart = command.IndexOf('[');
            var bracketEnd = command.IndexOf(']');
            if (bracketStart < 0 || bracketEnd < 0) return "0";

            if (!int.TryParse(command[(bracketStart + 1)..bracketEnd], out var idx))
                return "0";

            if (!_axes.TryGetValue(idx, out var axis))
                return "0";

            if (command.Contains("ActPos"))
                return axis.ActualPosition.ToString("F6");
            if (command.Contains("DesPos"))
                return axis.TargetPosition.ToString("F6");
            if (command.Contains("HomePos"))
                return "0.000000";
            if (command.Contains("HomeComplete"))
                return axis.IsHomeDone ? "1" : "0";
            if (command.Contains("Status[0]"))
            {
                uint status = 0;
                if (axis.IsEnabled) status |= 0x00001000;
                if (!axis.IsBusy) status |= 0x00002000;
                if (axis.IsInPosition) status |= 0x00000800;
                return $"0x{status:X8}";
            }

            return "0";
        }

        private void UpdateCallback(object? state)
        {
            foreach (var axis in _axes.Values)
            {
                if (!axis.IsBusy) continue;

                if (axis.IsJogging)
                {
                    axis.ActualPosition += axis.Velocity * 0.01;
                    continue;
                }

                var distance = axis.TargetPosition - axis.ActualPosition;
                var step = axis.Velocity * 0.01;

                if (Math.Abs(distance) <= Math.Abs(step))
                {
                    axis.ActualPosition = axis.TargetPosition;
                    axis.Velocity = 0;
                    axis.IsBusy = false;
                    axis.IsInPosition = true;
                }
                else
                {
                    axis.ActualPosition += Math.Sign(distance) * Math.Abs(step);
                    axis.IsInPosition = false;
                }
            }
        }

        internal class EmulatedAxis
        {
            public int Index { get; set; }
            public string Name { get; set; } = string.Empty;
            public bool IsEnabled { get; set; }
            public double ActualPosition { get; set; }
            public double TargetPosition { get; set; }
            public double Velocity { get; set; }
            public double SetVelocity { get; set; } = 10.0;
            public bool IsBusy { get; set; }
            public bool IsInPosition { get; set; } = true;
            public bool IsHomeDone { get; set; }
            public bool IsJogging { get; set; }
            public bool IsPositiveLimit { get; set; }
            public bool IsNegativeLimit { get; set; }
        }
    }
}
