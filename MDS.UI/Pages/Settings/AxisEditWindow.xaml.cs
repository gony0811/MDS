using System;
using System.Windows;
using Telerik.Windows.Controls;

namespace MDS.UI.Pages.Settings
{
    public partial class AxisEditWindow : RadWindow
    {
        public static MDS.Data.Entity.UnitType[] UnitTypes => Enum.GetValues<MDS.Data.Entity.UnitType>();

        public MDS.Data.Entity.Axis ResultAxis { get; private set; }

        private readonly MDS.Data.Entity.Axis _editingAxis;

        public AxisEditWindow()
        {
            InitializeComponent();
            Header = "Add Axis";
        }

        public AxisEditWindow(MDS.Data.Entity.Axis axis) : this()
        {
            _editingAxis = axis;
            Header = "Edit Axis";

            txtName.Text = axis.Name;
            txtMotorNo.Text = axis.MotorNo.ToString();
            cmbUnit.SelectedItem = axis.Unit;
            chkEnabled.IsChecked = axis.IsEnabled;
            txtMinSpeed.Text = axis.MinSpeed.ToString();
            txtMaxSpeed.Text = axis.MaxSpeed.ToString();
            txtMinPos.Text = axis.MinPosition.ToString();
            txtMaxPos.Text = axis.MaxPosition.ToString();
            txtEncoderCount.Text = axis.EncoderCountsPerUnit.ToString();
            txtHomingProgram.Text = axis.HomingProgramNumber.ToString();
        }

        private void OK_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtName.Text))
            {
                RadWindow.Alert("Name을 입력하세요.");
                return;
            }

            var axis = _editingAxis ?? new MDS.Data.Entity.Axis();
            axis.Name = txtName.Text.Trim();
            axis.MotorNo = int.TryParse(txtMotorNo.Text, out var mno) ? mno : 0;
            axis.Unit = (MDS.Data.Entity.UnitType)(cmbUnit.SelectedItem ?? MDS.Data.Entity.UnitType.None);
            axis.IsEnabled = chkEnabled.IsChecked == true;
            axis.MinSpeed = double.TryParse(txtMinSpeed.Text, out var mins) ? mins : 1;
            axis.MaxSpeed = double.TryParse(txtMaxSpeed.Text, out var maxs) ? maxs : 100;
            axis.MinPosition = double.TryParse(txtMinPos.Text, out var minp) ? minp : 0;
            axis.MaxPosition = double.TryParse(txtMaxPos.Text, out var maxp) ? maxp : 0;
            axis.EncoderCountsPerUnit = double.TryParse(txtEncoderCount.Text, out var enc) ? enc : 1;
            axis.HomingProgramNumber = int.TryParse(txtHomingProgram.Text, out var hpn) ? hpn : 0;

            ResultAxis = axis;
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
