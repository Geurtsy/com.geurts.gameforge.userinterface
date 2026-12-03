// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.IO;
using Geurts.GameForge.God;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Geurts.GameForge.UserInterface.Tests
{
    /// <summary>Checks sprite ownership, native control mapping and typed authoring without rendered inspection.</summary>
    public sealed class SpriteSkinTests
    {
        private UiTheme _theme;
        private Texture2D _texture;
        private Sprite _normal, _pressed, _disabled;
        private string _directory;
        private UiAppearanceService _appearance;
        private string _assetPath;

        /// <summary>Creates private artwork and a disposable appearance service with no live project state.</summary>
        [SetUp]
        public void SetUp()
        {
            _theme = ScriptableObject.CreateInstance<UiTheme>();
            _texture = new Texture2D(16, 16);
            _normal = Sprite.Create(_texture, new Rect(0, 0, 16, 16), Vector2.zero, 100, 0, SpriteMeshType.FullRect, new Vector4(2, 3, 4, 5));
            _pressed = Sprite.Create(_texture, new Rect(0, 0, 8, 8), Vector2.zero);
            _disabled = Sprite.Create(_texture, new Rect(8, 8, 8, 8), Vector2.zero);
            _directory = Path.Combine(Path.GetTempPath(), "ForgeSpriteSkin-" + Guid.NewGuid().ToString("N"));
            _appearance = new UiAppearanceService(_theme, new BrickSettingsStore(_directory));
        }

        /// <summary>Releases only fixture-owned resources and preference files.</summary>
        [TearDown]
        public void TearDown()
        {
            _appearance.Dispose();
            if (!string.IsNullOrEmpty(_assetPath)) AssetDatabase.DeleteAsset(_assetPath);
            UnityEngine.Object.DestroyImmediate(_theme);
            UnityEngine.Object.DestroyImmediate(_normal);
            UnityEngine.Object.DestroyImmediate(_pressed);
            UnityEngine.Object.DestroyImmediate(_disabled);
            UnityEngine.Object.DestroyImmediate(_texture);
            if (Directory.Exists(_directory)) Directory.Delete(_directory, true);
        }

        /// <summary>Exercises state precedence, inherited disable and restoration of custom inline image/slice values.</summary>
        [Test]
        public void StateFallbackAndRemovingSkinRestoreAuthoredStyles()
        {
            var root = new VisualElement(); var button = new Button(); root.Add(button);
            button.style.backgroundImage = new StyleBackground(_disabled);
            button.style.unitySliceLeft = 9;
            _theme.ConfigureSpriteSkin(new UiSpriteSkin(new UiSpriteStates(_normal, pressed: _pressed, disabled: _disabled)));
            using (_appearance.Attach(root))
            {
                Assert.That(button.style.backgroundImage.value.sprite, Is.SameAs(_normal));
                Assert.That(button.style.unitySliceLeft.value, Is.EqualTo(2));
                Assert.That(button.style.unityBackgroundImageTintColor.value, Is.EqualTo(Color.white));
                var states = _theme.SpriteSkin.Buttons;
                Assert.That(states.Resolve(true, true, true, true), Is.SameAs(_pressed));
                Assert.That(states.Resolve(true, false, true, true), Is.SameAs(_normal));
                root.SetEnabled(false); _appearance.Apply(root);
                Assert.That(button.style.backgroundImage.value.sprite, Is.SameAs(_disabled));
                _theme.ConfigureSpriteSkin(null);
                Assert.That(button.style.backgroundImage.value.sprite, Is.SameAs(_disabled));
                Assert.That(button.style.unitySliceLeft.value, Is.EqualTo(9));
            }
        }

        /// <summary>Checks native ScrollView parts in both orientations and excludes ordinary slider artwork.</summary>
        [Test]
        public void ScrollViewsMapBothOrientationsWithoutSkinningOrdinarySliders()
        {
            var root = new VisualElement(); var scroll = new ScrollView(ScrollViewMode.VerticalAndHorizontal); root.Add(scroll);
            var slider = new Slider(); root.Add(slider);
            _theme.ConfigureSpriteSkin(new UiSpriteSkin(new UiSpriteStates(_disabled),
                horizontalScrollbar: new UiScrollbarSprites(new UiSpriteStates(_normal), new UiSpriteStates(_pressed), new UiSpriteStates(_normal), new UiSpriteStates(_pressed)),
                verticalScrollbar: new UiScrollbarSprites(new UiSpriteStates(_disabled), new UiSpriteStates(_normal), new UiSpriteStates(_pressed), new UiSpriteStates(_disabled))));
            using (_appearance.Attach(root))
            {
                Assert.That(scroll.horizontalScroller.slider.Q(className: "unity-base-slider__tracker").style.backgroundImage.value.sprite, Is.SameAs(_normal));
                Assert.That(scroll.horizontalScroller.slider.Q(className: "unity-base-slider__dragger").style.backgroundImage.value.sprite, Is.SameAs(_pressed));
                Assert.That(scroll.verticalScroller.slider.Q(className: "unity-base-slider__tracker").style.backgroundImage.value.sprite, Is.SameAs(_disabled));
                Assert.That(scroll.verticalScroller.lowButton.style.backgroundImage.value.sprite, Is.SameAs(_pressed));
                Assert.That(scroll.verticalScroller.highButton.style.backgroundImage.value.sprite, Is.SameAs(_disabled));
                Assert.That(slider.Q(className: "unity-base-slider__dragger").style.backgroundImage.keyword, Is.EqualTo(StyleKeyword.Null));
            }
        }

        /// <summary>Uses the nearest scrollbar and restores nested styles when their subtree opts out.</summary>
        [Test]
        public void NestedScrollbarRestoresArtworkWhenItsAncestorOptsOut()
        {
            var outer = new ScrollView(ScrollViewMode.Vertical);
            var inner = new ScrollView(ScrollViewMode.Horizontal);
            var container = new VisualElement();
            outer.verticalScroller.hierarchy.Add(container);
            container.Add(inner);
            _theme.ConfigureSpriteSkin(new UiSpriteSkin(new UiSpriteStates(_disabled),
                horizontalScrollbar: new UiScrollbarSprites(new UiSpriteStates(_normal), null),
                verticalScrollbar: new UiScrollbarSprites(new UiSpriteStates(_pressed), null)));
            var outerTrack = outer.verticalScroller.slider.Q(className: "unity-base-slider__tracker");
            var innerTrack = inner.horizontalScroller.slider.Q(className: "unity-base-slider__tracker");

            using (_appearance.Attach(outer))
            {
                Assert.That(outerTrack.style.backgroundImage.value.sprite, Is.SameAs(_pressed));
                Assert.That(innerTrack.style.backgroundImage.value.sprite, Is.SameAs(_normal));
                container.AddToClassList("ggf-no-skin");
                _appearance.Apply(outer);
                Assert.That(innerTrack.style.backgroundImage.keyword, Is.EqualTo(StyleKeyword.Null));
                Assert.That(outerTrack.style.backgroundImage.value.sprite, Is.SameAs(_pressed));
                container.RemoveFromClassList("ggf-no-skin");
                _appearance.Apply(outer);
                Assert.That(innerTrack.style.backgroundImage.value.sprite, Is.SameAs(_normal));
            }
        }

        /// <summary>Verifies shared-theme changes, opt-out, dynamic descendants and colour preservation after disposal.</summary>
        [Test]
        public void SharedMenusAndDynamicControlsPreserveOptOutAndReleaseOwnership()
        {
            var root = new VisualElement(); var panel = new VisualElement(); panel.AddToClassList("ggf-panel"); root.Add(panel);
            var custom = new Button(); custom.AddToClassList("ggf-no-skin"); root.Add(custom);
            _theme.ConfigureSpriteSkin(new UiSpriteSkin(new UiSpriteStates(_normal), new UiSpriteStates(_pressed)));
            var attachment = _appearance.Attach(root);
            var button = new Button(); root.Add(button); _appearance.Apply(root);
            using (_appearance.Attach(new Button()))
            {
                Assert.That(panel.style.backgroundImage.value.sprite, Is.SameAs(_pressed));
                Assert.That(button.style.backgroundImage.value.sprite, Is.SameAs(_normal));
                Assert.That(custom.style.backgroundImage.keyword, Is.EqualTo(StyleKeyword.Null));
                Color controlColor = button.style.backgroundColor.value;
                attachment.Dispose();
                Assert.That(button.style.backgroundImage.keyword, Is.EqualTo(StyleKeyword.Null));
                Assert.That(button.style.backgroundColor.value, Is.EqualTo(controlColor));
                _theme.NotifyChanged();
                Assert.That(button.style.backgroundImage.keyword, Is.EqualTo(StyleKeyword.Null));
            }
        }

        /// <summary>Exercises the normal serialized Sprite property and Unity reload while retaining existing theme data.</summary>
        [Test]
        public void InspectorReferenceRoundTripRetainsSpritesAndExistingThemeIdentity()
        {
            string themeIdentity = _theme.ThemeId;
            using (var serialized = new SerializedObject(_theme))
            {
                var sprite = serialized.FindProperty("_spriteSkin").FindPropertyRelative("_buttons").FindPropertyRelative("_normal");
                Assert.That(sprite.propertyType, Is.EqualTo(SerializedPropertyType.ObjectReference));
                sprite.objectReferenceValue = _normal;
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }
            Assert.That(_theme.SpriteSkin.Buttons.Resolve(true, false, false, false), Is.SameAs(_normal));
            _assetPath = "Assets/DATA_UserInterface_SpriteSkinFixture" + Guid.NewGuid().ToString("N") + ".asset";
            AssetDatabase.CreateAsset(_theme, _assetPath);
            AssetDatabase.AddObjectToAsset(_texture, _theme);
            AssetDatabase.AddObjectToAsset(_normal, _theme);
            EditorUtility.SetDirty(_theme);
            AssetDatabase.SaveAssets();
            _appearance.Dispose();
            Resources.UnloadAsset(_theme);
            _theme = AssetDatabase.LoadAssetAtPath<UiTheme>(_assetPath);
            _normal = _theme.SpriteSkin.Buttons.Resolve(true, false, false, false);
            _texture = _normal.texture;
            Assert.That(_theme.SpriteSkin.Buttons.Resolve(true, false, false, false), Is.SameAs(_normal));
            Assert.That(_theme.ThemeId, Is.EqualTo(themeIdentity));
            Assert.That(_theme.ValidateConfiguration(), Is.Empty);
        }

    }
}
