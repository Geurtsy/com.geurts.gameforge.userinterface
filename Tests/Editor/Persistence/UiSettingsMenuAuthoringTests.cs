// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.IO;
using System.Linq;
using Geurts.GameForge.God;
using Geurts.GameForge.God.Editor;
using Geurts.GameForge.UserInterface.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Geurts.GameForge.UserInterface.Tests
{
    /// <summary>Exercises Ui Settings Menu Authoring behavior with isolated inputs and owned fixture cleanup.</summary>
    public sealed class UiSettingsMenuAuthoringTests
    {
        private string _folder;
        private Scene _scene;
        private GameObject _owner;
        private UserInterfaceHost _host;
        private MenuAsset _menu;
        private ScreenAsset _screen;
        private UiAction _action;
        private UiActionListener _listener;
        private ForgeSettingsMenuRequest _request;
        private readonly UiSettingsMenuAuthoring _api = new UiSettingsMenuAuthoring();
        /// <summary>Creates isolated fixture inputs and captures state needed for restoration after this test.</summary>
        [SetUp] public void Setup()
        {
            var eligibility = ForgeSettingsAuthoring.MenuEligibility(out _);
            if (eligibility != null) Assert.Ignore("Cooperating Settings fixture required: " + eligibility);
            _folder = "Assets/_Project/UI/settings_menu_" + Guid.NewGuid().ToString("N");
            AssetDatabase.CreateFolder("Assets/_Project/UI", Path.GetFileName(_folder)); AssetDatabase.CreateFolder(_folder, "Resources");
            _scene = EditorSceneManager.NewPreviewScene(); _owner = new GameObject("settings_menu_host"); SceneManager.MoveGameObjectToScene(_owner, _scene);
            _host = _owner.AddComponent<UserInterfaceHost>();
            _action = Asset<UiAction>("action"); _screen = Asset<ScreenAsset>("main");
            _screen.Configure("main", null, null, "settings", false, new[] { new UiButtonBinding { ElementName = "settings", Caption = "Settings", Action = UI_BUTTON_ACTION.INVOKE_ACTION, GameAction = _action } });
            _menu = Asset<MenuAsset>("menu"); _menu.Configure(null, new[] { _screen }, "main"); _host.Configure(_menu);
            _listener = _owner.AddComponent<UiActionListener>(); _listener.Configure(_action);
            _request = new ForgeSettingsMenuRequest { Host = _host, Menu = _menu, Screen = _screen, ControlName = "settings", Catalogue = Asset<UiSettingsTestCatalogue>("Resources/catalogue") };
        }
        /// <summary>Creates a typed asset under the fixture&#x27;s owned authoring folder.</summary>
        /// <typeparam name="T">The fixture object or callback value type selected by the test.</typeparam>
        /// <param name="name">The name used to find or create the specific fixture item.</param>
        /// <returns>The saved test asset.</returns>
        private T Asset<T>(string name) where T : ScriptableObject
        { var value = ScriptableObject.CreateInstance<T>(); AssetDatabase.CreateAsset(value, _folder + "/" + name + ".asset"); return value; }
        /// <summary>Restores the fixture's prior state and disposes only resources created by this test.</summary>
        [TearDown] public void Teardown()
        { typeof(UiSettingsMenuAuthoring).GetField("CommitCheckpoint", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).SetValue(null, null); if (_scene.IsValid()) EditorSceneManager.ClosePreviewScene(_scene); if (!string.IsNullOrEmpty(_folder) && AssetDatabase.IsValidFolder(_folder)) AssetDatabase.DeleteAsset(_folder); Undo.ClearAll(); }
        /// <summary>Reviews the current Settings menu request and requires successful admission.</summary>
        /// <returns>The review used by the explicit commit tests.</returns>
        private ForgeSettingsMenuReview Review()
        { var result = _api.Inspect(_request); Assert.That(result.CanCommit, Is.True, string.Join("\n", result.Issues)); return result; }
        /// <summary>Rejects ambiguous new screen identities without changing the component's retained identity or catalogue.</summary>
        /// <param name="identity">The invalid proposed identity checked through the public connection API.</param>
        [TestCase("game__settings")] [TestCase("game_")] [TestCase("_game")] [TestCase("game-settings")] [TestCase("Game_Settings")]
        public void NewSettingsConnectionIdentityRequiresSingleSnakeCaseSeparators(string identity)
        {
            var connection = _owner.AddComponent<UiSettingsConnection>();
            _request.ScreenId = identity;
            Assert.That(_api.Inspect(_request).Issues.Any(issue => issue.Code == "menu_id_invalid"), Is.True);
            Assert.Throws<ArgumentException>(() => connection.Configure(identity, _request.Catalogue));
            Assert.That(connection.ScreenId, Is.EqualTo("game_settings")); Assert.That(connection.Catalogue, Is.Null);
        }
        /// <summary>Retains an existing serialized legacy identity unchanged while allowing an explicit supported new identity.</summary>
        [Test] public void ExistingLegacySettingsIdentityIsRetainedWithoutAutomaticRename()
        {
            var connection = _owner.AddComponent<UiSettingsConnection>(); var serialized = new SerializedObject(connection);
            serialized.FindProperty("_screenId").stringValue = "legacy-menu"; serialized.ApplyModifiedPropertiesWithoutUndo();
            Assert.DoesNotThrow(() => connection.Configure("legacy-menu", _request.Catalogue));
            Assert.That(connection.ScreenId, Is.EqualTo("legacy-menu"));
            connection.Configure("current_menu", _request.Catalogue); Assert.That(connection.ScreenId, Is.EqualTo("current_menu"));
        }
        /// <summary>Connects an existing persistent scene callback for legacy-route preservation tests.</summary>
        /// <param name="host">The fixture menu host used by the existing route.</param>
        private void AddLegacyRoute(UserInterfaceHost host)
        {
            UnityEventTools.AddPersistentListener(_listener.OnInvoke, host.Reconnect);
            using (var serialized = new SerializedObject(_listener))
            {
                var calls = serialized.FindProperty("_onInvoke.m_PersistentCalls.m_Calls");
                calls.GetArrayElementAtIndex(calls.arraySize - 1).FindPropertyRelative("m_MethodName").stringValue = "OpenSettings";
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }
        }
        /// <summary>Asserts routes Conflict Review Preserves Unrelated Callbacks And Exact Repeat Is No Op using isolated fixture state.</summary>
        [Test] public void RoutesConflictReviewPreservesUnrelatedCallbacksAndExactRepeatIsNoOp()
        {
            AddLegacyRoute(_host);
            UnityEventTools.AddPersistentListener(_listener.OnInvoke, _host.Reconnect);
            Assert.That(_api.Inspect(_request).Issues.Any(issue => issue.Code == "menu_route_conflict"), Is.True);
            _request.ReplaceSelectedRoute = true;
            var result = _api.Commit(_request, Review()); Assert.That(result.Succeeded, Is.True, string.Join("\n", result.Issues));
            Assert.That(_owner.GetComponents<UiSettingsConnection>().Length, Is.EqualTo(1));
            Assert.That(_screen.Controls.Single().Action, Is.EqualTo(UI_BUTTON_ACTION.OPEN_POPUP)); Assert.That(_screen.Controls.Single().TargetScreen, Is.EqualTo("auto_settings_menu"));
            Assert.That(_screen.Controls.Single().GameAction, Is.SameAs(_action));
            Assert.That(_listener.OnInvoke.GetPersistentEventCount(), Is.EqualTo(1)); Assert.That(_listener.OnInvoke.GetPersistentMethodName(0), Is.EqualTo(nameof(UserInterfaceHost.Reconnect)));
            var repeat = _api.Commit(_request, Review()); Assert.That(repeat.Created, Is.Empty); Assert.That(repeat.Changed, Is.Empty);
            Undo.PerformUndo(); Assert.That(_owner.GetComponent<UiSettingsConnection>(), Is.Null); Assert.That(_listener.OnInvoke.GetPersistentEventCount(), Is.EqualTo(2));
            Assert.That(_screen.Controls.Single().Action, Is.EqualTo(UI_BUTTON_ACTION.INVOKE_ACTION));
        }
        /// <summary>Asserts changed Persistent Callback Makes Review Stale Without Mutation using isolated fixture state.</summary>
        [Test] public void ChangedPersistentCallbackMakesReviewStaleWithoutMutation()
        {
            var review = Review(); UnityEventTools.AddPersistentListener(_listener.OnInvoke, _host.Reconnect);
            var result = _api.Commit(_request, review); Assert.That(result.Succeeded, Is.False); Assert.That(result.Issues.Any(issue => issue.Code == "review_stale"), Is.True);
            Assert.That(_owner.GetComponent<UiSettingsConnection>(), Is.Null); Assert.That(_screen.Controls.Single().Action, Is.EqualTo(UI_BUTTON_ACTION.INVOKE_ACTION));
        }
        /// <summary>Asserts action Only Connection Survives Prefab And Asset Reload Exactly Once using isolated fixture state.</summary>
        [Test] public void ActionOnlyConnectionSurvivesPrefabAndAssetReloadExactlyOnce()
        {
            _request.Screen = null; _request.ControlName = null; _request.Action = _action;
            Assert.That(_api.Commit(_request, Review()).Succeeded, Is.True);
            var repeat = _api.Commit(_request, Review()); Assert.That(repeat.Created, Is.Empty); Assert.That(repeat.Changed, Is.Empty);
            string path = _folder + "/menu_host.prefab"; PrefabUtility.SaveAsPrefabAsset(_owner, path); AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path); var connection = prefab.GetComponent<UiSettingsConnection>();
            Assert.That(connection.Catalogue, Is.SameAs(_request.Catalogue)); Assert.That(connection.ScreenId, Is.EqualTo("auto_settings_menu"));
            var listener = prefab.GetComponent<UiActionListener>(); Assert.That(listener.OnInvoke.GetPersistentEventCount(), Is.EqualTo(1));
            Assert.That(listener.OnInvoke.GetPersistentTarget(0), Is.SameAs(connection)); Assert.That(listener.OnInvoke.GetPersistentMethodName(0), Is.EqualTo(nameof(UiSettingsConnection.OpenSettings)));
        }
        /// <summary>Asserts another Hosts Navigation Is Never Removed By Selected Route Replacement using isolated fixture state.</summary>
        [Test] public void AnotherHostsNavigationIsNeverRemovedBySelectedRouteReplacement()
        {
            var other = new GameObject("other_host"); other.transform.SetParent(_owner.transform); var host = other.AddComponent<UserInterfaceHost>();
            AddLegacyRoute(host); _request.ReplaceSelectedRoute = true;
            Assert.That(_api.Inspect(_request).Issues.Any(issue => issue.Code == "shared_navigation_conflict"), Is.True);
            Assert.That(_api.Commit(_request, _api.Inspect(_request)).Succeeded, Is.False); Assert.That(_listener.OnInvoke.GetPersistentEventCount(), Is.EqualTo(1));
        }
        /// <summary>Asserts disabled Connection And Catalogue Outside Resources Are Actionable using isolated fixture state.</summary>
        [Test] public void DisabledConnectionAndCatalogueOutsideResourcesAreActionable()
        {
            var connection = _owner.AddComponent<UiSettingsConnection>(); connection.enabled = false;
            _request.Catalogue = Asset<UiSettingsTestCatalogue>("not_included"); var review = _api.Inspect(_request);
            Assert.That(review.Issues.Any(issue => issue.Code == "connection_disabled"), Is.True); Assert.That(review.Issues.Any(issue => issue.Code == "catalogue_not_included"), Is.True);
        }
        /// <summary>Asserts saved Asset Failure Restores Exact Bytes And Existing Callbacks using isolated fixture state.</summary>
        [Test] public void SavedAssetFailureRestoresExactBytesAndExistingCallbacks()
        {
            EditorUtility.SetDirty(_screen); AssetDatabase.SaveAssetIfDirty(_screen); var path = AssetDatabase.GetAssetPath(_screen); var before = File.ReadAllBytes(path);
            UnityEventTools.AddPersistentListener(_listener.OnInvoke, _host.Reconnect);
            typeof(UiSettingsMenuAuthoring).GetField("CommitCheckpoint", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).SetValue(null, (Action<string>)(_ => throw new InvalidOperationException("Injected after save")));
            var result = _api.Commit(_request, Review()); Assert.That(result.Succeeded, Is.False); Assert.That(File.ReadAllBytes(path), Is.EqualTo(before));
            Assert.That(_owner.GetComponent<UiSettingsConnection>(), Is.Null); Assert.That(_listener.OnInvoke.GetPersistentEventCount(), Is.EqualTo(1)); Assert.That(_screen.Controls.Single().Action, Is.EqualTo(UI_BUTTON_ACTION.INVOKE_ACTION));
        }
    }
}
