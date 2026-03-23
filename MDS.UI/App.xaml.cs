using System.Windows;
using Telerik.Windows.Controls;

namespace MDS.UI
{
    public partial class App : Application
    {
        public App()
        {
            Windows11Palette.LoadPreset(Windows11Palette.ColorVariation.Dark);
            StyleManager.ApplicationTheme = new Windows11Theme();
            this.InitializeComponent();
        }
    }
}
