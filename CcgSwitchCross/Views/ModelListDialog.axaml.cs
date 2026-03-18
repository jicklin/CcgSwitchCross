using System.Collections.ObjectModel;
using Avalonia.Controls;
using CcgSwitchCross.Models;
using CcgSwitchCross.ViewModels;

namespace CcgSwitchCross.Views;

public partial class ModelListDialog : Window
{
    private MainViewModel? _vm;
    private bool _showAll;
    private string _searchText = "";

    public ModelListDialog()
    {
        InitializeComponent();

        CloseBtn.Click += (_, _) => Close();

        Opened += (_, _) =>
        {
            if (DataContext is not MainViewModel vm) return;
            _vm = vm;
            ModelTitle.Text = $"{vm.SelectedTool.GetDisplayName()} 模型列表";

            var configs = vm.CurrentToolData.Configs;
            ConfigPicker.ItemsSource = configs;

            // Pre-select active config or first
            var activeId = vm.CurrentToolData.ActiveConfigId;
            if (activeId.HasValue)
            {
                var idx = configs.FindIndex(c => c.Id == activeId.Value);
                ConfigPicker.SelectedIndex = idx >= 0 ? idx : 0;
            }
            else if (configs.Count > 0)
            {
                ConfigPicker.SelectedIndex = 0;
            }

            vm.PropertyChanged += (_, args) =>
            {
                if (args.PropertyName is nameof(vm.AllModelList) or nameof(vm.ModelList))
                {
                    UpdateModelList();
                    UpdateSummary();
                }
                if (args.PropertyName is nameof(vm.IsLoadingModels) or nameof(vm.ModelError))
                    UpdateVisibility();
            };

            UpdateVisibility();
        };

        FetchBtn.Click += async (_, _) =>
        {
            if (_vm == null) return;
            var selectedIndex = ConfigPicker.SelectedIndex;
            var configs = _vm.CurrentToolData.Configs;

            if (selectedIndex < 0 || selectedIndex >= configs.Count) return;
            var config = configs[selectedIndex];

            await _vm.FetchModelsCommand.ExecuteAsync(config);
        };

        SearchBox.TextChanged += (_, _) =>
        {
            _searchText = SearchBox.Text ?? "";
            UpdateModelList();
        };

        ShowAllCheck.IsCheckedChanged += (_, _) =>
        {
            _showAll = ShowAllCheck.IsChecked == true;
            UpdateModelList();
        };
    }

    private void UpdateModelList()
    {
        if (_vm == null) return;

        var source = _showAll ? _vm.AllModelList : _vm.ModelList;
        IEnumerable<ModelInfo> filtered = source;

        if (!string.IsNullOrWhiteSpace(_searchText))
            filtered = source.Where(m => m.Id.Contains(_searchText, StringComparison.OrdinalIgnoreCase));

        ModelListBox.ItemsSource = new ObservableCollection<ModelInfo>(filtered);
    }

    private void UpdateSummary()
    {
        if (_vm == null) return;
        SummaryText.Text = $"{_vm.SelectedTool.GetDisplayName()} 可用: {_vm.ModelList.Count} 个 / 站点共 {_vm.AllModelList.Count} 个模型";
    }

    private void UpdateVisibility()
    {
        if (_vm == null) return;
        var loading = _vm.IsLoadingModels;
        var hasError = !string.IsNullOrEmpty(_vm.ModelError);
        var hasModels = _vm.AllModelList.Count > 0;

        EmptyModelText.IsVisible = !loading && !hasError && !hasModels;
        ModelListBox.IsVisible = !loading && !hasError && hasModels;
    }
}
