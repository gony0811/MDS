using System.Windows;
using System.Windows.Controls;
using MDS.Service;
using MDS.UI.ViewModel;
using Telerik.Windows.Controls;

namespace MDS.UI.Pages
{
    public partial class MotionPage : UserControl
    {
        private MotionPageViewModel _viewModel;

        public MotionPage()
        {
            InitializeComponent();
            Loaded += MotionPage_Loaded;
            Unloaded += MotionPage_Unloaded;
        }

        public void Initialize(DeviceConnectionService connectionService)
        {
            if (_viewModel != null) return;
            _viewModel = new MotionPageViewModel(connectionService);
            DataContext = _viewModel;
        }

        private void MotionPage_Loaded(object sender, RoutedEventArgs e)
        {
            _viewModel?.Start();
        }

        private void MotionPage_Unloaded(object sender, RoutedEventArgs e)
        {
            _viewModel?.Stop();
        }

        // Servo / Home
        private void ServoOn_Click(object sender, RoutedEventArgs e) => _viewModel?.ServoOn();
        private void ServoOff_Click(object sender, RoutedEventArgs e) => _viewModel?.ServoOff();
        private void Home_Click(object sender, RoutedEventArgs e) => _viewModel?.Home();
        private void EStopAll_Click(object sender, RoutedEventArgs e) => _viewModel?.EStopAll();

        // Jog
        private void JogPlus_Click(object sender, RoutedEventArgs e) => _viewModel?.JogPlus();
        private void JogMinus_Click(object sender, RoutedEventArgs e) => _viewModel?.JogMinus();
        private void JogStop_Click(object sender, RoutedEventArgs e) => _viewModel?.JogStop();

        // Position Move
        private void MoveAbsolute_Click(object sender, RoutedEventArgs e) => _viewModel?.MoveAbsolute();
        private void MoveRelative_Click(object sender, RoutedEventArgs e) => _viewModel?.MoveRelative();
        private void MoveStop_Click(object sender, RoutedEventArgs e) => _viewModel?.MoveStop();

        // Position List
        private void AddPosition_Click(object sender, RoutedEventArgs e)
        {
            if (_viewModel == null) return;

            var dialog = new RadWindow
            {
                Header = "Add Position",
                Width = 350,
                Height = 250,
                WindowStartupLocation = WindowStartupLocation.CenterOwner,
                ResizeMode = ResizeMode.NoResize
            };

            var grid = new Grid { Margin = new Thickness(15) };
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(80) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            var lblName = new TextBlock { Text = "Name", VerticalAlignment = VerticalAlignment.Center };
            var txtName = new RadWatermarkTextBox { WatermarkContent = "Position name", Margin = new Thickness(0, 0, 0, 8) };
            Grid.SetColumn(txtName, 1);

            var lblPos = new TextBlock { Text = "Position", VerticalAlignment = VerticalAlignment.Center };
            Grid.SetRow(lblPos, 1);
            var txtPos = new RadWatermarkTextBox { Text = "0", Margin = new Thickness(0, 0, 0, 8) };
            Grid.SetRow(txtPos, 1); Grid.SetColumn(txtPos, 1);

            var lblSpd = new TextBlock { Text = "Speed", VerticalAlignment = VerticalAlignment.Center };
            Grid.SetRow(lblSpd, 2);
            var txtSpd = new RadWatermarkTextBox { Text = "10", Margin = new Thickness(0, 0, 0, 8) };
            Grid.SetRow(txtSpd, 2); Grid.SetColumn(txtSpd, 1);

            var btnPanel = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
            Grid.SetRow(btnPanel, 4); Grid.SetColumnSpan(btnPanel, 2);
            var btnOk = new RadButton { Content = "OK", Width = 80, Padding = new Thickness(0, 6, 0, 6) };
            var btnCancel = new RadButton { Content = "Cancel", Width = 80, Padding = new Thickness(0, 6, 0, 6), Margin = new Thickness(8, 0, 0, 0) };
            btnPanel.Children.Add(btnOk);
            btnPanel.Children.Add(btnCancel);

            grid.Children.Add(lblName); grid.Children.Add(txtName);
            grid.Children.Add(lblPos); grid.Children.Add(txtPos);
            grid.Children.Add(lblSpd); grid.Children.Add(txtSpd);
            grid.Children.Add(btnPanel);

            dialog.Content = grid;

            btnOk.Click += (s, args) =>
            {
                var name = txtName.Text?.Trim();
                if (string.IsNullOrEmpty(name)) { RadWindow.Alert("Name을 입력하세요."); return; }
                double.TryParse(txtPos.Text, out var pos);
                double.TryParse(txtSpd.Text, out var spd);
                _viewModel.AddPosition(name, pos, spd);
                dialog.Close();
            };
            btnCancel.Click += (s, args) => dialog.Close();

            dialog.ShowDialog();
        }

        private void DeletePosition_Click(object sender, RoutedEventArgs e)
        {
            if (_viewModel?.SelectedPosition == null) return;
            RadWindow.Confirm($"'{_viewModel.SelectedPosition.Name}' 포지션을 삭제하시겠습니까?",
                (s, args) =>
                {
                    if (args.DialogResult == true)
                        _viewModel.DeletePosition();
                });
        }

        private void TeachPosition_Click(object sender, RoutedEventArgs e) => _viewModel?.TeachPosition();
        private void MoveToPosition_Click(object sender, RoutedEventArgs e) => _viewModel?.MoveToPosition();
    }
}
