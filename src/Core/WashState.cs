namespace DormitoryNotes.Core
{
    /// <summary>
    /// 洗漱记录（F-0013-B1）：清晨（Dawn）与内务（DormitoryDuty）各每日一次，
    /// 按 CurrentDay 记账——跨日自动重置，无需清零调用。
    /// Washbasin（World）写，审计与测试读；纯静态与 AtmosphereState 同族。
    /// （P1c 第 9 批直迁；无引擎依赖，逐字等价。）
    /// </summary>
    public static class WashState
    {
        /// <summary>最近一次完成清晨洗漱的天数（0=本日未洗）。</summary>
        public static int LastDawnWashDay { get; set; }

        /// <summary>最近一次完成内务洗漱的天数（0=本日未洗）。</summary>
        public static int LastDutyWashDay { get; set; }
    }
}
