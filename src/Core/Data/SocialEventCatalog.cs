using System.Collections.Generic;

namespace DormitoryNotes.Core.Data
{
    /// <summary>
    /// 社交短事件清单（D3 / F-0013-D3）。与 <see cref="ErrandCatalog"/> 同一套做法：
    /// 运行时按内容取样（ADR-0003 数据驱动）。
    /// Godot 迁移注记（P2 第 1 批）：ScriptableObject→纯 C# 类（P1a 数据先例）。
    /// 源仓"单独成文件"的动机同 ErrandCatalog（源 Unity 工程的 SO 文件名约束），Godot 侧
    /// 不存在该病；体检逻辑沿用 P1a 已直迁的 SocialEventRules.DescribeCatalogProblems
    /// 单一真源，本类只做目录容器。资产实例由 ContentAssets 幂等物化（全量重写表）。
    /// </summary>
    public class SocialEventCatalog
    {
        /// <summary>冲突与和解短事件的池子。取样规则见 SocialEventRules，一天至多一条。</summary>
        public List<SocialEventDef> Events = new();

        public int Count => Events != null ? Events.Count : 0;

        /// <summary>定义体检：返回第一条坏配置的问题描述，全部正确时 null。</summary>
        public string? DescribeFirstProblem()
        {
            if (Events == null)
                return "事件列表为空";
            for (int i = 0; i < Events.Count; i++)
            {
                string? problem = SocialEventRules.DescribeProblem(Events[i]);
                if (problem != null)
                    return problem;
            }
            return null;
        }

        /// <summary>
        /// 目录级体检（M4·T1）：逐条体检 + 全表重复 id，返回全部问题（正常时空表）。
        /// 量产管线与自检都走这条，不再用"只报第一条"的 DescribeFirstProblem 做全量断言。
        /// </summary>
        public List<string> DescribeProblems()
        {
            return SocialEventRules.DescribeCatalogProblems(Events);
        }
    }
}
