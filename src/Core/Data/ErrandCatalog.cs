using System.Collections.Generic;

namespace DormitoryNotes.Core.Data
{
    /// <summary>
    /// 跑腿清单。运行时按 id 解析定义（ADR-0003 数据驱动）。
    /// Godot 迁移注记（P2 第 1 批）：ScriptableObject→纯 C# 类（P1a 数据先例）。
    /// 源仓"单独成文件"的动机（源 Unity 工程要求 SO 类名与文件名一致，否则资产 m_Script
    /// 为空、读档解析失败）属 Unity 资产落盘特有病，Godot 侧不存在——保留同文件结构
    /// 只为与源仓目录对齐；资产实例由 ContentAssets 幂等物化（id 重复以先出现者为准）。
    /// </summary>
    public class ErrandCatalog
    {
        /// <summary>已登记的跑腿。id 重复时以先出现者为准。</summary>
        public List<ErrandDef> Errands = new();

        public bool TryResolve(string errandId, out ErrandDef? def)
        {
            def = null;
            if (string.IsNullOrEmpty(errandId) || Errands == null)
                return false;

            for (int i = 0; i < Errands.Count; i++)
            {
                ErrandDef? candidate = Errands[i];
                if (candidate != null && candidate.Id == errandId)
                {
                    def = candidate;
                    return true;
                }
            }

            return false;
        }
    }
}
