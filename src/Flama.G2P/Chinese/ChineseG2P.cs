// Copyright (c) 2026 Trinh Chung.
//
// Licensed under the PolyForm Noncommercial License 1.0.0
// for non-commercial use.
//
// Commercial use requires a separate license from Flama.
// See LICENSE and COMMERCIAL_LICENSE.md.

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using Flama.G2P;
using Flama.G2P.English;

namespace Flama.G2P.Chinese;

public class ChineseG2P : IG2P
{
    private static readonly object LexiconCacheLock = new();
    private static (string Dir, long LargeTicks, long JiebaTicks, PhrasePinyinDictionary Dict, bool HighPrecision)? _defaultLexiconCache;

    private static readonly Regex CjkSegmentRegex = new(
        @"(?:[\u3007\u3400-\u4DBF\u4E00-\u9FFF\uF900-\uFAFF]|[\uD840-\uD88F][\uDC00-\uDFFF])+|(?:(?!(?:[\u3007\u3400-\u4DBF\u4E00-\u9FFF\uF900-\uFAFF]|[\uD840-\uD88F][\uDC00-\uDFFF])).)+",
        RegexOptions.Compiled | RegexOptions.Singleline);

    private static readonly Regex PureCjkRegex = new(
        @"^(?:[\u3007\u3400-\u4DBF\u4E00-\u9FFF\uF900-\uFAFF]|[\uD840-\uD88F][\uDC00-\uDFFF])+$",
        RegexOptions.Compiled);

    private static readonly HashSet<string> LexicalEr2Words = new(StringComparer.Ordinal)
    {
        "女儿", "婴儿", "少儿", "幼儿", "孤儿", "胎儿", "健儿", "宠儿",
        "混血儿", "新生儿", "男儿", "小儿", "产儿", "弃儿", "儿童",
        "儿女", "儿孙", "儿歌", "儿戏", "儿子", "儿科"
    };

    private const string DiNounPrefixChars = "土草工天基场田林山平洼圣内陆外本异各随何此";
    private const string DiNounNextChars = "球图铁址区位方道面表皮板震雷狱主权势利上";
    private const string DiAdverbPrevChars = "快慢好坏早晚真假暗悄轻重静紧深深高远近认仔努飞偷偷渐忽突特专故随白空";
    private const string DeVerbObjectNextChars = "到知以益分罪病奖失体寸意逞";
    private const string DeNonVerbPrevChars = "我你他她它们这那谁不也总还非必就";
    private const string ZhiNumeralPrevChars = "零〇一二三四五六七八九十百千万两几半多每各这那哪";
    private const string JiaoTeachNextChars = "我你他她它大中小孩学中文英日法德书课唱歌画";
    private const string ZheNonParticleNextChars = "急迷凉火陆手重落想";
    private const string LeNonParticleNextChars = "解脱然断当起得";
    private const string DegreeAdverbPrevChars = "很太真更最好多挺非特超偏过";
    private const string HangNumeralPrevChars = "一二三四五六七八九十百两几多每";
    private const string HangNonMeasureNextChars = "走动为李政";

    private readonly PinyinDictionary _pinyinDict;
    private PhrasePinyinDictionary _phraseDict;
    private readonly IG2P _englishG2p;
    private readonly ToneSandhi _toneSandhi;

    public bool IsHighPrecisionMode { get; private set; }
    public int LexiconWordCount => Volatile.Read(ref _phraseDict).Count;

    public ChineseG2P(IG2P? englishG2p = null, string? customDataDir = null)
    {
        _pinyinDict = new PinyinDictionary();
        _phraseDict = new PhrasePinyinDictionary();
        _englishG2p = englishG2p ?? new EnglishG2P();
        _toneSandhi = new ToneSandhi();

        InitializeLexicon(customDataDir);
    }

    public void InitializeLexicon(string? customDataDir = null, bool forceReload = false)
    {
        bool isDefaultDir = customDataDir == null;
        string dataDir = customDataDir
            ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Flama", "Audio", "data", "zh");

        string largePinyinTsv = Path.Combine(dataDir, "large_pinyin.txt");
        string jiebaTxt = Path.Combine(dataDir, "jieba_dict.txt");

        long largeTicks = File.Exists(largePinyinTsv) ? File.GetLastWriteTimeUtc(largePinyinTsv).Ticks : -1;
        long jiebaTicks = File.Exists(jiebaTxt) ? File.GetLastWriteTimeUtc(jiebaTxt).Ticks : -1;

        if (isDefaultDir && !forceReload)
        {
            lock (LexiconCacheLock)
            {
                if (_defaultLexiconCache is { } cached &&
                    cached.Dir == dataDir &&
                    cached.LargeTicks == largeTicks &&
                    cached.JiebaTicks == jiebaTicks)
                {
                    Volatile.Write(ref _phraseDict, cached.Dict);
                    IsHighPrecisionMode = cached.HighPrecision;
                    return;
                }
            }
        }

        var newDict = new PhrasePinyinDictionary();
        bool highPrecision = false;
        if (largeTicks >= 0)
        {
            int loaded = newDict.LoadExternalLexicon(largePinyinTsv);
            highPrecision = loaded > 0;
        }
        if (jiebaTicks >= 0)
        {
            newDict.LoadJiebaFrequencies(jiebaTxt);
        }

        if (isDefaultDir)
        {
            lock (LexiconCacheLock)
            {
                _defaultLexiconCache = (dataDir, largeTicks, jiebaTicks, newDict, highPrecision);
            }
        }

        Volatile.Write(ref _phraseDict, newDict);
        IsHighPrecisionMode = highPrecision;
    }

    public string Phonemize(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return string.Empty;

        // 1. Comprehensive Text Normalization (Dates, Times, Negatives, Percentages, Quantifiers, T2S)
        text = ChineseTextNormalizer.Normalize(text);

        // 2. Map punctuation (after numbers/times so colons/commas inside numbers stay intact)
        text = MapPunctuation(text);

        // 3. Segment and phonemize
        var phraseDict = Volatile.Read(ref _phraseDict);
        var matches = CjkSegmentRegex.Matches(text);
        var result = new StringBuilder();

        foreach (Match match in matches)
        {
            string segment = match.Value;
            if (string.IsNullOrEmpty(segment)) continue;

            if (PureCjkRegex.IsMatch(segment))
            {
                if (result.Length > 0 && result[^1] != ' ' && result[^1] is not ('(' or '“' or '"'))
                {
                    result.Append(' ');
                }
                result.Append(PhonemizeChineseSegment(segment, phraseDict));
            }
            else
            {
                string nonZh = PhonemizeNonChineseSegment(segment);
                if (!string.IsNullOrEmpty(nonZh))
                {
                    if (result.Length > 0 && result[^1] != ' ' && NeedsSpaceBeforeNonChinese(nonZh))
                    {
                        result.Append(' ');
                    }
                    result.Append(nonZh);
                }
            }
        }

        return CleanOutput(result.ToString());
    }

    private static bool NeedsSpaceBeforeNonChinese(string nonZh)
    {
        char first = nonZh[0];
        if (first == ' ') return false;
        return char.IsLetterOrDigit(first) || first is 'ˈ' or 'ˌ' or '(' or '“';
    }

    private string PhonemizeChineseSegment(string segment, PhrasePinyinDictionary phraseDict)
    {
        // 1. Segment into (WordText, Pinyins) groups
        var wordPairs = phraseDict.SegmentWithWords(segment, _pinyinDict);
        var wordGroups = new List<List<string>>(wordPairs.Count);
        var groupWords = new List<string>(wordPairs.Count);
        foreach (var (word, pinyins) in wordPairs)
        {
            wordGroups.Add(pinyins);
            groupWords.Add(word);
        }

        // 2. Contextual disambiguation for polyphones & structural particles 地/得 when not locked by phrase dictionary
        ApplyContextualPolyphoneRules(segment, wordPairs, phraseDict);

        // 3. Apply word-level neutral tones
        for (int g = 0; g < wordGroups.Count; g++)
        {
            _toneSandhi.ApplyNeuralTone(groupWords[g], wordGroups[g]);
        }

        // 4. Flatten pinyins to apply Yi, Bu, and word-boundary-aware 3rd-tone sandhi
        var flatPinyins = new List<string>(segment.Length);
        foreach (var group in wordGroups)
        {
            flatPinyins.AddRange(group);
        }

        _toneSandhi.ApplyYiSandhi(segment, flatPinyins);
        _toneSandhi.ApplyBuSandhi(segment, flatPinyins);
        _toneSandhi.ApplyThirdToneSandhi(segment, wordGroups, flatPinyins);

        // 5. Reconstruct word groups with erhua (儿化音) merging and convert to IPA
        int flatIdx = 0;
        var wordIpas = new List<string>(wordGroups.Count);
        var emittedWordTexts = new List<string>(wordGroups.Count);

        for (int g = 0; g < wordGroups.Count; g++)
        {
            string word = groupWords[g];
            var group = wordGroups[g];

            // Cross-word erhua suffix: standalone '儿' following a content Hanzi word (excluding 女儿, 儿童, etc.)
            if (word == "儿" && group.Count == 1 && wordIpas.Count > 0 && emittedWordTexts.Count > 0)
            {
                string prevWord = emittedWordTexts[^1];
                char prevLast = prevWord[^1];
                string twoChar = $"{prevLast}儿";
                if (!LexicalEr2Words.Contains(twoChar) && prevLast is not ('儿' or '的' or '了' or '着' or '过'))
                {
                    wordIpas[^1] = PinyinToIpa.ApplyErhuaToIpa(wordIpas[^1]);
                    flatIdx++;
                    continue;
                }
            }

            var sbWord = new StringBuilder();
            for (int k = 0; k < group.Count; k++)
            {
                string py = flatPinyins[flatIdx++];
                if (string.IsNullOrEmpty(py) || !IsPinyinToken(py))
                {
                    continue;
                }

                string ipa = PinyinToIpa.Convert(py);
                ipa = Retone(ipa);

                // Intra-word erhua suffix (e.g. 一点儿, 聊天儿)
                if (k + 1 < group.Count &&
                    word.Length == group.Count &&
                    word[k + 1] == '儿' &&
                    (flatPinyins[flatIdx].Equals("er5", StringComparison.OrdinalIgnoreCase) ||
                     (word.Length >= 2 && !LexicalEr2Words.Contains(word[^2..]))))
                {
                    ipa = PinyinToIpa.ApplyErhuaToIpa(ipa);
                    k++;
                    flatIdx++;
                }

                sbWord.Append(ipa);
            }

            if (sbWord.Length > 0)
            {
                wordIpas.Add(sbWord.ToString());
                emittedWordTexts.Add(word);
            }
        }

        return string.Join(" ", wordIpas);
    }

    private static void ApplyContextualPolyphoneRules(
        string segment,
        List<(string Word, List<string> Pinyins)> wordPairs,
        PhrasePinyinDictionary phraseDict)
    {
        int charPos = 0;
        for (int g = 0; g < wordPairs.Count; g++)
        {
            string word = wordPairs[g].Word;
            var group = wordPairs[g].Pinyins;
            bool exactPhrase = word.Length > 1 && phraseDict.ContainsExact(word);

            if (!exactPhrase && word.Length == group.Count)
            {
                string prevWord = g > 0 ? wordPairs[g - 1].Word : string.Empty;
                for (int k = 0; k < group.Count; k++)
                {
                    int segIdx = charPos + k;
                    char ch = word[k];
                    char prevChar = segIdx > 0 ? segment[segIdx - 1] : '\0';
                    char nextChar = segIdx + 1 < segment.Length ? segment[segIdx + 1] : '\0';

                    switch (ch)
                    {
                        case '地' when group.Count == 1:
                            if (segIdx > 0 && nextChar != '\0' &&
                                !DiNounPrefixChars.Contains(prevChar) &&
                                !DiNounNextChars.Contains(nextChar) &&
                                (prevWord.Length >= 2 || DiAdverbPrevChars.Contains(prevChar)))
                            {
                                group[k] = "de5";
                            }
                            break;

                        case '得' when group.Count == 1:
                            if (segIdx > 0 && nextChar != '\0' &&
                                !DeVerbObjectNextChars.Contains(nextChar) &&
                                !DeNonVerbPrevChars.Contains(prevChar))
                            {
                                group[k] = "de5";
                            }
                            break;

                        case '只':
                            if (prevChar != '\0' && ZhiNumeralPrevChars.Contains(prevChar))
                            {
                                group[k] = "zhi1";
                            }
                            break;

                        case '教':
                            if (nextChar != '\0' && JiaoTeachNextChars.Contains(nextChar))
                            {
                                group[k] = "jiao1";
                            }
                            break;

                        case '了' when group.Count == 1:
                            if (segIdx > 0 && prevChar != '不' && prevChar != '得' &&
                                (nextChar == '\0' || !LeNonParticleNextChars.Contains(nextChar)))
                            {
                                group[k] = "le5";
                            }
                            break;

                        case '着' when group.Count == 1:
                            if (segIdx > 0 && (nextChar == '\0' || !ZheNonParticleNextChars.Contains(nextChar)))
                            {
                                group[k] = "zhe5";
                            }
                            break;

                        case '长':
                            if (prevChar != '\0' && DegreeAdverbPrevChars.Contains(prevChar))
                            {
                                group[k] = "chang2";
                            }
                            break;

                        case '重':
                            if (prevChar != '\0' && DegreeAdverbPrevChars.Contains(prevChar))
                            {
                                group[k] = "zhong4";
                            }
                            break;

                        case '行':
                            if (prevChar != '\0' && HangNumeralPrevChars.Contains(prevChar) &&
                                (nextChar == '\0' || !HangNonMeasureNextChars.Contains(nextChar)))
                            {
                                group[k] = "hang2";
                            }
                            break;
                    }
                }
            }

            charPos += word.Length;
        }
    }

    private static bool IsPinyinToken(string py)
    {
        char c = py[0];
        return (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || c is 'ü' or 'ê' or 'v';
    }

    private string PhonemizeNonChineseSegment(string segment)
    {
        if (string.IsNullOrEmpty(segment)) return string.Empty;

        bool hasAlnum = false;
        foreach (char c in segment)
        {
            if (char.IsLetterOrDigit(c))
            {
                hasAlnum = true;
                break;
            }
        }

        if (!hasAlnum)
        {
            return segment;
        }

        // Preserve leading and trailing whitespace around contiguous English runs so context
        // (e.g. "the apple", "to record", "iPhone 15", "B2B") stays intact.
        int leadSpaces = 0;
        while (leadSpaces < segment.Length && char.IsWhiteSpace(segment[leadSpaces])) leadSpaces++;
        int trailSpaces = segment.Length;
        while (trailSpaces > leadSpaces && char.IsWhiteSpace(segment[trailSpaces - 1])) trailSpaces--;

        string core = segment[leadSpaces..trailSpaces];
        string enIpa = _englishG2p.Phonemize(core);

        var sb = new StringBuilder();
        if (leadSpaces > 0) sb.Append(' ');
        sb.Append(enIpa);
        if (trailSpaces < segment.Length) sb.Append(' ');
        return sb.ToString();
    }

    private static string Retone(string p)
    {
        p = p.Replace("˧˩˧", "↓"); // third tone
        p = p.Replace("˧˥", "↗");  // second tone
        p = p.Replace("˥˩", "↘");  // fourth tone
        p = p.Replace("˥", "→");   // first tone

        p = p.Replace("ɻ\u0329", "ɨ").Replace("ɹ\u0329", "ɨ");
        p = p.Replace("ɻ̩", "ɨ").Replace("ɹ̩", "ɨ");
        p = p.Replace("m0", "m").Replace("n0", "n").Replace("ŋ0", "ŋ");
        return p;
    }

    private static string MapPunctuation(string text)
    {
        text = text.Replace("、", ", ").Replace("，", ", ");
        text = text.Replace("。", ". ").Replace("．", ". ");
        text = text.Replace("！", "! ");
        text = text.Replace("：", ": ");
        text = text.Replace("；", "; ");
        text = text.Replace("？", "? ");
        text = text.Replace("……", "… ").Replace("...", "… ");
        text = text.Replace("«", " “").Replace("»", "” ");
        text = text.Replace("《", " “").Replace("》", "” ");
        text = text.Replace("「", " “").Replace("」", "” ");
        text = text.Replace("『", " “").Replace("』", "” ");
        text = text.Replace("（", " (").Replace("）", ") ");
        text = text.Replace("【", " (").Replace("】", ") ");
        text = text.Replace("[", " (").Replace("]", ") ");
        text = text.Replace("·", " ");
        text = text.Replace("~", " — ").Replace("～", " — ");
        text = text.Replace("—", " — ").Replace("–", " — ");
        return text.Trim();
    }

    public static string NormalizeNumbers(string text)
    {
        return Regex.Replace(text, @"\d+", m =>
        {
            if (long.TryParse(m.Value, out long val))
            {
                return IntegerToChinese(val);
            }
            return m.Value;
        });
    }

    private static readonly string[] ChineseDigits = { "零", "一", "二", "三", "四", "五", "六", "七", "八", "九" };
    private static readonly string[] ChineseUnits = { "", "十", "百", "千" };
    private static readonly string[] ChineseBigUnits = { "", "万", "亿", "万亿" };

    public static string IntegerToChinese(long number)
    {
        if (number == 0) return ChineseDigits[0];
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
                    result = ChineseDigits[0] + result;
                    needZero = false;
                }
                string unit = bigUnitIndex < ChineseBigUnits.Length ? ChineseBigUnits[bigUnitIndex] : "";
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
                    result = ChineseDigits[0] + result;
                    lastWasZero = false;
                }
                string unit = unitIndex < ChineseUnits.Length ? ChineseUnits[unitIndex] : "";
                result = ChineseDigits[digit] + unit + result;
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

    private static string CleanOutput(string input)
    {
        if (string.IsNullOrWhiteSpace(input)) return string.Empty;

        // 1. Remove whitespace before punctuation marks: , . ! ? : ; … ” )
        string cleaned = Regex.Replace(input, @"\s+([,.:;!?…\)""”])", "$1");

        // 2. Remove whitespace after opening punctuation marks: “ (
        cleaned = Regex.Replace(cleaned, @"([\(“""])\s+", "$1");

        // 3. Ensure single space after punctuation if followed by a non-punctuation char
        cleaned = Regex.Replace(cleaned, @"([,.:;!?…])([^\s,.:;!?…])", "$1 $2");

        // 4. Collapse multiple whitespace into a single space
        cleaned = Regex.Replace(cleaned, @"\s+", " ");

        return cleaned.Trim();
    }
}
