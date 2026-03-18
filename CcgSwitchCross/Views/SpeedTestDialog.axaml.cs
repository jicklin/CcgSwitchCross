using System.Collections.ObjectModel;
using Avalonia.Controls;
using Avalonia.Media;
using CcgSwitchCross.Models;
using CcgSwitchCross.ViewModels;

namespace CcgSwitchCross.Views;

public class SpeedTestItem
{
    public ApiConfig Config { get; set; } = null!;
    public string ResultText { get; set; } = "";
    public IBrush ResultColor { get; set; } = Brushes.Gray;
}

public partial class SpeedTestDialog : Window
{
    private MainViewModel? _vm;
    private ObservableCollection<SpeedTestItem> _items = new();

    public SpeedTestDialog()
    {
        InitializeComponent();
        CloseBtn.Click += (_, _) => Close();

        Opened += (_, _) =>
        {
            if (DataContext is not MainViewModel vm) return;
            _vm = vm;
            SpeedTestTitle.Text = $"{vm.SelectedTool.GetDisplayName()} 测速";

            _items = new ObservableCollection<SpeedTestItem>(
                vm.CurrentToolData.Configs.Select(c => new SpeedTestItem { Config = c })
            );
            ResultListBox.ItemsSource = _items;
        };

        StartTestBtn.Click += async (_, _) =>
        {
            if (_vm == null) return;
            StartTestBtn.IsEnabled = false;
            StartTestBtn.Content = "测试中...";

            // Mark all as testing
            foreach (var item in _items)
            {
                item.ResultText = "...";
                item.ResultColor = Brushes.Gray;
            }
            RefreshList();

            await _vm.SpeedTestAllCommand.ExecuteAsync(null);

            // Update results
            foreach (var item in _items)
            {
                var result = _vm.GetSpeedTestResult(item.Config.Id);
                if (result != null)
                {
                    item.ResultText = result.LatencyDisplay;
                    item.ResultColor = result.Status switch
                    {
                        SpeedTestStatus.Success when result.LatencyMs < 500 => Brushes.Green,
                        SpeedTestStatus.Success when result.LatencyMs < 1500 => Brushes.Orange,
                        SpeedTestStatus.Success => Brushes.Red,
                        SpeedTestStatus.Failed or SpeedTestStatus.Timeout => Brushes.Red,
                        _ => Brushes.Gray
                    };
                }
            }
            RefreshList();

            StartTestBtn.IsEnabled = true;
            StartTestBtn.Content = "开始测速";
        };
    }

    private void RefreshList()
    {
        // Force refresh by re-assigning
        var items = _items;
        ResultListBox.ItemsSource = null;
        ResultListBox.ItemsSource = items;
    }
}
