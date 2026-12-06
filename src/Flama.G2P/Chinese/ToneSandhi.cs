// Copyright (c) 2026 Trinh Chung.
//
// Licensed under the PolyForm Noncommercial License 1.0.0
// for non-commercial use.
//
// Commercial use requires a separate license from Flama.
// See LICENSE and COMMERCIAL_LICENSE.md.

using System;
using System.Collections.Generic;
using System.Linq;

namespace Flama.G2P.Chinese;

/// <summary>
/// Mandarin Chinese Tone Sandhi engine ported from Baidu PaddleSpeech and Misaki.
/// Handles neutral tone (轻声), 'yi' and 'bu' sandhi, and advanced 3rd-tone prosodic sandhi.
/// </summary>
public class ToneSandhi
{
    private static readonly HashSet<string> MustNeuralToneWords = new(StringComparer.Ordinal)
    {
        "麻烦", "麻利", "鸳鸯", "高粱", "骨头", "骆驼", "马虎", "首饰", "馒头", "馄饨", "风筝",
        "难为", "队伍", "阔气", "闺女", "门道", "锄头", "铺盖", "铃铛", "铁匠", "钥匙", "里脊",
        "里头", "部分", "那么", "道士", "造化", "迷糊", "连累", "这么", "这个", "运气", "过去",
        "软和", "转悠", "踏实", "跳蚤", "跟头", "趔趄", "财主", "豆腐", "讲究", "记性", "记号",
        "认识", "规矩", "见识", "裁缝", "补丁", "衣裳", "衣服", "衙门", "街坊", "行李", "行当",
        "蛤蟆", "蘑菇", "薄荷", "葫芦", "葡萄", "萝卜", "荸荠", "苗条", "苗头", "苍蝇", "芝麻",
        "舒服", "舒坦", "舌头", "自在", "膏药", "脾气", "脑袋", "脊梁", "能耐", "胳膊", "胭脂",
        "胡萝卜", "胡琴", "胡同", "聪明", "耽误", "耽搁", "耷拉", "耳朵", "老爷", "老实", "老婆",
        "戏弄", "翻腾", "罗嗦", "罐头", "结实", "红火", "累赘", "糨糊", "糊涂",
        "精神", "粮食", "簸箕", "篱笆", "算计", "算盘", "答应", "笤帚", "笑语", "笑话", "窟窿",
        "窝囊", "窗户", "稳当", "稀罕", "称呼", "秧歌", "秀气", "秀才", "福气", "祖宗", "砚台",
        "码头", "石榴", "石头", "石匠", "知识", "眼睛", "眯缝", "眨巴", "眉毛", "相声", "盘算",
        "白净", "痢疾", "痛快", "疟疾", "疙瘩", "疏忽", "畜生", "生意", "甘蔗", "琵琶", "琢磨",
        "琉璃", "玻璃", "玫瑰", "玄乎", "狐狸", "状元", "特务", "牲口", "牙碜", "牌楼", "爽快",
        "爱人", "热闹", "烧饼", "烟筒", "烂糊", "点心", "炊帚", "灯笼", "火候", "漂亮", "滑溜",
        "溜达", "温和", "清楚", "消息", "浪头", "活泼", "比方", "正经", "欺负", "模糊", "槟榔",
        "棺材", "棒槌", "棉花", "核桃", "栅栏", "柴火", "架势", "枕头", "枇杷", "机灵", "本事",
        "木头", "木匠", "朋友", "月饼", "月亮", "暖和", "明白", "时候", "新鲜", "故事", "收拾",
        "收成", "提防", "挖苦", "挑剔", "指甲", "指头", "拾掇", "拳头", "拨弄", "招牌", "招呼",
        "抬举", "护士", "折腾", "扫帚", "打量", "打算", "打扮", "打听", "打发", "扎实", "扁担",
        "戒指", "懒得", "意识", "意思", "悟性", "怪物", "思量", "怎么", "念头", "念叨", "别人",
        "快活", "忙活", "志气", "心思", "得罪", "张罗", "弟兄", "应酬", "庄稼",
        "帮手", "帐篷", "希罕", "师父", "师傅", "巴结", "巴掌", "差事", "工夫", "岁数", "屁股",
        "尾巴", "少爷", "小气", "小伙子", "将就", "对头", "对付", "寡妇", "家伙", "客气", "实在",
        "官司", "学问", "字号", "嫁妆", "媳妇", "媒人", "婆家", "娘家", "委屈", "姑娘", "姐夫",
        "妯娌", "妥当", "妖精", "奴才", "女婿", "头发", "太阳", "大爷", "大方", "大意", "大夫",
        "多少", "多么", "外甥", "壮实", "地道", "地方", "在乎", "困难", "嘴巴", "嘱咐", "嘟囔",
        "嘀咕", "喜欢", "喇嘛", "喇叭", "商量", "唾沫", "哑巴", "哈欠", "哆嗦", "咳嗽", "和尚",
        "告诉", "告示", "含糊", "吓唬", "后头", "名字", "名堂", "合同", "吆喝", "叫唤", "口袋",
        "厚道", "厉害", "千斤", "包袱", "包涵", "匀称", "勤快", "动静", "动弹", "功夫", "力气",
        "前头", "刺猬", "刺激", "别扭", "利落", "利索", "利害", "出息", "凑合", "凉快",
        "冤枉", "冒失", "养活", "关系", "先生", "兄弟", "便宜", "使唤", "佩服", "作坊",
        "体面", "位置", "似的", "伙计", "休息", "什么", "人家", "亲戚", "亲家", "交情", "云彩",
        "事情", "买卖", "主意", "丫头", "丧气", "两口子", "东西", "东家", "世故", "下水",
        "下巴", "上头", "丈夫", "丈人", "一辈子", "那个", "菩萨", "父亲", "母亲", "咕噜",
        "邋遢", "冤家", "甜头", "荒唐", "泥鳅", "幸福",
        "扑腾", "蜡烛", "姥爷", "照顾", "喉咙", "弄堂", "蚂蚱", "凤凰", "拖沓", "寒碜",
        "糟蹋", "倒腾", "报复", "盘缠", "喽啰", "牢骚", "咖喱", "扫把", "惦记", "孩子",
        "早上", "晚上", "身上", "头上", "手上", "脸上", "底下"
    };

    private static readonly HashSet<string> MustNotNeuralToneWords = new(StringComparer.Ordinal)
    {
        "男子", "女子", "分子", "原子", "量子", "莲子", "石子", "瓜子", "电子", "中子", "质子",
        "光子", "粒子", "离子", "因子", "转子", "定子", "孢子", "精子", "棋子", "松子", "鱼子",
        "甲子", "孔子", "孟子", "老子", "庄子", "墨子", "荀子", "君子", "天子", "太子", "王子",
        "才子", "孝子", "父子", "母子", "子女", "子孙", "赤子", "学子", "算子", "卵子", "妻子",
        "人人", "天天", "年年", "往往", "处处", "时时", "事事", "家家", "代代", "世世", "生生",
        "明明", "偏偏", "刚刚", "常常", "渐渐", "纷纷", "默默", "虎虎", "幺幺", "干嘛", "哈哈",
        "数数", "袅袅", "局地", "以下", "娃哈哈", "花花草草", "留得", "耕地", "想想", "熙熙",
        "攘攘", "死死", "冉冉", "恳恳", "佼佼", "吵吵", "打打", "考考", "整整", "莘莘", "落地",
        "家家户户", "青青", "目的", "的确", "的士", "标的", "天下", "马上", "上海", "上下"
    };

    private static readonly string ModalParticles = "吧呢吗啊呀啦呐噻嘛吖嗨哦哒哩哟喽啰耶喔诶";

    private static readonly string NonVerbBuPrefixChars =
        "我你他她它们这那哪谁什么怎么都也还就才却又再总只光偏全很太真更最绝决从永并既若如虽但而或和跟与被把给让向往在比连除对朝当趁按据由为因所的了着过吗呢吧啊呀哦嘛一二三四五六七八九十百千万零";

    private static readonly string PotentialComplementChars =
        "见懂到着了起下动完开上出进回过清明住好成及通透掉走光熟惯够";

    private static readonly HashSet<string> LexicalBuWords = new(StringComparer.Ordinal)
    {
        "不要", "不是", "不好", "不能", "不会", "不想", "不敢", "不用", "不必", "不该",
        "不准", "不许", "不管", "不论", "不仅", "不但", "不过", "不如", "不久", "不少",
        "不同", "不对", "不错", "不幸", "不便", "不安", "不满", "不平", "不足", "不顾",
        "不惜", "不妨", "不免", "不堪", "不料", "不然", "不曾", "不一", "不去", "不来", "不知"
    };

    private static readonly string YiCitationPrevChars = "第初十零〇一二三四五六七八九廿卅唯统单专万之";
    private static readonly string YiCitationNextChars = "零〇一二三四五六七八九十月";
    private static readonly string YiNeutralT4Targets = "个样下次块片面步会辈";
    private static readonly string PronounThirdToneChars = "我你他她它谁哪";
    private static readonly string DegreeAdverbThirdToneChars = "很太真好也只总老挺";

    /// <summary>
    /// Applies neutral tone (5) rules to a word and its pinyins.
    /// </summary>
    public void ApplyNeuralTone(string word, List<string> pinyins)
    {
        if (word.Length != pinyins.Count)
        {
            return;
        }

        if (MustNotNeuralToneWords.Contains(word))
        {
            // pinyin_dict.txt defaults '子' to zi5; restore citation 3rd tone on excluded words (e.g. 孔子, 中子, 电子)
            if (word.Length > 1 && word[^1] == '子' && pinyins[^1].Equals("zi5", StringComparison.OrdinalIgnoreCase))
            {
                pinyins[^1] = "zi3";
            }
            return;
        }

        // 1. Reduplication words (AA e.g. 看看, 听听, 常常)
        if (word.Length == 2 && word[0] == word[1])
        {
            pinyins[1] = SetTone(pinyins[1], 5);
            return;
        }

        // 2. Modal particles at the end (吧, 呢, 啊...)
        if (word.Length >= 1 && ModalParticles.Contains(word[^1]))
        {
            pinyins[^1] = SetTone(pinyins[^1], 5);
            return;
        }

        // 3. Structural particle 的 only (地/得 are disambiguated contextually)
        if (word == "的" || (word.Length > 1 && word[^1] == '的'))
        {
            pinyins[^1] = "de5";
            return;
        }

        // 4. Suffixes: 们, 子 (e.g. 我们, 孩子, 桌子)
        if (word.Length > 1 && (word[^1] == '们' || word[^1] == '子'))
        {
            pinyins[^1] = SetTone(pinyins[^1], 5);
            return;
        }

        // 5. Directional complement suffixes: 起来, 过来, 回去...
        if (word.Length > 1 && (word[^1] == '来' || word[^1] == '去') && "上下进出回过起开".Contains(word[^2]))
        {
            pinyins[^1] = SetTone(pinyins[^1], 5);
            return;
        }

        // 6. Conventional neutral tone lexicon match (exact word only; avoid corrupting compounds like 数据分析)
        if (MustNeuralToneWords.Contains(word))
        {
            pinyins[^1] = SetTone(pinyins[^1], 5);
        }
    }

    /// <summary>
    /// Applies tone sandhi rules for "不" (bu) across the entire segment.
    /// </summary>
    public void ApplyBuSandhi(string segment, List<string> pinyins)
    {
        if (segment.Length != pinyins.Count) return;

        // Potential complement (V + 不 + C) and A-not-A (V + 不 + V) -> bu5
        for (int i = 0; i < segment.Length - 2; i++)
        {
            int j = i + 1;
            if (segment[j] != '不' || !pinyins[j].StartsWith("bu", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            if ((segment[i] == segment[i + 2] && segment[i] != '不') || IsPotentialComplement(segment, i))
            {
                pinyins[j] = SetTone(pinyins[j], 5);
            }
        }

        for (int i = 0; i < pinyins.Count - 1; i++)
        {
            if (segment[i] == '不' && pinyins[i].StartsWith("bu", StringComparison.OrdinalIgnoreCase))
            {
                // "不" before 4th tone changes to 2nd tone (bú), but only if it was citation tone 4
                if (GetTone(pinyins[i]) == 4 && GetTone(pinyins[i + 1]) == 4)
                {
                    pinyins[i] = "bu2";
                }
            }
        }
    }

    private static bool IsPotentialComplement(string segment, int verbIdx)
    {
        char prev = segment[verbIdx];
        char next = segment[verbIdx + 2];
        if (NonVerbBuPrefixChars.Contains(prev)) return false;
        if (!PotentialComplementChars.Contains(next)) return false;
        string buPair = segment.Substring(verbIdx + 1, 2);
        return !LexicalBuWords.Contains(buPair);
    }

    /// <summary>
    /// Applies tone sandhi rules for "一" (yi) across the entire segment.
    /// </summary>
    public void ApplyYiSandhi(string segment, List<string> pinyins)
    {
        if (segment.Length != pinyins.Count) return;

        // 1. "一" between reduplicated verbs: 看一看, 听一听, 走一走 -> tone 5
        for (int i = 0; i < segment.Length - 2; i++)
        {
            if (segment[i + 1] == '一' && segment[i] != '一' && segment[i] == segment[i + 2] &&
                pinyins[i + 1].StartsWith("yi", StringComparison.OrdinalIgnoreCase))
            {
                pinyins[i + 1] = "yi5";
            }
        }

        for (int i = 0; i < pinyins.Count - 1; i++)
        {
            if (segment[i] == '一' && pinyins[i].StartsWith("yi", StringComparison.OrdinalIgnoreCase))
            {
                // Preserve V-一-V neutral tone (e.g. 看一看)
                if (GetTone(pinyins[i]) == 5) continue;

                // Skip ordinals, counting sequences, calendar months/years, and lexical citation "一"
                if (i > 0 && YiCitationPrevChars.Contains(segment[i - 1])) continue;
                if (i + 1 < segment.Length && YiCitationNextChars.Contains(segment[i + 1])) continue;
                if ((i > 0 && char.IsDigit(segment[i - 1])) || (i + 1 < segment.Length && char.IsDigit(segment[i + 1]))) continue;

                int nextTone = GetTone(pinyins[i + 1]);
                if (nextTone == 4 || (nextTone == 5 && YiNeutralT4Targets.Contains(segment[i + 1])))
                {
                    // "一" before 4th tone (or neutralized 4th-tone classifier/noun like 个/样/下) becomes 2nd tone (yí)
                    pinyins[i] = "yi2";
                }
                else if (nextTone == 1 || nextTone == 2 || nextTone == 3)
                {
                    // "一" before 1st, 2nd, 3rd tone becomes 4th tone (yì)
                    pinyins[i] = "yi4";
                }
            }
        }
    }

    /// <summary>
    /// Applies word-boundary-aware 3rd-tone sandhi across word groups.
    /// Handles intra-word sandhi, [1+2] vs [2+1] vs [2+2] prosodic grouping on monosyllables,
    /// and cross-word boundary adjacency checks.
    /// </summary>
    public void ApplyThirdToneSandhi(string segment, List<List<string>> wordGroups, List<string> flatPinyins)
    {
        if (wordGroups.Count == 0 || flatPinyins.Count < 2) return;

        var groupStarts = new int[wordGroups.Count];
        var groupChars = new string[wordGroups.Count];
        int flatPos = 0;
        int charPos = 0;
        for (int g = 0; g < wordGroups.Count; g++)
        {
            groupStarts[g] = flatPos;
            int count = wordGroups[g].Count;
            if (charPos + count <= segment.Length)
            {
                groupChars[g] = segment.Substring(charPos, count);
            }
            else
            {
                groupChars[g] = string.Empty;
            }
            flatPos += count;
            charPos += count;
        }

        if (flatPos != flatPinyins.Count)
        {
            ApplyThirdToneSandhi(flatPinyins);
            return;
        }

        // 1. Intra-word sandhi inside multi-syllable words
        for (int g = 0; g < wordGroups.Count; g++)
        {
            int count = wordGroups[g].Count;
            int start = groupStarts[g];
            if (count == 2)
            {
                if (GetTone(flatPinyins[start]) == 3 && GetTone(flatPinyins[start + 1]) == 3)
                {
                    flatPinyins[start] = SetTone(flatPinyins[start], 2);
                }
            }
            else if (count >= 3)
            {
                ApplyFootSandhiSlice(flatPinyins, start, count);
            }
        }

        // 2. Prosodic foot grouping across consecutive 1-syllable T3 words
        int gIdx = 0;
        while (gIdx < wordGroups.Count)
        {
            if (wordGroups[gIdx].Count != 1 || GetTone(flatPinyins[groupStarts[gIdx]]) != 3)
            {
                gIdx++;
                continue;
            }

            int runStart = gIdx;
            while (gIdx < wordGroups.Count &&
                   wordGroups[gIdx].Count == 1 &&
                   GetTone(flatPinyins[groupStarts[gIdx]]) == 3)
            {
                gIdx++;
            }

            int runLen = gIdx - runStart;
            if (runLen == 2)
            {
                flatPinyins[groupStarts[runStart]] = SetTone(flatPinyins[groupStarts[runStart]], 2);
            }
            else if (runLen == 3)
            {
                char c0 = groupChars[runStart].Length > 0 ? groupChars[runStart][0] : '\0';
                char c1 = groupChars[runStart + 1].Length > 0 ? groupChars[runStart + 1][0] : '\0';
                if (PronounThirdToneChars.Contains(c0) || DegreeAdverbThirdToneChars.Contains(c1))
                {
                    // [1 + 2] cadence (e.g. 我很好 -> 3 + 2 + 3)
                    flatPinyins[groupStarts[runStart + 1]] = SetTone(flatPinyins[groupStarts[runStart + 1]], 2);
                }
                else
                {
                    // [2 + 1] cadence -> 2 + 2 + 3
                    flatPinyins[groupStarts[runStart]] = SetTone(flatPinyins[groupStarts[runStart]], 2);
                    flatPinyins[groupStarts[runStart + 1]] = SetTone(flatPinyins[groupStarts[runStart + 1]], 2);
                }
            }
            else if (runLen >= 4)
            {
                // Group into [2 + 2 ...] prosodic feet; keep last syllable of each foot T3 unless trailing odd matches next group
                int k = 0;
                while (k + 1 < runLen)
                {
                    flatPinyins[groupStarts[runStart + k]] = SetTone(flatPinyins[groupStarts[runStart + k]], 2);
                    k += 2;
                }
                if (runLen % 2 == 1 && runLen >= 5)
                {
                    // E.g. 5 syllables -> [2 + 2 + 1] or [2 + 1 + 2]: raise middle foot end so no adjacent 3+3 remains
                    flatPinyins[groupStarts[runStart + runLen - 2]] = SetTone(flatPinyins[groupStarts[runStart + runLen - 2]], 2);
                }
            }
        }

        // 3. Cross-group boundary check: if two adjacent groups still touch as T3 + T3 (e.g. 展览 + 馆)
        for (int g = 0; g < wordGroups.Count - 1; g++)
        {
            int endOfCurrent = groupStarts[g] + wordGroups[g].Count - 1;
            int startOfNext = groupStarts[g + 1];
            if (GetTone(flatPinyins[endOfCurrent]) == 3 && GetTone(flatPinyins[startOfNext]) == 3)
            {
                flatPinyins[endOfCurrent] = SetTone(flatPinyins[endOfCurrent], 2);
            }
        }
    }

    private static void ApplyFootSandhiSlice(List<string> pinyins, int start, int count)
    {
        if (count == 3 &&
            GetTone(pinyins[start]) == 3 &&
            GetTone(pinyins[start + 1]) == 3 &&
            GetTone(pinyins[start + 2]) == 3)
        {
            pinyins[start] = SetTone(pinyins[start], 2);
            pinyins[start + 1] = SetTone(pinyins[start + 1], 2);
            return;
        }

        // Pairwise [2 + 2 ...] prosodic feet on runs of consecutive 3rd tones
        int i = start;
        int end = start + count;
        while (i < end)
        {
            if (GetTone(pinyins[i]) != 3)
            {
                i++;
                continue;
            }
            int r = i;
            while (r < end && GetTone(pinyins[r]) == 3) r++;
            int run = r - i;
            if (run == 2)
            {
                pinyins[i] = SetTone(pinyins[i], 2);
            }
            else if (run == 3)
            {
                pinyins[i] = SetTone(pinyins[i], 2);
                pinyins[i + 1] = SetTone(pinyins[i + 1], 2);
            }
            else if (run >= 4)
            {
                for (int p = 0; p + 1 < run; p += 2)
                {
                    pinyins[i + p] = SetTone(pinyins[i + p], 2);
                }
                if (run % 2 == 1)
                {
                    pinyins[i + run - 2] = SetTone(pinyins[i + run - 2], 2);
                }
            }
            i = r;
        }
    }

    /// <summary>
    /// Applies 3rd-tone sandhi across a flat syllable list using [2+2] prosodic grouping on 4+ runs.
    /// </summary>
    public void ApplyThirdToneSandhi(List<string> pinyins)
    {
        if (pinyins.Count < 2) return;
        ApplyFootSandhiSlice(pinyins, 0, pinyins.Count);
    }

    private static int GetTone(string pinyin)
    {
        if (pinyin.Length > 0 && char.IsDigit(pinyin[^1]))
        {
            return pinyin[^1] - '0';
        }
        return 5;
    }

    private static string SetTone(string pinyin, int tone)
    {
        if (pinyin.Length > 0 && char.IsDigit(pinyin[^1]))
        {
            return pinyin[..^1] + tone;
        }
        return pinyin + tone;
    }
}
