using System;
using System.Collections.Generic;
using System.Text.Json;
using Godot;

namespace DormitoryNotes.World
{
    /// <summary>
    /// 碰撞盒数据 —— PIPELINE §7 `<name>.colliders.json` 里的一个 box。
    /// 单位米；<c>Center</c>/<c>Size</c> 均相对视觉 root 的局部坐标
    /// （资产 pivot 在底面中心，见 PIPELINE §3），<c>RotYDegrees</c> 为绕 glTF/Godot Y 轴的偏航角。
    /// </summary>
    public sealed record ColliderBox(string Name, Vector3 Center, Vector3 Size, float RotYDegrees);

    /// <summary>
    /// 道具碰撞加载器（S00 建，PIPELINE §7/§8）：把 Blender 导出的 <c>.colliders.json</c>
    /// 读成 <see cref="ColliderBox"/> 表，再挂成 <see cref="StaticBody3D"/> 碰撞节点。
    ///
    /// 用途边界：只建**碰撞**（PIPELINE §10：视觉几何一律走资产，禁止再用 GeometryKit.Box）；
    /// 节点名 <c>&lt;visualName&gt;Col_&lt;NN&gt;</c>（NN 两位零填充），与现有碰撞命名同源，
    /// 保证 AUD / P1a 按名计数不变。
    /// </summary>
    public static class PropColliders
    {
        /// <summary>
        /// 碰撞层/掩码：沿用场景既有 <see cref="StaticBody3D"/>（GeometryKit.StaticBox 及
        /// 玩家 CharacterBody3D）的默认口径 —— 第 1 层。PIPELINE §1「碰撞层沿用现有常量」即此。
        /// </summary>
        public const uint DefaultCollisionLayer = 1u;
        public const uint DefaultCollisionMask = 1u;

        /// <summary>
        /// 解析 colliders.json（纯函数，可单测）。语义：
        /// <list type="bullet">
        /// <item>仅接受 <c>units == "m"</c>；<c>"cm"</c> 等一律报错（长度单位错会静默缩小 100 倍，必须拦）；</item>
        /// <item><c>units</c> / <c>boxes</c> 缺字段、box 缺 <c>name</c>/<c>center</c>/<c>size</c> 均报错；</item>
        /// <item><c>rotY</c> 可缺省（默认 0）；</item>
        /// <item><c>boxes</c> 允许为空数组（视为无碰撞件，返回空表）。</item>
        /// </list>
        /// 解析失败统一抛 <see cref="FormatException"/>（JSON 语法错误为 <see cref="JsonException"/>）。
        /// </summary>
        public static IReadOnlyList<ColliderBox> Parse(string json)
        {
            if (json == null)
                throw new ArgumentNullException(nameof(json));

            using JsonDocument doc = JsonDocument.Parse(json);
            JsonElement root = doc.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
                throw new FormatException("colliders.json 顶层必须是对象");

            string? units = GetString(root, "units");
            if (units == null)
                throw new FormatException("colliders.json 缺字段 units");
            if (!string.Equals(units, "m", StringComparison.OrdinalIgnoreCase))
                throw new FormatException(
                    $"colliders.json units=\"{units}\" 不受支持：仅接受 \"m\"（PIPELINE §7，禁止 cm）");

            if (!TryGetProperty(root, "boxes", out JsonElement boxesEl))
                throw new FormatException("colliders.json 缺字段 boxes");
            if (boxesEl.ValueKind != JsonValueKind.Array)
                throw new FormatException("colliders.json boxes 必须是数组");

            var result = new List<ColliderBox>(boxesEl.GetArrayLength());
            foreach (JsonElement box in boxesEl.EnumerateArray())
            {
                if (box.ValueKind != JsonValueKind.Object)
                    throw new FormatException("colliders.json boxes 元素必须是对象");

                string? name = GetString(box, "name");
                if (name == null)
                    throw new FormatException("colliders.json box 缺字段 name");

                Vector3 center = ReadVec3(box, "center");
                Vector3 size = ReadVec3(box, "size");
                float rotY = TryGetProperty(box, "rotY", out JsonElement rotEl)
                    ? ReadNumber(rotEl, "rotY")
                    : 0f;

                result.Add(new ColliderBox(name, center, size, rotY));
            }

            return result;
        }

        /// <summary>
        /// 把碰撞表挂到 <paramref name="parent"/> 下：每盒一个 <see cref="StaticBody3D"/>，
        /// 节点名 <c>&lt;visualName&gt;Col_&lt;NN&gt;</c>（NN 两位零填充、按 boxes 顺序），
        /// 碰撞形状 <see cref="BoxShape3D"/> 尺寸 = <c>Size</c>，盒位 = <c>Center</c>，
        /// 偏航 = <c>RotYDegrees</c>（绕父节点 Y 轴）。返回首个碰撞体（供调用方持有/连信号）。
        /// </summary>
        /// <exception cref="ArgumentException">boxes 为空 —— 没有碰撞可挂属调用错误，显式失败。</exception>
        public static StaticBody3D Attach(Node3D parent, string visualName, IReadOnlyList<ColliderBox> boxes)
            => Attach(parent, visualName, boxes, useBoxNames: false);

        /// <summary>
        /// 同上；<paramref name="useBoxNames"/> = true 时碰撞节点直接沿用 JSON 的
        /// <c>boxes[].name</c>（203 的 BedFrame_Body / Desk_Body / Stool_Body 等旧名），
        /// 否则仍按 <c>&lt;visualName&gt;Col_&lt;NN&gt;</c> 生成。
        /// </summary>
        public static StaticBody3D Attach(Node3D parent, string visualName, IReadOnlyList<ColliderBox> boxes,
            bool useBoxNames)
        {
            if (parent == null)
                throw new ArgumentNullException(nameof(parent));
            if (string.IsNullOrWhiteSpace(visualName))
                throw new ArgumentException("visualName 不得为空", nameof(visualName));
            if (boxes == null)
                throw new ArgumentNullException(nameof(boxes));
            if (boxes.Count == 0)
                throw new ArgumentException("boxes 为空：无碰撞可挂（PIPELINE §7）", nameof(boxes));

            StaticBody3D first = null!;
            for (int i = 0; i < boxes.Count; i++)
            {
                ColliderBox box = boxes[i];
                var body = new StaticBody3D
                {
                    Name = useBoxNames && !string.IsNullOrWhiteSpace(box.Name)
                        ? box.Name
                        : $"{visualName}Col_{i:D2}",
                    Position = box.Center,
                    Rotation = new Vector3(0f, Mathf.DegToRad(box.RotYDegrees), 0f),
                    CollisionLayer = DefaultCollisionLayer,
                    CollisionMask = DefaultCollisionMask,
                };
                body.AddChild(new CollisionShape3D
                {
                    Name = "Shape",
                    Shape = new BoxShape3D { Size = box.Size },
                });
                parent.AddChild(body);
                first ??= body;
            }

            return first;
        }

        // ── 小工具：字段读取（大小写不敏感，容忍手写 JSON 的 Units/RotY 写法）─────────

        private static bool TryGetProperty(JsonElement obj, string name, out JsonElement value)
        {
            if (obj.TryGetProperty(name, out value))
                return true;
            foreach (JsonProperty prop in obj.EnumerateObject())
            {
                if (string.Equals(prop.Name, name, StringComparison.OrdinalIgnoreCase))
                {
                    value = prop.Value;
                    return true;
                }
            }

            value = default;
            return false;
        }

        private static string? GetString(JsonElement obj, string name)
        {
            if (!TryGetProperty(obj, name, out JsonElement value) || value.ValueKind != JsonValueKind.String)
                return null;
            return value.GetString();
        }

        private static Vector3 ReadVec3(JsonElement obj, string name)
        {
            if (!TryGetProperty(obj, name, out JsonElement value)
                || value.ValueKind != JsonValueKind.Array
                || value.GetArrayLength() != 3)
                throw new FormatException($"colliders.json 缺字段 {name}（须为 3 元数组）");

            var parts = new float[3];
            int i = 0;
            foreach (JsonElement component in value.EnumerateArray())
                parts[i++] = ReadNumber(component, name);
            return new Vector3(parts[0], parts[1], parts[2]);
        }

        private static float ReadNumber(JsonElement element, string field)
        {
            double raw;
            try
            {
                raw = element.ValueKind == JsonValueKind.Number
                    ? element.GetDouble()
                    : double.Parse(element.ToString(), System.Globalization.CultureInfo.InvariantCulture);
            }
            catch (Exception exc) when (exc is FormatException or OverflowException or InvalidOperationException)
            {
                throw new FormatException($"colliders.json 字段 {field} 不是有效数字", exc);
            }

            if (!double.IsFinite(raw))
                throw new FormatException($"colliders.json 字段 {field} 不是有限数字");
            return (float)raw;
        }
    }
}
