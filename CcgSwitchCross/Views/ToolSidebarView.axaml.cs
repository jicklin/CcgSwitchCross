using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Data.Converters;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using Avalonia.Svg.Skia;
using CcgSwitchCross.Models;

namespace CcgSwitchCross.Views;

public partial class ToolSidebarView : UserControl
{
    public static readonly IValueConverter ToolNameConverter = new ToolNameValueConverter();
    public static readonly IValueConverter ToolIconConverter = new ToolIconValueConverter();

    public ToolSidebarView()
    {
        InitializeComponent();
    }

    private class ToolNameValueConverter : IValueConverter
    {
        public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            if (value is AgentTool tool)
                return tool.GetDisplayName();
            return "";
        }

        public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
            throw new NotSupportedException();
    }

    private class ToolIconValueConverter : IValueConverter
    {
        private static readonly Dictionary<AgentTool, IImage?> Cache = new();

        public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            if (value is not AgentTool tool) return null;

            if (Cache.TryGetValue(tool, out var cached))
                return cached;

            var uri = tool.GetIconUri();
            try
            {
                var svgSource = SvgSource.Load(uri, null);
                if (svgSource != null)
                {
                    var image = new SvgImage { Source = svgSource };
                    Cache[tool] = image;
                    return image;
                }
            }
            catch
            {
                // Fallback: return null, image won't show
            }

            Cache[tool] = null;
            return null;
        }

        public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
            throw new NotSupportedException();
    }
}
