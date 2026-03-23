using EPLE.Device;
using MDS.Device.PMAC.Native;

namespace MDS.Device.PMAC
{
    public class PmacMotionController : IMotionHandler, IMotionController
    {
        private IPmacNativeApi? _api;
        private PmacEmulator? _emulator;
        private readonly List<PmacMotionItem> _items = new();
        private Thread? _monitoringThread;
        private CancellationTokenSource? _cts;
        private DeviceStatus _status = DeviceStatus.Disconnected;
        private bool _simulationMode;

        public int AxisCount => _items.Count;
        public bool IsSimulationMode => _simulationMode;

        public PmacMotionItem this[int index] => _items[index];

        public void Init()
        {
            _status = DeviceStatus.Disconnected;
        }

        public bool Connect(string connectionString)
        {
            if (string.IsNullOrEmpty(connectionString) ||
                connectionString.StartsWith("Simulator", StringComparison.OrdinalIgnoreCase))
            {
                _simulationMode = true;
                _emulator = new PmacEmulator();
                _api = _emulator;
                _api.Initialize("127.0.0.1");
                _status = DeviceStatus.Simulating;
            }
            else
            {
                _simulationMode = false;
                var nativeApi = new PmacNativeApi();
                if (!nativeApi.Initialize(connectionString))
                {
                    _status = DeviceStatus.Error;
                    return false;
                }
                _api = nativeApi;
                _status = DeviceStatus.Connected;
            }

            StartMonitoring();
            return true;
        }

        public bool Disconnect()
        {
            StopMonitoring();
            _api?.Release();
            _api = null;
            _emulator = null;
            _items.Clear();
            _status = DeviceStatus.Disconnected;
            return true;
        }

        public bool Reset()
        {
            _api?.SendCommand("$$$");
            return true;
        }

        public DeviceStatus GetDeviceStatus() => _status;

        /// <summary>
        /// Add an axis configuration. Call after Init() and before Connect().
        /// </summary>
        public PmacMotionItem AddAxis(int motorIndex, string name, double encoderCountsPerUnit = 1000,
            uint homePlcNumber = 0, uint homeCompletePVar = 0, int homeTimeout = 600)
        {
            if (_api == null)
                throw new InvalidOperationException("Call Connect() first or set up axes after Connect().");

            var item = new PmacMotionItem(_api)
            {
                Index = motorIndex,
                Name = name,
                EncoderCountsPerUnit = encoderCountsPerUnit,
                HomePlcNumber = homePlcNumber,
                HomeCompletePVarNumber = homeCompletePVar,
                HomeTimeout = homeTimeout
            };
            _items.Add(item);

            if (_emulator != null)
                _emulator.AddAxis(motorIndex, name);

            return item;
        }

        #region IMotionController

        public void Enable(int axisIndex, bool enable) => GetItem(axisIndex).Enable(enable);
        public void Home(int axisIndex) => GetItem(axisIndex).StartHoming();
        public void Stop(int axisIndex) => GetItem(axisIndex).Stop();
        public void EStop(int axisIndex) => GetItem(axisIndex).EStop();

        public void EStopAll()
        {
            foreach (var item in _items) item.EStop();
        }

        public void MoveAbs(int axisIndex, double position) => GetItem(axisIndex).MoveAbs(position);

        public void MoveAbs(int axisIndex, double position, double velocity, double accelTime, double sCurveTime)
            => GetItem(axisIndex).MoveAbs(position, velocity, accelTime, sCurveTime);

        public void MoveRel(int axisIndex, double distance) => GetItem(axisIndex).MoveRel(distance);

        public void MoveRel(int axisIndex, double distance, double velocity, double accelTime, double sCurveTime)
            => GetItem(axisIndex).MoveRel(distance, velocity, accelTime, sCurveTime);

        public void MoveJog(int axisIndex, double velocity) => GetItem(axisIndex).MoveJog(velocity);
        public void JogStop(int axisIndex) => GetItem(axisIndex).JogStop();

        public void Apply2dMapCompensation(int axisIndex, double[] xMap, double[] yMap, double[] compensation)
        {
            if (_api == null) return;
            var item = GetItem(axisIndex);

            // PMAC CompTable configuration
            // CompTable[n].Ctrl = setup command
            // CompTable[n].Data[m] = compensation values
            _api.SendCommand($"CompTable[{item.Index}].Ctrl=$0");

            for (int i = 0; i < compensation.Length; i++)
            {
                var compCounts = compensation[i] * item.EncoderCountsPerUnit;
                _api.SendCommand($"CompTable[{item.Index}].Data[{i}]={compCounts}");
            }

            // Enable compensation table
            var numPoints = compensation.Length;
            _api.SendCommand($"CompTable[{item.Index}].Ctrl=$80000000+{numPoints}");
        }

        public bool IsHomeDone(int axisIndex) => GetItem(axisIndex).IsHomeDone;
        public bool IsInPosition(int axisIndex) => GetItem(axisIndex).IsInPosition;
        public bool IsBusy(int axisIndex) => GetItem(axisIndex).IsBusy;
        public bool IsEnabled(int axisIndex) => GetItem(axisIndex).IsEnabled;
        public double GetFeedbackPosition(int axisIndex) => GetItem(axisIndex).FeedbackPosition;
        public double GetActualVelocity(int axisIndex) => GetItem(axisIndex).ActualVelocity;

        public AxisStatus GetAxisStatus(int axisIndex)
        {
            var item = GetItem(axisIndex);
            return new AxisStatus
            {
                Index = item.Index,
                Name = item.Name,
                IsEnabled = item.IsEnabled,
                IsBusy = item.IsBusy,
                IsHomeDone = item.IsHomeDone,
                IsInPosition = item.IsInPosition,
                IsAlarm = item.IsAmpFault,
                IsPositiveLimit = item.IsPositiveLimit,
                IsNegativeLimit = item.IsNegativeLimit,
                FeedbackPosition = item.FeedbackPosition,
                CommandPosition = item.CommandPosition,
                ActualVelocity = item.ActualVelocity,
                FollowingError = item.FollowingError
            };
        }

        #endregion

        public void Dispose()
        {
            Disconnect();
            GC.SuppressFinalize(this);
        }

        private PmacMotionItem GetItem(int axisIndex)
        {
            var item = _items.FirstOrDefault(i => i.Index == axisIndex)
                ?? throw new ArgumentException($"Axis {axisIndex} not found.");
            return item;
        }

        private void StartMonitoring()
        {
            _cts = new CancellationTokenSource();
            _monitoringThread = new Thread(MonitoringLoop)
            {
                IsBackground = true,
                Name = "PMAC-Monitor"
            };
            _monitoringThread.Start();
        }

        private void StopMonitoring()
        {
            _cts?.Cancel();
            _monitoringThread?.Join(3000);
            _cts?.Dispose();
            _cts = null;
        }

        private void MonitoringLoop()
        {
            while (_cts != null && !_cts.IsCancellationRequested)
            {
                try
                {
                    if (_api?.IsConnected == true)
                    {
                        UpdateMotorStatus();
                        foreach (var item in _items)
                            item.ExecuteHoming();
                    }
                    Thread.Sleep(5);
                }
                catch
                {
                    // Continue monitoring even on errors
                }
            }
        }

        private void UpdateMotorStatus()
        {
            foreach (var item in _items)
            {
                var statusStr = _api!.SendCommand($"Motor[{item.Index}].Status[0]");
                var actPosStr = _api.SendCommand($"Motor[{item.Index}].ActPos");
                var desPosStr = _api.SendCommand($"Motor[{item.Index}].DesPos");
                item.UpdateStatus(statusStr, actPosStr, desPosStr);
            }
        }
    }
}
