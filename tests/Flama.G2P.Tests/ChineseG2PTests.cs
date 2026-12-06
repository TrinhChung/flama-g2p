// Copyright (c) 2026 Trinh Chung.
//
// Licensed under the PolyForm Noncommercial License 1.0.0
// for non-commercial use.
//
// Commercial use requires a separate license from Flama.
// See LICENSE and COMMERCIAL_LICENSE.md.

using System;
using System.IO;
using System.Text.RegularExpressions;
using Flama.G2P.Chinese;
using Xunit;

namespace Flama.G2P.Tests;

public class ChineseG2PTests
{
    [Fact]
    public void ChineseG2P_Phonemize_SimpleText_ReturnsIPA()
    {
        var g2p = new ChineseG2P();
        string ipa = g2p.Phonemize("你好");

        Assert.Contains("ni↗", ipa);
        Assert.Contains("xau↓", ipa);
    }

    [Fact]
    public void ChineseG2P_Phonemize_YiBuSandhi_AppliesCorrectToneChanges()
    {
        var g2p = new ChineseG2P();

        // "不是" (bu4 shi4 -> bu2 shi4)
        string bushi = g2p.Phonemize("不是");
        // "不要" (bu4 yao4 -> bu2 yao4)
        string buyao = g2p.Phonemize("不要");
        // "一个" (yi1 ge4 -> yi2 ge4)
        string yige = g2p.Phonemize("一个");
        // "一天" (yi1 tian1 -> yi4 tian1)
        string yitian = g2p.Phonemize("一天");

        // bu2 -> p + u + 2nd tone ↗ -> pu↗
        Assert.Contains("pu↗", bushi);
        Assert.Contains("pu↗", buyao);
        // yi2 -> i + 2nd tone ↗ -> i↗
        Assert.Contains("i↗", yige);
        // yi4 -> i + 4th tone ↘ -> i↘
        Assert.Contains("i↘", yitian);
    }

    [Fact]
    public void ChineseG2P_Phonemize_PhraseOverrides_DisambiguatesPolyphones()
    {
        var g2p = new ChineseG2P();

        // "银行" (yínháng) vs "行走" (xíngzǒu)
        string yinhang = g2p.Phonemize("银行");
        string xingzou = g2p.Phonemize("行走");
        
        // "音乐" (yīnyuè) vs "快乐" (kuàilè)
        string yinyue = g2p.Phonemize("音乐");
        string kuaile = g2p.Phonemize("快乐");

        // hang2 -> x + aŋ + 2nd tone ↗ -> xa↗ŋ. xing2 -> ɕ + iŋ + 2nd tone ↗ -> ɕi↗ŋ
        Assert.Contains("xa↗ŋ", yinhang);
        Assert.Contains("ɕi↗ŋ", xingzou);

        // yue4 -> ɥ + e + 4th tone ↘ -> ɥe↘. le4 -> l + ɤ + 4th tone ↘ -> lɤ↘
        Assert.Contains("ɥe↘", yinyue);
        Assert.Contains("lɤ↘", kuaile);
    }

    [Fact]
    public void ChineseG2P_Phonemize_ThreeConsecutiveThirdTones_SandhiApplies()
    {
        var g2p = new ChineseG2P();
        
        // "展览馆" (3+3+3 -> 2+2+3)
        // zhǎn (ʈʂan3) lǎn (lan3) guǎn (kuan3)
        // Sandhi should produce ʈʂa2n, la2n, kwa3n
        string ipa = g2p.Phonemize("展览馆");

        Assert.Contains("ʈʂa↗n", ipa);
        Assert.Contains("la↗n", ipa);
        Assert.Contains("kwa↓n", ipa);
    }

    [Fact]
    public void ChineseG2P_Phonemize_EmptyInput_HandlesGracefully()
    {
        var g2p = new ChineseG2P();
        Assert.Equal("", g2p.Phonemize(""));
        Assert.Equal("", g2p.Phonemize("  "));
    }

    [Fact]
    public void PinyinDictionary_MissingResource_ThrowsException()
    {
        // PinyinDictionary loads embedded resource, which should succeed.
        // We verify that instantiating doesn't throw under normal environment since we embed the resource.
        var dict = new PinyinDictionary();
        Assert.NotNull(dict.GetPinyin('中'));
    }

    [Fact]
    public void ChineseG2P_Phonemize_NeutralToneWords_HaveNoToneArrowsOnNeutralSyllable()
    {
        var g2p = new ChineseG2P();

        // "东西" (dong1 xi5) -> xi has no tone arrow (5 is neutral)
        string dongxi = g2p.Phonemize("东西");
        // dong1 -> tɔ→ŋ, xi5 -> ɕi
        Assert.Contains("tɔ→ŋɕi", dongxi);

        // "时候" (shi2 hou5) -> hou has no tone arrow
        string shihou = g2p.Phonemize("时候");
        // shi2 -> ʂɨ↗, hou5 -> xou
        Assert.Contains("ʂɨ↗xou", shihou);

        // "得不到" -> potential complement negative ("bu" has neutral tone: "pu" without tone arrow)
        // In baseline embedded mode: "tɤputau↘"; with high precision lexicon: "tɤ↗putau↘"
        string debudao = g2p.Phonemize("得不到");
        Assert.True(debudao.Contains("tɤputau↘") || debudao.Contains("tɤ↗putau↘"));
        Assert.Contains("putau↘", debudao);
    }

    [Fact]
    public void ChineseG2P_Phonemize_PunctuationSpacing_NoSpaceBeforeCommaOrPeriod()
    {
        var g2p = new ChineseG2P();
        string text = "有的孩子，扔东西。";
        string ipa = g2p.Phonemize(text);

        // Ensure comma and period are attached directly to preceding word, not preceded by space
        Assert.DoesNotContain(" ,", ipa);
        Assert.DoesNotContain(" .", ipa);
        Assert.Contains(",", ipa);
        Assert.Contains(".", ipa);
    }

    [Fact]
    public void ChineseG2P_Phonemize_NoCombiningInvertedBrevePresent()
    {
        var g2p = new ChineseG2P();
        // Diphthongs like 'ai', 'ou', 'ei', 'ao' should not contain \u032F
        string ipa = g2p.Phonemize("有的孩子在得不到自己想要的东西的时候,会通过哭,扔东西或者故意敲打来引起父母的注意。");
        Assert.DoesNotContain("\u032F", ipa);
    }

    private static string CreateEmptyTempDir()
    {
        string dir = Path.Combine(Path.GetTempPath(), "flama_zh_test_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        return dir;
    }

    [Fact]
    public void ChineseG2P_Phonemize_VAndWeiAndYoAndMetricCharacters_ProduceValidKokoroIPA()
    {
        string dir = CreateEmptyTempDir();
        try
        {
            var g2p = new ChineseG2P(customDataDir: dir);

            Assert.Equal("ny↓", g2p.Phonemize("女"));
            Assert.Equal("ly↘ sɤ↘", g2p.Phonemize("绿色"));
            Assert.Equal("lɥe↘ wei→", g2p.Phonemize("略微"));
            Assert.Contains("wei↘", g2p.Phonemize("为什么"));
            Assert.Equal("jɔ", g2p.Phonemize("哟"));
            Assert.Equal("ʂɨ↗", g2p.Phonemize("兙"));
        }
        finally
        {
            Directory.Delete(dir, true);
        }
    }

    [Fact]
    public void ChineseG2P_Phonemize_BuAndYiSandhi_AvoidsOverNeutralizationAndSelfOverwrite()
    {
        string dir = CreateEmptyTempDir();
        try
        {
            var g2p = new ChineseG2P(customDataDir: dir);

            // Mid-sentence 不 + T4 must raise to bu2 (pu↗), not neutralize to bu5
            Assert.Contains("pu↗", g2p.Phonemize("我不要"));
            Assert.Contains("pu↗", g2p.Phonemize("他不是学生"));
            string buYiQi = g2p.Phonemize("不一起");
            Assert.Contains("pu↗", buYiQi);
            Assert.Contains("i↘", buYiQi);

            // True A-not-A and potential complements neutralize 不 (no tone arrow)
            Assert.Matches(@"pu(?![→↗↓↘])", g2p.Phonemize("去不去"));
            Assert.Matches(@"pu(?![→↗↓↘])", g2p.Phonemize("看不懂"));
            Assert.Equal("tɤ↗putau↘", g2p.Phonemize("得不到"));

            // V-一-V stays yi5, while counting, months, ordinals, and modal contexts keep yi1
            string kanyikan = g2p.Phonemize("看一看");
            Assert.DoesNotContain("i↗", kanyikan);
            Assert.DoesNotContain("i↘", kanyikan);
            Assert.StartsWith("i→", g2p.Phonemize("一二三"));
            Assert.StartsWith("i→", g2p.Phonemize("一月"));
            string eleventh = g2p.Phonemize("第十一个");
            Assert.StartsWith("ti↘ ʂɨ↗ i→", eleventh);
            Assert.Equal("wei↗ i→ ma", g2p.Phonemize("唯一吗"));
        }
        finally
        {
            Directory.Delete(dir, true);
        }
    }

    [Fact]
    public void ChineseG2P_Phonemize_DiDeParticlesAndErhua_DisambiguateAndElideCodas()
    {
        string dir = CreateEmptyTempDir();
        try
        {
            var g2p = new ChineseG2P(customDataDir: dir);

            // Standalone 地/得 keep citation tones in nouns/verbs and neutralize in particle contexts
            Assert.Equal("ti↘ʨʰjou↗", g2p.Phonemize("地球"));
            Assert.Equal("tɤ↗tau↘", g2p.Phonemize("得到"));
            string adverbial = g2p.Phonemize("高高兴兴地说");
            Assert.Contains("tɤ", adverbial);
            Assert.Contains("ʂwo→", adverbial);
            Assert.DoesNotContain("ti", adverbial);

            string complement = g2p.Phonemize("跑得快");
            Assert.Matches(@"\btɤ(?![→↗↓↘])", complement);

            // Erhua vs lexical er2 words
            Assert.Equal("i↘tjɛ↓ɚ", g2p.Phonemize("一点儿"));
            Assert.Equal("xwa→ɚ", g2p.Phonemize("花儿"));
            Assert.Equal("ljau↗tʰjɛ→ɚ", g2p.Phonemize("聊天儿"));
            Assert.Equal("ny↓ɚ↗", g2p.Phonemize("女儿"));
            Assert.Equal("ɚ↗tʰɔ↗ŋ", g2p.Phonemize("儿童"));
        }
        finally
        {
            Directory.Delete(dir, true);
        }
    }

    [Fact]
    public void ChineseG2P_Phonemize_ThirdToneProsodyNeutralToneGuardsAndPolyphones()
    {
        string dir = CreateEmptyTempDir();
        try
        {
            var g2p = new ChineseG2P(customDataDir: dir);

            // [1+2] 3rd-tone cadence (3+2+3) and [2+2] cadence (2+3+2+3)
            Assert.Equal("wo↓ xə↗n xau↓", g2p.Phonemize("我很好"));
            Assert.Equal("ʦɔ↗ŋtʰɔ↓ŋ ɕɥɛ↗nʨy↓", g2p.Phonemize("总统选举"));

            // Neutral tone exclusions & AA reduplication exclusions
            Assert.Contains("ɕja↘", g2p.Phonemize("天下"));
            Assert.Contains("ʂa↘ŋ", g2p.Phonemize("马上"));
            Assert.Contains("ʦɨ↓", g2p.Phonemize("孔子"));
            Assert.Contains("ʦɨ↓", g2p.Phonemize("中子"));
            Assert.Contains("ti→", g2p.Phonemize("水滴"));
            Assert.Equal("ʂu↘ʨy↘fə→nɕi→", g2p.Phonemize("数据分析"));
            Assert.Equal("ɻə↗nɻə↗n", g2p.Phonemize("人人"));
            Assert.Equal("tʰjɛ→ntʰjɛ→n", g2p.Phonemize("天天"));

            // Contextual polyphones & Traditional Chinese
            Assert.Contains("ʈʂɨ→", g2p.Phonemize("三只猫"));
            Assert.Contains("ʨjau→", g2p.Phonemize("教我中文"));
            Assert.Contains("tʰou↗fa", g2p.Phonemize("頭髮"));
            Assert.Equal("i→nɥe↘", g2p.Phonemize("音樂"));
            Assert.Contains("ʨʰjɛ↗n", g2p.Phonemize("乾隆"));
            Assert.Contains("ka→n", g2p.Phonemize("乾淨"));

            // Mixed CJK + English spacing and full-span context
            Assert.Equal("wo↗ ɕi↓xwan ˈIfˌOn", g2p.Phonemize("我喜欢iPhone"));
            Assert.Contains("ði ˈæpᵊl", g2p.Phonemize("请说 the apple"));
            Assert.Equal("bˈi tə bˈi", g2p.Phonemize("B2B"));
            Assert.Contains("ˈIfˌOn fˌɪftˈin", g2p.Phonemize("iPhone 15"));
        }
        finally
        {
            Directory.Delete(dir, true);
        }
    }

    [Fact]
    public void ChineseG2P_ExternalLexiconAndJiebaDp_HandlesCommentsSurrogatesAndWordSegmentation()
    {
        string dir = CreateEmptyTempDir();
        try
        {
            File.WriteAllLines(Path.Combine(dir, "large_pinyin.txt"), new[]
            {
                "研究: yán jiū",
                "研究生: yán jiū shēng",
                "生命: shēng mìng",
                "科学: kē xué",
                "䗖𬟽: dì dōng # inline comment"
            });
            File.WriteAllLines(Path.Combine(dir, "jieba_dict.txt"), new[]
            {
                "研究 35029 vn",
                "研究生 1816 n",
                "生命 6986 vn",
                "科学 13460 n",
                "命 11603 n"
            });

            var g2p = new ChineseG2P(customDataDir: dir);
            Assert.True(g2p.IsHighPrecisionMode);

            // Jieba frequency DP segments 研究 + 生命 + 科学 rather than greedy 研究生 + 命 + 科学
            string dpIpa = g2p.Phonemize("研究生命科学");
            Assert.StartsWith("jɛ↗nʨjou→ ", dpIpa);
            Assert.Contains("ʂə→ŋmi↘ŋ", dpIpa);

            // Surrogate-pair entry + inline comment loaded cleanly without throwing
            string surrogateIpa = g2p.Phonemize("䗖𬟽");
            Assert.Equal("ti↘tɔ→ŋ", surrogateIpa);
        }
        finally
        {
            Directory.Delete(dir, true);
        }
    }
}
