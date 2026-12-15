using Xunit;
using DormitoryNotes.Core;
using DormitoryNotes.Core.Data;

namespace DormitoryNotesGodot.Tests
{
    /// <summary>
    /// QA-NEWRUN（八天人工通关补测第 4 节第 5 条）：主菜单「新开局」必须给出一份语义正确的
    /// 新周目档，而不是沿用上一周目、也不是把开局值写成 0。
    /// 旧实现里 GameManager.StartNewGame() 只清关系运行时/线索/里程碑并切 Playing，
    /// 天数、时钟、学业、宿舍分、饭卡、理智、压抑、背包、信任、玩家位置全部保留；
    /// 而它同时又是对话「读档后进入游戏」的共用入口，所以重置不能塞进它里面。
    /// 本组测试钉住开局语义值（GradeScoreStart/DormScoreStart/月额…），
    /// 防止「用全 0 档冒充新周目」这种比不重置更糟的假修复。
    /// </summary>
    public class NewRunDefaultsTests
    {
        [Fact]
        public void NewRun_StartsOnDayOneAtWakeUpClock()
        {
            SaveData data = SaveData.NewRunDefaults();
            Assert.Equal(1, data.CurrentDay);
            Assert.Equal(GameConstants.DayStartTime, data.CurrentTime);
        }

        [Fact]
        public void NewRun_UsesOpeningGradeNotZero()
        {
            SaveData data = SaveData.NewRunDefaults();
            Assert.Equal(GameConstants.GradeScoreStart, data.GradeScore);
        }

        [Fact]
        public void NewRun_UsesFullDormScoreAndMonthlyAllowance()
        {
            SaveData data = SaveData.NewRunDefaults();
            Assert.Equal(GameConstants.DormScoreStart, data.DormScore);
            Assert.Equal(GameConstants.MoneyAllowancePerMonth, data.MoneyBalance);
        }

        [Fact]
        public void NewRun_StartsCalmAndFullyEquipped()
        {
            SaveData data = SaveData.NewRunDefaults();
            Assert.Equal(GameConstants.SanityStart, data.SanityValue);
            Assert.Equal(GameConstants.PressureStart, data.PressureValue);
            Assert.Equal(GameConstants.StaminaStart, data.StaminaValue);
            Assert.Equal(GameConstants.BatteryStart, data.BatteryValue);
            Assert.Equal(0, data.ViolationScore);
            Assert.Equal(0, data.ConsecutiveLowSanityDays);
            Assert.Equal(0f, data.DirtValue);
        }

        [Fact]
        public void NewRun_HasNoLeftoverProgressLedgers()
        {
            SaveData data = SaveData.NewRunDefaults();
            Assert.Empty(data.Items);
            Assert.Empty(data.TakenPickupIds);
            Assert.Empty(data.ActiveQuests);
            Assert.Empty(data.CompletedQuests);
            Assert.Empty(data.ExamHistory);
            Assert.Empty(data.DiaryEntries);
            Assert.Empty(data.MoneyLedger);
            Assert.Empty(data.LearnedInfoIds);
            Assert.Empty(data.DiscoveredClues);
            Assert.Empty(data.DoneHooks);
            Assert.Equal(0, data.SocialEventCount);
            Assert.Empty(data.NPCRelations);
        }

        [Fact]
        public void NewRun_HasNoPunishmentOnRecord()
        {
            SaveData data = SaveData.NewRunDefaults();
            Assert.Equal(0, data.Punishment.ServedTier);
            Assert.Equal(0, data.Punishment.FreeSlotLocks);
            Assert.Equal(0, data.Punishment.DayLocks);
            Assert.False(data.Punishment.PermanentLockdown);
        }

        [Fact]
        public void NewRun_CarriesSpawnPositionSoPlayerLeavesLastRunLocation()
        {
            SaveData data = SaveData.NewRunDefaults();
            Assert.True(data.HasPlayerPosition,
                "新周目必须带出生点坐标；缺字段会让读档路径「保持当前位置」把玩家留在上一周目终点");
            Assert.Equal(GameConstants.PlayerSpawnX, data.PlayerPosition.X);
            Assert.Equal(GameConstants.PlayerSpawnY, data.PlayerPosition.Y);
            Assert.Equal(GameConstants.PlayerSpawnZ, data.PlayerPosition.Z);
        }

        [Fact]
        public void NewRun_IsWrittenInCurrentSaveVersion()
        {
            SaveData data = SaveData.NewRunDefaults();
            Assert.Equal(GameConstants.CurrentSaveVersion, data.SaveVersion);
        }
    }
}
