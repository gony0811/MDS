using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using MDS.Data;
using Telerik.Windows.Controls;

namespace MDS.UI.ViewModel
{
    public class MotionDeviceDetailViewModel : ViewModelBase
    {
        public string DeviceName { get; }
        public MDS.Data.Entity.MotionDeviceDetail Detail { get; }

        public ObservableCollection<MDS.Data.Entity.Axis> AxisList { get; set; }

        private MDS.Data.Entity.Axis _selectedAxis;
        public MDS.Data.Entity.Axis SelectedAxis
        {
            get => _selectedAxis;
            set
            {
                if (_selectedAxis != value)
                {
                    _selectedAxis = value;
                    RaisePropertyChanged(nameof(SelectedAxis));
                }
            }
        }

        public MotionDeviceDetailViewModel(string deviceName, MDS.Data.Entity.MotionDeviceDetail detail)
        {
            DeviceName = deviceName;
            Detail = detail;
            AxisList = new ObservableCollection<MDS.Data.Entity.Axis>(detail.Axes ?? Enumerable.Empty<MDS.Data.Entity.Axis>());
        }

        private AppDbContext CreateDbContext()
        {
            var optionsBuilder = new DbContextOptionsBuilder<AppDbContext>();
            optionsBuilder.UseSqlite($"Data Source={AppDbContextFactory.GetDbPath()}");
            return new AppDbContext(optionsBuilder.Options);
        }

        public async Task AddAxisAsync(MDS.Data.Entity.Axis axis)
        {
            axis.ParentDeviceId = Detail.DeviceId;

            using var db = CreateDbContext();
            db.Axes.Add(axis);
            await db.SaveChangesAsync();

            Detail.Axes.Add(axis);
            AxisList.Add(axis);
            SelectedAxis = axis;
        }

        public async Task UpdateAxisAsync(MDS.Data.Entity.Axis axis)
        {
            using var db = CreateDbContext();
            db.Axes.Update(axis);
            await db.SaveChangesAsync();

            var index = -1;
            for (int i = 0; i < AxisList.Count; i++)
            {
                if (AxisList[i].Id == axis.Id)
                {
                    index = i;
                    break;
                }
            }
            if (index >= 0)
            {
                AxisList[index] = axis;
                SelectedAxis = axis;
            }
        }

        public async Task DeleteAxisAsync()
        {
            if (SelectedAxis == null) return;

            using var db = CreateDbContext();
            var entity = await db.Axes.FindAsync(SelectedAxis.Id);
            if (entity != null)
            {
                db.Axes.Remove(entity);
                await db.SaveChangesAsync();
            }

            Detail.Axes.Remove(SelectedAxis);
            AxisList.Remove(SelectedAxis);
            SelectedAxis = null;
        }
    }
}
