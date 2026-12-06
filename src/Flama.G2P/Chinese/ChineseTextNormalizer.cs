// Copyright (c) 2026 Trinh Chung.
//
// Licensed under the PolyForm Noncommercial License 1.0.0
// for non-commercial use.
//
// Commercial use requires a separate license from Flama.
// See LICENSE and COMMERCIAL_LICENSE.md.

using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;

namespace Flama.G2P.Chinese;

/// <summary>
/// Text Normalizer for Mandarin Chinese G2P (adapted from PaddleSpeech and Misaki zh_normalization).
/// Converts non-standard words (NSW) such as dates, times, decimals, percentages,
/// fractions, phone numbers, and quantifiers into verbalized Chinese characters.
/// </summary>
public static class ChineseTextNormalizer
{
    private static readonly string[] Digits = { "零", "一", "二", "三", "四", "五", "六", "七", "八", "九" };
    private static readonly string[] Units = { "", "十", "百", "千" };
    private static readonly string[] BigUnits = { "", "万", "亿", "万亿" };

    // Common measure words where standalone "2" must be verbalized as "两" instead of "二"
    private static readonly HashSet<char> MeasureWords = new()
    {
        '个', '只', '条', '本', '支', '张', '块', '把', '位', '瓶', '杯',
        '双', '套', '家', '部', '间', '天', '年', '次', '份', '栋',
        '首', '门', '句', '辆', '台', '架', '艘', '匹', '座', '名', '斤'
    };

    private const string NonStandaloneTwoPrefixChars = "零〇一二三四五六七八九十百千万亿第初点.";

    public static string Normalize(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return string.Empty;

        // 1. Convert Full-width ASCII & digits to Half-width; normalize ideological zero 〇 and Unicode minus −
        text = ToHalfWidth(text).Replace('〇', '零').Replace('−', '-');

        // 2. Strip thousands separators inside grouped numbers ($1,200 / 1,234,567)
        text = Regex.Replace(text, @"(?<=\d),(?=\d{3}(?:,\d{3})*(?!\d))", "");

        // 3. Dates (e.g. 2026年9月6日, 2026-09-06, 2026/09/06) before fractions/times/integers
        text = NormalizeDates(text);

        // 4. Time (e.g. 15:30, 08:05:20)
        text = NormalizeTimes(text);

        // 5. Mobile & Landline Telephone numbers (13800138000, 010-12345678, 400/800)
        text = NormalizePhoneNumbers(text);

        // 6. Units, symbols and temperatures
        text = NormalizeSymbols(text);

        // 7. Percentages (e.g. 25%, -20%, 3.5%)
        text = NormalizePercentages(text);

        // 8. Fractions (e.g. 1/3, 2/5, 1.5/2)
        text = NormalizeFractions(text);

        // 9. Multi-dot versions and Decimals (e.g. 1.2.3, 3.14, -3.14, 0.05)
        text = NormalizeDecimals(text);

        // 10. Quantifier "2" before measure words (e.g. 2个 -> 两个, excluding 第2个, 2.5, 202个, 2两)
        text = NormalizeQuantifiers(text);

        // 11. Remaining integers (preserving alphanumeric tokens like B2B and English phrases like iPhone 15)
        text = NormalizeIntegers(text);

        // 12. Traditional to Simplified Chinese conversion
        text = TraditionalChineseMap.Convert(text);

        return text;
    }

    private static string ToHalfWidth(string input)
    {
        var sb = new StringBuilder(input.Length);
        foreach (char c in input)
        {
            if (c == 0x3000) // Full-width space
            {
                sb.Append(' ');
            }
            else if (c >= 0xFF01 && c <= 0xFF5E) // Full-width ASCII
            {
                sb.Append((char)(c - 0xFEE0));
            }
            else
            {
                sb.Append(c);
            }
        }
        return sb.ToString();
    }

    private static string NormalizeSymbols(string text)
    {
        text = Regex.Replace(text, @"(?<![\dA-Za-z])(-?)(\d+(?:\.\d+)?)\s*℃", m => $"{UnaryMinus(m.Groups[1].Value)}{m.Groups[2].Value}摄氏度");
        text = Regex.Replace(text, @"(?<![\dA-Za-z])(-?)(\d+(?:\.\d+)?)\s*°C", m => $"{UnaryMinus(m.Groups[1].Value)}{m.Groups[2].Value}摄氏度", RegexOptions.IgnoreCase);
        text = Regex.Replace(text, @"(?<![\dA-Za-z])(-?)(\d+(?:\.\d+)?)\s*°", m => $"{UnaryMinus(m.Groups[1].Value)}{m.Groups[2].Value}度");

        // Currencies (handle negative prefix either before or after symbol)
        text = Regex.Replace(text, @"(?<![\dA-Za-z])(-?)\$\s*(\d+(?:\.\d+)?)", m => $"{UnaryMinus(m.Groups[1].Value)}{m.Groups[2].Value}美元");
        text = Regex.Replace(text, @"\$\s*(-\d+(?:\.\d+)?)", m => $"负{m.Groups[1].Value[1..]}美元");
        text = Regex.Replace(text, @"(?<![\dA-Za-z])(-?)[¥￥]\s*(\d+(?:\.\d+)?)", m => $"{UnaryMinus(m.Groups[1].Value)}{m.Groups[2].Value}元");
        text = Regex.Replace(text, @"[¥￥]\s*(-\d+(?:\.\d+)?)", m => $"负{m.Groups[1].Value[1..]}元");
        text = Regex.Replace(text, @"(?<![\dA-Za-z])(-?)€\s*(\d+(?:\.\d+)?)", m => $"{UnaryMinus(m.Groups[1].Value)}{m.Groups[2].Value}欧元");
        text = Regex.Replace(text, @"€\s*(-\d+(?:\.\d+)?)", m => $"负{m.Groups[1].Value[1..]}欧元");

        // Units (m and g are case-sensitive lowercase to avoid matching 10M/5G as meters/grams)
        text = Regex.Replace(text, @"(?<![\dA-Za-z])(-?)(\d+(?:\.\d+)?)\s*kg(?![A-Za-z])", m => $"{UnaryMinus(m.Groups[1].Value)}{m.Groups[2].Value}千克", RegexOptions.IgnoreCase);
        text = Regex.Replace(text, @"(?<![\dA-Za-z])(-?)(\d+(?:\.\d+)?)\s*km(?![A-Za-z])", m => $"{UnaryMinus(m.Groups[1].Value)}{m.Groups[2].Value}千米", RegexOptions.IgnoreCase);
        text = Regex.Replace(text, @"(?<![\dA-Za-z])(-?)(\d+(?:\.\d+)?)\s*cm(?![A-Za-z])", m => $"{UnaryMinus(m.Groups[1].Value)}{m.Groups[2].Value}厘米", RegexOptions.IgnoreCase);
        text = Regex.Replace(text, @"(?<![\dA-Za-z])(-?)(\d+(?:\.\d+)?)\s*mm(?![A-Za-z])", m => $"{UnaryMinus(m.Groups[1].Value)}{m.Groups[2].Value}毫米", RegexOptions.IgnoreCase);
        text = Regex.Replace(text, @"(?<![\dA-Za-z])(-?)(\d+(?:\.\d+)?)\s*ml(?![A-Za-z])", m => $"{UnaryMinus(m.Groups[1].Value)}{m.Groups[2].Value}毫升", RegexOptions.IgnoreCase);
        text = Regex.Replace(text, @"(?<![\dA-Za-z])(-?)(\d+(?:\.\d+)?)\s*mg(?![A-Za-z])", m => $"{UnaryMinus(m.Groups[1].Value)}{m.Groups[2].Value}毫克", RegexOptions.IgnoreCase);
        text = Regex.Replace(text, @"(?<![\dA-Za-z])(-?)(\d+(?:\.\d+)?)\s*m(?![A-Za-z])", m => $"{UnaryMinus(m.Groups[1].Value)}{m.Groups[2].Value}米");
        text = Regex.Replace(text, @"(?<![\dA-Za-z])(-?)(\d+(?:\.\d+)?)\s*g(?![A-Za-z])", m => $"{UnaryMinus(m.Groups[1].Value)}{m.Groups[2].Value}克");

        return text;
    }

    private static string UnaryMinus(string sign) => sign == "-" ? "负" : string.Empty;

    private static string NormalizeDates(string text)
    {
        // ISO & slash dates: 2026-09-06, 2026/09/06
        text = Regex.Replace(text, @"(?<![\dA-Za-z])(1\d{3}|20\d{2})[-/](0?[1-9]|1[0-2])[-/](0?[1-9]|[12]\d|3[01])(?![\dA-Za-z])", m =>
        {
            string year = DigitsToChinese(m.Groups[1].Value);
            string month = IntegerToChinese(long.Parse(m.Groups[2].Value));
            string day = IntegerToChinese(long.Parse(m.Groups[3].Value));
            return $"{year}年{month}月{day}日";
        });

        // 2026年9月6日 or 2026年9月6号
        text = Regex.Replace(text, @"(\d{2,4})年\s*(\d{1,2})月\s*(\d{1,2})([日号])", m =>
        {
            string year = DigitsToChinese(m.Groups[1].Value);
            string month = IntegerToChinese(long.Parse(m.Groups[2].Value));
            string day = IntegerToChinese(long.Parse(m.Groups[3].Value));
            return $"{year}年{month}月{day}{m.Groups[4].Value}";
        });

        // 2026年9月
        text = Regex.Replace(text, @"(\d{2,4})年\s*(\d{1,2})月", m =>
        {
            string year = DigitsToChinese(m.Groups[1].Value);
            string month = IntegerToChinese(long.Parse(m.Groups[2].Value));
            return $"{year}年{month}月";
        });

        // Standalone 4-digit calendar year only (e.g. 2026年), leaving durations like 20年 / 2年 as cardinals/quantifiers
        text = Regex.Replace(text, @"(?<!\d)(\d{4})年", m =>
        {
            string year = DigitsToChinese(m.Groups[1].Value);
            return $"{year}年";
        });

        // 9月6日 or 9月6号
        text = Regex.Replace(text, @"(\d{1,2})月\s*(\d{1,2})([日号])", m =>
        {
            string month = IntegerToChinese(long.Parse(m.Groups[1].Value));
            string day = IntegerToChinese(long.Parse(m.Groups[2].Value));
            return $"{month}月{day}{m.Groups[3].Value}";
        });

        return text;
    }

    private static string NormalizeTimes(string text)
    {
        // HH:mm:ss
        text = Regex.Replace(text, @"(?<!\d)([01]?\d|2[0-3]):([0-5]\d):([0-5]\d)(?!\d)", m =>
        {
            string h = IntegerToChinese(long.Parse(m.Groups[1].Value));
            string min = IntegerToChinese(long.Parse(m.Groups[2].Value));
            string s = IntegerToChinese(long.Parse(m.Groups[3].Value));
            return $"{h}点{min}分{s}秒";
        });

        // HH:mm
        text = Regex.Replace(text, @"(?<!\d)([01]?\d|2[0-3]):([0-5]\d)(?!\d)", m =>
        {
            int hVal = int.Parse(m.Groups[1].Value);
            int mVal = int.Parse(m.Groups[2].Value);
            string h = IntegerToChinese(hVal);
            if (mVal == 0) return $"{h}点整";
            if (mVal == 30) return $"{h}点半";
            string min = IntegerToChinese(mVal);
            return $"{h}点{min}分";
        });

        return text;
    }

    private static string NormalizePhoneNumbers(string text)
    {
        // 11-digit Chinese mobile phone starting with 1
        text = Regex.Replace(text, @"(?<!\d)1[3-9]\d{9}(?!\d)", m =>
        {
            return DigitsToChinese(m.Value);
        });

        // Hotline numbers (400, 800)
        text = Regex.Replace(text, @"(?<!\d)(400|800)(?:-?\d{3,4}){2}(?!\d)", m =>
        {
            return DigitsToChinese(m.Value.Replace("-", ""));
        });

        // Landline numbers (e.g. 010-12345678, 0571-88888888)
        text = Regex.Replace(text, @"(?<!\d)0\d{2,3}-\d{7,8}(?!\d)", m =>
        {
            return DigitsToChinese(m.Value.Replace("-", ""));
        });

        return text;
    }

    private static string NormalizePercentages(string text)
    {
        return Regex.Replace(text, @"(?<![\dA-Za-z])(-?)(\d+(?:\.\d+)?)\s*%", m =>
        {
            string prefix = UnaryMinus(m.Groups[1].Value);
            string num = m.Groups[2].Value;
            string chineseNum = num.Contains('.') ? DecimalToChinese(num) : IntegerToChinese(long.Parse(num));
            return $"{prefix}百分之{chineseNum}";
        });
    }

    private static string NormalizeFractions(string text)
    {
        return Regex.Replace(text, @"(?<![\dA-Za-z])(-?)(\d+(?:\.\d+)?)/(\d+(?:\.\d+)?)(?![\dA-Za-z])", m =>
        {
            string prefix = UnaryMinus(m.Groups[1].Value);
            string numStr = m.Groups[2].Value;
            string denStr = m.Groups[3].Value;
            string numerator = numStr.Contains('.') ? DecimalToChinese(numStr) : IntegerToChinese(long.Parse(numStr));
            string denominator = denStr.Contains('.') ? DecimalToChinese(denStr) : IntegerToChinese(long.Parse(denStr));
            return $"{prefix}{denominator}分之{numerator}";
        });
    }

    private static string NormalizeDecimals(string text)
    {
        // Multi-dot version-like strings (e.g. 1.2.3, v1.2.3)
        text = Regex.Replace(text, @"(?<!\d)(\d+(?:\.\d+){2,})(?!\d)", m =>
        {
            var parts = m.Value.Split('.');
            for (int i = 0; i < parts.Length; i++)
            {
                parts[i] = parts[i].Length > 1 && parts[i][0] == '0'
                    ? DigitsToChinese(parts[i])
                    : (long.TryParse(parts[i], out long v) ? IntegerToChinese(v) : DigitsToChinese(parts[i]));
            }
            return string.Join("点", parts);
        });

        return Regex.Replace(text, @"(?<![\dA-Za-z])(-?)(\d+)\.(\d+)(?!\.\d)", m =>
        {
            return UnaryMinus(m.Groups[1].Value) + DecimalToChinese($"{m.Groups[2].Value}.{m.Groups[3].Value}");
        });
    }

    private static string NormalizeQuantifiers(string text)
    {
        // Replace standalone '2' before measure words with '两' (e.g. 2个 -> 两个, 2本 -> 两本)
        var sb = new StringBuilder();
        for (int i = 0; i < text.Length; i++)
        {
            char c = text[i];
            if (c == '2' || c == '二')
            {
                if (i + 1 < text.Length && MeasureWords.Contains(text[i + 1]))
                {
                    bool prevIsNumericOrOrdinal = i > 0 && (char.IsDigit(text[i - 1]) || NonStandaloneTwoPrefixChars.Contains(text[i - 1]));
                    if (!prevIsNumericOrOrdinal)
                    {
                        sb.Append('两');
                        continue;
                    }
                }
            }
            sb.Append(c);
        }
        return sb.ToString();
    }

    private static string NormalizeIntegers(string text)
    {
        return Regex.Replace(text, @"(?<![\dA-Za-z])(-?)(\d+)(?!\d)", m =>
        {
            string digits = m.Groups[2].Value;
            string sign = m.Groups[1].Value;

            // Keep trailing digits inside English-style phrases (e.g. "iPhone 15") unless followed by Chinese text
            if (string.IsNullOrEmpty(sign) && IsPrecededByLatinWordSpace(text, m.Index))
            {
                int afterIdx = m.Index + m.Length;
                bool followedByHanzi = afterIdx < text.Length && text[afterIdx] >= '\u3400' && text[afterIdx] <= '\u9FFF';
                if (!followedByHanzi)
                {
                    return m.Value;
                }
            }

            // Only treat '-' as unary negative sign when preceded by start, whitespace, or opening/punctuation char
            string prefix = "";
            if (sign == "-")
            {
                bool unary = m.Index == 0 || !char.IsLetterOrDigit(text[m.Index - 1]);
                if (unary)
                {
                    prefix = "负";
                }
                else
                {
                    prefix = "-";
                }
            }

            string numWords = long.TryParse(digits, out long val) ? IntegerToChinese(val) : DigitsToChinese(digits);
            return prefix + numWords;
        });
    }

    private static bool IsPrecededByLatinWordSpace(string text, int index)
    {
        int i = index - 1;
        if (i < 1 || text[i] != ' ') return false;
        while (i >= 0 && text[i] == ' ') i--;
        return i >= 0 && ((text[i] >= 'A' && text[i] <= 'Z') || (text[i] >= 'a' && text[i] <= 'z'));
    }

    public static string DecimalToChinese(string decimalStr)
    {
        var parts = decimalStr.Split('.');
        if (parts.Length != 2) return decimalStr;

        string integerPart = long.TryParse(parts[0], out long intVal) ? IntegerToChinese(intVal) : DigitsToChinese(parts[0]);
        string fractionPart = DigitsToChinese(parts[1]);

        return $"{integerPart}点{fractionPart}";
    }

    public static string DigitsToChinese(string digits)
    {
        var sb = new StringBuilder();
        foreach (char c in digits)
        {
            if (c >= '0' && c <= '9')
            {
                sb.Append(Digits[c - '0']);
            }
            else
            {
                sb.Append(c);
            }
        }
        return sb.ToString();
    }

    public static string IntegerToChinese(long number)
    {
        if (number == 0) return Digits[0];
        if (number < 0) return "负" + IntegerToChinese(-number);

        string result = "";
        int bigUnitIndex = 0;
        bool needZero = false;

        long temp = number;
        while (temp > 0)
        {
            int section = (int)(temp % 10000);
            if (section > 0)
            {
                string sectionStr = SectionToChinese(section);
                if (needZero)
                {
                    result = Digits[0] + result;
                    needZero = false;
                }
                string unit = bigUnitIndex < BigUnits.Length ? BigUnits[bigUnitIndex] : "";
                result = sectionStr + unit + result;
            }
            else
            {
                if (result.Length > 0)
                {
                    needZero = true;
                }
            }

            if (temp >= 10000 && section < 1000 && section > 0)
            {
                needZero = true;
            }

            temp /= 10000;
            bigUnitIndex++;
        }

        if (result.StartsWith("一十"))
        {
            result = result[1..];
        }

        result = Regex.Replace(result, "零+", "零");
        if (result.EndsWith("零") && result.Length > 1)
        {
            result = result[..^1];
        }

        return result;
    }

    private static string SectionToChinese(int section)
    {
        string result = "";
        bool lastWasZero = false;
        int unitIndex = 0;
        int temp = section;

        while (temp > 0)
        {
            int digit = temp % 10;
            if (digit > 0)
            {
                if (lastWasZero)
                {
                    result = Digits[0] + result;
                    lastWasZero = false;
                }
                string unit = unitIndex < Units.Length ? Units[unitIndex] : "";
                result = Digits[digit] + unit + result;
            }
            else
            {
                if (result.Length > 0)
                {
                    lastWasZero = true;
                }
            }
            temp /= 10;
            unitIndex++;
        }

        return result;
    }
}
