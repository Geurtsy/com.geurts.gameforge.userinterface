// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections;
using System.IO;
using Geurts.GameForge.God;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace Geurts.GameForge.UserInterface.Tests
{
    /// <summary>Checks native panel pointer/focus state and automatic enabled-state refresh without physical input or visual inspection.</summary>
    public sealed class SpriteSkinInteractionTests
    {
        /// <summary>Exercises actual panel event propagation, dynamic descendants and callback/scheduler cleanup.</summary>
        [UnityTest]
        public IEnumerator PointerStatesAndEnabledRefreshReleaseWithTheAttachment()
        {
            var panel = ScriptableObject.CreateInstance<PanelSettings>();
#if UNITY_EDITOR
            panel.themeStyleSheet = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>("Packages/com.geurts.gameforge.userinterface/Runtime/Templates/RuntimeTheme.tss");
#endif
            var theme = ScriptableObject.CreateInstance<UiTheme>();
            var texture = new Texture2D(16, 16);
            var normal = Sprite.Create(texture, new Rect(0, 0, 8, 8), Vector2.zero);
            var pressed = Sprite.Create(texture, new Rect(8, 8, 8, 8), Vector2.zero);
            var disabled = Sprite.Create(texture, new Rect(8, 0, 8, 8), Vector2.zero);
            var directory = Path.Combine(Path.GetTempPath(), "ForgeSpriteEvents-" + Guid.NewGuid().ToString("N"));
            var appearance = new UiAppearanceService(theme, new BrickSettingsStore(directory));
            var owner = new GameObject("UI_UserInterface_SpriteEventFixture");
            IDisposable attachment = null;
            try
            {
                var renderer = owner.AddComponent<PanelRenderer>(); renderer.panelSettings = panel;
                VisualElement surface = null;
                renderer.RegisterUIReloadCallback((PanelRenderer source, VisualElement tree, int version) => surface = tree);
                yield return null; yield return null;
                Assert.That(surface, Is.Not.Null);
                var root = new VisualElement(); var button = new Button(); root.Add(button); surface.Add(root);
                root.style.width = 800; root.style.height = 600;
                button.style.marginLeft = 100; button.style.marginTop = 100; button.style.width = 200; button.style.height = 40;
                yield return null;
                Assert.That(root.panel, Is.Not.Null);
                theme.ConfigureSpriteSkin(new UiSpriteSkin(new UiSpriteStates(normal, pressed: pressed, focused: disabled, disabled: disabled)));
                attachment = appearance.Attach(root);
                using (var change = PointerDownEvent.GetPooled(new Event { type = EventType.MouseDown, button = 0 }))
                { change.target = button; button.SendEvent(change); }
                Assert.That(button.style.backgroundImage.value.sprite, Is.SameAs(pressed));
                using (var change = PointerUpEvent.GetPooled(new Event { type = EventType.MouseUp, button = 0 }))
                { change.target = button; button.SendEvent(change); }
                button.Focus();
                yield return new WaitForSecondsRealtime(0.2f);
                Assert.That(root.panel.focusController.focusedElement, Is.SameAs(button));
                Assert.That(button.style.backgroundImage.value.sprite, Is.SameAs(disabled));
                using (var change = KeyDownEvent.GetPooled(new Event { type = EventType.KeyDown, keyCode = KeyCode.Space }))
                { change.target = button; button.SendEvent(change); }
                Assert.That(button.style.backgroundImage.value.sprite, Is.SameAs(pressed));
                using (var change = KeyUpEvent.GetPooled(new Event { type = EventType.KeyUp, keyCode = KeyCode.Space }))
                { change.target = button; button.SendEvent(change); }
                Assert.That(button.style.backgroundImage.value.sprite, Is.SameAs(disabled));
                root.SetEnabled(false);
                yield return new WaitForSecondsRealtime(0.2f);
                Assert.That(button.style.backgroundImage.value.sprite, Is.SameAs(disabled));
                root.SetEnabled(true);
                var dynamicButton = new Button(); root.Add(dynamicButton);
                yield return new WaitForSecondsRealtime(0.2f);
                Assert.That(dynamicButton.style.backgroundImage.value.sprite, Is.SameAs(normal));
                attachment.Dispose(); attachment = null;
                Assert.That(button.style.backgroundImage.keyword, Is.EqualTo(StyleKeyword.Null));
                root.SetEnabled(false);
                yield return new WaitForSecondsRealtime(0.2f);
                Assert.That(button.style.backgroundImage.keyword, Is.EqualTo(StyleKeyword.Null));
                Assert.That(dynamicButton.style.backgroundImage.keyword, Is.EqualTo(StyleKeyword.Null));
            }
            finally
            {
                attachment?.Dispose(); appearance.Dispose();
                foreach (var value in new UnityEngine.Object[] { owner, panel, theme, normal, pressed, disabled, texture })
                    if (value) UnityEngine.Object.DestroyImmediate(value);
                if (Directory.Exists(directory)) Directory.Delete(directory, true);
            }
        }
    }
}
