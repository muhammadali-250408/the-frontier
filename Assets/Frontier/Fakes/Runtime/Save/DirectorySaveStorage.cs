using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Frontier.Contracts;

namespace Frontier.Fakes
{
    /// <summary>
    /// <see cref="ISaveStorage"/> as one UTF-8 file per slot, "&lt;folder&gt;/&lt;slot&gt;.json". Writes go to a temp file that
    /// then replaces the old one, so a crash mid-write keeps the previous save. Good enough for desktop dev builds;
    /// the real Save module may wrap platform storage instead.
    /// </summary>
    public sealed class DirectorySaveStorage : ISaveStorage
    {
        private static readonly Encoding Utf8NoBom = new UTF8Encoding(false);

        public string Folder { get; }

        /// <param name="folder">Created if missing. In the game: <c>Path.Combine(Application.persistentDataPath, "saves")</c>.</param>
        public DirectorySaveStorage(string folder)
        {
            if (string.IsNullOrEmpty(folder)) throw new ArgumentException("Folder must not be empty.", nameof(folder));
            Folder = folder;
            Directory.CreateDirectory(folder);
        }

        public string PathFor(SaveSlotId slot) => Path.Combine(Folder, slot.Value + SaveFormat.FileExtension);

        public bool Exists(SaveSlotId slot) => slot.IsValid && File.Exists(PathFor(slot));

        public bool TryRead(SaveSlotId slot, out string text)
        {
            text = null;
            if (!Exists(slot)) return false;
            text = File.ReadAllText(PathFor(slot), Utf8NoBom);
            return true;
        }

        public void Write(SaveSlotId slot, string text)
        {
            string path = PathFor(slot);
            string tmp = path + ".tmp";
            File.WriteAllText(tmp, text ?? string.Empty, Utf8NoBom);
            if (File.Exists(path)) File.Replace(tmp, path, null);
            else File.Move(tmp, path);
        }

        public bool Delete(SaveSlotId slot)
        {
            if (!Exists(slot)) return false;
            File.Delete(PathFor(slot));
            return true;
        }

        public IReadOnlyList<SaveSlotId> List()
        {
            var list = new List<SaveSlotId>();
            if (!Directory.Exists(Folder)) return list;
            foreach (var file in Directory.GetFiles(Folder, "*" + SaveFormat.FileExtension))
            {
                string name = Path.GetFileName(file);
                name = name.Substring(0, name.Length - SaveFormat.FileExtension.Length);
                if (SaveSlotId.TryParse(name, out var id)) list.Add(id);
            }
            list.Sort((a, b) => string.CompareOrdinal(a.Value, b.Value));
            return list;
        }
    }
}
