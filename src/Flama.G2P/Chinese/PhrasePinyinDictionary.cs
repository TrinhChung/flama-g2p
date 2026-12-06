// Copyright (c) 2026 Trinh Chung.
//
// Licensed under the PolyForm Noncommercial License 1.0.0
// for non-commercial use.
//
// Commercial use requires a separate license from Flama.
// See LICENSE and COMMERCIAL_LICENSE.md.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;

namespace Flama.G2P.Chinese;

public class PhrasePinyinDictionary
{
    private readonly Dictionary<string, string[]> _phrases = new(StringComparer.Ordinal)
    {
        // Common polyphones & established phrases
        { "银行", new[] { "yin2", "hang2" } },
        { "行走", new[] { "xing2", "zou3" } },
        { "音乐", new[] { "yin1", "yue4" } },
        { "快乐", new[] { "kuai4", "le4" } },
        { "重庆", new[] { "chong2", "qing4" } },
        { "重要", new[] { "zhong4", "yao4" } },
        { "教育", new[] { "jiao4", "yu4" } },
        { "假话", new[] { "jia3", "hua4" } },
        { "假装", new[] { "jia3", "zhuang1" } },
        { "假使", new[] { "jia3", "shi3" } },
        { "假如", new[] { "jia3", "ru2" } },
        { "放假", new[] { "fang4", "jia4" } },
        { "假期", new[] { "jia4", "qi1" } },
        { "长假", new[] { "chang2", "jia4" } },
        { "了解", new[] { "liao3", "jie3" } },
        { "理解", new[] { "li3", "jie3" } },
        { "着急", new[] { "zhao2", "ji2" } },
        { "睡着", new[] { "shui4", "zhao2" } },
        { "看着", new[] { "kan4", "zhe5" } },
        { "听着", new[] { "ting1", "zhe5" } },
        { "走着", new[] { "zou3", "zhe5" } },
        { "拿着", new[] { "na2", "zhe5" } },
        { "笑着", new[] { "xiao4", "zhe5" } },
        { "很长", new[] { "hen3", "chang2" } },
        { "太长", new[] { "tai4", "chang2" } },
        { "长大", new[] { "zhang3", "da4" } },
        { "成长", new[] { "cheng2", "zhang3" } },
        { "校长", new[] { "xiao4", "zhang3" } },
        { "院长", new[] { "yuan4", "zhang3" } },
        { "部长", new[] { "bu4", "zhang3" } },
        { "长度", new[] { "chang2", "du4" } },
        { "长期", new[] { "chang2", "qi1" } },
        { "长江", new[] { "chang2", "jiang1" } },
        { "长城", new[] { "chang2", "cheng2" } },
        { "重复", new[] { "chong2", "fu4" } },
        { "重新", new[] { "chong2", "xin1" } },
        { "重担", new[] { "zhong4", "dan4" } },
        { "重量", new[] { "zhong4", "liang4" } },
        { "理发", new[] { "li3", "fa4" } },
        { "白发", new[] { "bai2", "fa4" } },
        { "发现", new[] { "fa1", "xian4" } },
        { "发展", new[] { "fa1", "zhan3" } },
        { "发生", new[] { "fa1", "sheng1" } },
        { "还钱", new[] { "huan2", "qian2" } },
        { "归还", new[] { "gui1", "huan2" } },
        { "偿还", new[] { "chang2", "huan2" } },
        { "还欠", new[] { "hai2", "qian4" } },
        { "还有", new[] { "hai2", "you3" } },
        { "还是", new[] { "hai2", "shi5" } },
        { "乐器", new[] { "yue4", "qi4" } },
        { "乐队", new[] { "yue4", "dui4" } },
        { "乐曲", new[] { "yue4", "qu3" } },
        { "睡觉", new[] { "shui4", "jiao4" } },
        { "午觉", new[] { "wu3", "jiao4" } },
        { "觉得", new[] { "jue2", "de5" } },
        { "感觉", new[] { "gan3", "jue2" } },
        { "视觉", new[] { "shi4", "jue2" } },
        { "没收", new[] { "mo4", "shou1" } },
        { "淹没", new[] { "yan1", "mo4" } },
        { "没有", new[] { "mei2", "you3" } },
        { "以为", new[] { "yi3", "wei2" } },
        { "认为", new[] { "ren4", "wei2" } },
        { "成为", new[] { "cheng2", "wei2" } },
        { "作为", new[] { "zuo4", "wei2" } },
        { "因为", new[] { "yin1", "wei4" } },
        { "为了", new[] { "wei4", "le5" } },
        { "为什么", new[] { "wei4", "shen2", "me5" } },
        { "空调", new[] { "kong1", "tiao2" } },
        { "调整", new[] { "tiao2", "zheng3" } },
        { "调节", new[] { "tiao2", "jie2" } },
        { "调查", new[] { "diao4", "cha2" } },
        { "声调", new[] { "sheng1", "diao4" } },
        { "语调", new[] { "yu3", "diao4" } },
        { "数落", new[] { "shu3", "luo5" } },
        { "数不清", new[] { "shu3", "bu5", "qing1" } },
        { "数学", new[] { "shu4", "xue2" } },
        { "数字", new[] { "shu4", "zi4" } },
        { "数据", new[] { "shu4", "ju4" } },
        { "数据分析", new[] { "shu4", "ju4", "fen1", "xi1" } },
        { "教书", new[] { "jiao1", "shu1" } },
        { "教课", new[] { "jiao1", "ke4" } },
        { "教师", new[] { "jiao4", "shi1" } },
        { "教授", new[] { "jiao4", "shou4" } },
        { "教室", new[] { "jiao4", "shi4" } },
        { "地球", new[] { "di4", "qiu2" } },
        { "地图", new[] { "di4", "tu2" } },
        { "地铁", new[] { "di4", "tie3" } },
        { "地址", new[] { "di4", "zhi3" } },
        { "地区", new[] { "di4", "qu1" } },
        { "地位", new[] { "di4", "wei4" } },
        { "土地", new[] { "tu3", "di4" } },
        { "草地", new[] { "cao3", "di4" } },
        { "目的地", new[] { "mu4", "di4", "di4" } },
        { "目的", new[] { "mu4", "di4" } },
        { "的确", new[] { "di2", "que4" } },
        { "得到", new[] { "de2", "dao4" } },
        { "获得", new[] { "huo4", "de2" } },
        { "取得", new[] { "qu3", "de2" } },
        { "赢得", new[] { "ying2", "de2" } },
        { "心得", new[] { "xin1", "de2" } },
        { "记得", new[] { "ji4", "de5" } },
        { "懂得", new[] { "dong3", "de5" } },
        { "值得", new[] { "zhi2", "de5" } },
        { "舍得", new[] { "she3", "de5" } },
        { "一点儿", new[] { "yi1", "dian3", "er5" } },
        { "一会儿", new[] { "yi1", "hui4", "er5" } },
        { "一块儿", new[] { "yi1", "kuai4", "er5" } },
        { "小孩儿", new[] { "xiao3", "hai2", "er5" } },
        { "老头儿", new[] { "lao3", "tou2", "er5" } },
        { "好玩儿", new[] { "hao3", "wan2", "er5" } },
        { "女儿", new[] { "nü3", "er2" } },
        { "婴儿", new[] { "ying1", "er2" } },
        { "儿童", new[] { "er2", "tong2" } },
        { "少儿", new[] { "shao4", "er2" } },
        { "幼儿", new[] { "you4", "er2" } },
        { "孤儿", new[] { "gu1", "er2" } },
        { "胎儿", new[] { "tai1", "er2" } },
        { "总统", new[] { "zong3", "tong3" } },
        { "选举", new[] { "xuan3", "ju3" } },
        { "雨伞", new[] { "yu3", "san3" } },
        { "孔子", new[] { "kong3", "zi3" } },
        { "中子", new[] { "zhong1", "zi3" } },
        { "电子", new[] { "dian4", "zi3" } },
        { "干净", new[] { "gan1", "jing4" } },

        // Potential complements (V + 不 + C -> bu5)
        { "得不到", new[] { "de2", "bu5", "dao4" } },
        { "看不懂", new[] { "kan4", "bu5", "dong3" } },
        { "想不到", new[] { "xiang3", "bu5", "dao4" } },
        { "找不着", new[] { "zhao3", "bu5", "zhao2" } },
        { "做不好", new[] { "zuo4", "bu5", "hao3" } },
        { "听不见", new[] { "ting1", "bu5", "jian4" } },
        { "拿不起", new[] { "na2", "bu5", "qi3" } },
        { "吃不下", new[] { "chi1", "bu5", "xia4" } },
        { "去不了", new[] { "qu4", "bu5", "liao3" } },

        // Essential neutral tone words (must_neural_tone_words from misaki)
        { "东西", new[] { "dong1", "xi5" } },
        { "时候", new[] { "shi2", "hou5" } },
        { "清楚", new[] { "qing1", "chu5" } },
        { "事情", new[] { "shi4", "qing5" } },
        { "孩子", new[] { "hai2", "zi5" } },
        { "朋友", new[] { "peng2", "you5" } },
        { "喜欢", new[] { "xi3", "huan5" } },
        { "明白", new[] { "ming2", "bai5" } },
        { "认识", new[] { "ren4", "shi5" } },
        { "告诉", new[] { "gao4", "su5" } },
        { "照顾", new[] { "zhao4", "gu5" } },
        { "客气", new[] { "ke4", "qi5" } },
        { "便宜", new[] { "pian2", "yi5" } },
        { "暖和", new[] { "nuan3", "huo5" } },
        { "舒服", new[] { "shu1", "fu5" } },
        { "精神", new[] { "jing1", "shen5" } },
        { "名字", new[] { "ming2", "zi5" } },
        { "地方", new[] { "di4", "fang5" } },
        { "打算", new[] { "da3", "suan5" } },
        { "打听", new[] { "da3", "ting5" } },
        { "意思", new[] { "yi4", "si5" } },
        { "麻烦", new[] { "ma2", "fan5" } },
        { "聪明", new[] { "cong1", "ming5" } },
        { "耳朵", new[] { "er3", "duo5" } },
        { "头发", new[] { "tou2", "fa5" } },
        { "眼睛", new[] { "yan3", "jing5" } },
        { "嘴巴", new[] { "zui3", "ba5" } },
        { "窗户", new[] { "chuang1", "hu5" } },
        { "怎么", new[] { "zen3", "me5" } },
        { "什么", new[] { "shen2", "me5" } },
        { "这么", new[] { "zhe4", "me5" } },
        { "那么", new[] { "na4", "me5" } },
        { "我们", new[] { "wo3", "men5" } },
        { "你们", new[] { "ni3", "men5" } },
        { "他们", new[] { "ta1", "men5" } },
        { "她们", new[] { "ta1", "men5" } },
        { "它们", new[] { "ta1", "men5" } },
        { "人们", new[] { "ren2", "men5" } },
        { "桌子", new[] { "zhuo1", "zi5" } },
        { "椅子", new[] { "yi3", "zi5" } },
        { "本子", new[] { "ben3", "zi5" } },
        { "屋子", new[] { "wu1", "zi5" } },
        { "儿子", new[] { "er2", "zi5" } },
        { "孙子", new[] { "sun1", "zi5" } },
        { "裤子", new[] { "ku4", "zi5" } },
        { "鞋子", new[] { "xie2", "zi5" } },
        { "杯子", new[] { "bei1", "zi5" } },
        { "瓶子", new[] { "ping2", "zi5" } },

        // Family reduplications
        { "爸爸", new[] { "ba4", "ba5" } },
        { "妈妈", new[] { "ma1", "ma5" } },
        { "爷爷", new[] { "ye2", "ye5" } },
        { "奶奶", new[] { "nai3", "nai5" } },
        { "哥哥", new[] { "ge1", "ge5" } },
        { "姐姐", new[] { "jie3", "jie5" } },
        { "弟弟", new[] { "di4", "di5" } },
        { "妹妹", new[] { "mei4", "mei5" } },
        { "叔叔", new[] { "shu1", "shu5" } },
        { "姑姑", new[] { "gu1", "gu5" } },
        { "舅舅", new[] { "jiu4", "jiu5" } },
        { "太太", new[] { "tai4", "tai5" } },

        // Directional complement suffixes
        { "起来", new[] { "qi3", "lai5" } },
        { "出来", new[] { "chu1", "lai5" } },
        { "进来", new[] { "jin4", "lai5" } },
        { "上来", new[] { "shang4", "lai5" } },
        { "下来", new[] { "xia4", "lai5" } },
        { "过来", new[] { "guo4", "lai5" } },
        { "回去", new[] { "hui2", "qu5" } },
        { "过去", new[] { "guo4", "qu5" } },
        { "进去", new[] { "jin4", "qu5" } },
        { "出去", new[] { "chu1", "qu5" } },

        // Common compound phrases in text
        { "弄清楚", new[] { "nong4", "qing1", "chu5" } },
        { "聊天儿", new[] { "liao2", "tian1", "er5" } },
        { "聊聊天", new[] { "liao2", "liao5", "tian1" } },
        { "聊聊天儿", new[] { "liao2", "liao5", "tian1", "er5" } },
        { "整理整理", new[] { "zheng3", "li3", "zheng3", "li5" } },
        { "高高兴兴", new[] { "gao1", "gao1", "xing4", "xing4" } },
        { "合适", new[] { "he2", "shi4" } },
        { "解决", new[] { "jie3", "jue2" } },
        { "选择", new[] { "xuan3", "ze2" } }
    };

    private readonly Dictionary<char, ulong> _firstCharLenMask = new();
    private readonly Dictionary<string, double> _wordLogProbs = new(StringComparer.Ordinal);
    private readonly HashSet<string> _customPhrases = new(StringComparer.Ordinal);
    private int _maxPhraseLen = 1;
    private double _minLogProb = -15.0;

    public PhrasePinyinDictionary()
    {
        foreach (string key in _phrases.Keys)
        {
            RegisterLengthMask(key);
            _customPhrases.Add(key);
        }
    }

    private void RegisterLengthMask(string phrase)
    {
        if (string.IsNullOrEmpty(phrase)) return;
        int len = phrase.Length;
        int bit = len <= 64 ? len - 1 : 63;
        _firstCharLenMask[phrase[0]] = _firstCharLenMask.GetValueOrDefault(phrase[0]) | (1UL << bit);
        if (len > _maxPhraseLen) _maxPhraseLen = len;
    }

    /// <summary>
    /// Registers a custom phrase to Pinyin mapping. 
    /// This makes the phrase lexicon extensible.
    /// </summary>
    public void AddPhrase(string phrase, string[] pinyins)
    {
        if (string.IsNullOrWhiteSpace(phrase))
        {
            throw new ArgumentException("Phrase cannot be empty.", nameof(phrase));
        }
        int runeCount = CountRunes(phrase);
        if (pinyins == null || pinyins.Length != runeCount)
        {
            throw new ArgumentException("Pinyin array length must match the phrase character count.", nameof(pinyins));
        }
        _phrases[phrase] = pinyins;
        _customPhrases.Add(phrase);
        RegisterLengthMask(phrase);
    }

    private static int CountRunes(string s)
    {
        int count = 0;
        foreach (var _ in s.EnumerateRunes()) count++;
        return count;
    }

    private static readonly Dictionary<char, (char Replacement, int Tone)> DiacriticMap = new()
    {
        { 'ā', ('a', 1) }, { 'á', ('a', 2) }, { 'ǎ', ('a', 3) }, { 'à', ('a', 4) },
        { 'ē', ('e', 1) }, { 'é', ('e', 2) }, { 'ě', ('e', 3) }, { 'è', ('e', 4) },
        { 'ī', ('i', 1) }, { 'í', ('i', 2) }, { 'ǐ', ('i', 3) }, { 'ì', ('i', 4) },
        { 'ō', ('o', 1) }, { 'ó', ('o', 2) }, { 'ǒ', ('o', 3) }, { 'ò', ('o', 4) },
        { 'ū', ('u', 1) }, { 'ú', ('u', 2) }, { 'ǔ', ('u', 3) }, { 'ù', ('u', 4) },
        { 'ǖ', ('ü', 1) }, { 'ǘ', ('ü', 2) }, { 'ǚ', ('ü', 3) }, { 'ǜ', ('ü', 4) },
        { 'ü', ('ü', 5) },
        { 'ế', ('ê', 2) }, { 'ề', ('ê', 4) }, { 'ê', ('ê', 5) },
        { 'ń', ('n', 2) }, { 'ň', ('n', 3) }, { 'ǹ', ('n', 4) },
        { 'ḿ', ('m', 2) }
    };

    public static string NormalizePinyinWithToneNumber(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return raw;
        raw = raw.Trim().Normalize(NormalizationForm.FormC).ToLowerInvariant().Replace("u:", "ü").Replace('v', 'ü');
        if (char.IsDigit(raw[^1])) return raw;

        int tone = 5;
        var sb = new StringBuilder(raw.Length + 1);
        foreach (char c in raw)
        {
            if (DiacriticMap.TryGetValue(c, out var mapped))
            {
                sb.Append(mapped.Replacement);
                if (mapped.Tone != 5) tone = mapped.Tone;
            }
            else if (c == '\u0304')
            {
                tone = 1;
            }
            else if (c == '\u0301')
            {
                tone = 2;
            }
            else if (c == '\u030C')
            {
                tone = 3;
            }
            else if (c == '\u0300')
            {
                tone = 4;
            }
            else
            {
                sb.Append(c);
            }
        }
        sb.Append(tone);
        return sb.ToString();
    }

    /// <summary>
    /// Loads an external large phrase lexicon file into memory.
    /// Supports TSV format (phrase \t py1 py2 ...), colon format (phrase: py1 py2 or phrase: py1,py2),
    /// and diacritic tones (e.g. yī -> yi1).
    /// </summary>
    public int LoadExternalLexicon(string filePath)
    {
        if (!File.Exists(filePath)) return 0;

        int loadedCount = 0;
        foreach (string rawLine in File.ReadLines(filePath, Encoding.UTF8))
        {
            int commentIdx = rawLine.IndexOf('#');
            string line = commentIdx >= 0 ? rawLine[..commentIdx] : rawLine;
            if (string.IsNullOrWhiteSpace(line)) continue;

            string phrase;
            string[] pinyins;

            if (line.Contains('\t'))
            {
                var parts = line.Split('\t', StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length < 2) continue;
                phrase = parts[0].Trim();
                pinyins = parts[1].Split(' ', StringSplitOptions.RemoveEmptyEntries);
            }
            else if (line.Contains(':'))
            {
                var parts = line.Split(':', 2, StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length < 2) continue;
                phrase = parts[0].Trim();
                pinyins = parts[1].Split(new[] { ' ', ',' }, StringSplitOptions.RemoveEmptyEntries);
            }
            else
            {
                var parts = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length < 2) continue;
                phrase = parts[0].Trim();
                pinyins = parts.Skip(1).ToArray();
            }

            int runeCount = CountRunes(phrase);
            if (runeCount > 0 && pinyins.Length == runeCount)
            {
                for (int k = 0; k < pinyins.Length; k++)
                {
                    pinyins[k] = NormalizePinyinWithToneNumber(pinyins[k]);
                }
                _phrases[phrase] = pinyins;
                RegisterLengthMask(phrase);
                loadedCount++;
            }
        }

        return loadedCount;
    }

    /// <summary>
    /// Loads word frequencies from a jieba-compatible dict.txt file (`word freq [pos]`)
    /// to enable frequency-weighted dynamic programming segmentation.
    /// </summary>
    public int LoadJiebaFrequencies(string jiebaFilePath)
    {
        if (!File.Exists(jiebaFilePath)) return 0;

        var rawFreqs = new Dictionary<string, double>(StringComparer.Ordinal);
        double totalFreq = 0.0;

        foreach (string rawLine in File.ReadLines(jiebaFilePath, Encoding.UTF8))
        {
            if (string.IsNullOrWhiteSpace(rawLine) || rawLine.StartsWith("#", StringComparison.Ordinal)) continue;
            var parts = rawLine.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length < 2) continue;
            if (!double.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out double freq) || freq <= 0)
            {
                continue;
            }

            string word = parts[0];
            if (!rawFreqs.TryGetValue(word, out double existing) || freq > existing)
            {
                rawFreqs[word] = freq;
            }
            totalFreq += freq;
        }

        if (rawFreqs.Count == 0 || totalFreq <= 0) return 0;

        _wordLogProbs.Clear();
        double logTotal = Math.Log(totalFreq);
        _minLogProb = Math.Log(1.0) - logTotal;

        foreach (var (word, freq) in rawFreqs)
        {
            _wordLogProbs[word] = Math.Log(Math.Max(freq, 1.0)) - logTotal;
            RegisterLengthMask(word);
        }

        return _wordLogProbs.Count;
    }

    public int Count => _phrases.Count;

    public bool ContainsExact(string phrase) => _phrases.ContainsKey(phrase);

    /// <summary>
    /// Processes Chinese text segments using word segmentation and phrase match resolution,
    /// falling back to the single character dictionary.
    /// </summary>
    public List<string> SegmentAndGetPinyin(string text, PinyinDictionary singleCharDict)
    {
        var result = new List<string>();
        foreach (var (_, pinyins) in SegmentWithWords(text, singleCharDict))
        {
            result.AddRange(pinyins);
        }
        return result;
    }

    /// <summary>
    /// Processes Chinese text segments into word-level pinyin groups.
    /// </summary>
    public List<List<string>> SegmentAndGetWordPinyin(string text, PinyinDictionary singleCharDict)
    {
        var groups = SegmentWithWords(text, singleCharDict);
        var result = new List<List<string>>(groups.Count);
        foreach (var (_, pinyins) in groups)
        {
            result.Add(pinyins);
        }
        return result;
    }

    /// <summary>
    /// Segments Chinese text into (WordText, WordPinyins) pairs using jieba frequency-weighted DP
    /// when available, or O(N * MaxLen) prefix-masked longest match otherwise.
    /// Leaves citation tones intact on AA reduplications so ToneSandhi owns neutralization.
    /// </summary>
    public List<(string Word, List<string> Pinyins)> SegmentWithWords(string text, PinyinDictionary singleCharDict)
    {
        if (string.IsNullOrEmpty(text)) return new List<(string, List<string>)>();

        if (_wordLogProbs.Count > 0)
        {
            return SegmentWithJiebaDp(text, singleCharDict);
        }

        return SegmentGreedyMasked(text, singleCharDict);
    }

    private List<(string Word, List<string> Pinyins)> SegmentGreedyMasked(string text, PinyinDictionary singleCharDict)
    {
        var result = new List<(string, List<string>)>();
        int i = 0;
        while (i < text.Length)
        {
            if (TryFindLongestPhrase(text, i, text.Length, out string? matchedPhrase, out string[]? matchedPinyins))
            {
                result.Add((matchedPhrase!, new List<string>(matchedPinyins!)));
                i += matchedPhrase!.Length;
                continue;
            }

            if (i + 1 < text.Length && !char.IsSurrogate(text[i]) && text[i] == text[i + 1])
            {
                string word = text.Substring(i, 2);
                string py = singleCharDict.GetPinyin(text[i]) ?? text[i].ToString();
                result.Add((word, new List<string> { py, py }));
                i += 2;
                continue;
            }

            int charLen = StepUtf16Length(text, i);
            string ch = text.Substring(i, charLen);
            string singlePy = charLen == 1 ? (singleCharDict.GetPinyin(text[i]) ?? ch) : ch;
            result.Add((ch, new List<string> { singlePy }));
            i += charLen;
        }
        return result;
    }

    private List<(string Word, List<string> Pinyins)> SegmentWithJiebaDp(string text, PinyinDictionary singleCharDict)
    {
        int n = text.Length;
        var routeScore = new double[n + 1];
        var routeEnd = new int[n + 1];
        routeScore[n] = 0.0;
        routeEnd[n] = n;

        double customWordFallbackScore = Math.Max(_minLogProb + 0.5, -13.5);

        for (int i = n - 1; i >= 0; i--)
        {
            int charStep = StepUtf16Length(text, i);
            int defaultNext = i + charStep;
            double bestScore = _minLogProb + routeScore[defaultNext];
            int bestEnd = defaultNext;

            if (_firstCharLenMask.TryGetValue(text[i], out ulong mask))
            {
                int maxTry = Math.Min(_maxPhraseLen, n - i);
                for (int len = charStep; len <= maxTry; len++)
                {
                    int bit = len <= 64 ? len - 1 : 63;
                    if ((mask & (1UL << bit)) == 0) continue;

                    // Do not split mid-surrogate pair
                    if (i + len < n && char.IsLowSurrogate(text[i + len])) continue;

                    string candidate = text.Substring(i, len);
                    double wordScore;
                    if (_wordLogProbs.TryGetValue(candidate, out double lp))
                    {
                        wordScore = lp;
                    }
                    else if (_customPhrases.Contains(candidate))
                    {
                        wordScore = customWordFallbackScore;
                    }
                    else if (_phrases.ContainsKey(candidate))
                    {
                        wordScore = _minLogProb + 0.5;
                    }
                    else
                    {
                        continue;
                    }

                    double total = wordScore + routeScore[i + len];
                    if (total > bestScore)
                    {
                        bestScore = total;
                        bestEnd = i + len;
                    }
                }
            }

            routeScore[i] = bestScore;
            routeEnd[i] = bestEnd;
        }

        var result = new List<(string, List<string>)>();
        int pos = 0;
        while (pos < n)
        {
            int end = routeEnd[pos];
            string word = text[pos..end];
            var pinyins = ResolveWordPinyins(word, singleCharDict);
            result.Add((word, pinyins));
            pos = end;
        }

        return result;
    }

    private List<string> ResolveWordPinyins(string word, PinyinDictionary singleCharDict)
    {
        if (_phrases.TryGetValue(word, out string[]? exact))
        {
            return new List<string>(exact);
        }

        var pinyins = new List<string>(word.Length);
        int i = 0;
        while (i < word.Length)
        {
            if (TryFindLongestPhrase(word, i, word.Length, out string? subPhrase, out string[]? subPinyins))
            {
                pinyins.AddRange(subPinyins!);
                i += subPhrase!.Length;
            }
            else
            {
                int charLen = StepUtf16Length(word, i);
                string py = charLen == 1 ? (singleCharDict.GetPinyin(word[i]) ?? word[i].ToString()) : word.Substring(i, charLen);
                pinyins.Add(py);
                i += charLen;
            }
        }
        return pinyins;
    }

    private bool TryFindLongestPhrase(string text, int start, int limit, out string? matchedPhrase, out string[]? matchedPinyins)
    {
        matchedPhrase = null;
        matchedPinyins = null;

        if (!_firstCharLenMask.TryGetValue(text[start], out ulong mask))
        {
            return false;
        }

        int maxTry = Math.Min(_maxPhraseLen, limit - start);
        for (int len = maxTry; len >= 1; len--)
        {
            int bit = len <= 64 ? len - 1 : 63;
            if ((mask & (1UL << bit)) == 0) continue;
            if (start + len < limit && char.IsLowSurrogate(text[start + len])) continue;

            string candidate = text.Substring(start, len);
            if (_phrases.TryGetValue(candidate, out string[]? pinyins))
            {
                matchedPhrase = candidate;
                matchedPinyins = pinyins;
                return true;
            }
        }

        return false;
    }

    private static int StepUtf16Length(string text, int index)
    {
        if (index + 1 < text.Length && char.IsHighSurrogate(text[index]) && char.IsLowSurrogate(text[index + 1]))
        {
            return 2;
        }
        return 1;
    }
}
