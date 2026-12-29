using System;
using System.Collections.Generic;
using DormitoryNotes.Core;
using Godot;
using Xunit;

namespace DormitoryNotesGodot.Tests
{
    /// <summary>CTL-04 改键纯逻辑：默认表、冲突裁决、非法键、配置载入与文案。</summary>
    public class KeyBindingRulesTests : IDisposable
    {
        public void Dispose() => KeyBindingRules.ResetDefaults();

        [Fact]
        public void DefaultsCoverAcceptanceActions()
        {
            KeyBindingRules.ResetDefaults();

            Assert.Equal(Key.W, KeyBindingRules.Get(InputActions.MoveForward));
            Assert.Equal(Key.S, KeyBindingRules.Get(InputActions.MoveBack));
            Assert.Equal(Key.A, KeyBindingRules.Get(InputActions.MoveLeft));
            Assert.Equal(Key.D, KeyBindingRules.Get(InputActions.MoveRight));
            Assert.Equal(Key.Space, KeyBindingRules.Get(InputActions.Jump));
            Assert.Equal(Key.C, KeyBindingRules.Get(InputActions.Crouch));
            Assert.Equal(Key.E, KeyBindingRules.Get(InputActions.Interact));
            Assert.Equal(Key.E, KeyBindingRules.Get(InputActions.DialogueAdvance));
        }

        [Fact]
        public void EveryDefinitionHasLabelAndIsRebindable()
        {
            foreach (KeyBindingDef def in KeyBindingRules.Definitions)
            {
                Assert.True(KeyBindingRules.IsRebindable(def.Action));
                Assert.False(string.IsNullOrWhiteSpace(def.Label));
                Assert.True(KeyBindingRules.IsBindable(def.Default));
            }
        }

        [Fact]
        public void TrySetRejectsConflictAndKeepsOriginal()
        {
            KeyBindingRules.ResetDefaults();

            Assert.False(KeyBindingRules.TrySet(InputActions.Jump, Key.W, out string? conflict));
            Assert.Equal(InputActions.MoveForward, conflict);
            Assert.Equal(Key.Space, KeyBindingRules.Get(InputActions.Jump));
            Assert.Equal(Key.W, KeyBindingRules.Get(InputActions.MoveForward));
        }

        [Fact]
        public void TrySetAcceptsFreeKey()
        {
            KeyBindingRules.ResetDefaults();

            Assert.True(KeyBindingRules.TrySet(InputActions.Jump, Key.F, out string? conflict));
            Assert.Null(conflict);
            Assert.Equal(Key.F, KeyBindingRules.Get(InputActions.Jump));
        }

        [Fact]
        public void SharedDefaultKeyE_CanBeRestored_ButThirdActionCannotStealIt()
        {
            KeyBindingRules.ResetDefaults();

            // 2026-12-29（UI 审查）：交互 / 对话推进默认同为 E（上下文互斥）。
            // 先把对话推进改到 F，再改回默认 E 必须放行——旧实现把它当冲突拒绝。
            Assert.True(KeyBindingRules.TrySet(InputActions.DialogueAdvance, Key.F, out _));
            Assert.True(KeyBindingRules.TrySet(InputActions.DialogueAdvance, Key.E, out string? conflict));
            Assert.Null(conflict);
            Assert.Equal(Key.E, KeyBindingRules.Get(InputActions.DialogueAdvance));
            Assert.Equal(Key.E, KeyBindingRules.Get(InputActions.Interact));

            // 其它动作（跳跃默认空格）不能抢 E：仍按与「交互」冲突拒绝。
            Assert.False(KeyBindingRules.TrySet(InputActions.Jump, Key.E, out string? jumpConflict));
            Assert.Equal(InputActions.Interact, jumpConflict);
            Assert.Equal(Key.Space, KeyBindingRules.Get(InputActions.Jump));
        }

        [Fact]
        public void TrySetRejectsEscapeAndNone()
        {
            KeyBindingRules.ResetDefaults();

            Assert.False(KeyBindingRules.TrySet(InputActions.Crouch, Key.Escape, out _));
            Assert.False(KeyBindingRules.TrySet(InputActions.Crouch, Key.None, out _));
            Assert.Equal(Key.C, KeyBindingRules.Get(InputActions.Crouch));
        }

        [Fact]
        public void TrySetRejectsUnknownAction()
        {
            KeyBindingRules.ResetDefaults();

            Assert.False(KeyBindingRules.TrySet("dn_not_an_action", Key.Q, out _));
        }

        [Fact]
        public void LoadAppliesSavedAndFallsBackOnBadEntries()
        {
            var saved = new Dictionary<string, Key>
            {
                [InputActions.MoveForward] = Key.I,
                [InputActions.Jump] = Key.D,      // 与右移冲突 → 回默认
                [InputActions.Crouch] = Key.None, // 非法 → 回默认
                ["dn_unknown"] = Key.Q,           // 未知动作 → 忽略
            };

            KeyBindingRules.Load(saved);

            Assert.Equal(Key.I, KeyBindingRules.Get(InputActions.MoveForward));
            Assert.Equal(Key.Space, KeyBindingRules.Get(InputActions.Jump));
            Assert.Equal(Key.C, KeyBindingRules.Get(InputActions.Crouch));
        }

        [Fact]
        public void SnapshotIsIndependentCopy()
        {
            KeyBindingRules.ResetDefaults();
            IReadOnlyDictionary<string, Key> snapshot = KeyBindingRules.Snapshot();

            Assert.True(KeyBindingRules.TrySet(InputActions.Jump, Key.G, out _));
            Assert.Equal(Key.Space, snapshot[InputActions.Jump]);
            Assert.Equal(Key.G, KeyBindingRules.Get(InputActions.Jump));
        }

        [Theory]
        [InlineData(Key.W, "W")]
        [InlineData(Key.Space, "空格")]
        [InlineData(Key.Up, "↑")]
        [InlineData(Key.Enter, "回车")]
        [InlineData(Key.Escape, "Esc")]
        public void DescribeUsesReadableLabels(Key key, string expected)
        {
            Assert.Equal(expected, KeyBindingRules.Describe(key));
        }

        [Fact]
        public void ParseAndSerializeRoundTrip()
        {
            foreach (Key key in new[] { Key.W, Key.Space, Key.Up, Key.Key1, Key.F5 })
            {
                string text = KeyBindingRules.Serialize(key);
                Assert.Equal(key, KeyBindingRules.Parse(text));
            }

            Assert.Equal(Key.None, KeyBindingRules.Parse("not-a-key"));
            Assert.Equal(Key.None, KeyBindingRules.Parse(null));
        }
    }
}
