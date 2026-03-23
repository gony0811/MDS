using System;
using System.Windows;
using System.Windows.Controls;

namespace MDS.UI
{
    public class NavigationContentTemplateSelector : DataTemplateSelector
    {
        public DataTemplate PageTemplate { get; set; }

        public override DataTemplate SelectTemplate(object item, DependencyObject container)
        {
            return PageTemplate;
        }
    }
}
