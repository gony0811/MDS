using MDS.Device.ACS.Options;
using MDS.Device.ACS.Sdk;

namespace MDS.Device.ACS
{
    public enum SpeedMode
    {
        Jog,
        Maint,
        Run
    }

    public class AcsMotionItem
    {
        private readonly IAcsApi _api;
        private readonly AcsAxisParameter _param;
        private int _homeStep;
        private readonly System.Diagnostics.Stopwatch _homeTimeout = new();

        public int Index { get; }
        public string Name => _param.Name;
        public double UnitFactor => _param.UnitFactor;

        // Status
        public bool IsEnabled { get; internal set; }
        public bool IsBusy { get; internal set; }
        public bool IsInPosition { get; internal set; }
        public bool IsHomeDone { get; internal set; }
        public bool IsAlarm { get; internal set; }
        public bool IsPositiveLimit { get; internal set; }
        public bool IsNegativeLimit { get; internal set; }
        public double FeedbackPosition { get; internal set; }
        public double CommandPosition { get; internal set; }
        public double ActualVelocity { get; internal set; }
        public double FollowingError { get; internal set; }

        internal AcsMotionItem(IAcsApi api, int index, AcsAxisParameter param)
        {
            _api = api;
            Index = index;
            _param = param;
        }

        public void Enable()
        {
            _api.FaultClear(Index);
            _api.Enable(Index);
        }

        public void Disable()
        {
            _api.Disable(Index);
        }

        public void SetSpeed(SpeedMode mode)
        {
            switch (mode)
            {
                case SpeedMode.Jog:
                    SetSpeed(_param.JogVelocity, _param.JogAcceleration, _param.JogDeceleration);
                    break;
                case SpeedMode.Maint:
                    SetSpeed(_param.MaintVelocity, _param.MaintAcceleration, _param.MaintDeceleration);
                    break;
                case SpeedMode.Run:
                    SetSpeed(_param.RunVelocity, _param.RunAcceleration, _param.RunDeceleration);
                    break;
            }
        }

        public void SetSpeed(double velocity, double acceleration, double deceleration)
        {
            _api.SetVelocity(Index, velocity);
            _api.SetAcceleration(Index, acceleration);
            _api.SetDeceleration(Index, deceleration);
        }

        public void MoveAbs(double position)
        {
            if (!IsHomeDone) return;
            _api.ToPoint((int)AcsMotionFlags.None, Index, position);
        }

        public void MoveAbs(double position, double velocity, double acceleration, double deceleration)
        {
            if (!IsHomeDone) return;
            SetSpeed(velocity, acceleration, deceleration);
            _api.ToPoint((int)AcsMotionFlags.None, Index, position);
        }

        public void MoveRel(double distance)
        {
            _api.ToPoint((int)AcsMotionFlags.Relative, Index, distance);
        }

        public void MoveRel(double distance, double velocity, double acceleration, double deceleration)
        {
            SetSpeed(velocity, acceleration, deceleration);
            _api.ToPoint((int)AcsMotionFlags.Relative, Index, distance);
        }

        public void MoveJog(double velocity)
        {
            _api.Jog((int)AcsMotionFlags.None, Index, velocity);
        }

        public void MoveJog(double velocity, double acceleration, double deceleration)
        {
            SetSpeed(velocity, acceleration, deceleration);
            _api.Jog((int)AcsMotionFlags.None, Index, velocity);
        }

        public void Stop()
        {
            _api.Halt(Index);
        }

        public void StartHome()
        {
            if (_homeStep != 0) return;
            _homeStep = 1;
            _homeTimeout.Restart();
            IsHomeDone = false;
        }

        internal void ExecuteHoming()
        {
            if (_homeStep == 0) return;

            if (_homeTimeout.ElapsedMilliseconds > _param.HomeTimeout * 1000)
            {
                _homeStep = 0;
                _homeTimeout.Stop();
                return;
            }

            switch (_homeStep)
            {
                case 1: // Clear fault and reset limits
                    _api.FaultClear(Index);
                    ResetSoftLimits();
                    _homeStep = 2;
                    break;
                case 2: // Enable servo
                    _api.Enable(Index);
                    _homeStep = 3;
                    break;
                case 3: // Write home flag and run home buffer
                    _api.WriteVariable($"HomeFlag", 1, _param.HomeBufferNumber, 0, 0, 0, 0);
                    _api.RunBuffer(_param.HomeBufferNumber, null);
                    _homeStep = 4;
                    break;
                case 4: // Wait for home completion
                    var flag = _api.ReadVariable($"HomeFlag", _param.HomeBufferNumber, 0, 0, 0, 0);
                    if (Convert.ToInt32(flag) == 0 || Convert.ToInt32(flag) == 2)
                    {
                        _homeStep = 5;
                    }
                    break;
                case 5: // Apply home offset
                    if (_param.HomeOffset != 0)
                    {
                        _api.ToPoint((int)AcsMotionFlags.Relative, Index, _param.HomeOffset);
                    }
                    _homeStep = 6;
                    break;
                case 6: // Apply soft limits and complete
                    ApplySoftLimits();
                    IsHomeDone = true;
                    _homeStep = 0;
                    _homeTimeout.Stop();
                    break;
            }
        }

        internal void UpdateStatus()
        {
            try
            {
                var motorState = _api.GetMotorState(Index);
                IsEnabled = (motorState & 0x20) != 0; // ENABLED bit
                IsBusy = (motorState & 0x01) != 0;    // MOVING bit

                FeedbackPosition = _api.GetFPosition(Index);
                CommandPosition = _api.GetRPosition(Index);
                ActualVelocity = _api.GetFVelocity(Index);

                var fault = _api.GetFault(Index);
                IsAlarm = fault != 0;

                IsInPosition = !IsBusy && IsEnabled;
            }
            catch
            {
                // Ignore status read errors
            }
        }

        private void ResetSoftLimits()
        {
            try
            {
                _api.Command($"FDEF({Index}).#SLL=0");
                _api.Command($"FDEF({Index}).#SRL=0");
            }
            catch { }
        }

        private void ApplySoftLimits()
        {
            try
            {
                if (_param.SoftNegativeLimit.HasValue)
                {
                    _api.Command($"SLLIMIT({Index})={_param.SoftNegativeLimit.Value}");
                    _api.Command($"FDEF({Index}).#SLL=1");
                }
                if (_param.SoftPositiveLimit.HasValue)
                {
                    _api.Command($"SRLIMIT({Index})={_param.SoftPositiveLimit.Value}");
                    _api.Command($"FDEF({Index}).#SRL=1");
                }
            }
            catch { }
        }
    }
}
