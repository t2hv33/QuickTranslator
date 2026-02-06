using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Platform.Storage;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using QuickTranslator.Avalonia.Services;

namespace QuickTranslator.Avalonia.ViewModels;

public partial class SettingsViewModel : ViewModelBase
{
    private readonly TranslationService _translationService;

    [ObservableProperty]
    private int _vietPhraseCount;

    [ObservableProperty]
    private int _phienAmCount;

    [ObservableProperty]
    private int _namesCount;

    [ObservableProperty]
    private int _namesPhuCount;

    [ObservableProperty]
    private string _dictionaryStatus = "Loading...";

    [ObservableProperty]
    private string _workingDirectory = "";

    [ObservableProperty]
    private string _vietPhrasePath = "";

    [ObservableProperty]
    private string _phienAmPath = "";

    [ObservableProperty]
    private string _namesPath = "";

    [ObservableProperty]
    private string _lacVietPath = "";

    [ObservableProperty]
    private string _thieuChuuPath = "";

    [ObservableProperty]
    private string _configFileStatus = "";

    [ObservableProperty]
    private string _optionalDictionaries = "";

    [ObservableProperty]
    private bool _showOnlyFirstMeaning = true;

    [ObservableProperty]
    private bool _prioritizeNames = true; // Default to true per user request

    [ObservableProperty]
    private int _translationAlgorithm = 2; // 0-based index: 2 = Algorithm 3

    [ObservableProperty]
    private int _wrapType = 0; // 0 = no wrap

    [ObservableProperty]
    private string _logFilePath = "";

    [ObservableProperty]
    private string _logSummary = "";

    // Theme Settings
    [ObservableProperty]
    private int _fontFamilyIndex = 0; // 0=Arial

    [ObservableProperty]
    private int _fontSizeIndex = 1; // 1=14pt

    [ObservableProperty]
    private int _backgroundColorIndex = 0; // 0=White

    [ObservableProperty]
    private int _textBrightnessIndex = 1; // 1=Dark

    [ObservableProperty]
    private int _lineSpacingIndex = 1; // 1=1.2

    public SettingsViewModel()
    {
        _translationService = new TranslationService();
        LoadSettings();
    }

    private void LoadSettings()
    {
        try
        {
            // Get working directory
            WorkingDirectory = Directory.GetCurrentDirectory();

            // Get log info
            LogFilePath = Logger.GetLogFilePath();
            LogSummary = Logger.GetLogSummary();

            // Get dictionary statistics using TranslatorEngine static methods
            VietPhraseCount = TranslatorEngine.TranslatorEngine.GetVietPhraseDictionaryCount();
            PhienAmCount = TranslatorEngine.TranslatorEngine.GetPhienAmDictionaryCount();
            NamesCount = TranslatorEngine.TranslatorEngine.GetNameDictionaryCount(true);
            NamesPhuCount = TranslatorEngine.TranslatorEngine.GetNameDictionaryCount(false);

            // Check dictionary paths
            var configPath = Path.Combine(WorkingDirectory, "Dictionaries.config");
            if (File.Exists(configPath))
            {
                ConfigFileStatus = $"✅ Found: {configPath}";
                LoadDictionaryPaths(configPath);
            }
            else
            {
                ConfigFileStatus = $"❌ Not Found: {configPath}";
            }

            // Status
            if (VietPhraseCount > 0 && PhienAmCount > 0)
            {
                DictionaryStatus = $"✅ Loaded successfully ({VietPhraseCount + PhienAmCount:N0} total entries)";
            }
            else
            {
                DictionaryStatus = "⚠️ Some dictionaries not loaded";
            }

            // Optional dictionaries status
            var optional = new System.Text.StringBuilder();
            optional.AppendLine("CEDict: Not configured (optional)");
            optional.AppendLine("ChinesePhienAmEnglish: Not configured (optional)");
            optional.AppendLine("LuatNhan: Not configured (optional)");
            optional.AppendLine("IgnoredChinesePhrases: Not configured (optional)");
            OptionalDictionaries = optional.ToString();
        }
        catch (Exception ex)
        {
            DictionaryStatus = $"❌ Error: {ex.Message}";
        }
    }

    private void LoadDictionaryPaths(string configPath)
    {
        try
        {
            var lines = File.ReadAllLines(configPath);
            foreach (var line in lines)
            {
                if (string.IsNullOrWhiteSpace(line) || line.StartsWith("#"))
                    continue;

                if (line.Contains("="))
                {
                    var parts = line.Split('=');
                    var key = parts[0].Trim();
                    var value = parts.Length > 1 ? parts[1].Trim() : "";

                    if (string.IsNullOrWhiteSpace(value))
                        continue;

                    var fullPath = Path.IsPathRooted(value) 
                        ? value 
                        : Path.Combine(WorkingDirectory, value);

                    var exists = File.Exists(fullPath) ? "✅" : "❌";

                    switch (key)
                    {
                        case "VietPhrase":
                            VietPhrasePath = $"{exists} {fullPath}";
                            break;
                        case "ChinesePhienAmWords":
                            PhienAmPath = $"{exists} {fullPath}";
                            break;
                        case "Names":
                            NamesPath = $"{exists} {fullPath}";
                            break;
                        case "LacViet":
                            LacVietPath = $"{exists} {fullPath}";
                            break;
                        case "ThieuChuu":
                            ThieuChuuPath = $"{exists} {fullPath}";
                            break;
                    }
                }
            }
        }
        catch (Exception ex)
        {
            ConfigFileStatus += $"\n⚠️ Error reading config: {ex.Message}";
        }
    }

    [RelayCommand]
    private void ReloadDictionaries()
    {
        try
        {
            DictionaryStatus = "🔄 Reloading...";
            TranslatorEngine.TranslatorEngine.LoadDictionaries();
            LoadSettings();
        }
        catch (Exception ex)
        {
            DictionaryStatus = $"❌ Reload failed: {ex.Message}";
        }
    }

    [RelayCommand]
    private async Task BrowseVietPhrase()
    {
        await BrowseDictionaryFile("VietPhrase", "VietPhrase.txt", ".txt");
    }

    [RelayCommand]
    private async Task BrowsePhienAm()
    {
        await BrowseDictionaryFile("ChinesePhienAmWords", "ChinesePhienAmWords.txt", ".txt");
    }

    [RelayCommand]
    private async Task BrowseNames()
    {
        await BrowseDictionaryFile("Names", "Names.txt", ".txt");
    }

    [RelayCommand]
    private async Task BrowseLacViet()
    {
        await BrowseDictionaryFile("LacViet", "LacViet.txt", ".txt");
    }

    [RelayCommand]
    private async Task BrowseThieuChuu()
    {
        await BrowseDictionaryFile("ThieuChuu", "ThieuChuu.txt", ".txt");
    }

    private async Task BrowseDictionaryFile(string configKey, string suggestedFileName, string fileExtension)
    {
        try
        {
            if (Application.Current?.ApplicationLifetime is not IClassicDesktopStyleApplicationLifetime desktop)
                return;

            var storageProvider = desktop.MainWindow?.StorageProvider;
            if (storageProvider == null)
                return;

            var files = await storageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
            {
                Title = $"Chọn file {configKey}",
                AllowMultiple = false,
                FileTypeFilter = new[]
                {
                    new FilePickerFileType("Text Files")
                    {
                        Patterns = new[] { "*.txt" }
                    },
                    FilePickerFileTypes.All
                }
            });

            if (files.Count > 0)
            {
                var selectedPath = files[0].Path.LocalPath;
                
                // Update config file
                UpdateConfigFile(configKey, selectedPath);
                
                // Reload settings
                LoadSettings();
                
                // Reload dictionaries
                ReloadDictionaries();
            }
        }
        catch (Exception ex)
        {
            ConfigFileStatus = $"❌ Browse error: {ex.Message}";
        }
    }

    private void UpdateConfigFile(string key, string newPath)
    {
        try
        {
            var configPath = Path.Combine(WorkingDirectory, "Dictionaries.config");
            
            if (!File.Exists(configPath))
            {
                // Create new config file
                var defaultConfig = new System.Text.StringBuilder();
                defaultConfig.AppendLine("# Dictionary Configuration File for QuickTranslator");
                defaultConfig.AppendLine("# Format: Key=RelativePath or AbsolutePath");
                defaultConfig.AppendLine();
                defaultConfig.AppendLine("# Chinese-Vietnamese Dictionary");
                defaultConfig.AppendLine("ChinesePhienAmWords=Resources/ChinesePhienAmWords.txt");
                defaultConfig.AppendLine();
                defaultConfig.AppendLine("# Vietnamese Phrase Dictionary");
                defaultConfig.AppendLine("VietPhrase=VietPhrase/VietPhrase.txt");
                defaultConfig.AppendLine();
                defaultConfig.AppendLine("# Names Dictionaries");
                defaultConfig.AppendLine("Names=Names.txt");
                defaultConfig.AppendLine("NamesPhu=Names2/Giáo Hoa Bức Hôn.txt");
                defaultConfig.AppendLine();
                defaultConfig.AppendLine("# Supporting Dictionaries");
                defaultConfig.AppendLine("LacViet=Resources/LacViet.txt");
                defaultConfig.AppendLine("ThieuChuu=Resources/ThieuChuu.txt");
                defaultConfig.AppendLine("Pronouns=Resources/Pronouns.txt");
                defaultConfig.AppendLine();
                defaultConfig.AppendLine("# Optional Dictionaries (empty values = not available)");
                defaultConfig.AppendLine("ChinesePhienAmEnglishWords=");
                defaultConfig.AppendLine("CEDict=");
                defaultConfig.AppendLine("Babylon=");
                defaultConfig.AppendLine("IgnoredChinesePhrases=");
                defaultConfig.AppendLine("LuatNhan=");
                defaultConfig.AppendLine();
                defaultConfig.AppendLine("# Algorithm Configuration");
                defaultConfig.AppendLine("ThuatToanNhan=3");
                
                File.WriteAllText(configPath, defaultConfig.ToString());
            }

            // Read existing config
            var lines = File.ReadAllLines(configPath).ToList();
            bool keyFound = false;

            // Update existing key or add new one
            for (int i = 0; i < lines.Count; i++)
            {
                var line = lines[i];
                if (!string.IsNullOrWhiteSpace(line) && !line.StartsWith("#") && line.StartsWith(key + "="))
                {
                    lines[i] = $"{key}={newPath}";
                    keyFound = true;
                    break;
                }
            }

            if (!keyFound)
            {
                lines.Add($"{key}={newPath}");
            }

            // Save back to file
            File.WriteAllLines(configPath, lines);
            
            ConfigFileStatus = $"✅ Updated {key} in config";
        }
        catch (Exception ex)
        {
            ConfigFileStatus = $"❌ Update config error: {ex.Message}";
        }
    }

    [RelayCommand]
    private void ApplyTheme()
    {
        try
        {
            // Save theme settings to config
            var configPath = Path.Combine(WorkingDirectory, "Theme.config");
            var themeConfig = new[]
            {
                $"FontFamily={FontFamilyIndex}",
                $"FontSize={FontSizeIndex}",
                $"BackgroundColor={BackgroundColorIndex}",
                $"TextBrightness={TextBrightnessIndex}",
                $"LineSpacing={LineSpacingIndex}"
            };
            
            File.WriteAllLines(configPath, themeConfig);
            
            Services.Logger.Info($"Theme applied: Font={GetFontFamilyName()}, Size={GetFontSize()}pt, BG={GetBackgroundColor()}");
            
            ConfigFileStatus = "✅ Theme đã được áp dụng! Khởi động lại ứng dụng để xem thay đổi.";
        }
        catch (Exception ex)
        {
            ConfigFileStatus = $"❌ Apply theme error: {ex.Message}";
            Services.Logger.Error($"Error applying theme: {ex.Message}");
        }
    }

    private string GetFontFamilyName()
    {
        return FontFamilyIndex switch
        {
            0 => "Arial",
            1 => "Times New Roman",
            2 => "Georgia",
            3 => "Palatino",
            4 => "Bookerly",
            5 => "Microsoft YaHei",
            _ => "Arial"
        };
    }

    private int GetFontSize()
    {
        return FontSizeIndex switch
        {
            0 => 12,
            1 => 14,
            2 => 16,
            3 => 18,
            4 => 20,
            _ => 14
        };
    }

    private string GetBackgroundColor()
    {
        return BackgroundColorIndex switch
        {
            0 => "#FFFFFF", // White
            1 => "#FFF8E1", // Kindle cream
            2 => "#F5F0E6", // Sepia
            3 => "#E0E0E0", // Light gray
            4 => "#2C2C2C", // Dark
            _ => "#FFFFFF"
        };
    }

    [RelayCommand]
    private void OpenLogFile()
    {
        try
        {
            var logPath = Logger.GetLogFilePath();
            if (File.Exists(logPath))
            {
                // Open with default text editor
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
                {
                    FileName = logPath,
                    UseShellExecute = true
                });
                
                Logger.Info("Opened log file from Settings");
            }
            else
            {
                Logger.Warning("Log file not found");
            }
        }
        catch (Exception ex)
        {
            Logger.Error("Failed to open log file", ex);
        }
    }
}
