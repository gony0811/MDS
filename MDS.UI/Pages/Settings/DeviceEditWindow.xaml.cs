using System;
using System.Windows;
using System.Windows.Controls;
using Telerik.Windows.Controls;

namespace MDS.UI.Pages.Settings
{
    public partial class DeviceEditWindow : RadWindow
    {
        public static MDS.Data.Entity.DeviceType[] DeviceTypes => Enum.GetValues<MDS.Data.Entity.DeviceType>();
        public static MDS.Data.Entity.MotionDeviceType[] MotionDeviceTypes => Enum.GetValues<MDS.Data.Entity.MotionDeviceType>();

        public MDS.Data.Entity.Device ResultDevice { get; private set; }

        private readonly MDS.Data.Entity.Device _editingDevice;

        public DeviceEditWindow()
        {
            InitializeComponent();
            cmbDeviceType.SelectedIndex = 0;
            Header = "Add Device";
        }

        public DeviceEditWindow(MDS.Data.Entity.Device device) : this()
        {
            _editingDevice = device;
            Header = "Edit Device";

            txtName.Text = device.Name;
            cmbDeviceType.SelectedItem = device.DeviceType;
            chkEnabled.IsChecked = device.IsEnabled;
            txtDescription.Text = device.Description;

            if (device.MotionDeviceDetail != null)
            {
                txtIp.Text = device.MotionDeviceDetail.Ip;
                txtPort.Text = device.MotionDeviceDetail.Port.ToString();
                cmbMotionType.SelectedItem = device.MotionDeviceDetail.MotionDeviceType;
            }
        }

        private void DeviceType_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (cmbDeviceType.SelectedItem is MDS.Data.Entity.DeviceType type)
            {
                motionPanel.Visibility = type == MDS.Data.Entity.DeviceType.MotionController
                    ? Visibility.Visible
                    : Visibility.Collapsed;
            }
        }

        private void OK_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtName.Text))
            {
                RadWindow.Alert("Name을 입력하세요.");
                return;
            }

            var device = _editingDevice ?? new MDS.Data.Entity.Device();
            device.Name = txtName.Text.Trim();
            device.DeviceType = (MDS.Data.Entity.DeviceType)cmbDeviceType.SelectedItem;
            device.IsEnabled = chkEnabled.IsChecked == true;
            device.Description = txtDescription.Text?.Trim();

            if (device.DeviceType == MDS.Data.Entity.DeviceType.MotionController)
            {
                device.MotionDeviceDetail ??= new MDS.Data.Entity.MotionDeviceDetail();
                device.MotionDeviceDetail.Ip = txtIp.Text?.Trim() ?? "";
                device.MotionDeviceDetail.Port = int.TryParse(txtPort.Text, out var port) ? port : 22;
                device.MotionDeviceDetail.MotionDeviceType = (MDS.Data.Entity.MotionDeviceType)(cmbMotionType.SelectedItem ?? MDS.Data.Entity.MotionDeviceType.PowerPmac);
            }
            else
            {
                device.MotionDeviceDetail = null;
            }

            ResultDevice = device;
            DialogResult = true;
            Close();
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}
