using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using Xunit;
using DormitoryNotes.Core;
using DormitoryNotes.Core.Data;

namespace DormitoryNotesGodot.Tests
{
    /// <summary>
    /// SaveSystem 纯逻辑与 STJ 序列化语义回归（P1a 第 6 批）。
    /// 静态参数化提取的判定逻辑 + System.Text.Json 与源仓 JsonUtility 的两处关键
    /// 差异验证（缺字段=默认值/字段初始化器行为、公共字段须 IncludeFields）。
    /// </summary>
    public class SaveRulesTests
    {
        [Fact]
        public void SlotName_And_SlotPath_AreStableFileNames()
        {
            Assert.Equal("2", SaveSystem.SlotName(2));
            Assert.Equal(
                Path.Combine("user", "saves", "save_auto.json"),
                SaveSystem.SlotPath(Path.Combine("user", "saves"), SaveSystem.AutoSlotName));
            Assert.Equal(
                Path.Combine("r", "save_1.json"),
                SaveSystem.SlotPath("r", SaveSystem.SlotName(1)));
        }

        [Fact]
        public void IsValidSlot_WithinConfiguredCount()
        {
            Assert.True(SaveSystem.IsValidSlot(1, 3));
            Assert.True(SaveSystem.IsValidSlot(3, 3));
            Assert.False(SaveSystem.IsValidSlot(0, 3));
            Assert.False(SaveSystem.IsValidSlot(4, 3));
        }

        [Fact]
        public void IsAutoSavePeriod_OnlyConfiguredPeriods()
        {
            var periods = new[] { TimePeriod.NoonBreak, TimePeriod.LightsOut };
            Assert.True(SaveSystem.IsAutoSavePeriod(TimePeriod.NoonBreak, periods));
            Assert.True(SaveSystem.IsAutoSavePeriod(TimePeriod.LightsOut, periods));
            Assert.False(SaveSystem.IsAutoSavePeriod(TimePeriod.FreeTime, periods));
            Assert.False(SaveSystem.IsAutoSavePeriod(TimePeriod.NoonBreak, null!));
        }

        [Fact]
        public void ShouldAutoSaveOnPeriodChange_OnlyOutsideRestore()
        {
            var periods = new[] { TimePeriod.NoonBreak, TimePeriod.LightsOut };
            Assert.True(SaveSystem.ShouldAutoSaveOnPeriodChange(TimePeriod.NoonBreak, false, periods));
            Assert.True(SaveSystem.ShouldAutoSaveOnPeriodChange(TimePeriod.LightsOut, false, periods));
            Assert.False(SaveSystem.ShouldAutoSaveOnPeriodChange(TimePeriod.NoonBreak, true, periods));
            Assert.False(SaveSystem.ShouldAutoSaveOnPeriodChange(TimePeriod.LightsOut, true, periods));
            Assert.False(SaveSystem.ShouldAutoSaveOnPeriodChange(TimePeriod.FreeTime, false, periods));
        }

        [Fact]
        public void ReadBackup_ValidBakIsLoadable_MissingOrCorruptIsNull()
        {
            string dir = NewTempDir();
            try
            {
                string main = Path.Combine(dir, "save_auto.json");
                string bak = main + ".bak";
                Assert.Null(SaveSystem.ReadBackup(bak));

                File.WriteAllText(bak, GoldenV10Save);
                SaveData? data = SaveSystem.ReadBackup(bak);
                Assert.NotNull(data);
                Assert.Equal(3, data!.CurrentDay);
                Assert.Equal(400, data.CurrentTime);

                File.WriteAllText(bak, "{ not json");
                Assert.Null(SaveSystem.ReadBackup(bak));
            }
            finally
            {
                Directory.Delete(dir, true);
            }
        }

        [Fact]
        public void IsWithinSaveRadius_UnresolvedDistanceIsNever()
        {
            Assert.False(SaveSystem.IsWithinSaveRadius(-1f, GameConstants.ManualSaveRadius));
            Assert.True(SaveSystem.IsWithinSaveRadius(0f, GameConstants.ManualSaveRadius));
            Assert.True(SaveSystem.IsWithinSaveRadius(GameConstants.ManualSaveRadius, GameConstants.ManualSaveRadius));
            Assert.False(SaveSystem.IsWithinSaveRadius(GameConstants.ManualSaveRadius + 0.1f, GameConstants.ManualSaveRadius));
        }

        [Fact]
        public void IsLoadableVersion_GodotEraOnly()
        {
            // 断代（D-2026-11-02-01）：Unity 侧 v1-v9 一律拒载
            Assert.False(SaveSystem.IsLoadableVersion(1));
            Assert.False(SaveSystem.IsLoadableVersion(9));
            // Godot 首 v10 起可载，高于当前版本拒
            Assert.True(SaveSystem.IsLoadableVersion(10));
            Assert.True(SaveSystem.IsLoadableVersion(GameConstants.CurrentSaveVersion));
            Assert.False(SaveSystem.IsLoadableVersion(GameConstants.CurrentSaveVersion + 1));
            Assert.False(SaveSystem.IsLoadableVersion(0));
        }

        [Fact]
        public void StjRoundTrip_PreservesCoreFields()
        {
            var data = new SaveData
            {
                SaveVersion = 10,
                SaveTime = "2026-11-02 12:00",
                SaveName = "DormitoryNotes",
                CurrentDay = 12,
                CurrentWeek = 2,
                CurrentTime = 1110,
                CurrentDayOfWeek = (int)Weekday.Saturday,
                PressureValue = 37.5f,
                SanityValue = 66.25f,
                GradeScore = 50.2f,
                ViolationScore = 11,
                ConsecutiveLowSanityDays = 2,
                Punishment = new PunishmentSaveData { ServedTier = 2, FreeSlotLocks = 1, DayLocks = 0, PermanentLockdown = false },
                PlayerPosition = new SerializableVector3(1.5f, 0.9f, -30.25f),
                PlayerRotationY = 180f,
                BatteryValue = 55.5f,
                FlashlightOn = true,
            };
            data.CompletedQuests.Add("errand_breakfast");
            data.TakenPickupIds.Add("pickup_battery");
            data.ExamHistory.Add(new ExamRecordSaveData { Day = 20, Kind = 1, Score = 50 });
            // P0-04：叙事三本账（线索/一次性钩子/社交计数）必须跟着档走
            data.DiscoveredClues.Add("clue_steps_true");
            data.DoneHooks.Add("dlg_roommate_a_deep");
            data.SocialEventCount = 9;

            string json = JsonSerializer.Serialize(data, SaveSystem.SaveJsonOptions);
            SaveData back = JsonSerializer.Deserialize<SaveData>(json, SaveSystem.SaveJsonOptions)!;

            Assert.Equal(data.SaveVersion, back.SaveVersion);
            Assert.Equal(data.CurrentDay, back.CurrentDay);
            Assert.Equal(data.CurrentTime, back.CurrentTime);
            Assert.Equal(data.PressureValue, back.PressureValue);
            Assert.Equal(data.GradeScore, back.GradeScore);
            Assert.Equal(data.Punishment.ServedTier, back.Punishment.ServedTier);
            Assert.Equal(data.Punishment.FreeSlotLocks, back.Punishment.FreeSlotLocks);
            Assert.Equal(data.PlayerPosition.X, back.PlayerPosition.X);
            Assert.Equal(data.PlayerPosition.Y, back.PlayerPosition.Y);
            Assert.Equal(data.PlayerPosition.Z, back.PlayerPosition.Z);
            Assert.Equal(data.BatteryValue, back.BatteryValue);
            Assert.Equal(data.FlashlightOn, back.FlashlightOn);
            Assert.Equal(new[] { "errand_breakfast" }, back.CompletedQuests);
            Assert.Equal(new[] { "pickup_battery" }, back.TakenPickupIds);
            Assert.Single(back.ExamHistory);
            Assert.Equal(50, back.ExamHistory[0].Score);
            Assert.Equal(new[] { "clue_steps_true" }, back.DiscoveredClues);
            Assert.Equal(new[] { "dlg_roommate_a_deep" }, back.DoneHooks);
            Assert.Equal(9, back.SocialEventCount);
        }

        /// <summary>
        /// JsonUtility vs STJ 差异钉子：缺字段的 JSON（旧档/部分档形态）。
        /// STJ 执行构造与字段初始化器 → List 保持 new()（非 null）、数值 0、string 为 null；
        /// 源仓 JsonUtility 不执行初始化器、List 为 null（其 Migrate 为此逐版本补空表——Godot 侧无需复刻）。
        /// </summary>
        [Fact]
        public void StjMissingFields_ListsStayInitialized_NumbersDefault()
        {
            const string partialJson = @"{""SaveVersion"":10}";

            SaveData data = JsonSerializer.Deserialize<SaveData>(partialJson, SaveSystem.SaveJsonOptions)!;

            Assert.Equal(10, data.SaveVersion);
            Assert.Equal(0, data.CurrentDay);
            Assert.Equal(0f, data.PressureValue);
            Assert.Null(data.SaveTime);       // string? 可空字段
            Assert.Null(data.CurrentScene);
            Assert.NotNull(data.CompletedQuests);   // 字段初始化器保活（STJ 差异点）
            Assert.Empty(data.CompletedQuests);
            Assert.NotNull(data.ActiveQuests);
            Assert.NotNull(data.ExamHistory);
            Assert.NotNull(data.MoneyLedger);
        }

        [Fact]
        public void StjOptions_IncludeFieldsIsOn_AndIndented()
        {
            Assert.True(SaveSystem.SaveJsonOptions.IncludeFields);
            Assert.True(SaveSystem.SaveJsonOptions.WriteIndented);

            // IncludeFields 关掉时公共字段根本不进 JSON（差异的反向证明）
            var json = JsonSerializer.Serialize(new SaveData(),
                new JsonSerializerOptions { IncludeFields = false });
            Assert.DoesNotContain("SaveVersion", json);
        }

        [Fact]
        public void DeserializeSaveData_MissingPlayerPosition_KeepsFlagOff()
        {
            // 旧档/手写档缺 PlayerPosition：STJ 给默认 (0,0,0)，但标记必须为 false，
            // 读档才不会把玩家传送到原点或墙里（交付前验收缺陷 1 的旧档兼容）。
            SaveData data = SaveSystem.DeserializeSaveData(@"{""SaveVersion"":10}")!;

            Assert.False(data.HasPlayerPosition);
            Assert.Equal(0f, data.PlayerPosition.X);
            Assert.Equal(0f, data.PlayerPosition.Y);
            Assert.Equal(0f, data.PlayerPosition.Z);
        }

        [Fact]
        public void DeserializeSaveData_PresentPlayerPosition_AllowsRestore()
        {
            var source = new SaveData
            {
                PlayerPosition = new SerializableVector3(1.5f, 0.9f, -30.25f),
                PlayerRotationY = 180f,
            };
            string json = JsonSerializer.Serialize(source, SaveSystem.SaveJsonOptions);
            SaveData back = SaveSystem.DeserializeSaveData(json)!;

            Assert.True(back.HasPlayerPosition);
            Assert.Equal(1.5f, back.PlayerPosition.X);
            Assert.Equal(0.9f, back.PlayerPosition.Y);
            Assert.Equal(-30.25f, back.PlayerPosition.Z);
            Assert.Equal(180f, back.PlayerRotationY);
        }

        // ── 原子写（2026-12-12）：旧实现直接 WriteAllText 覆盖，进程被杀会留半截档 ──

        [Fact]
        public void AtomicWrite_NewSlot_WritesUtf8WithoutBom()
        {
            string dir = NewTempDir();
            try
            {
                string path = Path.Combine(dir, "save_1.json");

                Assert.True(SaveSystem.TryWriteAtomic(path, "{\"SaveVersion\":10}", out string error), error);
                Assert.Equal("{\"SaveVersion\":10}", File.ReadAllText(path));
                byte[] head = File.ReadAllBytes(path).Take(3).ToArray();
                Assert.False(head.SequenceEqual(new byte[] { 0xEF, 0xBB, 0xBF }));
                Assert.False(File.Exists(path + ".tmp"));
            }
            finally
            {
                Directory.Delete(dir, true);
            }
        }

        [Fact]
        public void AtomicWrite_Overwrite_KeepsPreviousVersionAsBak()
        {
            string dir = NewTempDir();
            try
            {
                string path = Path.Combine(dir, "save_auto.json");
                Assert.True(SaveSystem.TryWriteAtomic(path, "v1", out _));
                Assert.True(SaveSystem.TryWriteAtomic(path, "v2", out _));

                Assert.Equal("v2", File.ReadAllText(path));
                Assert.Equal("v1", File.ReadAllText(path + ".bak"));
            }
            finally
            {
                Directory.Delete(dir, true);
            }
        }

        [Fact]
        public void AtomicWrite_Failure_LeavesOriginalIntactAndNoTmp()
        {
            string dir = NewTempDir();
            try
            {
                string path = Path.Combine(dir, "save_2.json");
                Assert.True(SaveSystem.TryWriteAtomic(path, "original", out _));

                // 注入失败：把 .tmp 预先占成目录，FileStream 打不开
                string tmp = path + ".tmp";
                Directory.CreateDirectory(tmp);

                Assert.False(SaveSystem.TryWriteAtomic(path, "new", out string error));
                Assert.NotEqual(string.Empty, error);
                Assert.Equal("original", File.ReadAllText(path));
            }
            finally
            {
                Directory.Delete(dir, true);
            }
        }

        private static string NewTempDir()
        {
            string dir = Path.Combine(Path.GetTempPath(), "dn-save-test-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            return dir;
        }

        // ── 冻结的 v10 存档夹具：字段语义或版本口径被改动时必须先改这里 ──
        private const string GoldenV10Save = """
        {
          "SaveVersion": 10,
          "SaveTime": "2026-12-01 08:00",
          "SaveName": "DormitoryNotes",
          "CurrentDay": 3,
          "CurrentWeek": 1,
          "CurrentTime": 400,
          "CurrentDayOfWeek": 3,
          "PressureValue": 42.5,
          "SanityValue": 70,
          "StaminaValue": 88,
          "MoneyBalance": 120,
          "DormScore": 100,
          "PlayerPosition": { "X": 1.5, "Y": 0.85, "Z": -30.25 },
          "PlayerRotationY": 180
        }
        """;

        [Fact]
        public void GoldenV10Save_DeserializesWithStableFieldSemantics()
        {
            SaveData data = SaveSystem.DeserializeSaveData(GoldenV10Save)!;

            Assert.Equal(10, data.SaveVersion);
            Assert.Equal(3, data.CurrentDay);
            Assert.Equal(400, data.CurrentTime);
            Assert.Equal(42.5f, data.PressureValue);
            Assert.Equal(70f, data.SanityValue);
            Assert.Equal(88f, data.StaminaValue);
            Assert.Equal(120, data.MoneyBalance);
            Assert.Equal(100, data.DormScore);
            Assert.True(data.HasPlayerPosition);
            Assert.Equal(1.5f, data.PlayerPosition.X);
            Assert.Equal(-30.25f, data.PlayerPosition.Z);
            Assert.Equal(180f, data.PlayerRotationY);

            // STJ 会执行字段初始化器：缺的集合必须是非 null 的空表，而不是 null（源仓 JsonUtility 差异）
            Assert.NotNull(data.ActiveQuests);
            Assert.NotNull(data.CompletedQuests);
            Assert.NotNull(data.Items);
            Assert.NotNull(data.TakenPickupIds);
        }

        [Fact]
        public void GoldenV10Save_RoundTripsWithoutLosingCoreFields()
        {
            SaveData first = SaveSystem.DeserializeSaveData(GoldenV10Save)!;
            string json = JsonSerializer.Serialize(first, SaveSystem.SaveJsonOptions);
            SaveData second = SaveSystem.DeserializeSaveData(json)!;

            Assert.Equal(first.CurrentDay, second.CurrentDay);
            Assert.Equal(first.CurrentTime, second.CurrentTime);
            Assert.Equal(first.PressureValue, second.PressureValue);
            Assert.Equal(first.PlayerPosition.ToVector3(), second.PlayerPosition.ToVector3());
            Assert.Equal(first.HasPlayerPosition, second.HasPlayerPosition);
        }
    }
}
