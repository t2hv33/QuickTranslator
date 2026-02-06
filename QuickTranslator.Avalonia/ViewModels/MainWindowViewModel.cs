using System;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Avalonia.Platform.Storage;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia;
using Avalonia.Input;
using Avalonia.Input.Platform;
using QuickTranslator.Avalonia.Services;
using QuickTranslator.Avalonia.Views;
using TranslatorEngine;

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

    // Mapping arrays for click synchronization between panels
    private CharRange[]? _chineseHanVietMappingArray;
    private CharRange[]? _chinesePhraseRanges;
    private CharRange[]? _vietPhraseRanges;
    private string _rawVietnameseText = ""; // Raw text from TranslatorEngine (for accurate mapping)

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
                // Real Han Viet conversion using TranslatorEngine with mapping
                HanVietText = _translationService.ConvertToHanViet(value, out _chineseHanVietMappingArray);
                
                // Convert to Vietnamese phrases (Việt Cú) with mapping
                string vietPhrase = _translationService.ConvertToVietnamesePhrase(value, out _chinesePhraseRanges, out _vietPhraseRanges);
                
                // Store raw Vietnamese text for accurate mapping
                _rawVietnameseText = vietPhrase;
                
                // IMPORTANT: Do NOT modify vietPhrase to keep mapping arrays accurate
                // ExtractFirstMeaning and CapitalizeVietnameseSentences change text length/positions
                // which breaks the mapping between Vietnamese text and Chinese text
                
                // NOTE: Commented out to preserve accurate mapping for click synchronization
                // If you need these features, they must recalculate mapping arrays
                
                // Extract only first meaning [0] if setting is enabled
                // if (VietPhraseShowOnlyFirstMeaning)
                // {
                //     vietPhrase = ExtractFirstMeaning(vietPhrase);
                // }
                
                // Apply Vietnamese sentence capitalization
                // VietnameseText = _translationService.CapitalizeVietnameseSentences(vietPhrase);
                
                // Use raw Vietnamese text directly to preserve mapping accuracy
                VietnameseText = vietPhrase;
                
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

            if (Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop
                && desktop.MainWindow != null)
            {
                var clipboard = desktop.MainWindow.Clipboard;
                if (clipboard != null)
                {
                    var text = await clipboard.GetTextAsync();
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

    #region Click Synchronization Methods

    /// <summary>
    /// Handle click on Chinese text - highlight corresponding HanViet and VietPhrase
    /// </summary>
    public void HandleChineseTextClick(int chineseCharIndex)
    {
        try
        {
            if (string.IsNullOrEmpty(ChineseText) || chineseCharIndex < 0 || chineseCharIndex >= ChineseText.Length)
                return;

            // Get meaning for clicked position
            int phraseLength;
            string meaning = TranslatorEngine.TranslatorEngine.ChineseToMeanings(
                ChineseText.Substring(chineseCharIndex), 
                out phraseLength
            );
            MeaningText = meaning.Replace("\\n", "\n").Replace("\\t", "\t");

            // Store the selected Chinese range for highlighting
            ChineseSelectionStart = chineseCharIndex;
            ChineseSelectionLength = phraseLength;
            OnPropertyChanged(nameof(ChineseSelectionStart));
            OnPropertyChanged(nameof(ChineseSelectionLength));
            
            // Calculate and set HanViet selection
            var hanVietRange = GetHanVietRangeFromChineseRange(chineseCharIndex, phraseLength);
            if (hanVietRange != null)
            {
                HanVietSelectionStart = hanVietRange.StartIndex;
                HanVietSelectionLength = hanVietRange.Length;
                OnPropertyChanged(nameof(HanVietSelectionStart));
                OnPropertyChanged(nameof(HanVietSelectionLength));
            }
            
            // Calculate and set VietPhrase selection
            var vietPhraseRange = GetVietPhraseRangeFromChineseIndex(chineseCharIndex);
            if (vietPhraseRange != null)
            {
                VietnameseSelectionStart = vietPhraseRange.StartIndex;
                VietnameseSelectionLength = vietPhraseRange.Length;
                OnPropertyChanged(nameof(VietnameseSelectionStart));
                OnPropertyChanged(nameof(VietnameseSelectionLength));
            }
            
            Services.Logger.Info($"Chinese click at index {chineseCharIndex}, phrase length {phraseLength}");
        }
        catch (Exception ex)
        {
            Services.Logger.Error($"Error in HandleChineseTextClick: {ex.Message}");
        }
    }

    /// <summary>
    /// Handle click on HanViet text - find corresponding Chinese position
    /// </summary>
    public void HandleHanVietTextClick(int hanVietCharIndex)
    {
        try
        {
            if (string.IsNullOrEmpty(HanVietText) || hanVietCharIndex < 0 || hanVietCharIndex >= HanVietText.Length)
                return;

            if (_chineseHanVietMappingArray == null || _chineseHanVietMappingArray.Length == 0)
                return;

            // Find which Chinese character corresponds to this HanViet position
            int chineseIndex = FindChineseIndexFromHanViet(hanVietCharIndex);
            if (chineseIndex >= 0)
            {
                HandleChineseTextClick(chineseIndex);
            }
            
            Services.Logger.Info($"HanViet click at index {hanVietCharIndex}, mapped to Chinese index {chineseIndex}");
        }
        catch (Exception ex)
        {
            Services.Logger.Error($"Error in HandleHanVietTextClick: {ex.Message}");
        }
    }

    /// <summary>
    /// Handle click on Vietnamese phrase text - find corresponding Chinese position
    /// </summary>
    public void HandleVietnameseTextClick(int vietPhraseCharIndex)
    {
        try
        {
            if (string.IsNullOrEmpty(VietnameseText) || vietPhraseCharIndex < 0 || vietPhraseCharIndex >= VietnameseText.Length)
                return;

            if (_vietPhraseRanges == null || _vietPhraseRanges.Length == 0)
                return;

            // Find which Chinese phrase corresponds to this Vietnamese position
            int chineseIndex = FindChineseIndexFromVietPhrase(vietPhraseCharIndex);
            if (chineseIndex >= 0)
            {
                HandleChineseTextClick(chineseIndex);
            }
            
            Services.Logger.Info($"VietPhrase click at index {vietPhraseCharIndex}, mapped to Chinese index {chineseIndex}");
        }
        catch (Exception ex)
        {
            Services.Logger.Error($"Error in HandleVietnameseTextClick: {ex.Message}");
        }
    }

    /// <summary>
    /// Find Chinese character index from HanViet text position
    /// </summary>
    private int FindChineseIndexFromHanViet(int hanVietCharIndex)
    {
        if (_chineseHanVietMappingArray == null)
            return -1;

        for (int i = 0; i < _chineseHanVietMappingArray.Length; i++)
        {
            if (_chineseHanVietMappingArray[i].IsInRange(hanVietCharIndex))
            {
                return i;
            }
        }
        
        return -1;
    }

    /// <summary>
    /// Find Chinese character index from VietPhrase text position
    /// </summary>
    private int FindChineseIndexFromVietPhrase(int vietPhraseCharIndex)
    {
        if (_vietPhraseRanges == null || _chinesePhraseRanges == null)
            return -1;

        for (int i = 0; i < _vietPhraseRanges.Length; i++)
        {
            if (_vietPhraseRanges[i].IsInRange(vietPhraseCharIndex))
            {
                // Return the start of the corresponding Chinese phrase
                return _chinesePhraseRanges[i].StartIndex;
            }
        }
        
        return -1;
    }

    /// <summary>
    /// Get HanViet range from Chinese range
    /// </summary>
    private CharRange? GetHanVietRangeFromChineseRange(int chineseStartIndex, int chineseLength)
    {
        if (_chineseHanVietMappingArray == null || chineseStartIndex < 0 || 
            chineseStartIndex >= _chineseHanVietMappingArray.Length)
            return null;

        int endIndex = Math.Min(chineseStartIndex + chineseLength - 1, _chineseHanVietMappingArray.Length - 1);
        if (endIndex < chineseStartIndex)
            return null;

        int startPos = _chineseHanVietMappingArray[chineseStartIndex].StartIndex;
        int endPos = _chineseHanVietMappingArray[endIndex].GetEndIndex();
        
        return new CharRange(startPos, endPos - startPos + 1);
    }

    /// <summary>
    /// Get VietPhrase range from Chinese index
    /// </summary>
    private CharRange? GetVietPhraseRangeFromChineseIndex(int chineseIndex)
    {
        if (_chinesePhraseRanges == null || _vietPhraseRanges == null)
            return null;

        for (int i = 0; i < _chinesePhraseRanges.Length; i++)
        {
            if (_chinesePhraseRanges[i].IsInRange(chineseIndex))
            {
                return _vietPhraseRanges[i];
            }
        }
        
        return null;
    }

    // Properties for text selection (used by UI for highlighting)
    public int ChineseSelectionStart { get; private set; }
    public int ChineseSelectionLength { get; private set; }
    public int HanVietSelectionStart { get; private set; }
    public int HanVietSelectionLength { get; private set; }
    public int VietnameseSelectionStart { get; private set; }
    public int VietnameseSelectionLength { get; private set; }

    /// <summary>
    /// Get Chinese text corresponding to Vietnamese text selection
    /// Uses raw Vietnamese text for accurate mapping
    /// </summary>
    public string GetChineseTextFromVietnameseSelection(int selectionStart, int selectionLength)
    {
        if (string.IsNullOrEmpty(ChineseText) || _vietPhraseRanges == null || _chinesePhraseRanges == null)
        {
            Services.Logger.Warning("Mapping arrays not available");
            return string.Empty;
        }

        // Note: selectionStart/selectionLength are from DISPLAY text (VietnameseText)
        // But mapping arrays point to RAW text (_rawVietnameseText)
        // For now, we'll try to map using the ranges directly
        // TODO: If ExtractFirstMeaning or CapitalizeVietnameseSentences significantly changes text,
        // we may need to map display positions back to raw positions first

        try
        {
            Services.Logger.Info($"Mapping Vietnamese selection: start={selectionStart}, length={selectionLength}");
            Services.Logger.Info($"Total Vietnamese phrases: {_vietPhraseRanges.Length}, Chinese phrases: {_chinesePhraseRanges.Length}");

            int selectionEnd = selectionStart + selectionLength;
            int startChineseIndex = -1;
            int endChineseIndex = -1;

            // Find the Chinese phrase ranges that overlap with the Vietnamese selection
            for (int i = 0; i < _vietPhraseRanges.Length; i++)
            {
                var vietRange = _vietPhraseRanges[i];
                var chineseRange = _chinesePhraseRanges[i];

                Services.Logger.Info($"  Phrase {i}: VietRange=[{vietRange.StartIndex},{vietRange.Length}], ChineseRange=[{chineseRange.StartIndex},{chineseRange.Length}]");

                // Check if this Vietnamese range overlaps with the selection
                if (vietRange.GetEndIndex() >= selectionStart && vietRange.StartIndex < selectionEnd)
                {
                    if (startChineseIndex == -1)
                    {
                        startChineseIndex = chineseRange.StartIndex;
                        Services.Logger.Info($"    -> Start match at Chinese index {startChineseIndex}");
                    }
                    endChineseIndex = chineseRange.GetEndIndex();
                    Services.Logger.Info($"    -> End match at Chinese index {endChineseIndex}");
                }
            }

            if (startChineseIndex >= 0 && endChineseIndex >= startChineseIndex)
            {
                int length = endChineseIndex - startChineseIndex + 1;
                if (startChineseIndex + length <= ChineseText.Length)
                {
                    string chineseText = ChineseText.Substring(startChineseIndex, length);
                    Services.Logger.Info($"Mapped to Chinese: '{chineseText}' at [{startChineseIndex},{length}]");
                    return chineseText;
                }
            }

            Services.Logger.Warning($"Could not map Vietnamese selection to Chinese text");
            return string.Empty;
        }
        catch (Exception ex)
        {
            Services.Logger.Error($"Error in GetChineseTextFromVietnameseSelection: {ex.Message}");
            return string.Empty;
        }
    }

    #endregion
}
