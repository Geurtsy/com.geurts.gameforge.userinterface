// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Geurts.GameForge.God;
using Geurts.GameForge.God.Editor;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UIElements;

namespace Geurts.GameForge.UserInterface.Editor
{
    /// <summary>UI-owned optional bridge. Public review/commit operations are independent of Editor controls and the Settings assembly.</summary>
    public sealed class UiSettingsMenuAuthoring : IForgeSettingsMenuAuthoring
    {
        internal static Action<string> CommitCheckpoint = default;
        public int ApiVersion => 1;
        public Type HostType => typeof(UserInterfaceHost);
        public Type MenuType => typeof(MenuAsset);
        public Type AppearanceType => typeof(UiTheme);
        /// <summary>Returns the authored menu associated with the selected UI host without changing the host.</summary>
        /// <param name="host">Caller-supplied Component input selecting the host for this operation.</param>
        /// <returns>The ScriptableObject result of the operation described above; absence and failures retain this owner&apos;s documented contract.</returns>
        public ScriptableObject MenuFor(Component host) => (host as UserInterfaceHost)?.Menu;
        /// <summary>Returns the authored appearance referenced by the selected menu without changing the asset.</summary>
        /// <param name="menu">Caller-supplied ScriptableObject input selecting the menu for this operation.</param>
        /// <returns>The ScriptableObject result of the operation described above; absence and failures retain this owner&apos;s documented contract.</returns>
        public ScriptableObject AppearanceFor(ScriptableObject menu) => (menu as MenuAsset)?.Theme;
        /// <summary>Lists the existing authored menu controls eligible for a Settings connection without adding or rewiring controls.</summary>
        /// <param name="menu">Caller-supplied ScriptableObject input selecting the menu for this operation.</param>
        /// <returns>The IReadOnlyList&lt;ForgeSettingsMenuControl&gt; result of the operation described above; absence and failures retain this owner&apos;s documented contract.</returns>
        public IReadOnlyList<ForgeSettingsMenuControl> Controls(ScriptableObject menu) => menu is MenuAsset asset ? asset.Screens.Where(screen => screen != null)
            .SelectMany(screen => screen.Controls.Where(control => control != null && control.Kind == UI_CONTROL_KIND.BUTTON).Select(control => new ForgeSettingsMenuControl { Screen = screen, Name = control.ElementName, Label = screen.Title + " → " + (string.IsNullOrWhiteSpace(control.Caption) ? control.ElementName : control.Caption) })).ToArray() : Array.Empty<ForgeSettingsMenuControl>();

        /// <summary>Inspects the supplied configuration through the owner&apos;s shared rules without committing authoring changes.</summary>
        /// <param name="request">Explicit selected inputs and arguments for this operation; no implicit project-wide scope is added.</param>
        /// <returns>The ForgeSettingsMenuReview result of the operation described above; absence and failures retain this owner&apos;s documented contract.</returns>
        public ForgeSettingsMenuReview Inspect(ForgeSettingsMenuRequest request)
        {
            var review = new ForgeSettingsMenuReview();
            void Issue(string code, string message, string action, UnityEngine.Object context = null) => review.Issues.Add(new ForgeAuthoringIssue(code, message, action, context));
            var eligibility = ForgeSettingsAuthoring.MenuEligibility(out _); if (eligibility != null) review.Issues.Add(eligibility);
            if (request == null) { Issue("menu_missing", "Choose your menu connection.", "Select its host, menu and Settings button."); return review; }
            try
            {
                var host = request.Host as UserInterfaceHost; var menu = request.Menu as MenuAsset;
                if (host == null || EditorUtility.IsPersistent(host) || !host.gameObject.scene.IsValid()) Issue("host_missing", "Choose an existing UI host in a scene or open prefab stage.", "Select its actual instance.", host);
                if (menu == null || !AssetDatabase.Contains(menu) || host == null || host.Menu != menu) Issue("menu_mismatch", "The selected menu must be the saved menu used by this host.", "Select the host's existing menu.", menu);
                if (menu != null && !AssetDatabase.GetAssetPath(menu).StartsWith("Assets/_Project/", StringComparison.Ordinal)) Issue("menu_read_only", "This menu belongs to a package or another owner.", "Choose a first-party menu under Assets/_Project.", menu);
                if (request.Screen != null && !AssetDatabase.GetAssetPath(request.Screen).StartsWith("Assets/_Project/", StringComparison.Ordinal)) Issue("screen_read_only", "This screen belongs to another owner.", "Choose a first-party Settings entry.", request.Screen);
                if (!(request.Catalogue is IForgeSettingsCatalogue catalogue)) Issue("catalogue_missing", "Select the Auto Settings Menu catalogue.", "Choose the runtime catalogue from Settings.");
                else { var definitions = catalogue.DescribeSettings(); if (definitions.Select(definition => definition.Id).Distinct().Count() != definitions.Count) Issue("catalogue_duplicate", "This catalogue repeats a definition.", "Remove the repeated reference.", request.Catalogue); }
                if (request.Catalogue != null && !AssetDatabase.GetAssetPath(request.Catalogue).Contains("/Resources/", StringComparison.Ordinal)) Issue("catalogue_not_included", "This catalogue isn't included by the runtime Settings loader.", "Choose a saved catalogue in a Resources folder.", request.Catalogue);
                if (request.Appearance != null && !(request.Appearance is UiTheme)) Issue("appearance_incompatible", "Choose a UI Foundations theme.", "Select a compatible appearance asset.");
                bool retainedIdentity = host != null && host.GetComponent<UiSettingsConnection>()?.ScreenId == request.ScreenId;
                if ((!retainedIdentity && !Regex.IsMatch(request.ScreenId ?? "", "^[a-z0-9]+(?:_[a-z0-9]+)*$")) || string.IsNullOrWhiteSpace(request.ScreenId) || request.ScreenId == "appearance") Issue("menu_id_invalid", "Use a distinct lower_snake_case menu ID without doubled or trailing underscores.", "Keep Settings Demo separate from the Auto Settings Menu; retain existing saved IDs unchanged when reusing a connection.");
                if (menu != null && menu.Screens.Any(screen => screen != null && screen.Id == request.ScreenId)) Issue("menu_id_collision", "An authored screen already uses " + request.ScreenId + ".", "Choose a new Auto Settings Menu ID.", menu);
                if (host != null && host.GetComponents<UiSettingsConnection>().Length > 1) Issue("connection_duplicate", "This host has several Settings connections.", "Keep one real Settings connection before continuing.", host);
                var connection = host != null ? host.GetComponent<UiSettingsConnection>() : null;
                if (host != null && (!host.enabled || !host.gameObject.activeInHierarchy)) Issue("host_disabled", "The selected UI host is disabled.", "Enable its authored owner before connecting.", host);
                if (connection != null && !connection.enabled) Issue("connection_disabled", "The existing Settings connection is disabled.", "Enable it before reusing this connection.", connection);
                if (connection != null) review.Changes.Add("Use Settings connection: " + host.name + " / " + connection.ScreenId + ". Configure destination " + request.ScreenId + ".");
                else review.Changes.Add("Add UiSettingsConnection to: " + host?.name);
                var control = SelectedControl(request);
                var action = control?.GameAction ?? request.Action as UiAction;
                if (request.Screen != null)
                {
                    if (menu == null || !menu.Screens.Contains(request.Screen as ScreenAsset) || control == null || control.Kind != UI_CONTROL_KIND.BUTTON)
                        Issue("control_missing", "The selected Settings button is missing or belongs to another menu.", "Select the button again.");
                    else
                    {
                        bool direct = control.Action == UI_BUTTON_ACTION.OPEN_POPUP && control.TargetScreen == request.ScreenId;
                        bool invoke = control.Action == UI_BUTTON_ACTION.INVOKE_ACTION;
                        review.Changes.Add("Button " + control.ElementName + ": " + control.Action + " → " + control.TargetScreen + ".");
                        if (!direct && !invoke && !request.ReplaceSelectedRoute) Issue("menu_route_conflict", "This button has an existing navigation route.", "Review Replace Selected Route to connect the Auto Settings Menu.", request.Screen);
                    }
                }
                else if (action == null) Issue("action_missing", "Choose a Settings button or action.", "Select an existing menu entry.");
                var routes = Routes(request, action);
                foreach (var route in routes)
                    if (route.target is Component destination && destination.gameObject != host?.gameObject)
                        Issue("shared_navigation_conflict", "The selected action also navigates another UI host.", "Choose a dedicated action for this Settings entry; preserve the other host's route.", route.listener);
                foreach (var route in routes) review.Changes.Add("Persistent route: " + route.listener.name + " → " + route.target.name + "." + route.method);
                bool identicalCallback = routes.Count == 1 && routes[0].target == connection && routes[0].method == nameof(UiSettingsConnection.OpenSettings) && (control == null || control.Action == UI_BUTTON_ACTION.INVOKE_ACTION) && routes[0].listener.enabled && routes[0].listener.gameObject.activeInHierarchy && routes[0].listener.OnInvoke.GetPersistentListenerState(routes[0].index) != UnityEventCallState.Off;
                if (control != null && action != null && routes.Count > 0 && !identicalCallback && AssetDatabase.FindAssets("t:ScreenAsset", new[] { "Assets" }).Select(AssetDatabase.GUIDToAssetPath).Select(AssetDatabase.LoadAssetAtPath<ScreenAsset>).Where(screen => screen != null).Any(screen => screen.Controls.Any(other => other != null && other.GameAction == action && (screen != request.Screen || other.ElementName != request.ControlName))))
                    Issue("shared_action_conflict", "Another menu entry uses this action's existing navigation.", "Choose a dedicated Settings action before replacing its callbacks.", action);
                if (routes.Count > 0 && !identicalCallback && !request.ReplaceSelectedRoute) Issue("menu_route_conflict", "The selected action has competing or duplicate persistent navigation.", "Review Replace Selected Route; unrelated callbacks are preserved.", action);
                foreach (var listener in Listeners(request, action))
                    for (int i = 0; i < listener.OnInvoke.GetPersistentEventCount(); i++)
                        if (!routes.Any(route => route.listener == listener && route.index == i)) review.Changes.Add("Preserve callback: " + listener.OnInvoke.GetPersistentTarget(i)?.name + "." + listener.OnInvoke.GetPersistentMethodName(i));
                review.Changes.Add(identicalCallback ? "Reuse the single real Settings callback." : control != null ? "Route the selected button to " + request.ScreenId + "; preserve its unrelated action callbacks." : "Connect the action to one persistent Open Settings callback.");
                review.Changes.Add("Runtime and preview catalogue: " + request.Catalogue?.name);
                if (request.Appearance != null && menu != null && menu.Theme != request.Appearance) review.Changes.Add("Change this menu's theme reference to " + request.Appearance.name + ". Preserve the theme asset.");
                review.Changes.Add("Save only changed menu assets. Scene and prefab-stage edits remain dirty for their owner to save.");
                review.Fingerprint = Fingerprint(request);
            }
            catch (Exception error) { Issue("menu_invalid", error.Message, "Refresh the selected menu and review again."); }
            return review;
        }
        /// <summary>Revalidates the supplied review and applies only its explicitly selected authoring changes through the shared Undo boundary.</summary>
        /// <param name="request">Explicit selected inputs and arguments for this operation; no implicit project-wide scope is added.</param>
        /// <param name="review">Previously inspected changes and fingerprint, checked again before any commit.</param>
        /// <returns>The ForgeAuthoringResult result of the operation described above; absence and failures retain this owner&apos;s documented contract.</returns>
        public ForgeAuthoringResult Commit(ForgeSettingsMenuRequest request, ForgeSettingsMenuReview review)
        {
            var result = new ForgeAuthoringResult(); var fresh = Inspect(request); result.Issues.AddRange(fresh.Issues);
            if (!fresh.CanCommit) return result;
            if (review == null || fresh.Fingerprint != review.Fingerprint) { result.Issues.Add(new ForgeAuthoringIssue("review_stale", "The host, menu, callbacks or configuration changed.", "Review the current connection again.")); return result; }
            Undo.IncrementCurrentGroup(); int group = Undo.GetCurrentGroup(); Undo.SetCurrentGroupName("Connect Auto Settings Menu");
            var before = new Dictionary<string, byte[]>(); var saved = new Dictionary<string, byte[]>(); var unsaved = new Dictionary<string, (UnityEngine.Object asset, string json)>();
            foreach (var asset in new UnityEngine.Object[] { request.Menu, request.Screen }.Where(value => value != null))
            { string path = AssetDatabase.GetAssetPath(asset); if (File.Exists(path)) before[path] = File.ReadAllBytes(path); if (EditorUtility.IsDirty(asset)) unsaved[path] = (asset, EditorJsonUtility.ToJson(asset)); }
            try
            {
                var host = (UserInterfaceHost)request.Host; var menu = (MenuAsset)request.Menu; var control = SelectedControl(request); var action = control?.GameAction ?? request.Action as UiAction;
                var connection = host.GetComponent<UiSettingsConnection>();
                if (connection == null) { connection = Undo.AddComponent<UiSettingsConnection>(host.gameObject); result.Created.Add(connection); }
                if (connection.ScreenId != request.ScreenId || connection.Catalogue != request.Catalogue)
                { Undo.RecordObject(connection, "Configure Auto Settings Menu"); connection.Configure(request.ScreenId, request.Catalogue); Record(connection); result.Changed.Add(connection); }
                else result.Reused.Add(connection);
                var routes = Routes(request, action);
                bool reuseCallback = routes.Count == 1 && routes[0].target == connection && routes[0].method == nameof(UiSettingsConnection.OpenSettings) && (control == null || control.Action == UI_BUTTON_ACTION.INVOKE_ACTION);
                if (!reuseCallback)
                {
                    foreach (var routesByListener in routes.GroupBy(route => route.listener))
                    {
                        Undo.RecordObject(routesByListener.Key, "Replace selected Settings route");
                        foreach (var route in routesByListener.OrderByDescending(route => route.index)) UnityEventTools.RemovePersistentListener(route.listener.OnInvoke, route.index);
                        Record(routesByListener.Key); result.Changed.Add(routesByListener.Key);
                    }
                    if (control != null)
                    {
                        if (control.Action != UI_BUTTON_ACTION.OPEN_POPUP || control.TargetScreen != request.ScreenId)
                        { Undo.RecordObject(request.Screen, "Connect selected Settings button"); control.Action = UI_BUTTON_ACTION.OPEN_POPUP; control.TargetScreen = request.ScreenId; EditorUtility.SetDirty(request.Screen); result.Changed.Add(request.Screen); }
                        else result.Reused.Add(request.Screen);
                    }
                    else
                    {
                        var listener = Listeners(request, action).FirstOrDefault(item => item.gameObject == host.gameObject);
                        if (listener == null) { listener = Undo.AddComponent<UiActionListener>(host.gameObject); listener.Configure(action); result.Created.Add(listener); }
                        Undo.RecordObject(listener, "Connect Settings action"); UnityEventTools.AddPersistentListener(listener.OnInvoke, connection.OpenSettings); Record(listener); result.Changed.Add(listener);
                    }
                }
                if (request.Appearance is UiTheme theme && menu.Theme != theme) { Undo.RecordObject(menu, "Select menu appearance"); menu.ConfigureTheme(theme); EditorUtility.SetDirty(menu); result.Changed.Add(menu); }
                foreach (var asset in result.Changed.Where(EditorUtility.IsPersistent).Distinct())
                { AssetDatabase.SaveAssetIfDirty(asset); string path = AssetDatabase.GetAssetPath(asset); saved[path] = File.ReadAllBytes(path); CommitCheckpoint?.Invoke("saved_asset"); }
                Undo.CollapseUndoOperations(group); return result;
            }
            catch (Exception error)
            {
                try { Undo.RevertAllDownToGroup(group); } catch (Exception cleanup) { result.Issues.Add(new ForgeAuthoringIssue("cleanup_failed", cleanup.Message, "Inspect the affected connection before retrying.")); }
                foreach (var pair in saved)
                {
                    try
                    {
                        if (!File.Exists(pair.Key) || !File.ReadAllBytes(pair.Key).SequenceEqual(pair.Value)) throw new IOException("The asset changed outside this operation: " + pair.Key);
                        File.WriteAllBytes(pair.Key, before[pair.Key]); AssetDatabase.ImportAsset(pair.Key, ImportAssetOptions.ForceUpdate);
                        if (unsaved.TryGetValue(pair.Key, out var original)) { EditorJsonUtility.FromJsonOverwrite(original.json, original.asset); EditorUtility.SetDirty(original.asset); }
                    }
                    catch (Exception cleanup) { result.Issues.Add(new ForgeAuthoringIssue("cleanup_failed", cleanup.Message, "Review this existing asset before retrying.")); }
                }
                result.Created.Clear(); result.Changed.Clear(); result.Issues.Add(new ForgeAuthoringIssue("menu_commit_failed", error.Message, "Correct the setup and review again.")); return result;
            }
        }
        /// <summary>Resolves the exact authored control selected for Settings menu wiring.</summary>
        /// <param name="request">The selected Settings route and its authoring context.</param>
        /// <returns>The matching control or null when absent.</returns>
        private static UiControlBinding SelectedControl(ForgeSettingsMenuRequest request) => (request.Screen as ScreenAsset)?.Controls.SingleOrDefault(control => control != null && control.ElementName == request.ControlName);
        /// <summary>Finds scene listeners already assigned to the selected UI action.</summary>
        /// <param name="request">The selected Settings route and its authoring context.</param>
        /// <param name="action">The authored action whose scene route is inspected.</param>
        /// <returns>The matching listeners from the request&#x27;s owner scene.</returns>
        private static UiActionListener[] Listeners(ForgeSettingsMenuRequest request, UiAction action) => request.Host != null && action != null && request.Host.gameObject.scene.IsValid() ? request.Host.gameObject.scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<UiActionListener>(true)).Where(listener => listener.Action == action).ToArray() : Array.Empty<UiActionListener>();
        /// <summary>Collects the concrete persistent scene callback routes for an authored UI action.</summary>
        /// <param name="request">The selected Settings route and its authoring context.</param>
        /// <param name="action">The authored action whose scene route is inspected.</param>
        /// <returns>The listener, callback index, target and method of each route.</returns>
        private static List<(UiActionListener listener, int index, UnityEngine.Object target, string method)> Routes(ForgeSettingsMenuRequest request, UiAction action)
        {
            var routes = new List<(UiActionListener, int, UnityEngine.Object, string)>();
            foreach (var listener in Listeners(request, action))
            {
                for (int i = 0; i < listener.OnInvoke.GetPersistentEventCount(); i++)
                {
                    var target = listener.OnInvoke.GetPersistentTarget(i); string method = listener.OnInvoke.GetPersistentMethodName(i);
                    if ((target is UiSettingsConnection && method == nameof(UiSettingsConnection.OpenSettings)) || (target is UserInterfaceHost && new[] { "Open", "OpenPopup", "OpenSettings", "OpenAppearance", "Back", "Close", "Resume", "ReturnToMain" }.Contains(method))) routes.Add((listener, i, target, method));
                }
            }
            return routes;
        }
        /// <summary>Captures the source state used to detect changes since Settings route review.</summary>
        /// <param name="request">The selected Settings route and its authoring context.</param>
        /// <returns>The current review fingerprint for this request.</returns>
        private static string Fingerprint(ForgeSettingsMenuRequest request)
        {
            var data = new StringBuilder(request.ControlName + "|" + request.ScreenId + "|" + request.ReplaceSelectedRoute);
            var action = SelectedControl(request)?.GameAction ?? request.Action as UiAction;
            var objects = new UnityEngine.Object[] { request.Host, request.Menu, request.Screen, request.Action, request.Catalogue, request.Appearance }.Concat(Listeners(request, action)).Concat(request.Host != null ? request.Host.GetComponents<UiSettingsConnection>() : Array.Empty<UiSettingsConnection>());
            foreach (var obj in objects)
            {
                data.Append('|').Append(obj == null ? "null" : GlobalObjectId.GetGlobalObjectIdSlow(obj) + ":" + obj.GetEntityId() + ":" + EditorJsonUtility.ToJson(obj));
                string path = AssetDatabase.GetAssetPath(obj); if (File.Exists(path)) data.Append('|').Append(Convert.ToBase64String(File.ReadAllBytes(path)));
            }
            using (var hash = SHA256.Create()) return Convert.ToBase64String(hash.ComputeHash(Encoding.UTF8.GetBytes(data.ToString())));
        }
        /// <summary>Records the component, prefab overrides and owning scene after an explicit change.</summary>
        /// <param name="component">The affected scene or prefab component.</param>
        private static void Record(Component component)
        { EditorUtility.SetDirty(component); if (PrefabUtility.IsPartOfPrefabInstance(component)) PrefabUtility.RecordPrefabInstancePropertyModifications(component); EditorSceneManager.MarkSceneDirty(component.gameObject.scene); }
        /// <summary>Creates an isolated Settings presentation using the supplied service, selection and appearance; the caller disposes its owned view.</summary>
        /// <param name="service">Existing registered service used by this view; creating the view does not enable its owner.</param>
        /// <param name="selection">Caller-supplied IReadOnlyList&lt;string&gt; input selecting the selection for this operation.</param>
        /// <param name="appearance">Caller-supplied ScriptableObject input selecting the appearance for this operation.</param>
        /// <returns>The IForgeSettingsPreviewView result of the operation described above; absence and failures retain this owner&apos;s documented contract.</returns>
        public IForgeSettingsPreviewView CreatePreview(IForgeSettingsService service, IReadOnlyList<string> selection, ScriptableObject appearance)
        {
            var eligibility = ForgeSettingsAuthoring.MenuEligibility(out _); if (eligibility != null) throw new InvalidOperationException(eligibility.ToString());
            return new PreviewView(service, selection, appearance as UiTheme);
        }
        /// <summary>Owns an isolated settings preview, its navigator and optional appearance resources.</summary>
        private sealed class PreviewView : IForgeSettingsPreviewView
        {
            public VisualElement Root { get; } = new VisualElement();
            private readonly ScreenNavigator _navigator;
            private readonly UiSettingsScreen _screen;
            private readonly UiAppearanceService _appearance;
            /// <summary>Creates the contained preview for the selected settings and optional theme.</summary>
            /// <param name="service">The Settings capability used by the isolated preview.</param>
            /// <param name="selection">The selected Settings identities shown in the preview.</param>
            /// <param name="theme">The optional authored theme shared with the preview.</param>
            public PreviewView(IForgeSettingsService service, IReadOnlyList<string> selection, UiTheme theme)
            {
                Root.style.flexGrow = 1; Root.style.minHeight = 420;
                _navigator = new ScreenNavigator(Root);
                try { if (theme != null) _appearance = UiAppearanceService.CreatePreview(theme); _screen = new UiSettingsScreen(_navigator, service, "auto_settings_preview", _appearance, selection, true); _screen.Open(); }
                catch { _screen?.Dispose(); _navigator.Dispose(); _appearance?.Dispose(); throw; }
            }
            /// <summary>Disposes the preview screen, navigator and appearance before removing the preview root.</summary>
            public void Dispose() { _screen.Dispose(); _navigator.Dispose(); _appearance?.Dispose(); Root.RemoveFromHierarchy(); }
        }
    }
}
