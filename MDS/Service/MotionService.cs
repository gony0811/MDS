using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using EPLE.Device;
using EPLE.Service;
using MDS.Data;
using MDS.Data.Entity;
using MDS.Device.PMAC;
using MDS.Device.ACS;
using MDS.Device.ACS.Options;

namespace MDS.Service
{
    /// <summary>
    /// DB에서 로드한 장치-축 정보를 담는 구조체. 연결 전에도 사용 가능.
    /// </summary>
    public class MotionDeviceInfo
    {
        public int DeviceId { get; set; }
        public string DeviceName { get; set; } = "";
        public MotionDeviceType MotionDeviceType { get; set; }
        public string Ip { get; set; } = "";
        public int Port { get; set; }
        public List<Axis> Axes { get; set; } = new();
    }

    public class MotionService : IDeviceService
    {
        private readonly Dictionary<int, IMotionController> _controllers = new();
        private readonly Dictionary<int, IMotionHandler> _handlers = new();
        private readonly List<AxisStatus> _axisStatuses = new();
        private readonly List<MotionDeviceInfo> _deviceInfos = new();

        private CancellationTokenSource? _cts;
        private Task? _monitorTask;

        public bool IsRunning => _monitorTask != null && !_monitorTask.IsCompleted;
        public bool IsLoaded => _deviceInfos.Count > 0;

        public IReadOnlyDictionary<int, IMotionController> Controllers => _controllers;
        public IReadOnlyList<AxisStatus> AxisStatuses => _axisStatuses;

        /// <summary>
        /// DB에서 로드한 장치-축 정보. 연결 전에도 접근 가능.
        /// </summary>
        public IReadOnlyList<MotionDeviceInfo> DeviceInfos => _deviceInfos;

        private AppDbContext CreateDbContext()
        {
            var optionsBuilder = new DbContextOptionsBuilder<AppDbContext>();
            optionsBuilder.UseSqlite($"Data Source={AppDbContextFactory.GetDbPath()}");
            return new AppDbContext(optionsBuilder.Options);
        }

        /// <summary>
        /// DB에서 Device + MotionDeviceDetail + Axes 로드하여 DeviceInfos를 채웁니다.
        /// 연결 없이 호출 가능.
        /// </summary>
        public async Task LoadFromDatabaseAsync()
        {
            using var db = CreateDbContext();
            await db.Database.EnsureCreatedAsync();

            var devices = await db.Devices
                .Include(d => d.MotionDeviceDetail)
                    .ThenInclude(m => m.Axes)
                        .ThenInclude(a => a.Positions)
                .Where(d => d.IsEnabled && d.DeviceType == DeviceType.MotionController)
                .ToListAsync();

            _deviceInfos.Clear();

            foreach (var device in devices)
            {
                var detail = device.MotionDeviceDetail;
                if (detail == null) continue;

                _deviceInfos.Add(new MotionDeviceInfo
                {
                    DeviceId = device.Id,
                    DeviceName = device.Name,
                    MotionDeviceType = detail.MotionDeviceType,
                    Ip = detail.Ip,
                    Port = detail.Port,
                    Axes = detail.Axes.Where(a => a.IsEnabled).OrderBy(a => a.MotorNo).ToList()
                });
            }
        }

        /// <summary>
        /// DB를 다시 로드합니다.
        /// </summary>
        public async Task ReloadAsync()
        {
            await LoadFromDatabaseAsync();
        }

        /// <summary>
        /// 축 정보를 DB에 저장합니다 (위치, 속도 등 설정 변경 후 호출).
        /// </summary>
        public async Task SaveAxisAsync(Axis axis)
        {
            using var db = CreateDbContext();
            db.Axes.Update(axis);
            await db.SaveChangesAsync();
        }

        /// <summary>
        /// DeviceInfos에서 특정 장치의 축 목록을 반환합니다.
        /// </summary>
        public IReadOnlyList<Axis> GetAxes(int deviceId)
        {
            var info = _deviceInfos.FirstOrDefault(d => d.DeviceId == deviceId);
            return info?.Axes ?? new List<Axis>();
        }

        /// <summary>
        /// Position을 추가합니다.
        /// </summary>
        public async Task<MotionPosition> AddPositionAsync(int axisId, string name, double position, double speed)
        {
            var mp = new MotionPosition { AxisId = axisId, Name = name, Position = position, Speed = speed };
            using var db = CreateDbContext();
            db.MotionPositions.Add(mp);
            await db.SaveChangesAsync();

            var axis = _deviceInfos.SelectMany(d => d.Axes).FirstOrDefault(a => a.Id == axisId);
            axis?.Positions.Add(mp);

            return mp;
        }

        /// <summary>
        /// Position을 업데이트합니다.
        /// </summary>
        public async Task UpdatePositionAsync(MotionPosition mp)
        {
            using var db = CreateDbContext();
            db.MotionPositions.Update(mp);
            await db.SaveChangesAsync();
        }

        /// <summary>
        /// Position을 삭제합니다.
        /// </summary>
        public async Task DeletePositionAsync(MotionPosition mp)
        {
            using var db = CreateDbContext();
            var entity = await db.MotionPositions.FindAsync(mp.Id);
            if (entity != null)
            {
                db.MotionPositions.Remove(entity);
                await db.SaveChangesAsync();
            }

            var axis = _deviceInfos.SelectMany(d => d.Axes).FirstOrDefault(a => a.Id == mp.AxisId);
            axis?.Positions.Remove(mp);
        }

        /// <summary>
        /// DeviceInfos 기반으로 컨트롤러를 생성·연결합니다.
        /// LoadFromDatabaseAsync()가 먼저 호출되어야 합니다.
        /// </summary>
        public void ConnectAll()
        {
            foreach (var info in _deviceInfos)
            {
                try
                {
                    switch (info.MotionDeviceType)
                    {
                        case MotionDeviceType.PowerPmac:
                            ConnectPmac(info);
                            break;
                        case MotionDeviceType.ACS:
                            ConnectAcs(info);
                            break;
                    }
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"[MotionService] Failed to connect device '{info.DeviceName}': {ex.Message}");
                }
            }
        }

        private void ConnectPmac(MotionDeviceInfo info)
        {
            var controller = new PmacMotionController();
            controller.Init();

            var connectionString = string.IsNullOrWhiteSpace(info.Ip) ? "Simulator" : info.Ip;
            var connected = controller.Connect(connectionString);

            if (!connected) return;

            foreach (var axis in info.Axes)
            {
                controller.AddAxis(axis.MotorNo, axis.Name, axis.EncoderCountsPerUnit,
                    (uint)axis.HomingProgramNumber);
            }

            _controllers[info.DeviceId] = controller;
            _handlers[info.DeviceId] = controller;
        }

        private void ConnectAcs(MotionDeviceInfo info)
        {
            var controller = new AcsMotionController();
            controller.Init();

            var settings = new AcsSettings
            {
                AxisCount = info.Axes.Count,
                Simulation = string.IsNullOrWhiteSpace(info.Ip),
                Communication = string.IsNullOrWhiteSpace(info.Ip)
                    ? "Simulator"
                    : $"Ethernet,{info.Ip},{info.Port}",
                AxisParameters = info.Axes
                    .Select(a => new AcsAxisParameter
                    {
                        Name = a.Name,
                        UnitFactor = a.EncoderCountsPerUnit,
                        HomeBufferNumber = a.HomingProgramNumber,
                        SoftPositiveLimit = a.MaxPosition > 0 ? a.MaxPosition : null,
                        SoftNegativeLimit = a.MinPosition < 0 ? a.MinPosition : null
                    })
                    .ToList()
            };

            controller.ApplySettings(settings);

            var connectionString = settings.Communication;
            var connected = controller.Connect(connectionString);

            if (!connected) return;

            _controllers[info.DeviceId] = controller;
            _handlers[info.DeviceId] = controller;
        }

        public void DisconnectAll()
        {
            foreach (var handler in _handlers.Values)
            {
                try
                {
                    handler.Disconnect();
                    if (handler is IDisposable disposable)
                        disposable.Dispose();
                }
                catch { }
            }

            _controllers.Clear();
            _handlers.Clear();
            _axisStatuses.Clear();
        }

        public Task StartAsync(CancellationToken ct = default)
        {
            if (IsRunning) return Task.CompletedTask;

            _cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            _monitorTask = Task.Run(() => MonitorLoop(_cts.Token), _cts.Token);
            return Task.CompletedTask;
        }

        public async Task StopAsync(CancellationToken ct = default)
        {
            if (_cts == null) return;

            _cts.Cancel();

            if (_monitorTask != null)
            {
                try { await _monitorTask; }
                catch (OperationCanceledException) { }
            }

            _cts.Dispose();
            _cts = null;
            _monitorTask = null;
        }

        private async Task MonitorLoop(CancellationToken ct)
        {
            while (!ct.IsCancellationRequested)
            {
                try
                {
                    UpdateAllStatuses();
                    await Task.Delay(100, ct);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"[MotionService] Monitor error: {ex.Message}");
                }
            }
        }

        private void UpdateAllStatuses()
        {
            _axisStatuses.Clear();

            foreach (var kvp in _controllers)
            {
                var controller = kvp.Value;
                for (int i = 0; i < controller.AxisCount; i++)
                {
                    try
                    {
                        var status = controller.GetAxisStatus(i);
                        _axisStatuses.Add(status);
                    }
                    catch { }
                }
            }
        }

        public void Dispose()
        {
            StopAsync().GetAwaiter().GetResult();
            DisconnectAll();
        }
    }
}
