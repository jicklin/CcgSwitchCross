using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Svg.Skia;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CcgSwitchCross.Models;
using CcgSwitchCross.ViewModels;

namespace CcgSwitchCross.Views;

public partial class ToolDetailView : UserControl
{
    private bool _eventsWired;

    public ToolDetailView()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;

        // Update active indicators after layout is complete
        ConfigListBox.LayoutUpdated += (_, _) =>
        {
            if (DataContext is MainViewModel vm)
                UpdateActiveIndicators(vm);
        };
    }

    private void OnDataContextChanged(object? sender, EventArgs e)
    {
        if (DataContext is not MainViewModel vm) return;

        if (!_eventsWired)
        {
            _eventsWired = true;

            ConfigListBox.SelectionChanged += (_, _) =>
            {
                if (DataContext is not MainViewModel currentVm) return;
                if (ConfigListBox.SelectedItem is ApiConfig selectedConfig)
                {
                    currentVm.SelectedConfigId = selectedConfig.Id;
                }
            };

            SpeedTestBtn.Click += async (_, _) =>
            {
                if (DataContext is not MainViewModel currentVm) return;
                var dialog = new SpeedTestDialog { DataContext = currentVm };
                if (TopLevel.GetTopLevel(this) is Window window)
                    await dialog.ShowDialog(window);
            };

            ModelListBtn.Click += async (_, _) =>
            {
                if (DataContext is not MainViewModel currentVm) return;
                var dialog = new ModelListDialog { DataContext = currentVm };
                if (TopLevel.GetTopLevel(this) is Window window)
                    await dialog.ShowDialog(window);
            };

            AlertOkBtn.Click += (_, _) =>
            {
                if (DataContext is MainViewModel currentVm)
                    currentVm.DismissAlert();
            };
        }

        vm.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName is nameof(vm.SelectedTool) or nameof(vm.Configs)
                or nameof(vm.IsAddingNew) or nameof(vm.SwitchHistory)
                or nameof(vm.ActiveConfig) or nameof(vm.SelectedConfig))
                UpdateView(vm);
        };
        UpdateView(vm);
    }

    private void UpdateView(MainViewModel vm)
    {
        var tool = vm.SelectedTool;
        HeaderToolName.Text = tool.GetDisplayName();
        HeaderConfigPath.Text = $"配置文件: {tool.GetConfigFileDescription(vm.IsWindowsPlatform)}";

        try
        {
            var svgSource = SvgSource.Load(tool.GetIconUri(), null);
            if (svgSource != null)
                HeaderIcon.Source = new SvgImage { Source = svgSource };
        }
        catch { /* ignore */ }

        var configCount = vm.Configs.Count;
        ConfigCount.Text = $"{configCount} 项";

        var hasConfigs = configCount > 0;
        EmptyConfigPanel.IsVisible = !hasConfigs;
        ConfigListBox.IsVisible = hasConfigs;

        // Sync selected item
        var selectedConfig = vm.SelectedConfig;
        if (ConfigListBox.SelectedItem != selectedConfig)
            ConfigListBox.SelectedItem = selectedConfig;

        var hasHistory = vm.SwitchHistory.Count > 0;
        EmptyHistoryPanel.IsVisible = !hasHistory;
        HistoryListBox.IsVisible = hasHistory;

        EditTitle.Text = vm.IsAddingNew ? "添加配置" : "编辑配置";

        var showAlias = tool == AgentTool.Codex;
        AliasLabel.IsVisible = showAlias;
        AliasInput.IsVisible = showAlias;
        DetailAliasLabel.IsVisible = showAlias;
        DetailAliasValue.IsVisible = showAlias;

        // Schedule active indicator update after containers are realized
        Dispatcher.UIThread.Post(() => UpdateActiveIndicators(vm), DispatcherPriority.Loaded);
    }

    private void UpdateActiveIndicators(MainViewModel vm)
    {
        var activeId = vm.CurrentToolData.ActiveConfigId;
        for (int i = 0; i < ConfigListBox.ItemCount; i++)
        {
            var container = ConfigListBox.ContainerFromIndex(i);
            if (container == null) continue;

            var config = vm.Configs.ElementAtOrDefault(i);
            if (config == null) continue;

            var isActive = config.Id == activeId;

            var dot = FindDescendant<Avalonia.Controls.Shapes.Ellipse>(container, "ActiveDot");
            if (dot != null)
                dot.Fill = isActive ? Brushes.Green : new SolidColorBrush(Color.Parse("#4D808080"));
        }
    }

    private static T? FindDescendant<T>(Avalonia.Visual parent, string name) where T : Avalonia.Controls.Control
    {
        foreach (var desc in parent.GetVisualDescendants())
        {
            if (desc is T control && control.Name == name)
                return control;
        }
        return null;
    }
}
