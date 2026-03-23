using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows.Threading;
using EPLE.Device;
using MDS.Data.Entity;
using MDS.Service;
using Telerik.Windows.Controls;

namespace MDS.UI.ViewModel
{
    public class AxisItemViewModel : ViewModelBase
    {
        public int DeviceId { get; set; }
        public int AxisIndex { get; set; }
        public string DeviceName { get; set; } = "";
        public MDS.Data.Entity.Axis AxisEntity { get; set; }

        private AxisStatus _status = new();
        public AxisStatus Status
        {
            get => _status;
            set { _status = value; RaisePropertyChanged(nameof(Status)); }
        }

        public IMotionController Controller { get; set; }
        public bool IsConnected => Controller != null;

        public string DisplayName => $"{DeviceName} - {AxisEntity?.Name ?? $"Axis {AxisIndex}"}";
    }

    public class MotionPageViewModel : ViewModelBase, IDisposable
    {
        private readonly DeviceConnectionService _connectionService;
        private readonly DispatcherTimer _timer;

        public ObservableCollection<AxisItemViewModel> AxisList { get; } = new();
        public ObservableCollection<MotionPosition> PositionList { get; } = new();

        private AxisItemViewModel _selectedAxis;
        public AxisItemViewModel SelectedAxis
        {
            get => _selectedAxis;
            set
            {
                if (_selectedAxis != value)
                {
                    _selectedAxis = value;
                    RaisePropertyChanged(nameof(SelectedAxis));
                    RaisePropertyChanged(nameof(HasSelectedAxis));
                    RefreshPositionList();
                }
            }
        }

        private MotionPosition _selectedPosition;
        public MotionPosition SelectedPosition
        {
            get => _selectedPosition;
            set { _selectedPosition = value; RaisePropertyChanged(nameof(SelectedPosition)); }
        }

        public bool HasSelectedAxis => _selectedAxis != null;

        private double _jogSpeed = 10.0;
        public double JogSpeed
        {
            get => _jogSpeed;
            set { _jogSpeed = value; RaisePropertyChanged(nameof(JogSpeed)); }
        }

        private double _movePosition;
        public double MovePosition
        {
            get => _movePosition;
            set { _movePosition = value; RaisePropertyChanged(nameof(MovePosition)); }
        }

        private double _moveSpeed = 10.0;
        public double MoveSpeed
        {
            get => _moveSpeed;
            set { _moveSpeed = value; RaisePropertyChanged(nameof(MoveSpeed)); }
        }

        public MotionPageViewModel(DeviceConnectionService connectionService)
        {
            _connectionService = connectionService;

            _timer = new DispatcherTimer
            {
                Interval = TimeSpan.FromMilliseconds(100)
            };
            _timer.Tick += Timer_Tick;
        }

        public async void Start()
        {
            var motionService = _connectionService.MotionService;
            if (!motionService.IsLoaded)
                await motionService.LoadFromDatabaseAsync();

            RefreshAxisList();
            _timer.Start();
        }

        public void Stop()
        {
            _timer.Stop();
        }

        private void RefreshAxisList()
        {
            AxisList.Clear();
            var motionService = _connectionService.MotionService;

            foreach (var info in motionService.DeviceInfos)
            {
                for (int i = 0; i < info.Axes.Count; i++)
                {
                    var axis = info.Axes[i];
                    IMotionController controller = null;
                    motionService.Controllers.TryGetValue(info.DeviceId, out controller);

                    AxisList.Add(new AxisItemViewModel
                    {
                        DeviceId = info.DeviceId,
                        AxisIndex = i,
                        DeviceName = info.DeviceName,
                        AxisEntity = axis,
                        Status = new AxisStatus { Name = axis.Name, Index = axis.MotorNo },
                        Controller = controller
                    });
                }
            }

            if (AxisList.Count > 0 && SelectedAxis == null)
                SelectedAxis = AxisList[0];
        }

        private void RefreshPositionList()
        {
            PositionList.Clear();
            if (_selectedAxis?.AxisEntity?.Positions == null) return;

            foreach (var pos in _selectedAxis.AxisEntity.Positions)
                PositionList.Add(pos);
        }

        private void Timer_Tick(object sender, EventArgs e)
        {
            var motionService = _connectionService.MotionService;

            foreach (var item in AxisList)
            {
                if (item.Controller == null)
                {
                    motionService.Controllers.TryGetValue(item.DeviceId, out var ctrl);
                    if (ctrl != null) item.Controller = ctrl;
                }

                if (item.Controller != null)
                {
                    try
                    {
                        var status = item.Controller.GetAxisStatus(item.AxisIndex);
                        item.Status = status;
                    }
                    catch { }
                }
            }
        }

        // === Position CRUD ===

        public async void AddPosition(string name, double position, double speed)
        {
            if (SelectedAxis?.AxisEntity == null) return;
            var mp = await _connectionService.MotionService.AddPositionAsync(
                SelectedAxis.AxisEntity.Id, name, position, speed);
            PositionList.Add(mp);
        }

        public async void UpdatePosition(MotionPosition mp)
        {
            await _connectionService.MotionService.UpdatePositionAsync(mp);
        }

        public async void DeletePosition()
        {
            if (SelectedPosition == null) return;
            await _connectionService.MotionService.DeletePositionAsync(SelectedPosition);
            PositionList.Remove(SelectedPosition);
            SelectedPosition = null;
        }

        public void TeachPosition()
        {
            if (SelectedAxis == null || SelectedPosition == null) return;
            if (SelectedAxis.Controller == null) return;

            SelectedPosition.Position = SelectedAxis.Status.FeedbackPosition;
            UpdatePosition(SelectedPosition);
            RefreshPositionList();
        }

        public void MoveToPosition()
        {
            if (SelectedAxis?.Controller == null || SelectedPosition == null) return;
            SelectedAxis.Controller.MoveAbs(SelectedAxis.AxisIndex,
                SelectedPosition.Position, SelectedPosition.Speed, 0.1, 0);
        }

        // === Motion Commands ===

        public void ServoOn()
        {
            if (SelectedAxis?.Controller == null) return;
            SelectedAxis.Controller.Enable(SelectedAxis.AxisIndex, true);
        }

        public void ServoOff()
        {
            if (SelectedAxis?.Controller == null) return;
            SelectedAxis.Controller.Enable(SelectedAxis.AxisIndex, false);
        }

        public void Home()
        {
            if (SelectedAxis?.Controller == null) return;
            SelectedAxis.Controller.Home(SelectedAxis.AxisIndex);
        }

        public void JogPlus()
        {
            if (SelectedAxis?.Controller == null) return;
            SelectedAxis.Controller.MoveJog(SelectedAxis.AxisIndex, Math.Abs(JogSpeed));
        }

        public void JogMinus()
        {
            if (SelectedAxis?.Controller == null) return;
            SelectedAxis.Controller.MoveJog(SelectedAxis.AxisIndex, -Math.Abs(JogSpeed));
        }

        public void JogStop()
        {
            if (SelectedAxis?.Controller == null) return;
            SelectedAxis.Controller.JogStop(SelectedAxis.AxisIndex);
        }

        public void MoveAbsolute()
        {
            if (SelectedAxis?.Controller == null) return;
            SelectedAxis.Controller.MoveAbs(SelectedAxis.AxisIndex, MovePosition, MoveSpeed, 0.1, 0);
        }

        public void MoveRelative()
        {
            if (SelectedAxis?.Controller == null) return;
            SelectedAxis.Controller.MoveRel(SelectedAxis.AxisIndex, MovePosition, MoveSpeed, 0.1, 0);
        }

        public void MoveStop()
        {
            if (SelectedAxis?.Controller == null) return;
            SelectedAxis.Controller.Stop(SelectedAxis.AxisIndex);
        }

        public void EStopAll()
        {
            var motionService = _connectionService.MotionService;
            foreach (var controller in motionService.Controllers.Values)
            {
                try { controller.EStopAll(); } catch { }
            }
        }

        public void Dispose()
        {
            _timer.Stop();
        }
    }
}
