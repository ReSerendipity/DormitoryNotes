using System;
using DormitoryNotes.World;
using Godot;
using Xunit;

namespace DormitoryNotesGodot.Tests
{
    /// <summary>
    /// PropColliders.Parse 纯逻辑回归（S00）：colliders.json 的解析契约 ——
    /// 单位仅 m、缺字段报错、空 boxes 合法、rotY 保留（PIPELINE §7）。
    /// </summary>
    public class PropCollidersTests
    {
        private const string SampleJson = """
            {"units":"m","boxes":[{"name":"body","center":[0,0,0],"size":[0.75,0.76,0.5],"rotY":0}]}
            """;

        [Fact]
        public void Parse_NormalBox_ReturnsSameFields()
        {
            var boxes = PropColliders.Parse(SampleJson);

            Assert.Single(boxes);
            ColliderBox box = boxes[0];
            Assert.Equal("body", box.Name);
            Assert.Equal(new Vector3(0f, 0f, 0f), box.Center);
            Assert.Equal(new Vector3(0.75f, 0.76f, 0.5f), box.Size);
            Assert.Equal(0f, box.RotYDegrees);
        }

        [Fact]
        public void Parse_RotYAndMultipleBoxes_PreserveOrderAndValue()
        {
            const string json = """
                {"units":"m","boxes":[
                  {"name":"seat","center":[0,0.44,0],"size":[0.4,0.1,0.38]},
                  {"name":"back","center":[0,0.68,-0.17],"size":[0.4,0.5,0.05],"rotY":90}
                ]}
                """;

            var boxes = PropColliders.Parse(json);

            Assert.Equal(2, boxes.Count);
            Assert.Equal("seat", boxes[0].Name);
            Assert.Equal(0f, boxes[0].RotYDegrees); // rotY 缺省 = 0
            Assert.Equal("back", boxes[1].Name);
            Assert.Equal(90f, boxes[1].RotYDegrees);
            Assert.Equal(new Vector3(0f, 0.68f, -0.17f), boxes[1].Center);
        }

        [Fact]
        public void Parse_MissingCenter_Throws()
        {
            const string json = """
                {"units":"m","boxes":[{"name":"body","size":[0.75,0.76,0.5]}]}
                """;

            Assert.Throws<FormatException>(() => PropColliders.Parse(json));
        }

        [Fact]
        public void Parse_MissingUnits_Throws()
        {
            const string json = """
                {"boxes":[{"name":"body","center":[0,0,0],"size":[1,1,1]}]}
                """;

            Assert.Throws<FormatException>(() => PropColliders.Parse(json));
        }

        [Fact]
        public void Parse_UnitsCm_Throws()
        {
            const string json = """
                {"units":"cm","boxes":[{"name":"body","center":[0,38,0],"size":[75,76,50]}]}
                """;

            // cm 必须显式报错：长度单位错会静默缩小 100 倍（PIPELINE §7）
            Assert.Throws<FormatException>(() => PropColliders.Parse(json));
        }

        [Fact]
        public void Parse_EmptyBoxes_ReturnsEmpty()
        {
            const string json = """{"units":"m","boxes":[]}""";

            var boxes = PropColliders.Parse(json);

            Assert.NotNull(boxes);
            Assert.Empty(boxes);
        }
    }
}
