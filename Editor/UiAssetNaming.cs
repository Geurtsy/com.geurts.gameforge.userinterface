// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using UnityEditor;

namespace Geurts.GameForge.UserInterface.Editor
{
    /// <summary>Names only newly generated project content; existing identities and explicit custom destinations are retained.</summary>
    internal static class UiAssetNaming
    {
        /// <summary>Converts an authored screen identity into the descriptive part of its filename.</summary>
        /// <param name="id">The stable identity of the screen, setting or selected authored control.</param>
        /// <returns>The formatted screen description.</returns>
        internal static string ScreenDescription(string id)
        {
            var result = new StringBuilder(); bool upper = true;
            foreach (char character in id)
            {
                if (character == '-' || character == '_') { upper = true; continue; }
                result.Append(upper ? char.ToUpperInvariant(character) : character); upper = false;
            }
            if (result.Length == 0 || result[0] < 'A' || result[0] > 'Z') result.Insert(0, "Screen");
            string description = result.ToString();
            if (!description.EndsWith("Screen", StringComparison.Ordinal)) description += "Screen";
            if (description.Length > 56)
                using (var hash = SHA256.Create()) description = description.Substring(0, 46) + BitConverter.ToString(hash.ComputeHash(Encoding.UTF8.GetBytes(id)), 0, 5).Replace("-", "");
            return description;
        }
        /// <summary>Finds an unused path for a typed User Interface asset.</summary>
        /// <param name="folder">The project-relative destination folder.</param>
        /// <param name="type">The requested asset type prefix used in the filename.</param>
        /// <param name="description">The text describing the authored screen or generated asset.</param>
        /// <param name="extension">The required filename extension.</param>
        /// <returns>The available asset path with the requested extension.</returns>
        internal static string Unique(string folder, string type, string description, string extension)
        {
            string stem = type + "_UserInterface_" + description;
            for (int index = 0; ; index++)
            {
                string path = folder + "/" + stem + (index == 0 ? "" : index.ToString(System.Globalization.CultureInfo.InvariantCulture)) + extension;
                if (!File.Exists(path) && !Directory.Exists(path) && !File.Exists(path + ".meta") && string.IsNullOrEmpty(AssetDatabase.AssetPathToGUID(path))) return path;
            }
        }
    }
}
