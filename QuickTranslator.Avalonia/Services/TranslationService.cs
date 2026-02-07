using System;
using System.IO;
using System.Text;
using TranslatorEngine;

namespace QuickTranslator.Avalonia.Services
{
    /// <summary>
    /// Service wrapper for TranslatorEngine library
    /// Integrates the existing business logic with Avalonia UI
    /// </summary>
    public class TranslationService
    {
        private bool _dictionariesLoaded = false;
        private string _lastChineseText = string.Empty;
        private string _lastHanVietResult = string.Empty;

        public TranslationService()
        {
            try
            {
                // Load all dictionaries using TranslatorEngine static methods
                TranslatorEngine.TranslatorEngine.LoadDictionaries();
                
                _dictionariesLoaded = true;
                Logger.Info("✅ TranslatorEngine dictionaries loaded successfully!");
                Logger.Info($"   VietPhrase entries: {TranslatorEngine.TranslatorEngine.GetVietPhraseDictionaryCount()}");
                Logger.Info($"   PhienAm entries: {TranslatorEngine.TranslatorEngine.GetPhienAmDictionaryCount()}");
            }
            catch (Exception ex)
            {
                Logger.Warning($"⚠️ TranslatorEngine initialization warning: {ex.Message}");
                Logger.Warning("   Some dictionaries may not be available");
                _dictionariesLoaded = false;
            }
        }

        /// <summary>
        /// Convert Chinese text to Han Viet phonetic notation
        /// </summary>
        public string ConvertToHanViet(string chineseText)
        {
            CharRange[] mappingArray;
            return ConvertToHanViet(chineseText, out mappingArray);
        }

        /// <summary>
        /// Convert Chinese text to Han Viet phonetic notation with mapping array
        /// </summary>
        public string ConvertToHanViet(string chineseText, out CharRange[] chineseHanVietMappingArray)
        {
            if (string.IsNullOrWhiteSpace(chineseText))
            {
                chineseHanVietMappingArray = Array.Empty<CharRange>();
                return string.Empty;
            }

            try
            {
                // Use TranslatorEngine static method to convert Chinese to Han Viet
                string hanViet = TranslatorEngine.TranslatorEngine.ChineseToHanViet(chineseText, out chineseHanVietMappingArray);
                
                return hanViet;
            }
            catch (Exception ex)
            {
                chineseHanVietMappingArray = Array.Empty<CharRange>();
                return $"[Error converting: {ex.Message}]";
            }
        }

        /// <summary>
        /// Get dictionary meaning for Chinese text
        /// </summary>
        public string GetMeaning(string chineseText)
        {
            if (string.IsNullOrWhiteSpace(chineseText))
                return string.Empty;

            try
            {
                // Use TranslatorEngine to get meanings
                int phraseLength;
                string meanings = TranslatorEngine.TranslatorEngine.ChineseToMeanings(chineseText, out phraseLength);
                
                return !string.IsNullOrEmpty(meanings) 
                    ? meanings 
                    : "No dictionary entries found.";
            }
            catch (Exception ex)
            {
                return $"Dictionary lookup error: {ex.Message}";
            }
        }

        /// <summary>
        /// Convert Chinese to Vietnamese phrases
        /// </summary>
        public string ConvertToVietnamesePhrase(string chineseText)
        {
            CharRange[] chinesePhraseRanges;
            CharRange[] vietPhraseRanges;
            return ConvertToVietnamesePhrase(chineseText, out chinesePhraseRanges, out vietPhraseRanges);
        }

        /// <summary>
        /// Convert Chinese to Vietnamese phrases with mapping arrays
        /// </summary>
        public string ConvertToVietnamesePhrase(string chineseText, out CharRange[] chinesePhraseRanges, out CharRange[] vietPhraseRanges)
        {
            if (string.IsNullOrWhiteSpace(chineseText))
            {
                chinesePhraseRanges = Array.Empty<CharRange>();
                vietPhraseRanges = Array.Empty<CharRange>();
                return string.Empty;
            }

            try
            {
                // wrapType: 0=none, 1=square brackets, 2=curly braces
                // translationAlgorithm: 1=pronouns, 2=pronouns+names, 3=pronouns+names+vietphrase
                // prioritizedName: true to prioritize name translations
                
                Logger.Info($"Converting to VietPhrase: '{chineseText.Substring(0, Math.Min(50, chineseText.Length))}'...");
                
                string vietPhrase = TranslatorEngine.TranslatorEngine.ChineseToVietPhrase(
                    chineseText, 
                    wrapType: 0, 
                    translationAlgorithm: 3, 
                    prioritizedName: false,
                    out chinesePhraseRanges,
                    out vietPhraseRanges
                );
                
                if (string.IsNullOrWhiteSpace(vietPhrase))
                {
                    Logger.Warning("ChineseToVietPhrase returned empty string");
                    return "[Empty translation result]";
                }
                
                Logger.Info($"VietPhrase conversion successful: {vietPhrase.Length} characters");
                return vietPhrase;
            }
            catch (Exception ex)
            {
                Logger.Error($"Vietnamese phrase conversion error: {ex.Message}");
                Logger.Error($"Stack trace: {ex.StackTrace}");
                chinesePhraseRanges = Array.Empty<CharRange>();
                vietPhraseRanges = Array.Empty<CharRange>();
                return $"[Translation error: {ex.Message}]";
            }
        }

        /// <summary>
        /// Convert single Chinese character to Han Viet
        /// </summary>
        public string ConvertCharacterToHanViet(char character)
        {
            try
            {
                return TranslatorEngine.TranslatorEngine.ChineseToHanViet(character);
            }
            catch
            {
                return character.ToString();
            }
        }

        /// <summary>
        /// Check if text is all Chinese characters
        /// </summary>
        public bool IsAllChinese(string text)
        {
            return TranslatorEngine.TranslatorEngine.IsAllChinese(text);
        }

        /// <summary>
        /// Capitalize the first letter after sentence endings (. ? ! : ;)
        /// Vietnamese grammar: capitalize after periods, question marks, exclamation marks, colons, semicolons
        /// Also handles spacing: removes double spaces after punctuation + space in Chinese
        /// </summary>
        public string CapitalizeVietnameseSentences(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
                return text;

            // First pass: fix double spaces after punctuation
            // Chinese often has "， " (comma + space), which when translated adds another space
            var normalized = new StringBuilder(text.Length);
            bool lastWasSpace = false;
            bool lastWasPunctuation = false;
            
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                
                // Remove duplicate spaces after punctuation
                if (c == ' ')
                {
                    if (lastWasPunctuation && lastWasSpace)
                    {
                        // Skip this space (already have one after punctuation)
                        continue;
                    }
                    lastWasSpace = true;
                }
                else
                {
                    lastWasSpace = false;
                }
                
                if (c == ',' || c == '.' || c == '?' || c == '!' || c == ':' || c == ';')
                {
                    lastWasPunctuation = true;
                }
                else if (!char.IsWhiteSpace(c))
                {
                    lastWasPunctuation = false;
                }
                
                normalized.Append(c);
            }
            
            // Second pass: capitalize after sentence endings
            var result = new StringBuilder(normalized.Length);
            bool capitalizeNext = true; // Capitalize first character
            
            for (int i = 0; i < normalized.Length; i++)
            {
                char c = normalized[i];
                
                if (capitalizeNext && char.IsLetter(c))
                {
                    result.Append(char.ToUpper(c));
                    capitalizeNext = false;
                }
                else
                {
                    result.Append(c);
                }
                
                // Check for sentence endings: . ? ! : ; and newline
                if (c == '.' || c == '?' || c == '!' || c == ':' || c == ';' || c == '\n')
                {
                    capitalizeNext = true;
                }
            }
            
            return result.ToString();
        }

        /// <summary>
        /// Load a translation file
        /// </summary>
        public bool LoadFile(string filePath)
        {
            try
            {
                return File.Exists(filePath);
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Save translation to file
        /// </summary>
        public bool SaveFile(string filePath, string content)
        {
            try
            {
                File.WriteAllText(filePath, content, Encoding.UTF8);
                return true;
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Get statistics about loaded dictionaries
        /// </summary>
        public string GetStatistics()
        {
            try
            {
                var stats = new StringBuilder();
                stats.AppendLine("📚 Dictionary Statistics:");
                stats.AppendLine($"   Status: {(_dictionariesLoaded ? "Loaded ✅" : "Not loaded ❌")}");
                
                if (_dictionariesLoaded)
                {
                    stats.AppendLine($"   VietPhrase entries: {TranslatorEngine.TranslatorEngine.GetVietPhraseDictionaryCount()}");
                    stats.AppendLine($"   PhienAm entries: {TranslatorEngine.TranslatorEngine.GetPhienAmDictionaryCount()}");
                    stats.AppendLine($"   Names (Main): {TranslatorEngine.TranslatorEngine.GetNameDictionaryCount(true)}");
                    stats.AppendLine($"   Names (Secondary): {TranslatorEngine.TranslatorEngine.GetNameDictionaryCount(false)}");
                }
                
                return stats.ToString();
            }
            catch (Exception ex)
            {
                return $"Statistics error: {ex.Message}";
            }
        }

        /// <summary>
        /// Check if dictionaries are loaded and ready
        /// </summary>
        public bool IsReady => _dictionariesLoaded;
    }
}
