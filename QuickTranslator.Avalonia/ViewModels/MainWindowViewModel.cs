using System;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Avalonia.Platform.Storage;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia;
using QuickTranslator.Avalonia.Services;

namespace QuickTranslator.Avalonia.ViewModels;

public partial class MainWindowViewModel : ViewModelBase
{
    private readonly TranslationService _translationService;

    [ObservableProperty]
    private string _chineseText = "";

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

    public MainWindowViewModel()
    {
        // Initialize TranslationService with real dictionary loading
        _translationService = new TranslationService();
        
        StatusText = "TranslatorEngine loaded - Ready to translate!";
        MeaningText = _translationService.GetStatistics();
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
                
                // Real dictionary lookup
                MeaningText = _translationService.GetMeaning(value);
                
                StatusText = "✅ Conversion complete!";
            }
            catch (Exception ex)
            {
                StatusText = $"❌ Error: {ex.Message}";
                HanVietText = "[Conversion error]";
                MeaningText = $"Error: {ex.Message}";
            }
        }
        else
        {
            WordCount = "Characters: 0";
            HanVietText = "";
            MeaningText = _translationService.GetStatistics();
            StatusText = "Ready";
        }
    }

    [RelayCommand]
    private async Task OpenFile()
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
}
