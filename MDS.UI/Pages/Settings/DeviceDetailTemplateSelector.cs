using System.Windows;
using System.Windows.Controls;
using MDS.UI.ViewModel;

namespace MDS.UI.Pages.Settings
{
    public class DeviceDetailTemplateSelector : DataTemplateSelector
    {
        public DataTemplate MotionTemplate { get; set; }

        public override DataTemplate SelectTemplate(object item, DependencyObject container)
        {
            if (item is MotionDeviceDetailViewModel)
                return MotionTemplate;

            return null;
        }
    }
}
