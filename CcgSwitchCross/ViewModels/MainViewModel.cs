using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CcgSwitchCross.Models;
using CcgSwitchCross.Services;

namespace CcgSwitchCross.ViewModels;

public partial class MainViewModel : ViewModelBase
{
    private readonly StorageService _storage;
    private readonly ApiService _apiService;
    private readonly ConfigSyncService _configSync;
    private readonly PlatformPaths _paths;

    // ========== Observable Properties ==========

    [ObservableProperty] private AppData _appData = new();
    [ObservableProperty] private AgentTool _selectedTool = AgentTool.ClaudeCode;
    [ObservableProperty] private Guid? _selectedConfigId;

    // Editing
    [ObservableProperty] private bool _isEditing;
    [ObservableProperty] private bool _isAddingNew;
    [ObservableProperty] private string _editName = "";
    [ObservableProperty] private string _editBaseUrl = "";
    [ObservableProperty] private string _editApiKey = "";
    [ObservableProperty] private string _editProviderAlias = "custom";
    [ObservableProperty] private string _editNotes = "";
    private Guid? _editingConfigId;

    // Speed test
    [ObservableProperty] private bool _isSpeedTesting;
    private readonly Dictionary<Guid, SpeedTestResult> _speedTestResults = new();

    // Models
    [ObservableProperty] private bool _isLoadingModels;
    [ObservableProperty] private string? _modelError;
    [ObservableProperty] private ObservableCollection<ModelInfo> _allModelList = new();
    [ObservableProperty] private ObservableCollection<ModelInfo> _modelList = new();

    // Alerts
    [ObservableProperty] private bool _showAlert;
    [ObservableProperty] private string _alertTitle = "";
    [ObservableProperty] private string _alertMessage = "";

    // ========== Computed Properties ==========

    public ToolData CurrentToolData =>
        AppData.Tools.TryGetValue(SelectedTool, out var td) ? td : new ToolData { Tool = SelectedTool };

    public IReadOnlyList<ApiConfig> Configs => CurrentToolData.Configs;

    public ApiConfig? ActiveConfig => CurrentToolData.ActiveConfig;

    public IReadOnlyList<SwitchRecord> SwitchHistory => CurrentToolData.SwitchHistory;

    public ApiConfig? SelectedConfig => Configs.FirstOrDefault(c => c.Id == SelectedConfigId);

    public AgentTool[] AllTools => AgentToolExtensions.AllTools;

    public bool IsWindowsPlatform => _paths.IsWindows;

    // ========== Constructor ==========

    public MainViewModel(StorageService storage, ApiService apiService, ConfigSyncService configSync, PlatformPaths paths)
    {
        _storage = storage;
        _apiService = apiService;
        _configSync = configSync;
        _paths = paths;

        AppData = _storage.Load();
        AutoDetectSystemConfigs();
        SelectedConfigId = CurrentToolData.ActiveConfigId ?? Configs.FirstOrDefault()?.Id;
        NotifyComputedChanged();
    }

    // Design-time constructor
    public MainViewModel()
    {
        var paths = new PlatformPaths();
        _paths = paths;
        _storage = new StorageService(paths);
        _apiService = new ApiService();
        _configSync = new ConfigSyncService(paths);
    }

    // ========== Property Changed Hooks ==========

    partial void OnSelectedToolChanged(AgentTool value)
    {
        SelectedConfigId = CurrentToolData.ActiveConfigId ?? Configs.FirstOrDefault()?.Id;
        IsEditing = false;
        IsAddingNew = false;
        AllModelList.Clear();
        ModelList.Clear();
        ModelError = null;
        NotifyComputedChanged();
    }

    partial void OnAppDataChanged(AppData value)
    {
        NotifyComputedChanged();
    }

    partial void OnSelectedConfigIdChanged(Guid? value)
    {
        OnPropertyChanged(nameof(SelectedConfig));
    }

    private void NotifyComputedChanged()
    {
        OnPropertyChanged(nameof(CurrentToolData));
        OnPropertyChanged(nameof(Configs));
        OnPropertyChanged(nameof(ActiveConfig));
        OnPropertyChanged(nameof(SwitchHistory));
        OnPropertyChanged(nameof(SelectedConfig));
    }

    // ========== Auto Detect ==========

    private void AutoDetectSystemConfigs()
    {
        var changed = false;

        foreach (var tool in AgentToolExtensions.AllTools)
        {
            if (!AppData.Tools.TryGetValue(tool, out var toolData) || toolData.Configs.Count > 0)
                continue;

            var current = _configSync.ReadCurrentConfig(tool);
            if (current == null || (string.IsNullOrEmpty(current.Value.BaseUrl) && string.IsNullOrEmpty(current.Value.ApiKey)))
                continue;

            var config = new ApiConfig
            {
                Name = "系统当前配置",
                BaseUrl = current.Value.BaseUrl,
                ApiKey = current.Value.ApiKey,
                ProviderAlias = tool == AgentTool.Codex ? _configSync.ReadCodexProviderAlias() : "default",
                Notes = $"从 {tool.GetConfigFileDescription(_paths.IsWindows)} 自动读取"
            };

            toolData.Configs.Add(config);
            toolData.ActiveConfigId = config.Id;
            changed = true;
        }

        if (changed)
            _storage.Save(AppData);
    }

    // ========== Tool Selection ==========

    [RelayCommand]
    private void SelectTool(AgentTool tool)
    {
        SelectedTool = tool;
    }

    // ========== CRUD ==========

    [RelayCommand]
    private void AddConfig()
    {
        _editingConfigId = null;
        EditName = "新站点";
        EditBaseUrl = "https://api.example.com";
        EditApiKey = "";
        EditProviderAlias = "custom";
        EditNotes = "";
        IsEditing = true;
        IsAddingNew = true;
    }

    [RelayCommand]
    private void StartEditing(ApiConfig config)
    {
        _editingConfigId = config.Id;
        EditName = config.Name;
        EditBaseUrl = config.BaseUrl;
        EditApiKey = config.ApiKey;
        EditProviderAlias = config.ProviderAlias;
        EditNotes = config.Notes;
        IsEditing = true;
        IsAddingNew = false;
    }

    [RelayCommand]
    private void SaveEditing()
    {
        if (!AppData.Tools.TryGetValue(SelectedTool, out var toolData))
            return;

        var sanitizedBaseUrl = Sanitize(EditBaseUrl);
        var sanitizedApiKey = Sanitize(EditApiKey);

        if (IsAddingNew)
        {
            var newConfig = new ApiConfig
            {
                Name = EditName.Trim(),
                BaseUrl = sanitizedBaseUrl,
                ApiKey = sanitizedApiKey,
                ProviderAlias = EditProviderAlias.Trim(),
                Notes = EditNotes.Trim(),
            };
            toolData.Configs.Add(newConfig);
            SelectedConfigId = newConfig.Id;
        }
        else if (_editingConfigId.HasValue)
        {
            var existing = toolData.Configs.FirstOrDefault(c => c.Id == _editingConfigId.Value);
            if (existing != null)
            {
                existing.Name = EditName.Trim();
                existing.BaseUrl = sanitizedBaseUrl;
                existing.ApiKey = sanitizedApiKey;
                existing.ProviderAlias = EditProviderAlias.Trim();
                existing.Notes = EditNotes.Trim();
                existing.UpdatedAt = DateTime.UtcNow;
            }
        }

        IsEditing = false;
        IsAddingNew = false;
        Save();
        NotifyComputedChanged();
    }

    [RelayCommand]
    private void CancelEditing()
    {
        IsEditing = false;
        IsAddingNew = false;
    }

    [RelayCommand]
    private void DeleteConfig(ApiConfig config)
    {
        if (!AppData.Tools.TryGetValue(SelectedTool, out var toolData))
            return;

        toolData.Configs.RemoveAll(c => c.Id == config.Id);
        if (toolData.ActiveConfigId == config.Id)
            toolData.ActiveConfigId = null;
        if (SelectedConfigId == config.Id)
            SelectedConfigId = toolData.Configs.FirstOrDefault()?.Id;

        Save();
        NotifyComputedChanged();
    }

    // ========== Activate ==========

    [RelayCommand]
    private void ActivateConfig(ApiConfig config)
    {
        if (!AppData.Tools.TryGetValue(SelectedTool, out var toolData))
            return;

        var (success, msg) = _configSync.SyncConfig(config, SelectedTool);

        if (success)
        {
            toolData.ActiveConfigId = config.Id;

            var record = new SwitchRecord
            {
                ConfigId = config.Id,
                ConfigName = config.Name,
                BaseUrl = config.BaseUrl
            };
            toolData.SwitchHistory.Insert(0, record);
            if (toolData.SwitchHistory.Count > 20)
                toolData.SwitchHistory.RemoveRange(20, toolData.SwitchHistory.Count - 20);

            Save();
            NotifyComputedChanged();

            AlertTitle = "切换成功 ✅";
            AlertMessage = $"{SelectedTool.GetDisplayName()} 已切换到「{config.Name}」\n{msg}";
        }
        else
        {
            AlertTitle = "切换失败 ❌";
            AlertMessage = msg;
        }

        ShowAlert = true;
    }

    [RelayCommand]
    private void ActivateFromHistory(SwitchRecord record)
    {
        var config = Configs.FirstOrDefault(c => c.Id == record.ConfigId);
        if (config == null)
        {
            AlertTitle = "配置不存在";
            AlertMessage = "该配置已被删除";
            ShowAlert = true;
            return;
        }
        ActivateConfig(config);
    }

    [RelayCommand]
    private void ClearHistory()
    {
        if (!AppData.Tools.TryGetValue(SelectedTool, out var toolData))
            return;

        toolData.SwitchHistory.Clear();
        Save();
        NotifyComputedChanged();
    }

    // ========== Speed Test ==========

    public SpeedTestResult? GetSpeedTestResult(Guid configId) =>
        _speedTestResults.TryGetValue(configId, out var r) ? r : null;

    [RelayCommand]
    private async Task SpeedTestAllAsync()
    {
        IsSpeedTesting = true;
        var configs = Configs.ToList();

        foreach (var c in configs)
            _speedTestResults[c.Id] = new SpeedTestResult { ConfigId = c.Id, Status = SpeedTestStatus.Testing };
        OnPropertyChanged(nameof(Configs));

        var results = await _apiService.SpeedTestAllAsync(configs);
        foreach (var r in results)
            _speedTestResults[r.ConfigId] = r;

        IsSpeedTesting = false;
        OnPropertyChanged(nameof(Configs));
    }

    [RelayCommand]
    private async Task SpeedTestSingleAsync(ApiConfig config)
    {
        _speedTestResults[config.Id] = new SpeedTestResult { ConfigId = config.Id, Status = SpeedTestStatus.Testing };
        OnPropertyChanged(nameof(Configs));

        var result = await _apiService.SpeedTestAsync(config);
        _speedTestResults[config.Id] = result;
        OnPropertyChanged(nameof(Configs));
    }

    // ========== Models ==========

    [RelayCommand]
    private async Task FetchModelsAsync(ApiConfig config)
    {
        IsLoadingModels = true;
        ModelError = null;
        AllModelList.Clear();
        ModelList.Clear();

        try
        {
            var all = await _apiService.FetchModelsAsync(config);
            AllModelList = new ObservableCollection<ModelInfo>(all);
            ModelList = new ObservableCollection<ModelInfo>(all.Where(m => SelectedTool.MatchesModel(m.Id)));
        }
        catch (Exception ex)
        {
            ModelError = ex.Message;
        }

        IsLoadingModels = false;
    }

    // ========== Helpers ==========

    private void Save()
    {
        _storage.Save(AppData);
    }

    private static string Sanitize(string input) =>
        input.Replace("\n", "").Replace("\r", "").Replace("\t", "").Trim();

    public void DismissAlert()
    {
        ShowAlert = false;
    }
}
