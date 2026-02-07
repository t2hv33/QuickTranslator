using System;
using System.Collections.Generic;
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

    [ObservableProperty]
    private string _themeSelectionBrush = "#B3D4FC"; // Default light blue selection

    [ObservableProperty]
    private string _themeSelectionForeground = "#000000"; // Default black text on selection
    
    [ObservableProperty]
    private string _syncHighlightBrush = "#FF5252"; // Red highlight for synchronization
    
    [ObservableProperty]
    private string _syncHighlightForeground = "#FFFFFF"; // White text on red background

    // Mapping arrays for click synchronization between panels
    private CharRange[]? _chineseHanVietMappingArray;
    private CharRange[]? _chinesePhraseRanges;
    private CharRange[]? _vietPhraseRanges;
    private string _rawVietnameseText = ""; // Raw text from TranslatorEngine (for accurate mapping)
    private Dictionary<int, int> _processedToRawPositionMap = new Dictionary<int, int>(); // Map processed position to raw position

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
            
            // Set selection colors based on theme
            // For dark themes (dark background), use light selection
            // For light themes (light background), use dark selection
            if (IsDarkBackground(theme.BackgroundColor))
            {
                ThemeSelectionBrush = "#4A90E2"; // Bright blue for dark themes
                ThemeSelectionForeground = "#FFFFFF"; // White text
            }
            else
            {
                ThemeSelectionBrush = "#B3D4FC"; // Light blue for light themes
                ThemeSelectionForeground = theme.TextColor; // Use theme text color
            }
            
            Services.Logger.Info($"Theme applied to UI: {ThemeFontFamily} {ThemeFontSize}pt");
        }
        catch (Exception ex)
        {
            Services.Logger.Warning($"Error loading theme: {ex.Message}");
        }
    }

    private bool IsDarkBackground(string colorHex)
    {
        try
        {
            // Remove # if present
            colorHex = colorHex.TrimStart('#');
            
            // Convert hex to RGB
            int r = Convert.ToInt32(colorHex.Substring(0, 2), 16);
            int g = Convert.ToInt32(colorHex.Substring(2, 2), 16);
            int b = Convert.ToInt32(colorHex.Substring(4, 2), 16);
            
            // Calculate luminance (perceived brightness)
            double luminance = (0.299 * r + 0.587 * g + 0.114 * b) / 255.0;
            
            // Consider dark if luminance < 0.5
            return luminance < 0.5;
        }
        catch
        {
            return false; // Default to light theme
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
                
                // Store raw Vietnamese text for accurate mapping (IMPORTANT: must be unmodified)
                _rawVietnameseText = vietPhrase;
                
                // Create display version with processing
                string displayText = vietPhrase;
                
                // Build position mapping from processed text to raw text
                BuildPositionMapping(vietPhrase, ref displayText);
                
                // Set VietnameseText for display (this is what user sees)
                VietnameseText = displayText;
                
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
                    var text = await clipboard.TryGetTextAsync();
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
                
                // Extract first meaning before / | or \
                if (cleanWord.Contains('/') || cleanWord.Contains('|') || cleanWord.Contains('\\'))
                {
                    var meanings = cleanWord.Split(new[] { '/', '|', '\\' }, StringSplitOptions.RemoveEmptyEntries);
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

    // Event for requesting UI scroll operation (since ViewModel can't directly control View)
    public event Action<int>? ScrollChineseTextToIndex;
    
    // Events for updating TextBox selections (to highlight text)
    public event Action<int, int>? UpdateChineseSelection;
    public event Action<int, int>? UpdateVietnameseSelection;
    public event Action<int, int>? UpdateHanVietSelection;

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
            
            // Trigger UI update for Chinese TextBox selection
            UpdateChineseSelection?.Invoke(chineseCharIndex, phraseLength);
            
            // Calculate and set HanViet selection
            var hanVietRange = GetHanVietRangeFromChineseRange(chineseCharIndex, phraseLength);
            if (hanVietRange != null)
            {
                HanVietSelectionStart = hanVietRange.StartIndex;
                HanVietSelectionLength = hanVietRange.Length;
                OnPropertyChanged(nameof(HanVietSelectionStart));
                OnPropertyChanged(nameof(HanVietSelectionLength));
                
                // Trigger UI update for HanViet TextBox selection
                UpdateHanVietSelection?.Invoke(hanVietRange.StartIndex, hanVietRange.Length);
            }
            
            // Calculate and set VietPhrase selection
            var vietPhraseRange = GetVietPhraseRangeFromChineseIndex(chineseCharIndex);
            if (vietPhraseRange != null)
            {
                VietnameseSelectionStart = vietPhraseRange.StartIndex;
                VietnameseSelectionLength = vietPhraseRange.Length;
                OnPropertyChanged(nameof(VietnameseSelectionStart));
                OnPropertyChanged(nameof(VietnameseSelectionLength));
                
                // Trigger UI update for Vietnamese TextBox selection
                UpdateVietnameseSelection?.Invoke(vietPhraseRange.StartIndex, vietPhraseRange.Length);
            }
            
            // Request UI to scroll Chinese TextBox to the selected position
            ScrollChineseTextToIndex?.Invoke(chineseCharIndex);
            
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
    /// Build mapping between processed text positions and raw text positions
    /// This allows accurate click synchronization even when text is modified
    /// </summary>
    private void BuildPositionMapping(string rawText, ref string processedText)
    {
        _processedToRawPositionMap.Clear();
        
        // Start with raw text
        string workingText = rawText;
        
        // Step 1: Apply ExtractFirstMeaning if enabled
        if (VietPhraseShowOnlyFirstMeaning)
        {
            workingText = ExtractFirstMeaning(workingText);
        }
        
        // Step 2: Apply CapitalizeVietnameseSentences
        // Note: Capitalization doesn't change text length, only case
        workingText = _translationService.CapitalizeVietnameseSentences(workingText);
        
        // Build simple mapping: for now, since ExtractFirstMeaning can significantly change text,
        // we'll use word-based mapping instead of character-based
        // A more sophisticated approach would track each character transformation
        
        processedText = workingText;
        
        // For word-based mapping, we'll map based on word boundaries
        // This is a simplified approach - exact char mapping would need tracking through each transformation
        // For now, we'll use a heuristic: find the closest word boundary in raw text
    }

    /// <summary>
    /// Find Chinese character index from VietPhrase text position
    /// IMPORTANT: Must handle case where VietnameseText is modified (ExtractFirstMeaning, Capitalize)
    /// Uses word-based matching to find corresponding position in raw text
    /// </summary>
    private int FindChineseIndexFromVietPhrase(int vietPhraseCharIndex)
    {
        if (_vietPhraseRanges == null || _chinesePhraseRanges == null)
            return -1;

        // Get the word around the clicked position in processed text
        string clickedWord = GetWordAtPosition(VietnameseText, vietPhraseCharIndex);
        if (string.IsNullOrEmpty(clickedWord))
            return -1;
            
        Services.Logger.Info($"Clicked word in processed text: '{clickedWord}' at position {vietPhraseCharIndex}");
        
        // Find this word in raw Vietnamese text to get the raw position
        int rawPosition = FindWordPositionInRawText(clickedWord, vietPhraseCharIndex);
        if (rawPosition < 0)
        {
            Services.Logger.Warning($"Could not find word '{clickedWord}' in raw text, using approximate mapping");
            // Fallback: use the position ranges we have
            rawPosition = vietPhraseCharIndex;
        }
        
        Services.Logger.Info($"Mapped to raw text position: {rawPosition}");

        // Now find which phrase range contains this raw position
        for (int i = 0; i < _vietPhraseRanges.Length; i++)
        {
            if (_vietPhraseRanges[i].IsInRange(rawPosition))
            {
                Services.Logger.Info($"Found range {i}: raw Vietnamese [{_vietPhraseRanges[i].StartIndex}, {_vietPhraseRanges[i].Length}] -> Chinese index {_chinesePhraseRanges[i].StartIndex}");
                // Return the start of the corresponding Chinese phrase
                return _chinesePhraseRanges[i].StartIndex;
            }
        }
        
        return -1;
    }
    
    /// <summary>
    /// Get the word at the specified position
    /// </summary>
    private string GetWordAtPosition(string text, int position)
    {
        if (string.IsNullOrEmpty(text) || position < 0 || position >= text.Length)
            return "";
            
        // Find word boundaries (space, comma, period, etc.)
        int start = position;
        int end = position;
        
        // Expand left to word start
        while (start > 0 && !IsWordBoundary(text[start - 1]))
            start--;
            
        // Expand right to word end
        while (end < text.Length && !IsWordBoundary(text[end]))
            end++;
            
        return text.Substring(start, end - start).Trim();
    }
    
    /// <summary>
    /// Check if character is a word boundary
    /// </summary>
    private bool IsWordBoundary(char c)
    {
        return char.IsWhiteSpace(c) || c == ',' || c == '.' || c == '?' || c == '!' || c == ';' || c == ':' || c == '\n';
    }
    
    /// <summary>
    /// Find the position of a word in raw Vietnamese text
    /// Searches near the approximate position first
    /// </summary>
    private int FindWordPositionInRawText(string word, int approximatePosition)
    {
        if (string.IsNullOrEmpty(_rawVietnameseText) || string.IsNullOrEmpty(word))
            return -1;
            
        // Strategy: Search for the word near the approximate position
        // ExtractFirstMeaning typically makes text shorter, so raw position might be slightly after
        
        // Search window: +/- 100 chars around approximate position
        int searchStart = Math.Max(0, approximatePosition - 100);
        int searchEnd = Math.Min(_rawVietnameseText.Length, approximatePosition + 200);
        
        // Search in the window
        int index = _rawVietnameseText.IndexOf(word, searchStart, searchEnd - searchStart, StringComparison.OrdinalIgnoreCase);
        if (index >= 0)
            return index;
            
        // If not found in window, search entire text
        index = _rawVietnameseText.IndexOf(word, StringComparison.OrdinalIgnoreCase);
        return index;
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
