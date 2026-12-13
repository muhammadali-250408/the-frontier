using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine.InputSystem;

namespace Frontier.Player.Tests
{
    /// <summary>Checks the shared input actions asset has what the controller reads.</summary>
    public class PlayerInputActionsTests
    {
        static InputActionAsset LoadAsset()
        {
            var asset = AssetDatabase.LoadAssetAtPath<InputActionAsset>(PlayerInputReader.DefaultAssetPath);
            Assert.That(asset, Is.Not.Null, $"No InputActionAsset at {PlayerInputReader.DefaultAssetPath}");
            return asset;
        }

        static string[] Paths(InputAction action) => action.bindings.Select(b => b.path).ToArray();

        [Test]
        public void PlayerMapHasEveryAction()
        {
            var map = LoadAsset().FindActionMap(PlayerInputReader.MapName);
            Assert.That(map, Is.Not.Null);
            foreach (var name in PlayerInputReader.Actions.All)
                Assert.That(map.FindAction(name), Is.Not.Null, $"Missing action {name}");
        }

        [Test]
        public void MoveIsBoundToWasd()
        {
            var move = LoadAsset().FindAction($"{PlayerInputReader.MapName}/{PlayerInputReader.Actions.Move}", true);
            Assert.That(Paths(move), Is.SupersetOf(new[] { "<Keyboard>/w", "<Keyboard>/a", "<Keyboard>/s", "<Keyboard>/d" }));
        }

        [Test]
        public void LookIsBoundToMouseDelta()
        {
            var look = LoadAsset().FindAction($"{PlayerInputReader.MapName}/{PlayerInputReader.Actions.Look}", true);
            Assert.That(Paths(look), Does.Contain("<Mouse>/delta"));
            Assert.That(look.type, Is.EqualTo(InputActionType.PassThrough));
        }

        [Test]
        public void ReaderWorksOnACopyAndReadsIdleInput()
        {
            var source = LoadAsset();
            using (var reader = new PlayerInputReader(source))
            {
                var frame = reader.Read();
                Assert.That(frame.Move, Is.EqualTo(UnityEngine.Vector2.zero));
                Assert.That(frame.JumpPressed, Is.False);
            }
            Assert.That(source.enabled, Is.False, "The shared asset must never be enabled by a reader");
        }
    }
}
