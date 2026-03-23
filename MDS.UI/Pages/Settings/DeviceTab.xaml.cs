using System.Windows;
using System.Windows.Controls;
using MDS.UI.ViewModel;
using Telerik.Windows.Controls;

namespace MDS.UI.Pages.Settings
{
    public partial class DeviceTab : UserControl
    {
        private DeviceTabViewModel ViewModel => (DeviceTabViewModel)DataContext;

        public DeviceTab()
        {
            InitializeComponent();
            DataContext = new DeviceTabViewModel();
            Loaded += DeviceTab_Loaded;
        }

        private async void DeviceTab_Loaded(object sender, RoutedEventArgs e)
        {
            await ViewModel.LoadDevicesAsync();
        }

        private async void AddDevice_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new DeviceEditWindow();
            dialog.ShowDialog();
            if (dialog.DialogResult == true)
            {
                await ViewModel.AddDeviceAsync(dialog.ResultDevice);
            }
        }

        private async void EditDevice_Click(object sender, RoutedEventArgs e)
        {
            if (ViewModel.SelectedDevice == null) return;

            var dialog = new DeviceEditWindow(ViewModel.SelectedDevice);
            dialog.ShowDialog();
            if (dialog.DialogResult == true)
            {
                await ViewModel.UpdateDeviceAsync(dialog.ResultDevice);
            }
        }

        private void DeleteDevice_Click(object sender, RoutedEventArgs e)
        {
            if (ViewModel.SelectedDevice == null) return;

            RadWindow.Confirm(
                $"'{ViewModel.SelectedDevice.Name}' 장치를 삭제하시겠습니까?",
                async (s, args) =>
                {
                    if (args.DialogResult == true)
                    {
                        await ViewModel.DeleteDeviceAsync();
                    }
                });
        }
    }
}
