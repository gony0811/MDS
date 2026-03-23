using System.Collections.ObjectModel;
using MDS.UI.Pages;
using Telerik.Windows.Controls;

namespace MDS.UI.ViewModel
{
    public class MainViewModel : ViewModelBase
    {
        public ObservableCollection<NavigationItemModel> Items { get; set; }

        private NavigationItemModel _selectedItem;
        public NavigationItemModel SelectedItem
        {
            get => _selectedItem;
            set
            {
                if (_selectedItem != value)
                {
                    _selectedItem = value;
                    RaisePropertyChanged(nameof(SelectedItem));
                    OnNavigationItemSelected(value);
                }
            }
        }

        private object _currentPage;
        public object CurrentPage
        {
            get => _currentPage;
            private set
            {
                if (_currentPage != value)
                {
                    _currentPage = value;
                    RaisePropertyChanged(nameof(CurrentPage));
                }
            }
        }

        private NavigationItemModel _settingsItem;
        public NavigationItemModel SettingsItem => _settingsItem;

        public MainViewModel()
        {
            Items = new ObservableCollection<NavigationItemModel>
            {
                new NavigationItemModel
                {
                    Title = "Accuracy",
                    IconGlyph = "&#xe401;",
                    PageType = typeof(AccuracyPage)
                },
            };

            _motionItem = new NavigationItemModel
            {
                Title = "Motion",
                IconGlyph = "&#xe500;",
                PageType = typeof(MotionPage)
            };

            _settingsItem = new NavigationItemModel
            {
                Title = "Settings",
                IconGlyph = "&#xe13a;",
                PageType = typeof(SettingsPage)
            };
        }

        private NavigationItemModel _motionItem;

        public void NavigateToMotion()
        {
            SelectedItem = null;
            CurrentPage = PageCache.GetOrCreate(_motionItem.PageType);
        }

        public void NavigateToSettings()
        {
            SelectedItem = null;
            CurrentPage = PageCache.GetOrCreate(_settingsItem.PageType);
        }

        public void OnNavigationItemSelected(NavigationItemModel item)
        {
            if (item?.PageType != null)
            {
                CurrentPage = PageCache.GetOrCreate(item.PageType);
            }
        }
    }
}
