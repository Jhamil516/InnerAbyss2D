using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine.InputSystem;

namespace InnerAbyss2D.EditorTests
{
    /// <summary>
    /// The whole game can be played with either a keyboard/mouse or a gamepad: every gameplay action has a binding on
    /// both, and no two gameplay actions share the same gamepad control (the Synchrony and the power slots 1–3 had no
    /// gamepad binding until 2026-11-28, which made the Synchrony puzzles impossible on a gamepad).
    /// </summary>
    public sealed class InnerAbyssInputTests
    {
        private const string AssetPath = "Assets/_InnerAbyss2D/Input/InnerAbyss2D.inputactions";

        [Test]
        public void Input_EveryGameplayActionOnKeyboardAndGamepad_WithoutGamepadClashes()
        {
            var asset = AssetDatabase.LoadAssetAtPath<InputActionAsset>(AssetPath);
            Assert.That(asset, Is.Not.Null, "input actions asset");
            var map = asset.FindActionMap("Gameplay", true);
            var owners = new Dictionary<string, string>();
            var problems = new List<string>();
            foreach (var action in map.actions)
            {
                var paths = action.bindings.Where(b => !b.isComposite).Select(b => b.path ?? string.Empty).ToList();
                if (!paths.Any(p => p.StartsWith("<Keyboard>") || p.StartsWith("<Mouse>")))
                    problems.Add(action.name + ": no keyboard/mouse binding");
                var pad = paths.Where(p => p.StartsWith("<Gamepad>")).ToList();
                if (pad.Count == 0) problems.Add(action.name + ": no gamepad binding");
                foreach (var p in pad)
                {
                    if (owners.TryGetValue(p, out var other)) problems.Add($"{p} is used by {other} and {action.name}");
                    else owners[p] = action.name;
                }
            }
            Assert.That(problems, Is.Empty, string.Join("\n", problems));

            Assert.That(map.FindAction("Synchrony", true).bindings.Any(b => b.path == "<Gamepad>/leftShoulder"), "Synchrony on LB");
            Assert.That(map.FindAction("PowerSlot1", true).bindings.Any(b => b.path == "<Gamepad>/dpad/left"), "power 1 on d-pad left");
            Assert.That(map.FindAction("PowerSlot2", true).bindings.Any(b => b.path == "<Gamepad>/dpad/up"), "power 2 on d-pad up");
            Assert.That(map.FindAction("PowerSlot3", true).bindings.Any(b => b.path == "<Gamepad>/dpad/right"), "power 3 on d-pad right");

            // the menus (2026-11-30): A accepts and B goes back on a gamepad, Enter and Esc on the keyboard; the d-pad
            // and the left stick move
            var ui = asset.FindActionMap("UI", true);
            var submit = ui.FindAction("Submit", true).bindings.Select(b => b.path).ToList();
            var cancel = ui.FindAction("Cancel", true).bindings.Select(b => b.path).ToList();
            var navigate = ui.FindAction("Navigate", true).bindings.Select(b => b.path).ToList();
            CollectionAssert.Contains(submit, "<Gamepad>/buttonSouth", "A accepts");
            CollectionAssert.Contains(submit, "<Keyboard>/enter", "Enter accepts");
            CollectionAssert.Contains(cancel, "<Gamepad>/buttonEast", "B goes back");
            CollectionAssert.Contains(cancel, "<Keyboard>/escape", "Esc goes back");
            CollectionAssert.Contains(navigate, "<Gamepad>/dpad");
            CollectionAssert.Contains(navigate, "<Gamepad>/leftStick");
        }
    }
}
