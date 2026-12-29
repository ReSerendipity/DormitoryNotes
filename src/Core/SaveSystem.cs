using System;
using System.IO;
using System.Text;
using System.Text.Json;
using Godot;
using DormitoryNotes.Core.Data;
using DormitoryNotes.Core.Events;

namespace DormitoryNotes.Core
{
    /// <summary>
    /// 存档系统。JSON 序列化到 user://（TechArchitecture §6，ADR-0004）。
    ///
    /// 依赖方向（§12.2 禁止 Core 反向引用业务程序集）：
    /// Core 内的进度/时间/压抑/理智/违规/处分由本类直接收集与还原；
    /// 背包、体力、手电、玩家位置、NPC 信任度等跨程序集状态经
    /// CollectSaveEvent / ApplySaveEvent 由各系统自行填充与读取。
    ///
    /// 还原顺序固定：进度 → 时间 → 压抑 → 理智 → 违规 → 处分 → 业务系统，
    /// 因为理智上限受压抑值压制，顺序颠倒会把理智写进错误的上限里。
    ///
    /// Godot 迁移注记（P1a 第 6 批）：
    /// ① 序列化器 System.Text.Json（拍板，预研见 reports/p1a-serializer-research.md）——
    ///    与源仓 JsonUtility 的两处关键差异：(a) SaveData 全公共字段，STJ 必须显式
    ///    IncludeFields=true（JsonUtility 默认含字段）；(b) STJ 反序列化执行构造与字段
    ///    初始化器——缺 List 字段保持 new() 非 null（JsonUtility 为 null、源仓 Migrate
    ///    为此逐版本补空表；Godot 版无需复刻该防线，语义已注记于 Migrate）。
    /// ② Application.persistentDataPath → user:// 的全局化路径（GlobalizePath），
    ///    根目录可在 _Ready 后经 DebugSetRootDir 覆盖（测试夹具先例同 DebugSetGrade）。
    /// ③ P1c 第 9 批接线（原「距离恒 -1 占位」收口）：主口径恢复源仓结构
    ///    AreaRegistry.IsInDormitorySaveZone（楼内任意层可存），兜底距离半径——
    ///    宿舍门位置经 SpawnAnchors.DoorKey 锚点登记（Unity 侧由 CampusBuilder 建
    ///    门口 Transform、SceneSetupTool 写入 _dormitoryDoor；Godot 侧场景搭建批次
    ///    登记锚点，未登记时等价源仓「门没摆」= -1），玩家位置 SpawnAnchors.Resolve
    ///    PlayerTransform（P1b 先例）。判定逻辑本体未改（IsWithinSaveRadius 真源）。
    /// ④ 首版 SaveVersion=10（决策 D-2026-11-02-01，与 Unity v9 断代）：
    ///    读到 <10 的档一律视为 Unity 档拒载；Migrate 不复刻源仓 v1-v9 换算链。
    /// </summary>
    public partial class SaveSystem : Node
    {
        public static SaveSystem? Instance { get; private set; }

        /// <summary>手动存档槽数量，自动槽另计。</summary>
        [Export] private int _manualSlotCount = 3;

        /// <summary>进入这些时段时写入自动槽（GDD §2.1 午休与熄灯存档点）。
        /// Godot 注记：源仓为 [SerializeField] 数组；Godot 源生成器不支持枚举数组 Export（GD0102），
        /// 故不导出——字段默认值即源仓默认，Inspector 装配候后续批次接 int[] 转换层。</summary>
        private TimePeriod[] _autoSavePeriods =
        {
            TimePeriod.NoonBreak,
            TimePeriod.LightsOut
        };

        /// <summary>手动存档半径。默认取 GameConstants。</summary>
        [Export] private float _manualSaveRadius = GameConstants.ManualSaveRadius;

        /// <summary>自动槽名，DebugTool 与测试按此引用。</summary>
        public const string AutoSlotName = "auto";
        private const string FilePrefix = "save_";
        private const string FileExtension = ".json";

        /// <summary>Godot 首版存档版本（断代口径，D-2026-11-02-01）。</summary>
        public const int GodotFirstSaveVersion = 10;

        /// <summary>
        /// 存档根目录（user:// 的全局化路径）。测试夹具可经 DebugSetRootDir 重定向到临时目录。
        /// </summary>
        private string _saveRootDir = ".";

        /// <summary>
        /// headless 自检/审计的存档根目录覆盖：进程级设置，避免自检写坏玩家真档。
        /// GUI 启动保持 null，走真实 user://。
        /// </summary>
        public static string? DebugRootOverride { get; set; }

        /// <summary>
        /// STJ 序列化口径：SaveData 全公共字段须 IncludeFields；缩进对齐源仓 prettyPrint。
        /// public：序列化语义是存档格式契约的一部分，tests/ 双轨直测。
        /// </summary>
        public static readonly JsonSerializerOptions SaveJsonOptions = new()
        {
            IncludeFields = true,
            WriteIndented = true,
        };

        public int ManualSlotCount => _manualSlotCount;
        public bool HasAutoSave => File.Exists(SlotPath(_saveRootDir, AutoSlotName));
        public bool HasManualSave(int slotIndex) => File.Exists(SlotPath(_saveRootDir, SlotName(slotIndex)));

        public override void _Ready()
        {
            if (Instance != null && Instance != this)
            {
                QueueFree();
                return;
            }

            Instance = this;
            // headless 自检隔离优先：绝不把 P1A/审计的中间态写进玩家真档
            if (!string.IsNullOrEmpty(DebugRootOverride))
            {
                _saveRootDir = DebugRootOverride;
                return;
            }
            // Application.persistentDataPath 的 Godot 等价：user:// 全局化
            string userDir = ProjectSettings.GlobalizePath("user://");
            if (!string.IsNullOrEmpty(userDir))
                _saveRootDir = userDir;
        }

        public override void _ExitTree()
        {
            EventBus.Unsubscribe<TimePeriodChangedEvent>(OnPeriodChanged);
            if (Instance == this)
                Instance = null; // Godot 迁移注记：对应 Unity OnDestroy 后引擎 null 化
        }

        public override void _EnterTree()
        {
            EventBus.Subscribe<TimePeriodChangedEvent>(OnPeriodChanged);
        }

        /// <summary>测试夹具：重定向存档根目录（如临时目录），避免自检污染真实存档。</summary>
        public void DebugSetRootDir(string dir)
        {
            _saveRootDir = dir;
            _autoSlotSummary = null;
        }

        // ──────────────────────────────────────────────
        // 对外入口
        // ──────────────────────────────────────────────

        /// <summary>
        /// 读档还原期间为 true：读档会经 TimeManager.RestoreTime 发布 TimePeriodChangedEvent，
        /// 若还原后的时段正好是午休/熄灯，未加锁会把半还原状态写回自动槽，覆盖玩家真正的自动档。
        /// </summary>
        private bool _restoring;

        private void OnPeriodChanged(TimePeriodChangedEvent e)
        {
            if (!ShouldAutoSaveOnPeriodChange(e.NewPeriod, _restoring, _autoSavePeriods))
                return;

            SaveToSlot(AutoSlotName, auto: true);
        }

        /// <summary>时段事件是否应触发自动存档（还原进行中一律不写，防止读档反覆盖自动档）。</summary>
        public static bool ShouldAutoSaveOnPeriodChange(TimePeriod newPeriod, bool restoring,
            TimePeriod[] autoSavePeriods)
        {
            return !restoring && IsAutoSavePeriod(newPeriod, autoSavePeriods);
        }

        /// <summary>
        /// 写入自动槽（DebugTool 与时段触发共用）。
        /// </summary>
        public bool SaveAuto()
        {
            return SaveToSlot(AutoSlotName, auto: true);
        }

        /// <summary>
        /// 写入指定手动槽。玩家不在宿舍范围内时拒绝（校规世界的一致性约束）。
        /// A 期升级：主路径按 AreaRegistry 的「在宿舍楼内/门厅/走廊/楼梯间/寝室」判定，
        /// 距离门半径作为兜底。Godot 注记：AreaRegistry 候 P1c、宿舍门与玩家候 P1b 接线，
        /// 接线前 DistanceToDormitoryDoor 恒 -1（接线批次不改本判定结构）。
        /// </summary>
        public bool SaveToManualSlot(int slotIndex)
        {
            if (!IsValidSlot(slotIndex, _manualSlotCount))
            {
                EventBus.Publish(new NoticeEvent($"没有 {slotIndex} 号存档槽。"));
                return false;
            }

            if (!CanManualSave())
            {
                EventBus.Publish(new NoticeEvent("不在宿舍范围内，回到宿舍楼里或楼前广场才能手动存档。"));
                return false;
            }

            return SaveToSlot(SlotName(slotIndex), auto: false);
        }

        public bool LoadAutoSlot()
        {
            return LoadFromSlot(AutoSlotName);
        }

        public bool LoadManualSlot(int slotIndex)
        {
            if (!IsValidSlot(slotIndex, _manualSlotCount))
            {
                EventBus.Publish(new NoticeEvent($"没有 {slotIndex} 号存档槽。"));
                return false;
            }

            return LoadFromSlot(SlotName(slotIndex));
        }

        /// <summary>判定半径（米）。与 GameConstants.ManualSaveRadius 同源。</summary>
        public float ManualSaveRadius => _manualSaveRadius;

        /// <summary>
        /// 玩家到宿舍门的距离（米）；门或玩家取不到时返回 -1。
        /// 单独暴露是为了让调试面板能显示"离门多远/半径多少"——
        /// 只有"能不能存"的二值提示时，玩家与开发者都无从判断该往哪儿走。
        /// Godot 注记（P1c 接线）：门=SpawnAnchors.DoorKey 登记的锚点（场景搭建批
        /// 摆门口物体时登记；未登记等价源仓「门没摆」），玩家=SpawnAnchors 注册表
        /// 解析（PlayerController._EnterTree 登记，P1b 先例）。
        /// </summary>
        public float DistanceToDormitoryDoor
        {
            get
            {
                if (!SpawnAnchors.TryGet(SpawnAnchors.DoorKey, out Node3D? door) || door == null)
                    return -1f;

                Node3D? player = SpawnAnchors.ResolvePlayerTransform();
                if (player == null)
                    return -1f;

                return player.GlobalPosition.DistanceTo(door.GlobalPosition);
            }
        }

        /// <summary>
        /// 玩家当前是否处于可手动存档的宿舍范围内。
        /// A 期（docs/BuildingInteriors.md §4）：主口径为 AreaRegistry 判定
        /// （楼内任意层门厅/走廊/寝室/楼梯都算，AreaVolume 触发）。
        /// 兜底：若 AreaRegistry 不存在或未落地则回退到距离半径，保证旧场景不损坏。
        /// </summary>
        public bool CanManualSave()
        {
            AreaRegistry? registry = AreaRegistry.Instance;
            if (registry != null)
            {
                if (registry.IsInDormitorySaveZone())
                    return true;
            }

            float distance = DistanceToDormitoryDoor;
            return IsWithinSaveRadius(distance, _manualSaveRadius);
        }

        /// <summary>
        /// 存档槽概要，供调试面板显示。无档时返回「空」。
        /// 注意这是带文件读取的，UI 里请用缓存版 AutoSlotSummary。
        /// </summary>
        public string DescribeSlot(string slotName)
        {
            string path = SlotPath(_saveRootDir, slotName);
            if (!File.Exists(path))
                return "空";

            try
            {
                SaveData? data = Read(path);
                if (data == null)
                    return "损坏";

                // 2026-12-29（UI 审查）：旧文案「第1天 12:30 压抑0」把机制数值裸拼在时间后（缺空格/缺单位），
                // 与槽位「第N天 HH:MM · 地点」的摘要风格不统一 → 统一为「第N天 HH:MM · 压抑 X」。
                return $"第{data.CurrentDay}天 {TimeRules.FormatTime(data.CurrentTime)} · 压抑 {data.PressureValue:0.#}";
            }
            catch (Exception e)
            {
                return "损坏（" + e.Message + "）";
            }
        }

        private string? _autoSlotSummary;

        /// <summary>自动槽概要的缓存版：只在存档发生后失效，避免每帧读盘。</summary>
        public string AutoSlotSummary
        {
            get
            {
                if (string.IsNullOrEmpty(_autoSlotSummary))
                    _autoSlotSummary = DescribeSlot(AutoSlotName);

                return _autoSlotSummary;
            }
        }

        // ──────────────────────────────────────────────
        // 写入
        // ──────────────────────────────────────────────

        private bool SaveToSlot(string slotName, bool auto)
        {
            SaveData data = Capture();
            string json;

            try
            {
                json = JsonSerializer.Serialize(data, SaveJsonOptions);
            }
            catch (Exception e)
            {
                GD.PrintErr("[Save] 序列化失败：" + e.Message);
                EventBus.Publish(new NoticeEvent("存档失败：数据序列化异常。"));
                return false;
            }

            string path = SlotPath(_saveRootDir, slotName);
            if (!TryWriteAtomic(path, json, out string writeError))
            {
                GD.PrintErr($"[Save] 写入 {path} 失败：{writeError}");
                EventBus.Publish(new NoticeEvent("存档失败：无法写入文件。"));
                return false;
            }

            EventBus.Publish(new SaveCompletedEvent(slotName, auto, data.CurrentDay, data.CurrentTime));
            _autoSlotSummary = null; // 概要已过期，下次读取时重算
            // 自动存档 toast 由 NoticePanel 订阅 SaveCompletedEvent 后在「显示时」按当前游戏时间
            // 格式化并就地刷新（复测缺陷 5）；此处保留手动存档文案。
            if (!auto)
                EventBus.Publish(new NoticeEvent($"已存入「{slotName}」号槽（第{data.CurrentDay}天）"));
            return true;
        }

        /// <summary>
        /// 汇总当前状态为一份存档数据。Core 系统直接读，业务系统经事件填充。
        /// </summary>
        private SaveData Capture()
        {
            var data = new SaveData
            {
                SaveVersion = GameConstants.CurrentSaveVersion,
                SaveTime = DateTime.Now.ToString("yyyy-MM-dd HH:mm"),
                SaveName = "DormitoryNotes"
            };

            GameManager? gm = GameManager.Instance;
            if (gm != null)
            {
                data.CurrentDay = gm.CurrentDay;
                data.CurrentWeek = gm.CurrentWeek;
                data.CurrentDayOfWeek = (int)gm.CurrentWeekday;

                if (gm.Time != null)
                    data.CurrentTime = gm.Time.CurrentTime;

                if (gm.Pressure != null)
                {
                    data.PressureValue = gm.Pressure.PressureValue;
                    data.ConsecutiveLowSanityDays = gm.Pressure.ConsecutiveLowSanityDays;
                }

                if (gm.Sanity != null)
                    data.SanityValue = gm.Sanity.Sanity;

                if (gm.Violation != null)
                    data.ViolationScore = gm.Violation.ViolationScore;

                if (gm.Punishment != null)
                    data.Punishment = gm.Punishment.CaptureSave();
            }

            // 业务系统（背包/体力/手电/位置/信任度）自行填充同一份数据
            EventBus.Publish(new CollectSaveEvent(data));
            return data;
        }

        // ──────────────────────────────────────────────
        // 读取
        // ──────────────────────────────────────────────

        private bool LoadFromSlot(string slotName)
        {
            string path = SlotPath(_saveRootDir, slotName);
            string backupPath = BackupPath(path);
            bool mainExists = File.Exists(path);
            // 主档缺失但 .bak 完好（如上次恢复失败/被外部删除）同样算有档可救；
            // 只有两者都不存在才判「该槽位没有存档」。
            if (!mainExists && !File.Exists(backupPath))
            {
                EventBus.Publish(new NoticeEvent("该槽位没有存档。"));
                return false;
            }

            SaveData? data = null;
            if (mainExists)
            {
                try
                {
                    data = Read(path);
                }
                catch (Exception e)
                {
                    data = null;
                    GD.PrintErr($"[Save] 读取 {path} 失败：" + e.Message);
                }
            }

            // 主档损坏/缺失/不可读时先尝试上一份原子写留下的 .bak；仍不可用才另存损坏件并失败。
            bool recoveredFromBackup = false;
            if (data == null)
            {
                SaveData? backup = ReadBackup(backupPath);
                if (backup != null)
                {
                    data = backup;
                    recoveredFromBackup = true;
                }
            }

            if (data == null)
            {
                BackupCorrupt(path);
                EventBus.Publish(new NoticeEvent("存档文件已损坏，原文件已另存为备份。"));
                return false;
            }

            // 高版本档多半含本构建不认识的结构，直接读风险大于收益
            if (data.SaveVersion > GameConstants.CurrentSaveVersion)
            {
                EventBus.Publish(new NoticeEvent("该存档版本高于当前游戏版本，无法读取。"));
                return false;
            }

            // 断代口径（D-2026-11-02-01）：< GodotFirstSaveVersion 一律是 Unity 档，
            // 跨引擎不互通（§8-3），拒载而非误读。
            if (data.SaveVersion < GodotFirstSaveVersion)
            {
                EventBus.Publish(new NoticeEvent(
                    $"该存档来自 Unity 版（v{data.SaveVersion}），与 Godot 版存档不互通。"));
                return false;
            }

            if (recoveredFromBackup)
            {
                // 写回成功才宣告「已自动恢复」；失败时数据已在内存里可用，但主档仍未重建，
                // 必须如实提示，不虚报。RestoreMainFromBackup 会先把坏主档挪走，
                // 因此写回失败也不会让下一次 TryWriteAtomic 把坏档拷进 .bak 覆盖唯一好档。
                if (RestoreMainFromBackup(path, backupPath))
                {
                    GD.PushWarning("[Save] 主档损坏或缺失，已从 .bak 自动恢复：" + path);
                    EventBus.Publish(new NoticeEvent("主存档损坏，已从上一份备份自动恢复。"));
                }
                else
                {
                    GD.PrintErr("[Save] 已从 .bak 读取，但写回主档失败：" + path);
                    EventBus.Publish(new NoticeEvent(
                        "主存档损坏，已从上一份备份读取；写回主档失败，下次存档将重新生成主档。"));
                }
            }

            Migrate(data);

            // 当前学期（GameConstants.SemesterDays）存档口径：超出当前学期天数或异常天数不静默越界，
            // 明确提示后钳到学期最后一天；后续由 RestoreProgress 按钳后的天数还原日历。
            int rawDay = data.CurrentDay;
            int clampedDay = GameManager.ClampDayToSemester(rawDay);
            if (rawDay != clampedDay)
            {
                data.CurrentDay = clampedDay;
                EventBus.Publish(new NoticeEvent(
                    $"该存档位于第 {rawDay} 天，已超出当前 {GameConstants.SemesterDays} 天学期；" +
                    $"已调整到第 {clampedDay} 天继续。"));
            }

            Restore(data);

            EventBus.Publish(new GameLoadedEvent(data.CurrentDay, data.CurrentTime, slotName));
            EventBus.Publish(new NoticeEvent(
                $"已读取存档（第{data.CurrentDay}天 {TimeRules.FormatTime(data.CurrentTime)}）"));
            return true;
        }

        /// <summary>
        /// 新周目：把 <see cref="SaveData.NewRunDefaults"/> 走同一条还原管线
        /// （进度→时间→压抑→理智→违规→处分→业务系统），因此背包/信任/已完成对话/
        /// 体力/手电/玩家位置都由各系统自己按开局档清账，不在 Core 里另开第二套重置逻辑。
        ///
        /// 刻意不复用 LoadFromSlot：那会带「已读取存档」toast，且要求磁盘上真有这个槽。
        /// 也刻意不改 GameManager.StartNewGame()：它同时是读档后进入游戏的共用入口，
        /// 在里面重置会把「继续」的存档清掉。
        /// </summary>
        public bool StartNewRun()
        {
            SaveData data = SaveData.NewRunDefaults();
            Restore(data);
            EventBus.Publish(new GameLoadedEvent(data.CurrentDay, data.CurrentTime, NewRunSlotName));
            EventBus.Publish(new NoticeEvent(
                $"新的一学期开始了（第{data.CurrentDay}天 {TimeRules.FormatTime(data.CurrentTime)}）"));
            return true;
        }

        /// <summary>新周目不是存档槽，这里只是给 GameLoadedEvent 一个可辨识的来源名。</summary>
        public const string NewRunSlotName = "新周目";

        private static SaveData? Read(string path)
        {
            string json = File.ReadAllText(path);
            return DeserializeSaveData(json);
        }

        /// <summary>
        /// 反序列化存档 JSON，并标记玩家坐标字段是否真实存在。
        /// 旧档/手写档缺 PlayerPosition 时 STJ 给默认 (0,0,0)——直接还原会把玩家
        /// 传送到原点或墙里；用字段存在性判定，缺失时读档保持当前位置。
        /// 存档 schema 未变（HasPlayerPosition 为 [JsonIgnore]），无需升版本。
        /// </summary>
        public static SaveData? DeserializeSaveData(string json)
        {
            if (string.IsNullOrEmpty(json))
                return null;

            SaveData? data = JsonSerializer.Deserialize<SaveData>(json, SaveJsonOptions);
            if (data == null)
                return null;

            using JsonDocument doc = JsonDocument.Parse(json);
            data.HasPlayerPosition = doc.RootElement.TryGetProperty(
                nameof(SaveData.PlayerPosition), out _);
            return data;
        }

        /// <summary>
        /// 版本迁移链（ADR-0004 模式：每次结构升级在此追加一段一次性转换）。
        ///
        /// Godot 迁移注记（P1a 第 6 批，决策 D-2026-11-02-01）：源仓 v1→v9 的换算链
        /// 是 Unity 侧历史（Fear→Pressure 改名、宿舍分补满分、生活费补月额、学业分补 50、
        /// 各版本补空表等——语义详见源仓 ADR-0004 与 GameConstants 版本注释），随跨引擎
        /// 断代拍板整体作废、不复刻：Godot 首版即 v10，读到 <10 的档在 LoadFromSlot 已拒载。
        /// 另注：源仓 Migrate 逐版本补 List 空表的防线，源于 JsonUtility 不执行字段
        /// 初始化器（旧档 List 为 null）——STJ 反序列化执行构造与初始化器，缺字段时
        /// List 保持 new()、数值为 0，该防线在 Godot 侧天然不需要。
        /// Godot 侧自 v10 起的未来版本按上述模式在此向下追加。
        /// </summary>
        private static void Migrate(SaveData data)
        {
            data.SaveVersion = GameConstants.CurrentSaveVersion;
        }

        private void Restore(SaveData data)
        {
            GameManager? gm = GameManager.Instance;
            if (gm == null)
            {
                GD.PrintErr("[Save] 读档失败：场景中没有 GameManager。");
                return;
            }

            _restoring = true;
            try
            {
                gm.RestoreProgress(data.CurrentDay);

                if (gm.Time != null)
                    gm.Time.RestoreTime(data.CurrentTime);

                if (gm.Pressure != null)
                    gm.Pressure.ApplySave(data.PressureValue, data.ConsecutiveLowSanityDays);

                if (gm.Sanity != null)
                    gm.Sanity.ApplySave(data.SanityValue, data.PressureValue);

                if (gm.Violation != null)
                    gm.Violation.ApplySave(data.ViolationScore);

                if (gm.Punishment != null)
                    gm.Punishment.ApplySave(data.Punishment);

                // 业务系统按各自实现还原（背包需要 ItemCatalog 解析 id）
                EventBus.Publish(new ApplySaveEvent(data));
            }
            finally
            {
                _restoring = false;
            }
        }

        private static string BackupPath(string path) => path + ".bak";

        /// <summary>读取原子写保留的上一份存档（.bak）；缺失或损坏返回 null。</summary>
        public static SaveData? ReadBackup(string backupPath)
        {
            if (!File.Exists(backupPath))
                return null;
            try
            {
                return DeserializeSaveData(File.ReadAllText(backupPath));
            }
            catch
            {
                return null;
            }
        }

        /// <summary>
        /// 用已校验的 .bak 重建主档：先把损坏主档挪成 <c>.corrupt-&lt;时间戳&gt;</c>
        /// （缺失时无事发生），再把 .bak 拷到 .tmp 后同目录 Move 覆盖。返回是否写回成功。
        ///
        /// 关键点：坏主档被「挪走」而不是只拷贝一份——这样即使下面写回失败，
        /// 主档位是空的，下一次 <see cref="TryWriteAtomic"/> 走「无旧档」分支直接从 .tmp 建主档，
        /// 不会走到「拷贝旧档→.bak」，把唯一一份好备份覆盖成坏 JSON。
        /// </summary>
        private static bool RestoreMainFromBackup(string path, string backupPath)
        {
            if (File.Exists(path))
            {
                string corrupt = path + ".corrupt-" + DateTime.Now.ToString("yyyyMMdd-HHmmss");
                try
                {
                    File.Move(path, corrupt, true);
                    GD.PushWarning("[Save] 损坏存档已另存到 " + corrupt);
                }
                catch (Exception e)
                {
                    // 挪不动（如被杀毒/外部进程占用）时退回另存拷贝：主档仍可被覆盖，不阻断恢复。
                    GD.PrintErr("[Save] 损坏主档挪出失败，退回另存拷贝：" + e.Message);
                    BackupCorrupt(path);
                }
            }

            string tmp = path + ".tmp";
            try
            {
                File.Copy(backupPath, tmp, true);
                File.Move(tmp, path, true);
                return true;
            }
            catch (Exception e)
            {
                GD.PrintErr("[Save] 从备份恢复主档失败：" + e.Message);
                try
                {
                    if (File.Exists(tmp))
                        File.Delete(tmp);
                }
                catch
                {
                    // 清理失败不掩盖恢复错误
                }

                return false;
            }
        }

        private static void BackupCorrupt(string path)
        {
            if (!File.Exists(path))
                return; // 主档缺失时没有损坏件可另存（不是错误）
            try
            {
                // 与原子写保留的 .bak 区分开：损坏件用 .corrupt-<时间戳>，绝不覆盖可恢复的 .bak。
                string backup = path + ".corrupt-" + DateTime.Now.ToString("yyyyMMdd-HHmmss");
                File.Copy(path, backup, true);
                GD.PushWarning("[Save] 损坏存档已另存到 " + backup);
            }
            catch (Exception e)
            {
                GD.PrintErr("[Save] 损坏存档另存失败：" + e.Message);
            }
        }

        /// <summary>
        /// 原子写存档：先写 <c>save_x.json.tmp</c> 并 fsync，再备份旧档为 <c>.bak</c>，
        /// 最后同目录 rename 覆盖。任何一步失败都保留原档——进程被杀 / 断电 / 磁盘满
        /// 不再留下半截 JSON（旧实现直接 WriteAllText 覆盖，最坏情况整槽丢失）。
        ///
        /// 跨平台取舍：不用 File.Replace（Android/Mono 上可能 PlatformNotSupported），
        /// 改「拷贝旧档 → Move(overwrite)」；同目录 rename 在 NTFS/ext4 上原子，
        /// 两次系统调用之间崩溃也只会留下完整旧档 + 完整 .bak。
        /// public 供 tests/ 直接注入失败路径。
        /// </summary>
        public static bool TryWriteAtomic(string path, string content, out string error)
        {
            error = string.Empty;
            string? dir = Path.GetDirectoryName(path);
            string tmp = path + ".tmp";
            string backup = path + ".bak";

            try
            {
                if (!string.IsNullOrEmpty(dir))
                    Directory.CreateDirectory(dir);

                // FileShare.None：第二个存档进程不能同时写同一槽
                // 注：Godot 的 FileAccess 枚举会遮蔽 System.IO.FileAccess，必须写全名
                using (var stream = new FileStream(
                           tmp, FileMode.Create, System.IO.FileAccess.Write, System.IO.FileShare.None))
                using (var writer = new StreamWriter(stream, new UTF8Encoding(false)))
                {
                    writer.Write(content);
                    writer.Flush();
                    stream.Flush(true); // 落盘再替换，防「rename 成功但内容是空的」
                }

                if (File.Exists(path))
                {
                    File.Copy(path, backup, true);
                    File.Move(tmp, path, true);
                }
                else
                {
                    File.Move(tmp, path);
                }

                return true;
            }
            catch (Exception e)
            {
                error = e.Message;
                try
                {
                    if (File.Exists(tmp))
                        File.Delete(tmp);
                }
                catch
                {
                    // 清理失败不覆盖原始错误
                }

                return false;
            }
        }

        // ──────────────────────────────────────────────
        // 纯逻辑（静态参数化提取，xUnit 直测；实例字段经参数注入，语义同源仓）
        // ──────────────────────────────────────────────

        public static bool IsValidSlot(int slotIndex, int manualSlotCount)
        {
            return slotIndex >= 1 && slotIndex <= manualSlotCount;
        }

        public static string SlotName(int slotIndex) => slotIndex.ToString();

        public static string SlotPath(string rootDir, string slotName)
        {
            return Path.Combine(rootDir, FilePrefix + slotName + FileExtension);
        }

        public static bool IsAutoSavePeriod(TimePeriod period, TimePeriod[] autoSavePeriods)
        {
            if (autoSavePeriods == null)
                return false;

            for (int i = 0; i < autoSavePeriods.Length; i++)
            {
                if (autoSavePeriods[i] == period)
                    return true;
            }

            return false;
        }

        /// <summary>手动存档半径判定：距离取不到（&lt;0）恒 false，合法距离在半径内（含端点）。</summary>
        public static bool IsWithinSaveRadius(float distance, float radius)
        {
            return distance >= 0f && distance <= radius;
        }

        /// <summary>版本可载判定：Godot 断代下限 ≤ v ≤ 当前版本（两端含）。</summary>
        public static bool IsLoadableVersion(int saveVersion)
        {
            return saveVersion >= GodotFirstSaveVersion
                && saveVersion <= GameConstants.CurrentSaveVersion;
        }
    }
}
