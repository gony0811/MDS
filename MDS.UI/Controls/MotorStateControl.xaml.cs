using System.Windows;
using System.Windows.Controls;
using EPLE.Device;

namespace MDS.UI.Controls
{
    public partial class MotorStateControl : UserControl
    {
        public static readonly DependencyProperty StatusProperty =
            DependencyProperty.Register(nameof(Status), typeof(AxisStatus), typeof(MotorStateControl), new PropertyMetadata(null));

        public AxisStatus Status
        {
            get => (AxisStatus)GetValue(StatusProperty);
            set => SetValue(StatusProperty, value);
        }

        public MotorStateControl()
        {
            InitializeComponent();
        }
    }
}
