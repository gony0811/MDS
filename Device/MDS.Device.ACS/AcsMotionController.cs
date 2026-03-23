using System.Text.Json;
using EPLE.Device;
using MDS.Device.ACS.Options;
using MDS.Device.ACS.Sdk;

namespace MDS.Device.ACS
{
    public class AcsMotionController : IMotionHandler, IMotionController
    {
        private IAcsApi? _api;
        private AcsEmulator? _emulator;
        private readonly List<AcsMotionItem> _items = new();
        private Thread? _monitoringThread;
        private CancellationTokenSource? _cts;
        private DeviceStatus _status = DeviceStatus.Disconnected;
        private bool _simulationMode;
        private AcsSettings? _settings;

        public int AxisCount => _items.Count;
        public bool IsSimulationMode => _simulationMode;
        public AcsSettings? Settings => _settings;

        public AcsMotionItem this[int index] => _items[index];

        public void Init()
        {
            _status = DeviceStatus.Disconnected;
        }

        /// <summary>
        /// Load settings from a JSON file.
        /// </summary>
        public void LoadSettings(string jsonFilePath)
        {
            var json = File.ReadAllText(jsonFilePath);
            var root = JsonSerializer.Deserialize<Dictionary<string, AcsSettings>>(json,
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            _settings = root?.Values.FirstOrDefault();
        }

        /// <summary>
        /// Apply settings directly.
        /// </summary>
        public void ApplySettings(AcsSettings settings)
        {
            _settings = settings;
        }

        public bool Connect(string connectionString)
        {
            if (string.IsNullOrEmpty(connectionString) ||
                connectionString.StartsWith("Simulator", StringComparison.OrdinalIgnoreCase))
            {
                _simulationMode = true;
                _emulator = new AcsEmulator();
                _api = _emulator;
                _api.OpenCommSimulator();
                _status = DeviceStatus.Simulating;
            }
            else
            {
                // Parse "Ethernet,address,port" format
                _simulationMode = false;
                var parts = connectionString.Split(',');
                if (parts.Length >= 3 && parts[0].Equals("Ethernet", StringComparison.OrdinalIgnoreCase))
                {
                    try
                    {
                        var adapter = new AcsApiAdapter();
                        adapter.OpenCommEthernet(parts[1].Trim(), int.Parse(parts[2].Trim()));
                        _api = adapter;
                        _status = DeviceStatus.Connected;
                    }
                    catch
                    {
                        _status = DeviceStatus.Error;
                        return false;
                    }
                }
                else
                {
                    _status = DeviceStatus.Error;
                    return false;
                }
            }

            // Create axis items from settings
            if (_settings != null)
            {
                for (int i = 0; i < _settings.AxisParameters.Count; i++)
                {
                    var param = _settings.AxisParameters[i];
                    var item = new AcsMotionItem(_api, i, param);
                    _items.Add(item);
                    _emulator?.AddAxis(i);
                }
            }

            StartMonitoring();
            return true;
        }

        public bool Disconnect()
        {
            StopMonitoring();
            _api?.CloseComm();
            _api?.Dispose();
            _api = null;
            _emulator = null;
            _items.Clear();
            _status = DeviceStatus.Disconnected;
            return true;
        }

        public bool Reset()
        {
            foreach (var item in _items)
            {
                if (_api != null) _api.FaultClear(item.Index);
            }
            return true;
        }

        public DeviceStatus GetDeviceStatus() => _status;

        #region IMotionController

        public void Enable(int axisIndex, bool enable)
        {
            var item = GetItem(axisIndex);
            if (enable) item.Enable();
            else item.Disable();
        }

        public void Home(int axisIndex) => GetItem(axisIndex).StartHome();
        public void Stop(int axisIndex) => GetItem(axisIndex).Stop();
        public void EStop(int axisIndex) => GetItem(axisIndex).Stop();

        public void EStopAll()
        {
            foreach (var item in _items) item.Stop();
        }

        public void MoveAbs(int axisIndex, double position) => GetItem(axisIndex).MoveAbs(position);

        public void MoveAbs(int axisIndex, double position, double velocity, double accelTime, double sCurveTime)
            => GetItem(axisIndex).MoveAbs(position, velocity, accelTime, accelTime);

        public void MoveRel(int axisIndex, double distance) => GetItem(axisIndex).MoveRel(distance);

        public void MoveRel(int axisIndex, double distance, double velocity, double accelTime, double sCurveTime)
            => GetItem(axisIndex).MoveRel(distance, velocity, accelTime, accelTime);

        public void MoveJog(int axisIndex, double velocity) => GetItem(axisIndex).MoveJog(velocity);
        public void JogStop(int axisIndex) => GetItem(axisIndex).Stop();

        public void Apply2dMapCompensation(int axisIndex, double[] xMap, double[] yMap, double[] compensation)
        {
            if (_api == null) return;
            var item = GetItem(axisIndex);

            // ACS 2D MAP compensation via ACSPL+ commands
            // Load compensation data into ACSPL+ global array and apply MAP2D
            for (int i = 0; i < compensation.Length; i++)
            {
                _api.WriteVariable("GLOBAL.CompData", compensation[i],
                    -1, i, i, 0, 0);
            }

            // Configure and enable 2D compensation map
            _api.Command($"MAP2DSET {item.Index},{compensation.Length}");
            _api.Command($"MAP2DON {item.Index}");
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
                IsAlarm = item.IsAlarm,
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

        private AcsMotionItem GetItem(int axisIndex)
        {
            if (axisIndex < 0 || axisIndex >= _items.Count)
                throw new ArgumentException($"Axis {axisIndex} not found.");
            return _items[axisIndex];
        }

        private void StartMonitoring()
        {
            _cts = new CancellationTokenSource();
            _monitoringThread = new Thread(MonitoringLoop)
            {
                IsBackground = true,
                Name = "ACS-Monitor"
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
                        foreach (var item in _items)
                        {
                            item.UpdateStatus();
                            item.ExecuteHoming();
                        }
                    }
                    Thread.Sleep(20);
                }
                catch
                {
                    // Continue monitoring
                }
            }
        }
    }
}
