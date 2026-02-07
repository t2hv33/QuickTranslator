using System;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Input;
using QuickTranslator.Avalonia.ViewModels;

namespace QuickTranslator.Avalonia.Views;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        
        // Subscribe to scroll request from ViewModel
        DataContextChanged += (s, e) =>
        {
            if (DataContext is MainWindowViewModel vm)
            {
                vm.ScrollChineseTextToIndex += OnScrollChineseTextToIndex;
                vm.UpdateChineseSelection += OnUpdateChineseSelection;
                vm.UpdateVietnameseSelection += OnUpdateVietnameseSelection;
                vm.UpdateHanVietSelection += OnUpdateHanVietSelection;
            }
        };
        
        // Attach to context menu opening event
        this.Opened += (s, e) =>
        {
            if (this.FindControl<TextBox>("ChineseTextBox") is TextBox chineseBox)
            {
                if (chineseBox.ContextMenu != null)
                {
                    chineseBox.ContextMenu.Opening += (sender, args) =>
                    {
                        if (DataContext is MainWindowViewModel vm)
                        {
                            // Capture selected text when context menu opens
                            if (chineseBox.SelectionEnd > chineseBox.SelectionStart)
                            {
                                var selectedText = chineseBox.Text?.Substring(
                                    chineseBox.SelectionStart, 
                                    chineseBox.SelectionEnd - chineseBox.SelectionStart
                                ) ?? "";
                                vm.SelectedChineseText = selectedText;
                            }
                            else
                            {
                                vm.SelectedChineseText = ""; // Clear selection if nothing selected
                            }
                        }
                    };
                }
                
                // Chinese TextBox - click handler for synchronization
                chineseBox.Tapped += (sender, args) =>
                {
                    if (DataContext is MainWindowViewModel vm && sender is TextBox textBox)
                    {
                        // Use a small delay to ensure CaretIndex is updated
                        global::Avalonia.Threading.Dispatcher.UIThread.Post(() =>
                        {
                            QuickTranslator.Avalonia.Services.Logger.Info($"Chinese TextBox tapped, CaretIndex={textBox.CaretIndex}");
                            if (textBox.CaretIndex >= 0)
                            {
                                vm.HandleChineseTextClick(textBox.CaretIndex);
                            }
                        }, global::Avalonia.Threading.DispatcherPriority.Background);
                    }
                };
            }
            
            // HanViet TextBox - click handler
            if (this.FindControl<TextBox>("HanVietTextBox") is TextBox hanVietBox)
            {
                hanVietBox.Tapped += (sender, args) =>
                {
                    if (DataContext is MainWindowViewModel vm && sender is TextBox textBox)
                    {
                        global::Avalonia.Threading.Dispatcher.UIThread.Post(() =>
                        {
                            QuickTranslator.Avalonia.Services.Logger.Info($"HanViet TextBox tapped, CaretIndex={textBox.CaretIndex}");
                            if (textBox.CaretIndex >= 0)
                            {
                                vm.HandleHanVietTextClick(textBox.CaretIndex);
                            }
                        }, global::Avalonia.Threading.DispatcherPriority.Background);
                    }
                };
            }
            
            // Vietnamese TextBox - click handler
            if (this.FindControl<TextBox>("VietnameseTextBox") is TextBox vietnameseBox)
            {
                // Context menu handler for Vietnamese TextBox
                if (vietnameseBox.ContextMenu != null)
                {
                    vietnameseBox.ContextMenu.Opening += (sender, args) =>
                    {
                        if (DataContext is MainWindowViewModel vm)
                        {
                            // Capture selected Vietnamese text when context menu opens
                            if (vietnameseBox.SelectionEnd > vietnameseBox.SelectionStart)
                            {
                                int selectionStart = vietnameseBox.SelectionStart;
                                int selectionLength = vietnameseBox.SelectionEnd - vietnameseBox.SelectionStart;
                                
                                // Convert Vietnamese selection to Chinese text using mapping
                                string chineseText = vm.GetChineseTextFromVietnameseSelection(selectionStart, selectionLength);
                                
                                if (!string.IsNullOrEmpty(chineseText))
                                {
                                    vm.SelectedChineseText = chineseText;
                                    QuickTranslator.Avalonia.Services.Logger.Info($"Vietnamese context menu: mapped to Chinese '{chineseText.Substring(0, Math.Min(50, chineseText.Length))}'");
                                }
                                else
                                {
                                    vm.SelectedChineseText = "";
                                    QuickTranslator.Avalonia.Services.Logger.Warning("Vietnamese context menu: could not map to Chinese");
                                }
                            }
                            else
                            {
                                vm.SelectedChineseText = ""; // Clear selection if nothing selected
                                QuickTranslator.Avalonia.Services.Logger.Info("Vietnamese context menu opened with no selection");
                            }
                        }
                    };
                }
                
                vietnameseBox.Tapped += (sender, args) =>
                {
                    if (DataContext is MainWindowViewModel vm && sender is TextBox textBox)
                    {
                        global::Avalonia.Threading.Dispatcher.UIThread.Post(() =>
                        {
                            QuickTranslator.Avalonia.Services.Logger.Info($"Vietnamese TextBox tapped, CaretIndex={textBox.CaretIndex}");
                            if (textBox.CaretIndex >= 0)
                            {
                                vm.HandleVietnameseTextClick(textBox.CaretIndex);
                            }
                        }, global::Avalonia.Threading.DispatcherPriority.Background);
                    }
                };
            }
        };
    }    
    private void OnScrollChineseTextToIndex(int index)
    {
        // Find Chinese TextBox and scroll to the specified index
        if (this.FindControl<TextBox>("ChineseTextBox") is TextBox chineseBox)
        {
            global::Avalonia.Threading.Dispatcher.UIThread.Post(() =>
            {
                // Set CaretIndex to trigger scroll, then restore selection
                chineseBox.CaretIndex = index;
                chineseBox.SelectionStart = index;
                chineseBox.Focus(); // Focus to ensure visibility
                
                QuickTranslator.Avalonia.Services.Logger.Info($"Scrolled Chinese TextBox to index {index}");
            }, global::Avalonia.Threading.DispatcherPriority.Background);
        }
    }
    
    private void OnUpdateChineseSelection(int start, int length)
    {
        if (this.FindControl<TextBox>("ChineseTextBox") is TextBox chineseBox)
        {
            global::Avalonia.Threading.Dispatcher.UIThread.Post(() =>
            {
                // Temporarily set red highlight for sync
                if (DataContext is MainWindowViewModel vm)
                {
                    var redBrush = new global::Avalonia.Media.SolidColorBrush(global::Avalonia.Media.Color.Parse("#FF5252"));
                    var whiteBrush = new global::Avalonia.Media.SolidColorBrush(global::Avalonia.Media.Colors.White);
                    chineseBox.SelectionBrush = redBrush;
                    chineseBox.SelectionForegroundBrush = whiteBrush;
                }
                
                chineseBox.SelectionStart = start;
                chineseBox.SelectionEnd = start + length;
                QuickTranslator.Avalonia.Services.Logger.Info($"Chinese selection: {start} length {length}");
            }, global::Avalonia.Threading.DispatcherPriority.Background);
        }
    }
    
    private void OnUpdateVietnameseSelection(int start, int length)
    {
        if (this.FindControl<TextBox>("VietnameseTextBox") is TextBox vietBox)
        {
            global::Avalonia.Threading.Dispatcher.UIThread.Post(() =>
            {
                // Temporarily set red highlight for sync
                if (DataContext is MainWindowViewModel vm)
                {
                    var redBrush = new global::Avalonia.Media.SolidColorBrush(global::Avalonia.Media.Color.Parse("#FF5252"));
                    var whiteBrush = new global::Avalonia.Media.SolidColorBrush(global::Avalonia.Media.Colors.White);
                    vietBox.SelectionBrush = redBrush;
                    vietBox.SelectionForegroundBrush = whiteBrush;
                }
                
                // Set selection immediately without delay to avoid flicker
                vietBox.SelectionStart = start;
                vietBox.SelectionEnd = start + length;
                QuickTranslator.Avalonia.Services.Logger.Info($"Vietnamese selection: {start} length {length}");
            }, global::Avalonia.Threading.DispatcherPriority.Render); // Use Render priority for immediate visual update
        }
    }
    
    private void OnUpdateHanVietSelection(int start, int length)
    {
        if (this.FindControl<TextBox>("HanVietTextBox") is TextBox hanVietBox)
        {
            global::Avalonia.Threading.Dispatcher.UIThread.Post(() =>
            {
                // Temporarily set red highlight for sync
                if (DataContext is MainWindowViewModel vm)
                {
                    var redBrush = new global::Avalonia.Media.SolidColorBrush(global::Avalonia.Media.Color.Parse("#FF5252"));
                    var whiteBrush = new global::Avalonia.Media.SolidColorBrush(global::Avalonia.Media.Colors.White);
                    hanVietBox.SelectionBrush = redBrush;
                    hanVietBox.SelectionForegroundBrush = whiteBrush;
                }
                
                hanVietBox.SelectionStart = start;
                hanVietBox.SelectionEnd = start + length;
                QuickTranslator.Avalonia.Services.Logger.Info($"HanViet selection: {start} length {length}");
            }, global::Avalonia.Threading.DispatcherPriority.Background);
        }
    }
}