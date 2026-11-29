// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.IO;
using System.Runtime.InteropServices;


namespace Geurts.GameForge.UserInterface
{
    /// <summary>Explicit Windows preset exchange. Native dialogs choose a file; Settings alone validates its contents.</summary>
    public static class UiSettingsPresetFiles
    {
        /// <summary>Reads one user-selected bounded import, or returns null on conservative dialog cancellation.</summary>
        /// <returns>The import result described above.</returns>
        public static byte[] Import()
        {
            string path = Select(false); if (path == null) return null;
            using (var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                if (stream.Length > 8 * 1024 * 1024) throw new InvalidDataException("The selected preset exceeds the supported file size.");
                byte[] bytes = new byte[checked((int)stream.Length)]; int read = 0;
                while (read < bytes.Length) { int count = stream.Read(bytes, read, bytes.Length - read); if (count == 0) throw new IOException("The selected preset changed while reading."); read += count; }
                return bytes;
            }
        }
        /// <summary>Writes a validated custom preset only to an unused user-selected path; never overwrites another file.</summary>
        /// <param name="bytes">Bounded document bytes.</param>
        /// <returns>The export result described above.</returns>
        public static bool Export(byte[] bytes)
        {
            if (bytes == null) throw new ArgumentNullException(nameof(bytes)); string path = Select(true); if (path == null) return false;
            using (var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None)) { stream.Write(bytes, 0, bytes.Length); stream.Flush(true); }
            return true;
        }
        /// <summary>Opens the platform file picker for preset import or export and releases native buffers.</summary>
        /// <param name="save">Whether to choose a new export path instead of an import file.</param>
        /// <returns>The selected path or null when the picker is cancelled.</returns>
        private static string Select(bool save)
        {
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            var selection = new OpenFileName
            {
                Size = Marshal.SizeOf<OpenFileName>(), Owner = GetActiveWindow(), MaximumFile = 32768,
                Flags = 0x00080000 | 0x02000000 | 0x00000008 | 0x00000800 | (save ? 0 : 0x00001000)
            };
            try
            {
                // A blittable native structure avoids Mono's unsupported StringBuilder field marshalling.
                selection.Filter = Marshal.StringToHGlobalUni("Settings preset (*.xml)\0*.xml\0\0");
                selection.DefaultExtension = Marshal.StringToHGlobalUni("xml");
                selection.Title = Marshal.StringToHGlobalUni(save ? "Export preset to a new file" : "Choose a preset to import");
                selection.File = Marshal.AllocHGlobal(selection.MaximumFile * sizeof(char)); Marshal.WriteInt16(selection.File, 0);
                bool selected = save ? GetSaveFileName(ref selection) : GetOpenFileName(ref selection);
                if (!selected) { uint error = CommDlgExtendedError(); if (error != 0) throw new IOException("The file picker could not open (" + error + ")."); return null; }
                string path = Marshal.PtrToStringUni(selection.File);
                if (save && File.Exists(path)) throw new IOException("Choose a new filename. Existing exports are preserved.");
                return path;
            }
            finally
            {
                Marshal.FreeHGlobal(selection.Filter); Marshal.FreeHGlobal(selection.DefaultExtension); Marshal.FreeHGlobal(selection.Title); Marshal.FreeHGlobal(selection.File);
            }
#else
            throw new PlatformNotSupportedException("Preset file dialogs currently require Windows. A platform host can use the neutral ImportPreset and ExportPreset APIs.");
#endif
        }
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct OpenFileName
        {
            internal int Size;
            internal IntPtr Owner, Instance;
            internal IntPtr Filter;
            internal IntPtr CustomFilter;
            internal int MaximumCustomFilter, FilterIndex;
            internal IntPtr File;
            internal int MaximumFile;
            internal IntPtr FileTitle;
            internal int MaximumFileTitle;
            internal IntPtr InitialDirectory, Title;
            internal int Flags;
            internal short FileOffset, FileExtension;
            internal IntPtr DefaultExtension;
            internal IntPtr CustomData, Hook, TemplateName, Reserved;
            internal int ReservedValue, FlagsEx;
        }
        /// <summary>Invokes the Windows open dialog with the bounded preset file buffer.</summary>
        /// <param name="value">The native open dialog parameters and output buffer.</param>
        /// <returns>Whether the user selected a file.</returns>
        [DllImport("comdlg32.dll", EntryPoint = "GetOpenFileNameW", CharSet = CharSet.Unicode, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)] private static extern bool GetOpenFileName(ref OpenFileName value);
        /// <summary>Invokes the Windows save dialog for a user-selected export path.</summary>
        /// <param name="value">The native save dialog parameters and output buffer.</param>
        /// <returns>Whether the user selected a destination.</returns>
        [DllImport("comdlg32.dll", EntryPoint = "GetSaveFileNameW", CharSet = CharSet.Unicode, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)] private static extern bool GetSaveFileName(ref OpenFileName value);
        /// <summary>Reads the last Windows common-dialog failure status.</summary>
        /// <returns>The native error code or zero when the dialog was cancelled.</returns>
        [DllImport("comdlg32.dll")] private static extern uint CommDlgExtendedError();
        /// <summary>Gets the active Windows window for parenting the file picker.</summary>
        /// <returns>The window handle, when an active window is available.</returns>
        [DllImport("user32.dll")] private static extern IntPtr GetActiveWindow();
#endif
    }
}
