using System.Windows;
using System.Windows.Controls;
using MDS.UI.ViewModel;
using Telerik.Windows.Controls;

namespace MDS.UI.Pages.Settings
{
    public partial class MotionDeviceDetailView : UserControl
    {
        private MotionDeviceDetailViewModel ViewModel
        {
            get
            {
                var content = DataContext;
                if (content is MotionDeviceDetailViewModel vm)
                    return vm;
                return null;
            }
        }

        public MotionDeviceDetailView()
        {
            InitializeComponent();
        }

        private async void AddAxis_Click(object sender, RoutedEventArgs e)
        {
            if (ViewModel == null) return;

            var dialog = new AxisEditWindow();
            dialog.ShowDialog();
            if (dialog.DialogResult == true)
            {
                await ViewModel.AddAxisAsync(dialog.ResultAxis);
            }
        }

        private async void EditAxis_Click(object sender, RoutedEventArgs e)
        {
            if (ViewModel?.SelectedAxis == null) return;

            var dialog = new AxisEditWindow(ViewModel.SelectedAxis);
            dialog.ShowDialog();
            if (dialog.DialogResult == true)
            {
                await ViewModel.UpdateAxisAsync(dialog.ResultAxis);
            }
        }

        private void DeleteAxis_Click(object sender, RoutedEventArgs e)
        {
            if (ViewModel?.SelectedAxis == null) return;

            RadWindow.Confirm(
                $"'{ViewModel.SelectedAxis.Name}' 축을 삭제하시겠습니까?",
                async (s, args) =>
                {
                    if (args.DialogResult == true)
                    {
                        await ViewModel.DeleteAxisAsync();
                    }
                });
        }
    }
}
