using System;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using QuickTranslator.Avalonia.Services;
using QuickTranslator.Avalonia.Views;
using TranslatorEngine;

namespace QuickTranslator.Avalonia.ViewModels;

public partial class UpdateDictionaryViewModel : ViewModelBase
{
    public enum DictionaryType
    {
        VietPhrase,
        Name,
        NamePhu,
        PhienAm
    }

    private readonly TranslationService _translationService;
    private readonly DictionaryType _dictionaryType;
    private readonly Action? _onUpdated;

    [ObservableProperty]
    private string _windowTitle = "Cập Nhật Từ Điển";

    [ObservableProperty]
    private string _chineseText = "";

    [ObservableProperty]
    private bool _isChineseReadOnly = true;

    [ObservableProperty]
    private string _hanVietText = "";

    [ObservableProperty]
    private string _vietnameseText = "";

    [ObservableProperty]
    private string _valueLabel = "Nghĩa tiếng Việt:";

    [ObservableProperty]
    private bool _sortAfterUpdate = true;

    [ObservableProperty]
    private string _statusText = "";

    [ObservableProperty]
    private string _entryCountText = "";

    [ObservableProperty]
    private bool _canDelete = false;

    public UpdateDictionaryViewModel()
    {
        _translationService = new TranslationService();
        _dictionaryType = DictionaryType.VietPhrase;
    }

    public UpdateDictionaryViewModel(string selectedText, DictionaryType dictionaryType, Action? onUpdated = null)
    {
        _translationService = new TranslationService();
        _dictionaryType = dictionaryType;
        _onUpdated = onUpdated;

        // Set window title and labels based on dictionary type
        switch (dictionaryType)
        {
            case DictionaryType.VietPhrase:
                WindowTitle = "Cập Nhật VietPhrase";
                ValueLabel = "VietPhrase:";
                EntryCountText = $"Tổng số: {TranslatorEngine.TranslatorEngine.GetVietPhraseDictionaryCount():N0} entries";
                break;
            case DictionaryType.Name:
                WindowTitle = "Cập Nhật Name (Chính)";
                ValueLabel = "Name:";
                EntryCountText = $"Tổng số: {TranslatorEngine.TranslatorEngine.GetNameDictionaryCount(true):N0} entries";
                break;
            case DictionaryType.NamePhu:
                WindowTitle = "Cập Nhật Name (Phụ)";
                ValueLabel = "Name (Phụ):";
                EntryCountText = $"Tổng số: {TranslatorEngine.TranslatorEngine.GetNameDictionaryCount(false):N0} entries";
                break;
            case DictionaryType.PhienAm:
                WindowTitle = "Cập Nhật Phiên Âm";
                ValueLabel = "Phiên Âm:";
                EntryCountText = $"Tổng số entries in Phiên Âm dictionary";
                break;
        }

        // Set the selected text
        ChineseText = selectedText.Trim();
        IsChineseReadOnly = false; // Allow editing to trim or adjust Chinese text

        // Get Han Viet conversion
        HanVietText = _translationService.ConvertToHanViet(ChineseText);

        // Load existing value if it exists
        LoadExistingValue();
    }

    /// <summary>
    /// Update HanViet and Vietnamese preview when Chinese text changes
    /// </summary>
    partial void OnChineseTextChanged(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            HanVietText = "";
            return;
        }

        try
        {
            // Update Han Viet in real-time
            HanVietText = _translationService.ConvertToHanViet(value);
            
            // Update Vietnamese preview if text already exists in dictionary
            LoadExistingValue();
            
            // If no existing value and Vietnamese text is empty, show preview
            if (string.IsNullOrWhiteSpace(VietnameseText))
            {
                // Show Vietnamese phrase preview if available, otherwise HanViet
                string vietPhrasePreview = _translationService.ConvertToVietnamesePhrase(value);
                
                if (!string.IsNullOrWhiteSpace(vietPhrasePreview) && vietPhrasePreview != value)
                {
                    VietnameseText = vietPhrasePreview; // Auto-fill with VietPhrase translation
                }
                else
                {
                    VietnameseText = HanVietText; // Fallback to HanViet if no VietPhrase
                }
            }
        }
        catch (Exception ex)
        {
            Services.Logger.Error($"Error updating preview: {ex.Message}");
            HanVietText = "[Error]";
        }
    }

    private void LoadExistingValue()
    {
        string? existingValue = null;

        try
        {
            switch (_dictionaryType)
            {
                case DictionaryType.VietPhrase:
                    existingValue = TranslatorEngine.TranslatorEngine.GetVietPhraseValueFromKey(ChineseText);
                    if (existingValue != null)
                    {
                        StatusText = $"Đã tồn tại trong từ điển. Log: {TranslatorEngine.TranslatorEngine.GetVietPhraseHistoryLogRecord(ChineseText)}";
                        CanDelete = true;
                    }
                    else
                    {
                        StatusText = "Chưa có trong từ điển. Sẽ thêm mới.";
                        CanDelete = false;
                    }
                    break;
                case DictionaryType.Name:
                    existingValue = TranslatorEngine.TranslatorEngine.GetNameValueFromKey(ChineseText, true);
                    if (existingValue != null)
                    {
                        StatusText = $"Đã tồn tại trong từ điển. Log: {TranslatorEngine.TranslatorEngine.GetNameHistoryLogRecord(ChineseText, true)}";
                        CanDelete = true;
                    }
                    else
                    {
                        StatusText = "Chưa có trong từ điển. Sẽ thêm mới.";
                        CanDelete = false;
                    }
                    break;
                case DictionaryType.NamePhu:
                    existingValue = TranslatorEngine.TranslatorEngine.GetNameValueFromKey(ChineseText, false);
                    if (existingValue != null)
                    {
                        StatusText = $"Đã tồn tại trong từ điển. Log: {TranslatorEngine.TranslatorEngine.GetNameHistoryLogRecord(ChineseText, false)}";
                        CanDelete = true;
                    }
                    else
                    {
                        StatusText = "Chưa có trong từ điển. Sẽ thêm mới.";
                        CanDelete = false;
                    }
                    break;
                case DictionaryType.PhienAm:
                    // PhienAm doesn't have GetValueFromKey, so we'll just use HanViet as default
                    existingValue = null;
                    StatusText = "Nhập phiên âm cho từ này.";
                    CanDelete = false;
                    break;
            }

            // Set Vietnamese text: use existing value if available, otherwise use Han Viet
            if (existingValue != null)
            {
                VietnameseText = existingValue;
            }
            else
            {
                // For Name dictionaries, capitalize the Han Viet text
                if (_dictionaryType == DictionaryType.Name || _dictionaryType == DictionaryType.NamePhu)
                {
                    VietnameseText = CapitalizeWords(HanVietText);
                }
                else
                {
                    VietnameseText = HanVietText;
                }
            }
        }
        catch (Exception ex)
        {
            StatusText = $"Lỗi: {ex.Message}";
            VietnameseText = HanVietText;
        }
    }

    private string CapitalizeWords(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return text;

        var words = text.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        for (int i = 0; i < words.Length; i++)
        {
            if (words[i].Length > 0)
            {
                words[i] = char.ToUpper(words[i][0]) + (words[i].Length > 1 ? words[i].Substring(1).ToLower() : "");
            }
        }
        return string.Join(" ", words);
    }

    [RelayCommand]
    private void Update()
    {
        if (string.IsNullOrWhiteSpace(ChineseText) || string.IsNullOrWhiteSpace(VietnameseText))
        {
            StatusText = "❌ Vui lòng nhập đầy đủ thông tin!";
            return;
        }

        try
        {
            switch (_dictionaryType)
            {
                case DictionaryType.VietPhrase:
                    TranslatorEngine.TranslatorEngine.UpdateVietPhraseDictionary(ChineseText, VietnameseText, SortAfterUpdate);
                    Services.Logger.Info($"Updated VietPhrase: {ChineseText} -> {VietnameseText}");
                    break;
                case DictionaryType.Name:
                    TranslatorEngine.TranslatorEngine.UpdateNameDictionary(ChineseText, VietnameseText, SortAfterUpdate, true);
                    Services.Logger.Info($"Updated Name (Chính): {ChineseText} -> {VietnameseText}");
                    break;
                case DictionaryType.NamePhu:
                    TranslatorEngine.TranslatorEngine.UpdateNameDictionary(ChineseText, VietnameseText, SortAfterUpdate, false);
                    Services.Logger.Info($"Updated Name (Phụ): {ChineseText} -> {VietnameseText}");
                    break;
                case DictionaryType.PhienAm:
                    TranslatorEngine.TranslatorEngine.UpdatePhienAmDictionary(ChineseText, VietnameseText, SortAfterUpdate);
                    Services.Logger.Info($"Updated PhienAm: {ChineseText} -> {VietnameseText}");
                    break;
            }

            StatusText = "✅ Đã cập nhật thành công!";
            
            // Notify parent to refresh
            _onUpdated?.Invoke();

            // Close window after a short delay
            CloseWindow();
        }
        catch (Exception ex)
        {
            StatusText = $"❌ Lỗi khi cập nhật: {ex.Message}";
            Services.Logger.Error($"Error updating dictionary: {ex.Message}");
        }
    }

    [RelayCommand]
    private void Delete()
    {
        if (string.IsNullOrWhiteSpace(ChineseText))
        {
            StatusText = "❌ Không có gì để xóa!";
            return;
        }

        try
        {
            switch (_dictionaryType)
            {
                case DictionaryType.VietPhrase:
                    TranslatorEngine.TranslatorEngine.DeleteKeyFromVietPhraseDictionary(ChineseText, SortAfterUpdate);
                    Services.Logger.Info($"Deleted VietPhrase: {ChineseText}");
                    break;
                case DictionaryType.Name:
                    TranslatorEngine.TranslatorEngine.DeleteKeyFromNameDictionary(ChineseText, SortAfterUpdate, true);
                    Services.Logger.Info($"Deleted Name (Chính): {ChineseText}");
                    break;
                case DictionaryType.NamePhu:
                    TranslatorEngine.TranslatorEngine.DeleteKeyFromNameDictionary(ChineseText, SortAfterUpdate, false);
                    Services.Logger.Info($"Deleted Name (Phụ): {ChineseText}");
                    break;
                case DictionaryType.PhienAm:
                    // PhienAm doesn't have delete method
                    StatusText = "❌ Phiên âm không hỗ trợ xóa!";
                    return;
            }

            StatusText = "✅ Đã xóa thành công!";
            
            // Notify parent to refresh
            _onUpdated?.Invoke();

            // Close window
            CloseWindow();
        }
        catch (Exception ex)
        {
            StatusText = $"❌ Lỗi khi xóa: {ex.Message}";
            Services.Logger.Error($"Error deleting from dictionary: {ex.Message}");
        }
    }

    [RelayCommand]
    private void Cancel()
    {
        CloseWindow();
    }

    private void CloseWindow()
    {
        // Find and close the window
        if (Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var window = desktop.Windows.FirstOrDefault(w => w is UpdateDictionaryWindow);
            window?.Close();
        }
    }
}
