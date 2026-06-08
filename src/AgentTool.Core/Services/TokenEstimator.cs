using AgentTool.Core.Models;

namespace AgentTool.Core.Services;

/// <summary>
/// Rough token estimation for context window management.
/// Uses character-based heuristics since we don't bundle a tokenizer.
///
/// Approximate ratios:
///   - English / Latin script: ~4 chars per token
///   - CJK (Chinese/Japanese/Korean): ~1.5 chars per token
///   - Mixed content default: ~3 chars per token
/// </summary>
public static class TokenEstimator
{
    /// <summary>
    /// Roughly estimate token count for a text string.
    /// </summary>
    public static int EstimateTokens(string text)
    {
        if (string.IsNullOrEmpty(text)) return 0;

        var charCount = text.Length;
        var cjkCount = text.Count(c => IsCjk(c));

        // CJK chars are denser (more chars per token)
        var nonCjk = charCount - cjkCount;
        return (int)(cjkCount / 1.5 + nonCjk / 4.0);
    }

    /// <summary>
    /// Roughly estimate token count for a list of messages.
    /// </summary>
    public static int EstimateTokens(List<LlmMessage> messages)
    {
        return messages.Sum(m =>
        {
            var tokens = EstimateTokens(m.Content ?? "");

            // ~4 overhead tokens per message for role/markers
            tokens += 4;

            // Images: ~85 tokens each (CLIP base64 overhead)
            if (m.Metadata?.ContainsKey("images") == true)
            {
                if (m.Metadata["images"] is List<string> images)
                    tokens += images.Count * 85;
            }

            return tokens;
        });
    }

    private static bool IsCjk(char c)
    {
        return (c >= 0x4E00 && c <= 0x9FFF)   // CJK Unified
            || (c >= 0x3400 && c <= 0x4DBF)    // CJK Extension A
            || (c >= 0x20000 && c <= 0x2A6DF)  // CJK Extension B
            || (c >= 0x3040 && c <= 0x309F)    // Hiragana
            || (c >= 0x30A0 && c <= 0x30FF)    // Katakana
            || (c >= 0xAC00 && c <= 0xD7AF);   // Hangul
    }
}
