using System;
using System.Collections.Generic;
using System.Windows.Controls;

namespace MDS.UI
{
    public static class PageCache
    {
        private static readonly Dictionary<Type, UserControl> _cache = new();

        public static UserControl GetOrCreate(Type pageType)
        {
            if (!_cache.TryGetValue(pageType, out var page))
            {
                page = (UserControl)Activator.CreateInstance(pageType)!;
                _cache[pageType] = page;
            }
            return page;
        }
    }
}
