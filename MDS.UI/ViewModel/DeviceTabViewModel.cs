using System.Collections.ObjectModel;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using MDS.Data;
using Telerik.Windows.Controls;

namespace MDS.UI.ViewModel
{
    public class DeviceTabViewModel : ViewModelBase
    {
        public ObservableCollection<MDS.Data.Entity.Device> DeviceList { get; set; } = new();

        private MDS.Data.Entity.Device _selectedDevice;
        public MDS.Data.Entity.Device SelectedDevice
        {
            get => _selectedDevice;
            set
            {
                if (_selectedDevice != value)
                {
                    _selectedDevice = value;
                    RaisePropertyChanged(nameof(SelectedDevice));
                    UpdateDetailViewModel();
                }
            }
        }

        private object _selectedDetailViewModel;
        public object SelectedDetailViewModel
        {
            get => _selectedDetailViewModel;
            set
            {
                if (_selectedDetailViewModel != value)
                {
                    _selectedDetailViewModel = value;
                    RaisePropertyChanged(nameof(SelectedDetailViewModel));
                }
            }
        }

        private AppDbContext CreateDbContext()
        {
            var optionsBuilder = new DbContextOptionsBuilder<AppDbContext>();
            optionsBuilder.UseSqlite($"Data Source={AppDbContextFactory.GetDbPath()}");
            return new AppDbContext(optionsBuilder.Options);
        }

        public async Task LoadDevicesAsync()
        {
            using var db = CreateDbContext();
            await db.Database.EnsureCreatedAsync();

            var devices = await db.Devices
                .Include(d => d.MotionDeviceDetail)
                    .ThenInclude(m => m.Axes)
                .ToListAsync();

            DeviceList.Clear();
            foreach (var d in devices)
                DeviceList.Add(d);
        }

        public async Task AddDeviceAsync(MDS.Data.Entity.Device device)
        {
            using var db = CreateDbContext();
            db.Devices.Add(device);
            await db.SaveChangesAsync();

            DeviceList.Add(device);
            SelectedDevice = device;
        }

        public async Task UpdateDeviceAsync(MDS.Data.Entity.Device device)
        {
            using var db = CreateDbContext();
            db.Devices.Update(device);

            if (device.MotionDeviceDetail != null)
            {
                var existingDetail = await db.MotionDeviceDetails.FindAsync(device.Id);
                if (existingDetail != null)
                {
                    db.Entry(existingDetail).CurrentValues.SetValues(device.MotionDeviceDetail);
                }
                else
                {
                    device.MotionDeviceDetail.DeviceId = device.Id;
                    db.MotionDeviceDetails.Add(device.MotionDeviceDetail);
                }
            }

            await db.SaveChangesAsync();

            var index = -1;
            for (int i = 0; i < DeviceList.Count; i++)
            {
                if (DeviceList[i].Id == device.Id)
                {
                    index = i;
                    break;
                }
            }
            if (index >= 0)
            {
                DeviceList[index] = device;
                SelectedDevice = device;
            }
        }

        public async Task DeleteDeviceAsync()
        {
            if (SelectedDevice == null) return;

            using var db = CreateDbContext();
            var entity = await db.Devices.FindAsync(SelectedDevice.Id);
            if (entity != null)
            {
                db.Devices.Remove(entity);
                await db.SaveChangesAsync();
            }

            DeviceList.Remove(SelectedDevice);
            SelectedDevice = null;
        }

        private void UpdateDetailViewModel()
        {
            if (_selectedDevice?.DeviceType == MDS.Data.Entity.DeviceType.MotionController
                && _selectedDevice.MotionDeviceDetail != null)
            {
                SelectedDetailViewModel = new MotionDeviceDetailViewModel(
                    _selectedDevice.Name,
                    _selectedDevice.MotionDeviceDetail);
            }
            else
            {
                SelectedDetailViewModel = null;
            }
        }
    }
}
