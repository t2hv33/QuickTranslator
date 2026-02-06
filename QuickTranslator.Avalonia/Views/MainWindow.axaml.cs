using Avalonia.Controls;
using Avalonia.Interactivity;
using QuickTranslator.Avalonia.ViewModels;

namespace QuickTranslator.Avalonia.Views;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        
        // Subscribe to context menu opening to capture selected text
        if (this.FindControl<TextBox>("ChineseTextBox") is TextBox chineseBox)
        {
            chineseBox.ContextMenuOpening += (s, e) =>
            {
                if (DataContext is MainWindowViewModel vm && chineseBox.SelectionEnd > chineseBox.SelectionStart)
                {
                    var selectedText = chineseBox.Text?.Substring(
                        chineseBox.SelectionStart, 
                        chineseBox.SelectionEnd - chineseBox.SelectionStart
                    ) ?? "";
                    vm.SelectedChineseText = selectedText;
                }
            };
        }
    }
}