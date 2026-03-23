using System.Windows;
using MDS.Service;
using MDS.UI.Pages;
using MDS.UI.ViewModel;
using Telerik.Windows.Controls;

namespace MDS.UI
{
    public partial class MainWindow : Window
    {
        private readonly MainViewModel _viewModel;
        private readonly DeviceConnectionService _deviceService = new();

        public MainWindow()
        {
            InitializeComponent();
            _viewModel = new MainViewModel();
            this.DataContext = _viewModel;
        }

        private void InitializeMotionPage()
        {
            var motionPage = PageCache.GetOrCreate(typeof(MotionPage)) as MotionPage;
            motionPage?.Initialize(_deviceService);
        }

        private void Motion_Click(object sender, RoutedEventArgs e)
        {
            navigationView.SelectedItem = null;
            InitializeMotionPage();
            _viewModel.NavigateToMotion();
        }

        private void Settings_Click(object sender, RoutedEventArgs e)
        {
            navigationView.SelectedItem = null;
            _viewModel.NavigateToSettings();
        }

        private async void DeviceConnection_Click(object sender, Telerik.Windows.RadRoutedEventArgs e)
        {
            try
            {
                await _deviceService.ConnectAsync();
                InitializeMotionPage();
                RadWindow.Alert("장치 연결이 완료되었습니다.");
            }
            catch (System.Exception ex)
            {
                RadWindow.Alert($"연결 실패: {ex.Message}");
            }
        }

        private async void DeviceDisconnection_Click(object sender, Telerik.Windows.RadRoutedEventArgs e)
        {
            try
            {
                await _deviceService.DisconnectAsync();
                RadWindow.Alert("장치 연결이 해제되었습니다.");
            }
            catch (System.Exception ex)
            {
                RadWindow.Alert($"해제 실패: {ex.Message}");
            }
        }

        private void Exit_Click(object sender, Telerik.Windows.RadRoutedEventArgs e)
        {
            _deviceService.Dispose();
            Application.Current.Shutdown();
        }

        protected override void OnClosed(System.EventArgs e)
        {
            _deviceService.Dispose();
            base.OnClosed(e);
        }
    }
}
