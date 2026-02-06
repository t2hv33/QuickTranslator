using System;
using System.IO;

namespace QuickTranslator.Avalonia.Services
{
    public class ThemeService
    {
        public string FontFamily { get; set; } = "Arial";
        public int FontSize { get; set; } = 14;
        public string BackgroundColor { get; set; } = "#FFFFFF";
        public string TextColor { get; set; } = "#333333";
        public double LineSpacing { get; set; } = 1.2;

        public static ThemeService LoadTheme()
        {
            var theme = new ThemeService();
            
            try
            {
                var configPath = Path.Combine(Directory.GetCurrentDirectory(), "Theme.config");
                
                if (File.Exists(configPath))
                {
                    var lines = File.ReadAllLines(configPath);
                    
                    foreach (var line in lines)
                    {
                        if (string.IsNullOrWhiteSpace(line) || !line.Contains('='))
                            continue;
                        
                        var parts = line.Split('=');
                        if (parts.Length != 2)
                            continue;
                        
                        var key = parts[0].Trim();
                        var value = parts[1].Trim();
                        
                        switch (key)
                        {
                            case "FontFamily":
                                theme.FontFamily = GetFontFamilyName(int.Parse(value));
                                break;
                            case "FontSize":
                                theme.FontSize = GetFontSize(int.Parse(value));
                                break;
                            case "BackgroundColor":
                                theme.BackgroundColor = GetBackgroundColor(int.Parse(value));
                                break;
                            case "TextBrightness":
                                theme.TextColor = GetTextColor(int.Parse(value));
                                break;
                            case "LineSpacing":
                                theme.LineSpacing = GetLineSpacing(int.Parse(value));
                                break;
                        }
                    }
                    
                    Logger.Info($"Theme loaded: {theme.FontFamily} {theme.FontSize}pt, BG={theme.BackgroundColor}");
                }
                else
                {
                    Logger.Info("No theme config found, using defaults");
                }
            }
            catch (Exception ex)
            {
                Logger.Warning($"Error loading theme: {ex.Message}");
            }
            
            return theme;
        }

        private static string GetFontFamilyName(int index)
        {
            return index switch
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

        private static int GetFontSize(int index)
        {
            return index switch
            {
                0 => 12,
                1 => 14,
                2 => 16,
                3 => 18,
                4 => 20,
                _ => 14
            };
        }

        private static string GetBackgroundColor(int index)
        {
            return index switch
            {
                0 => "#FFFFFF", // White
                1 => "#FFF8E1", // Kindle cream
                2 => "#F5F0E6", // Sepia
                3 => "#E0E0E0", // Light gray
                4 => "#2C2C2C", // Dark
                _ => "#FFFFFF"
            };
        }

        private static string GetTextColor(int index)
        {
            return index switch
            {
                0 => "#000000", // Black
                1 => "#333333", // Dark
                2 => "#555555", // Medium
                3 => "#777777", // Light
                _ => "#333333"
            };
        }

        private static double GetLineSpacing(int index)
        {
            return index switch
            {
                0 => 1.0,
                1 => 1.2,
                2 => 1.5,
                3 => 1.8,
                4 => 2.0,
                _ => 1.2
            };
        }
    }
}
