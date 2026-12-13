using System.Collections.Generic;

namespace DormitoryNotes.Core.Data
{
    /// <summary>
    /// 对话脚本配置（框架级）。线性推进 + 一层分支选项；
    /// 更深的条件解锁（按信任度/压抑阶段换句）留给剧情主线定稿后扩展。
    /// 选项上唯一允许的"逻辑字段"是跑腿动作（ErrandChoiceAction，F-0011）——
    /// 它只是把请求转交给 ErrandManager 裁决，对话本身不记账、不判窗口。
    /// Godot 迁移注记（P1d 第 10 批）：ScriptableObject/Serializable→纯 C#（P1a 数据先例）。
    /// </summary>
    public class DialogueData
    {
        public string DialogueId = "";
        public List<DialogueLineData> Lines = new();
    }

    public class DialogueLineData
    {
        /// <summary>对话内唯一 id，供 NextLineId / Choice 跳转引用。</summary>
        public string LineId = "";
        /// <summary>留空则显示 NPC 名；空 speaker 的整句按旁白渲染（DLG-04）。</summary>
        public string Speaker = "";
        public string Text = "";
        /// <summary>
        /// DLG-04：与台词同帧展示的动作 beat（「他揉了揉眼睛。」这类旁白）。
        /// 由 ContentDrafts.Line 从混写句里拆出，台词正文只留可听见的话。
        /// </summary>
        public string Narration = "";
        /// <summary>线性下一句的 LineId；空 = 对话结束。</summary>
        public string NextLineId = "";
        /// <summary>非空则本句说完等待数字键选择，而非继续推进。</summary>
        public List<DialogueChoiceData> Choices = new();
    }

    public class DialogueChoiceData
    {
        public string Label = "";
        /// <summary>选中后跳转的 LineId；空 = 对话结束。</summary>
        public string NextLineId = "";
        /// <summary>信任度增量（运行时记账，随 SaveSystem 落盘）。</summary>
        public int TrustDelta;

        /// <summary>跑腿动作。非 None 时必须填 ErrandId，且只在条件成立时显示该选项。</summary>
        public ErrandChoiceAction Action = ErrandChoiceAction.None;

        /// <summary>关联的跑腿 id（ErrandCatalog.Errands[].Id）。</summary>
        public string ErrandId = "";
    }
}
