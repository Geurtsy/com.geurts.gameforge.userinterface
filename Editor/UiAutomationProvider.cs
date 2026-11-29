// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections.Generic;
using System.Linq;
using Geurts.GameForge.God;
using Geurts.GameForge.God.Editor;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;
namespace Geurts.GameForge.UserInterface.Editor
{
    /// <summary>Installed owner automation over existing source rules and explicit authoring services.</summary>
    public sealed class UiAutomationProvider : ForgeAutomationProvider
    {
        public override string OwnerPackageId => UserInterfaceBrick.PackageId;
        /// <summary>Reads source rules without creating views or reading runtime value channels.</summary>
        /// <param name="targets">Caller-supplied IEnumerable&lt;Object&gt; input selecting the targets for this operation.</param>
        /// <returns>The IEnumerable&lt;ForgeAuthoringObjectResult&gt; result of the operation described above; absence and failures retain this owner&apos;s documented contract.</returns>
        public override IEnumerable<ForgeAuthoringObjectResult> Inspect(IEnumerable<Object> targets)
        {
            foreach (var value in ForgeAutomationUtility.Targets<UiAuthoringAsset>(targets)) { yield return Owned(UiAuthoringRules.Source(value)); yield return Owned(UiAuthoringRules.OperationEvidence(value)); }
            var components = ForgeAutomationUtility.Targets<UserInterfaceHost>(targets).Cast<Object>()
                .Concat(ForgeAutomationUtility.Targets<UiActionListener>(targets))
                .Concat(ForgeAutomationUtility.Targets<UiBoolValueListener>(targets))
                .Concat(ForgeAutomationUtility.Targets<UiFloatValueListener>(targets))
                .Concat(ForgeAutomationUtility.Targets<UiStringValueListener>(targets));
            foreach (var value in components) { yield return Owned(UiAuthoringRules.Component(value)); yield return Owned(UiAuthoringRules.OperationEvidence(value)); }
            if (targets == null) yield return Owned(UiAuthoringRules.Preferences((BrickHost.Current?.Find(OwnerPackageId)?.Brick as UserInterfaceBrick)?.Preferences));
        }
        /// <summary>Declares the supported explicit authoring operations using the same review and draft routes as the Editor.</summary>
        /// <returns>The owning operations and their preview callbacks.</returns>
        protected override IEnumerable<ForgeOperation> Actions()
        {
            yield return new ForgeOperation("create_theme", "Create a named Theme through the existing reviewed draft backend.",
                r => { bool ready = MenuThemeUtility.CanCreateTheme(r.Argument("name"), out string path, out string reason); return ForgeOperationResult.For(r, ready ? FORGE_OPERATION_STATUS.SUCCEEDED : FORGE_OPERATION_STATUS.BLOCKED, reason ?? path, FORGE_VERIFICATION.NOT_APPLICABLE); },
                r => ForgeAutomationUtility.Author(r, () => new Object[] { MenuThemeUtility.CreateTheme(r.Argument("name")) }));
            yield return new ForgeOperation("create_menu", "Create a named empty Menu referencing exactly one saved Theme.",
                r => { bool ready = MenuThemeUtility.CanCreateMenu(r.Argument("name"), r.RequireTarget<UiTheme>(), out string path, out string reason); return ForgeOperationResult.For(r, ready ? FORGE_OPERATION_STATUS.SUCCEEDED : FORGE_OPERATION_STATUS.BLOCKED, reason ?? path, FORGE_VERIFICATION.NOT_APPLICABLE); },
                r => ForgeAutomationUtility.Author(r, () => new Object[] { MenuThemeUtility.CreateMenu(r.Argument("name"), r.RequireTarget<UiTheme>()) }));
            yield return new ForgeOperation("create_screen", "Create and add a screen to exactly one selected Menu through its supported authoring backend.",
                r => { bool ready = MenuScreenUtility.CanCreate(r.RequireTarget<MenuAsset>(), r.Argument("id"), r.Argument("title"), out string reason); return ForgeOperationResult.For(r, ready ? FORGE_OPERATION_STATUS.SUCCEEDED : FORGE_OPERATION_STATUS.BLOCKED, reason ?? "Screen draft accepted.", FORGE_VERIFICATION.NOT_APPLICABLE); },
                r => ForgeAutomationUtility.Author(r, () => new Object[] { MenuScreenUtility.CreateAndAdd(r.RequireTarget<MenuAsset>(), r.Argument("id"), r.Argument("title"), bool.Parse(r.Argument("include_back", "true"))) }));
            yield return new ForgeOperation("create_draft", "Commit an explicit UiCreationDraft using the same backend as the Editor.",
                r => { var draft = r.RequirePayload<UiCreationDraft>(); bool ready = draft.CanCreate(out string reason); return ForgeOperationResult.For(r, ready ? FORGE_OPERATION_STATUS.SUCCEEDED : FORGE_OPERATION_STATUS.BLOCKED, reason ?? "Draft source admission passed; native admission remains an explicit create-time check.", FORGE_VERIFICATION.NOT_APPLICABLE); },
                r => ForgeAutomationUtility.Author(r, () => new Object[] { r.RequirePayload<UiCreationDraft>().CreateAssets() }));
            yield return new ForgeOperation("save_asset", "Save only one selected authoring asset through UI Foundations' existing persistence rules.",
                r => { bool ready = UiAuthoringPersistence.CanSave(r.RequireTarget<UiAuthoringAsset>(), out string path, out string reason); return ForgeOperationResult.For(r, ready ? FORGE_OPERATION_STATUS.SUCCEEDED : FORGE_OPERATION_STATUS.BLOCKED, reason ?? path, FORGE_VERIFICATION.NOT_APPLICABLE); },
                r => { var asset = r.RequireTarget<UiAuthoringAsset>(); bool saved = UiAuthoringPersistence.Save(asset); return new ForgeOperationResult(OwnerPackageId, r.OperationId, saved ? FORGE_OPERATION_STATUS.SUCCEEDED : FORGE_OPERATION_STATUS.FAILED, saved ? "Selected asset saved." : "The owner could not save this asset. Inspect its retained save status.", new[] { ForgeTarget.Capture(asset) }, saved ? FORGE_VERIFICATION.VERIFIED : FORGE_VERIFICATION.UNKNOWN); });
        }
    }
}
