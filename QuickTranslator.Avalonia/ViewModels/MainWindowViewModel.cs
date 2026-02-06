using System;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Avalonia.Platform.Storage;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia;
using Avalonia.Input.Platform;
using QuickTranslator.Avalonia.Services;
using QuickTranslator.Avalonia.Views;

namespace QuickTranslator.Avalonia.ViewModels;

public partial class MainWindowViewModel : ViewModelBase
{
    private readonly TranslationService _translationService;

    [ObservableProperty]
    private string _chineseText = "";

    [ObservableProperty]
    private string _selectedChineseText = ""; // Track selected text for context menu

    [ObservableProperty]
    private string _hanVietText = "";

    [ObservableProperty]
    private string _vietnameseText = "";

    [ObservableProperty]
    private string _meaningText = "";

    [ObservableProperty]
    private string _statusText = "Ready";

    [ObservableProperty]
    private string _wordCount = "Words: 0";

    [ObservableProperty]
    private bool _vietPhraseShowOnlyFirstMeaning = true;

    [ObservableProperty]
    private int _vietPhraseWrapType = 0; // 0=no wrap, 1=brackets []

    // Theme properties
    [ObservableProperty]
    private string _themeFontFamily = "Arial";

    [ObservableProperty]
    private int _themeFontSize = 16; // Increased for better readability

    [ObservableProperty]
    private string _themeBackgroundColor = "#FFFFFF";

    [ObservableProperty]
    private string _themeTextColor = "#333333";

    [ObservableProperty]
    private double _themeLineHeight = 1.6; // Increased for better readability

    public MainWindowViewModel()
    {
        // Initialize TranslationService with real dictionary loading
        _translationService = new TranslationService();
        
        // Load theme settings
        LoadTheme();
        
        StatusText = "TranslatorEngine loaded - Ready to translate!";
        MeaningText = _translationService.GetStatistics();
    }

    private void LoadTheme()
    {
        try
        {
            var theme = Services.ThemeService.LoadTheme();
            ThemeFontFamily = theme.FontFamily;
            ThemeFontSize = theme.FontSize;
            ThemeBackgroundColor = theme.BackgroundColor;
            ThemeTextColor = theme.TextColor;
            ThemeLineHeight = theme.LineSpacing;
            
            Services.Logger.Info($"Theme applied to UI: {ThemeFontFamily} {ThemeFontSize}pt");
        }
        catch (Exception ex)
        {
            Services.Logger.Warning($"Error loading theme: {ex.Message}");
        }
    }

    partial void OnChineseTextChanged(string value)
    {
        if (!string.IsNullOrEmpty(value))
        {
            WordCount = $"Characters: {value.Length}";
            StatusText = "Converting to Hán Việt...";
            
            try
            {
                // Real Han Viet conversion using TranslatorEngine
                HanVietText = _translationService.ConvertToHanViet(value);
                
                // Convert to Vietnamese phrases (Việt Cú)
                string vietPhrase = _translationService.ConvertToVietnamesePhrase(value);
                
                // Extract only first meaning [0] if setting is enabled
                if (VietPhraseShowOnlyFirstMeaning)
                {
                    vietPhrase = ExtractFirstMeaning(vietPhrase);
                }
                
                // Apply Vietnamese sentence capitalization
                VietnameseText = _translationService.CapitalizeVietnameseSentences(vietPhrase);
                
                // Real dictionary lookup
                MeaningText = _translationService.GetMeaning(value);
                
                StatusText = "✅ Conversion complete!";
            }
            catch (Exception ex)
            {
                StatusText = $"❌ Error: {ex.Message}";
                HanVietText = "[Conversion error]";
                VietnameseText = "[Translation error]";
                MeaningText = $"Error: {ex.Message}";
            }
        }
        else
        {
            WordCount = "Characters: 0";
            HanVietText = "";
            VietnameseText = "";
            MeaningText = _translationService.GetStatistics();
            StatusText = "Ready";
        }
    }

    [RelayCommand]
    private void OpenFile()
    {
        StatusText = "Opening file...";
        
        try
        {
            // Demo: Load sample Chinese text
            ChineseText = "欢迎使用快速翻译器\n" +
                          "這是一個演示文本\n" +
                          "现在使用真实的翻译引擎!\n\n" +
                          "Try typing Chinese characters here!\n" +
                          "TranslatorEngine is now connected and working! ✅";
            
            StatusText = "Demo file loaded - Try editing the Chinese text!";
        }
        catch (Exception ex)
        {
            StatusText = $"Error opening file: {ex.Message}";
        }
    }

    [RelayCommand]
    private void Save()
    {
        StatusText = "Saving...";
        
        try
        {
            // Create a save summary
            var content = $"Chinese:\n{ChineseText}\n\n" +
                         $"Hán Việt:\n{HanVietText}\n\n" +
                         $"Vietnamese:\n{VietnameseText}\n\n" +
                         $"Dictionary:\n{MeaningText}";
            
            var savePath = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.Desktop),
                $"Translation_{DateTime.Now:yyyyMMdd_HHmmss}.txt"
            );
            
            if (_translationService.SaveFile(savePath, content))
            {
                StatusText = $"✅ Saved to: {savePath}";
            }
            else
            {
                StatusText = "❌ Save failed";
            }
        }
        catch (Exception ex)
        {
            StatusText = $"❌ Save error: {ex.Message}";
        }
    }

    [RelayCommand]
    private async Task TranslateFromClipboard()
    {
        try
        {
            StatusText = "📋 Reading from clipboard...";

            var clipboard = Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop
                ? desktop.MainWindow?.Clipboard
                : null;

            if (clipboard != null)
            {
                var text = await clipboard.GetTextAsync() ?? "";
                if (!string.IsNullOrWhiteSpace(text))
                {
                    ChineseText = text;
                    StatusText = $"✅ Pasted {text.Length} characters from clipboard";
                }
                else
                {
                    StatusText = "⚠️ Clipboard is empty";
                }
            }
        }
        catch (Exception ex)
        {
            StatusText = $"❌ Clipboard error: {ex.Message}";
        }
    }

    [RelayCommand]
    private void OpenSettings()
    {
        try
        {
            var settingsWindow = new SettingsWindow();
            
            if (Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop
                && desktop.MainWindow != null)
            {
                settingsWindow.ShowDialog(desktop.MainWindow);
            }
        }
        catch (Exception ex)
        {
            StatusText = $"❌ Settings error: {ex.Message}";
        }
    }

    // Dictionary Update Commands (from Chinese TextBox)
    [RelayCommand]
    private void UpdateVietPhrase()
    {
        OpenUpdateDictionaryWindow(UpdateDictionaryViewModel.DictionaryType.VietPhrase);
    }

    [RelayCommand]
    private void UpdateName()
    {
        OpenUpdateDictionaryWindow(UpdateDictionaryViewModel.DictionaryType.Name);
    }

    [RelayCommand]
    private void UpdateNamePhu()
    {
        OpenUpdateDictionaryWindow(UpdateDictionaryViewModel.DictionaryType.NamePhu);
    }

    [RelayCommand]
    private void UpdatePhienAm()
    {
        OpenUpdateDictionaryWindow(UpdateDictionaryViewModel.DictionaryType.PhienAm);
    }

    // Dictionary Update Commands (from Vietnamese TextBox with selection)
    [RelayCommand]
    private void UpdateVietPhraseFromSelection()
    {
        OpenUpdateDictionaryWindow(UpdateDictionaryViewModel.DictionaryType.VietPhrase);
    }

    [RelayCommand]
    private void UpdateNameFromSelection()
    {
        OpenUpdateDictionaryWindow(UpdateDictionaryViewModel.DictionaryType.Name);
    }

    [RelayCommand]
    private void UpdateNamePhuFromSelection()
    {
        OpenUpdateDictionaryWindow(UpdateDictionaryViewModel.DictionaryType.NamePhu);
    }

    [RelayCommand]
    private void UpdatePhienAmFromSelection()
    {
        OpenUpdateDictionaryWindow(UpdateDictionaryViewModel.DictionaryType.PhienAm);
    }

    private void OpenUpdateDictionaryWindow(UpdateDictionaryViewModel.DictionaryType dictionaryType)
    {
        try
        {
            // Use selected text if available, otherwise use first line or full text
            string textToUpdate;
            
            if (!string.IsNullOrWhiteSpace(SelectedChineseText))
            {
                // Use selected text (user highlighted specific text)
                textToUpdate = SelectedChineseText.Trim();
                Services.Logger.Info($"Using selected text: '{textToUpdate}'");
            }
            else if (!string.IsNullOrWhiteSpace(ChineseText))
            {
                // No selection - use first line only
                var lines = ChineseText.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
                textToUpdate = lines.Length > 0 ? lines[0].Trim() : ChineseText.Trim();
                Services.Logger.Info($"No selection, using first line: '{textToUpdate}'");
            }
            else
            {
                StatusText = "⚠️ Vui lòng nhập hoặc chọn văn bản tiếng Trung!";
                return;
            }
            
            if (string.IsNullOrWhiteSpace(textToUpdate))
            {
                StatusText = "⚠️ Vui lòng nhập văn bản tiếng Trung trước!";
                return;
            }

            var viewModel = new UpdateDictionaryViewModel(textToUpdate, dictionaryType, () =>
            {
                // Refresh translation after dictionary update
                OnChineseTextChanged(ChineseText);
                StatusText = "✅ Đã cập nhật từ điển và làm mới bản dịch!";
            });

            var window = new UpdateDictionaryWindow
            {
                DataContext = viewModel
            };

            if (Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop
                && desktop.MainWindow != null)
            {
                window.ShowDialog(desktop.MainWindow);
            }
        }
        catch (Exception ex)
        {
            StatusText = $"❌ Error: {ex.Message}";
            Services.Logger.Error($"Error opening update dictionary window: {ex.Message}");
        }
    }

    /// <summary>
    /// Extract only the first meaning [0] from VietPhrase result
    /// Meanings are separated by / or |
    /// Example: "người/kẻ/bọn" -> "người", "[đi/tới/lại]" -> "đi"
    /// </summary>
    private string ExtractFirstMeaning(string vietPhrase)
    {
        if (string.IsNullOrWhiteSpace(vietPhrase))
            return vietPhrase;

        try
        {
            var result = new System.Text.StringBuilder();
            var words = vietPhrase.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);

            foreach (var word in words)
            {
                // Remove brackets if present
                string cleanWord = word.Trim('[', ']');
                
                // Extract first meaning before / or |
                if (cleanWord.Contains('/') || cleanWord.Contains('|'))
                {
                    var meanings = cleanWord.Split(new[] { '/', '|' }, StringSplitOptions.RemoveEmptyEntries);
                    if (meanings.Length > 0)
                    {
                        result.Append(meanings[0]);
                    }
                    else
                    {
                        result.Append(cleanWord); // Fallback to original if split fails
                    }
                }
                else
                {
                    result.Append(cleanWord);
                }
                
                result.Append(' ');
            }

            return result.ToString().Trim();
        }
        catch (Exception ex)
        {
            Services.Logger.Error($"Error in ExtractFirstMeaning: {ex.Message}");
            Services.Logger.Error($"Stack trace: {ex.StackTrace}");
            return vietPhrase; // Return original if extraction fails
        }
    }
}
