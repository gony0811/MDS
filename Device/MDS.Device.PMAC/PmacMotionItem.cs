using MDS.Device.PMAC.Native;

namespace MDS.Device.PMAC
{
    public class PmacMotionItem
    {
        private readonly IPmacNativeApi _api;
        private int _homeStep;
        private readonly System.Diagnostics.Stopwatch _homeTimeout = new();

        public int Index { get; set; }
        public string Name { get; set; } = string.Empty;
        public double EncoderCountsPerUnit { get; set; } = 1000.0;
        public HomeExecutionMode HomeExecutionMode { get; set; } = HomeExecutionMode.PLC;
        public uint HomePlcNumber { get; set; }
        public uint HomeCompletePVarNumber { get; set; }
        public int HomeTimeout { get; set; } = 600;

        // Status properties
        public double FeedbackPosition { get; internal set; }
        public double CommandPosition { get; internal set; }
        public double ActualVelocity { get; internal set; }
        public double FollowingError { get; internal set; }
        public bool IsEnabled { get; internal set; }
        public bool IsBusy { get; internal set; }
        public bool IsInPosition { get; internal set; }
        public bool IsHomeDone { get; internal set; }
        public bool IsAmpFault { get; internal set; }
        public bool IsPositiveLimit { get; internal set; }
        public bool IsNegativeLimit { get; internal set; }
        public bool IsMotionDone { get; internal set; }

        internal PmacMotionItem(IPmacNativeApi api)
        {
            _api = api;
        }

        public void Enable(bool enable)
        {
            if (enable)
                _api.SendCommand($"#{Index}J/");
            else
            {
                _api.SendCommand($"#{Index}K");
                IsHomeDone = false;
            }
        }

        public void MoveAbs(double position)
        {
            if (!IsHomeDone) return;
            var counts = position * EncoderCountsPerUnit;
            _api.SendCommand($"#{Index}J={counts}");
        }

        public void MoveAbs(double position, double velocity, double accelTime, double sCurveTime)
        {
            if (!IsHomeDone) return;
            SetMotionParameters(velocity, accelTime, sCurveTime);
            var counts = position * EncoderCountsPerUnit;
            _api.SendCommand($"#{Index}J={counts}");
        }

        public void MoveRel(double distance)
        {
            var counts = distance * EncoderCountsPerUnit;
            _api.SendCommand($"#{Index}J:{counts}");
        }

        public void MoveRel(double distance, double velocity, double accelTime, double sCurveTime)
        {
            SetMotionParameters(velocity, accelTime, sCurveTime);
            var counts = distance * EncoderCountsPerUnit;
            _api.SendCommand($"#{Index}J:{counts}");
        }

        public void MoveJog(double velocity)
        {
            var velCounts = Math.Abs(velocity) * EncoderCountsPerUnit / 1000.0;
            var direction = velocity >= 0 ? "+" : "-";
            _api.SendCommand($"I{Index}22={velCounts} #{Index}J{direction}");
        }

        public void JogStop()
        {
            _api.SendCommand($"#{Index}J/");
        }

        public void Stop()
        {
            _api.SendCommand($"#{Index}J/");
        }

        public void EStop()
        {
            _api.SendCommand($"#{Index}J/");
        }

        public void StartHoming()
        {
            if (_homeStep != 0) return;
            _homeStep = 1;
            _homeTimeout.Restart();
        }

        internal void ExecuteHoming()
        {
            if (_homeStep == 0) return;

            if (_homeTimeout.ElapsedMilliseconds > HomeTimeout * 1000)
            {
                _homeStep = 0;
                _homeTimeout.Stop();
                return;
            }

            switch (_homeStep)
            {
                case 1:
                    _api.SendCommand($"ENABLE PLC {HomePlcNumber}");
                    _homeStep = 2;
                    break;
                case 2:
                    if (CheckHomeDoneFlag())
                        _homeStep = 3;
                    break;
                case 3:
                    IsHomeDone = true;
                    _homeStep = 0;
                    _homeTimeout.Stop();
                    break;
            }
        }

        public void SetSoftPositiveLimit(double value)
        {
            var counts = value * EncoderCountsPerUnit;
            _api.SendCommand($"I{Index}13={counts}");
        }

        public void SetSoftNegativeLimit(double value)
        {
            var counts = value * EncoderCountsPerUnit;
            _api.SendCommand($"I{Index}14={counts}");
        }

        internal void UpdateStatus(string statusHex, string actPosStr, string desPosStr)
        {
            if (uint.TryParse(statusHex.Replace("0x", "").Replace("$", ""),
                    System.Globalization.NumberStyles.HexNumber, null, out var status))
            {
                IsEnabled = (status & 0x00001000) != 0;
                IsAmpFault = (status & 0x00100000) != 0;
                IsPositiveLimit = (status & 0x10000000) != 0;
                IsNegativeLimit = (status & 0x20000000) != 0;
                IsMotionDone = (status & 0x00004000) != 0;
                IsBusy = (status & 0x00002000) == 0;
                IsInPosition = (status & 0x00000800) != 0;
            }

            if (double.TryParse(actPosStr, out var actPos))
                FeedbackPosition = actPos / EncoderCountsPerUnit;

            if (double.TryParse(desPosStr, out var desPos))
                CommandPosition = desPos / EncoderCountsPerUnit;
        }

        private void SetMotionParameters(double velocity, double accelTime, double sCurveTime)
        {
            var velCounts = velocity * EncoderCountsPerUnit / 1000.0;
            _api.SendCommand($"I{Index}22={velCounts}");
            _api.SendCommand($"I{Index}20={accelTime}");
            _api.SendCommand($"I{Index}21={sCurveTime}");
        }

        private bool CheckHomeDoneFlag()
        {
            var response = _api.SendCommand($"P{HomeCompletePVarNumber}");
            if (double.TryParse(response, out var val))
                return val > 0;
            return false;
        }
    }
}
