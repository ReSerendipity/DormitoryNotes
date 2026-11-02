using System.Collections.Generic;
using DormitoryNotes.Core.Data;

namespace DormitoryNotes.Core
{
    /// <summary>
    /// 社交短事件的取样纯逻辑（D3 / F-0013-D3）。住 Core、零引擎依赖——
    /// 与 <see cref="ErrandRules"/> 同族：可确定性断言，
    /// 刻意**不用随机数**：事件池要 GDD §2.5"确定性节律"——同一天重算必得同一结果，
    /// 否则测试无法复现、玩家改系统时间还会刷事件。
    ///
    /// 加权口径（GDD §2.5"负向与喘息大体均衡、按压抑加权"）：
    /// - 冲突类在**低信任**时更易冒头（关系本来就僵）；
    /// - 和解类在**高压抑**时更易被安排（该给玩家一个喘息的台阶）；
    /// - 每天至多一条，且设激活阈值——多数日子风平浪静，偶发才是"插曲"而非"主菜"。
    /// Godot 迁移注记（P1a 第 5 批）：零引擎依赖，逐字直迁。
    /// </summary>
    public static class SocialEventRules
    {
        /// <summary>压抑档 0-3（对齐 SanityTier/Pressure 阶段口径，越界自动夹取）。</summary>
        public static int ClampStage(int stage)
        {
            return stage < 0 ? 0 : (stage > 3 ? 3 : stage);
        }

        /// <summary>信任档 0-100（对齐 DialogueSystem 账本区间，越界自动夹取）。</summary>
        public static int ClampTrust(int trust)
        {
            return trust < 0 ? 0 : (trust > 100 ? 100 : trust);
        }

        /// <summary>
        /// 32 位确定性 hash：day 与 seed 混合，稳定、跨平台一致。
        /// 输出映射到 [0,1) 作为该事件当天的"冒头强度"。
        /// </summary>
        public static float Roll(int day, int seed)
        {
            unchecked
            {
                uint h = (uint)(day * 73856093) ^ (uint)(seed * 19349663) ^ 0x9E3779B9u;
                h ^= h >> 16;
                h *= 0x7FEB352Du;
                h ^= h >> 15;
                return (h & 0xFFFFFF) / (float)0x1000000; // [0,1)
            }
        }

        /// <summary>
        /// 某事件当天的激活强度：基础 hash 叠加"信任/压抑"与"冲突/和解"的匹配加权。
        /// 冲突越缺信任越旺；和解越压抑越旺。返回 &lt; 阈值(见 <see cref="TryPick"/>) 即不冒头。
        /// </summary>
        public static float ActivationScore(int day, SocialEventDef def, int trust, int pressureStage)
        {
            if (def == null)
                return 0f;

            float baseRoll = Roll(day, def.Seed);
            int t = ClampTrust(trust);
            int p = ClampStage(pressureStage);

            // 归一到 [0,1]：信任越低越偏向冲突，压抑越高越偏向和解
            float lowTrust = 1f - t / 100f;
            float highPressure = p / 3f;

            float affinity = def.Kind == SocialEventKind.Conflict
                ? lowTrust
                : highPressure;

            // base 权重 0.35、affinity 权重 0.65：高信任日冲突最多 0.35×(1+0.1)≈0.39，
            // 永远够不着阈值（关系好就没有口角，语义正确）；低信任日 base>0.12 即可能冒头。
            // 反之和解要高压抑档才有资格。曾用 50/50 权重，冲突数学上永不可达（0.5+0.5×上限结构
            // 对不上阈值），写测试预计算时抓到，教训入库。
            return baseRoll * 0.35f + affinity * 0.65f;
        }

        /// <summary>激活阈值：一天至多一条、且多数日子无人冒头（保证"插曲"分寸）。</summary>
        public const float ActivationThreshold = 0.62f;

        /// <summary>
        /// 从池子里取当天该触发的那条：逐条算激活强度，只有过阈值的才有资格，
        /// 其中取最高分者（一天至多一条）。无过阈值者返回 false（今日无事发生）。
        /// 纯函数——同 (day,trust,stage,pool) 必得同结果，可确定性回归。
        /// </summary>
        public static bool TryPick(int day, IReadOnlyList<SocialEventDef> pool,
            int trust, int pressureStage, out SocialEventDef? picked)
        {
            picked = null;
            if (pool == null || pool.Count == 0)
                return false;

            float best = ActivationThreshold;
            for (int i = 0; i < pool.Count; i++)
            {
                SocialEventDef def = pool[i];
                if (def == null || string.IsNullOrEmpty(def.Id))
                    continue;

                float score = ActivationScore(day, def, trust, pressureStage);
                if (score > best)
                {
                    best = score;
                    picked = def;
                }
            }

            return picked != null;
        }

        /// <summary>
        /// 定义体检：返回可读问题、正确时 null（与 ErrandRules.DescribeProblem 同一手法）。
        /// 坏配置不会编译报错，只会表现为"某事件永不冒头"或"结算到空 NPC"，故启动时吵出来。
        /// </summary>
        public static string? DescribeProblem(SocialEventDef? def)
        {
            if (def == null)
                return "定义为空";
            if (string.IsNullOrEmpty(def.Id))
                return "缺少 Id";
            if (string.IsNullOrEmpty(def.NpcId))
                return $"{def.Id}：缺少 NpcId";
            if (string.IsNullOrEmpty(def.Notice))
                return $"{def.Id}：缺少 Notice（玩家收到空提示）";
            if (def.Kind == SocialEventKind.Conflict && def.TrustDelta > 0)
                return $"{def.Id}：冲突类却是信任+，语义写反";
            if (def.Kind == SocialEventKind.Reconcile && def.TrustDelta < 0)
                return $"{def.Id}：和解类却是信任-，语义写反";
            return null;
        }

        /// <summary>
        /// 目录级体检（M4·T1）：逐条 <see cref="DescribeProblem"/> + 全表 id 去重，
        /// 返回**全部**问题（不止第一条——量产一批时要知道坏在哪几条）。
        /// 录入侧、审计侧、测试侧共用这一份真源；"故意塞重复 id 必须红"的抓法就落在这里。
        /// </summary>
        public static List<string> DescribeCatalogProblems(IEnumerable<SocialEventDef>? defs)
        {
            var problems = new List<string>();
            if (defs == null)
            {
                problems.Add("事件列表为空");
                return problems;
            }

            var seen = new HashSet<string>();
            int index = 0;
            foreach (SocialEventDef? def in defs)
            {
                index++;
                string? problem = DescribeProblem(def);
                if (problem != null)
                    problems.Add($"#{index} {problem}");
                if (def != null && !string.IsNullOrEmpty(def.Id) && !seen.Add(def.Id))
                    problems.Add($"{def.Id}：重复 id（事件池 id 必须唯一）");
            }

            return problems;
        }
    }
}
