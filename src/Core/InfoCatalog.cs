using DormitoryNotes.Core.Data;

namespace DormitoryNotes.Core
{
    /// <summary>
    /// 情报目录（D2 / F-0013-D2 最小情报载体，已拍板日常化方向）。
    /// 静态表（非 SO——条目少且固定，省一层资产）；"听过没有"的账本在
    /// <see cref="InfoSystem"/>（存档），本表只管"世界上有哪些情报"。
    /// 内容基调：校史档案/校园传闻/同学八卦，全部日常化（GDD §1.2；§3.6-D 口耳相传）。
    ///
    /// Godot 迁移注记（情报批，第 38 批）：纯静态表逐字直迁（真源 Unity
    /// Assets\Scripts\Core\InfoCatalog.cs，M4·T5 扩量 8→20 已落）；不含引擎类型，
    /// 故 20 条目录与 Find 契约由 xUnit（引擎外）承载，InfoSystem 账本走 headless。
    /// </summary>
    public static class InfoCatalog
    {
        public static readonly InfoDef[] All =
        {
            // ── 校史档案 ──
            new InfoDef
            {
                Id = "info_history_oldwing",
                Kind = InfoKind.SchoolHistory,
                Text = "校史馆的旧照片里，主楼西侧原先有一排老翼楼，后来不知为什么拆掉了——" +
                       "现在的围墙上还留着一段对不上的砖色。",
            },
            new InfoDef
            {
                Id = "info_history_founder",
                Kind = InfoKind.SchoolHistory,
                Text = "建校的老校长立过一条规矩：晚自习结束铃要响两遍。第一遍是提醒，" +
                       "第二遍是送学生回寝——这传统一直没断。",
            },

            // ── 校园传闻 ──
            new InfoDef
            {
                Id = "info_rumor_lake",
                Kind = InfoKind.Rumor,
                Text = "有人说湖心那圈芦苇比别处密，是因为底下垫过旧校舍的砖——信不信由你，" +
                       "反正没人下水验证过。",
            },
            new InfoDef
            {
                Id = "info_rumor_bell",
                Kind = InfoKind.Rumor,
                Text = "体育老师说他年轻时也在这上学，那时候广播室每天早上会放同一首曲子，" +
                       "后来广播换了新机器，曲子就再也找不到了。",
            },
            new InfoDef
            {
                Id = "info_rumor_wing",
                Kind = InfoKind.Rumor,
                Text = "高二有人翻墙去老库房探险，回来说里面课桌摆得整整齐齐，" +
                       "黑板上还有半截没擦掉的板书——第二天他就在课桌上睡着了。",
            },

            // ── 同学八卦 ──
            new InfoDef
            {
                Id = "info_gossip_canteen",
                Kind = InfoKind.Gossip,
                Text = "食堂三号窗口的阿姨记性极好——谁爱吃什么、谁上周刚吐槽过哪个菜，" +
                       "她都记得。所以别当着她的面挑食。",
            },
            new InfoDef
            {
                Id = "info_gossip_couple",
                Kind = InfoKind.Gossip,
                Text = "三班那两个人每天在图书馆窄巷口碰头，谁都没承认，但全班都看见了——" +
                       "月考成绩出来那天，两个人都退了十名。",
            },
            new InfoDef
            {
                Id = "info_gossip_teacher",
                Kind = InfoKind.Gossip,
                Text = "班主任办公室的抽屉里锁着一盒信，有人看见他偶尔拿出来读——" +
                       "不过他讲题的时候比谁都凶。",
            },

            // ── M4·T5 扩量 +12（8→20：校史 5 / 传闻 7 / 八卦 8）──
            // 仍守日常化方向与 P-4 基调：传闻一律"可被现实解释"收尾（不坐实超自然，
            // 与主角臆想设定咬合）；多处与同学台词互为出处（404/半夜水房/三楼楼梯口）。

            // 校史档案 +3
            new InfoDef
            {
                Id = "info_history_bell",
                Kind = InfoKind.SchoolHistory,
                Text = "主楼前那口铜钟据说是从山下庙里搬来的，建校那年学生抬上来的。" +
                       "钟槌换过三回，钟没人挪过窝。",
            },
            new InfoDef
            {
                Id = "info_history_yearbook",
                Kind = InfoKind.SchoolHistory,
                Text = "校史刊最早是油印的，图书馆还摞着两捆合订本。纸糙，" +
                       "可里头的作文一笔一画，写得都挺认真。",
            },
            new InfoDef
            {
                Id = "info_history_track",
                Kind = InfoKind.SchoolHistory,
                Text = "县里开运动会那年，学校自己动手挖过跑道。如今操场角上那段比外头低，" +
                       "就是当年挖的——老校工认得，说那截他挑过土。",
            },

            // 校园传闻 +4
            new InfoDef
            {
                Id = "info_rumor_404",
                Kind = InfoKind.Rumor,
                Text = "404据说放过器材，后来搬空了就锁着。有人说半夜见门缝透光——" +
                       "王师傅去看了一眼：路灯照在玻璃上。",
                // 注：与周远 press 链（"那间屋不住学生"/房梁弹响）同一事件的两个口供
            },
            new InfoDef
            {
                Id = "info_rumor_nightwater",
                Kind = InfoKind.Rumor,
                Text = "半夜水房有龙头响，值夜的说有人起来洗脸。其实水管是走明管的，" +
                       "一降温管箍自己收紧，滴答一声，再滴答一声。",
            },
            new InfoDef
            {
                Id = "info_rumor_wire",
                Kind = InfoKind.Rumor,
                Text = "广播室白天试机器，夜里偶尔也冒一个字。管广播的说这叫串线——" +
                       "老线绞在一块儿，声音也爱绞在一块儿。",
            },
            new InfoDef
            {
                Id = "info_rumor_stairwell",
                Kind = InfoKind.Rumor,
                Text = "三楼楼梯口的事有好几个版本，一人一个讲法，凑不到一处去。" +
                       "只有一条是齐的：那事都发生在夜里。",
            },

            // 同学八卦 +5
            new InfoDef
            {
                Id = "info_gossip_radar",
                Kind = InfoKind.Gossip,
                Text = "班主任身上有雷达——谁在底下递条子，他能回头的就是那一秒。" +
                       "没人验证过雷达是怎么设的，但没人敢质疑它存在。",
            },
            new InfoDef
            {
                Id = "info_gossip_draft",
                Kind = InfoKind.Gossip,
                Text = "年级第一坐在尖子班靠窗，听说从不外借作业。有人瞟见过他的草稿纸：" +
                       "满满一页全是图，字里行间的那种演算，几乎没有。",
            },
            new InfoDef
            {
                Id = "info_gossip_instructor",
                Kind = InfoKind.Gossip,
                Text = "军训的教员骂过我们班是全校最懒的。当晚班里几个就偷偷去操场跑了一圈。" +
                       "第二年教员又来了，提起这茬：去年那句话，是真是假，你们自己心里有数。",
            },
            new InfoDef
            {
                Id = "info_gossip_tomato",
                Kind = InfoKind.Gossip,
                Text = "食堂包菜里见番茄的那个月，都说后厨进了便宜货。有个高年级的打菜时说破了：" +
                       "番茄是搁进来叫包菜好下筷的。",
            },
            new InfoDef
            {
                Id = "info_gossip_bike",
                Kind = InfoKind.Gossip,
                Text = "传达室老头说他当年推自行车去过隔壁县送信。他儿子听见了，问谁说的。" +
                       "屋里没人接话，老头把茶缸子三两口喝了。",
            },
        };

        /// <summary>按 id 取条目（找不到返回 null）。</summary>
        public static InfoDef? Find(string id)
        {
            foreach (InfoDef def in All)
            {
                if (def.Id == id)
                    return def;
            }
            return null;
        }
    }
}
