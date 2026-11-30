using System;
using System.IO;
using System.Threading;

namespace Wordys.Core
{
    public sealed class SaveFile
    {
        private readonly string path;
        private bool primaryValid;

        public bool WritesBlocked { get; private set; }
        public bool RecoveredBackup { get; private set; }
        /// <summary>The save was corrupt and had no usable backup: play starts over, the old file is kept as .corrupt.</summary>
        public bool DiscardedCorrupt { get; private set; }

        public SaveFile(string path) => this.path = path;

        public SaveData Load()
        {
            WritesBlocked = false;
            RecoveredBackup = false;
            DiscardedCorrupt = false;
            var primary = Read(path, out bool missing, out bool unreadable);
            primaryValid = primary != null;
            if (primaryValid)
                return primary;

            var backup = Read(path + ".bak", out _, out bool backupUnreadable);
            RecoveredBackup = backup != null;
            // A read error may be temporary (locked file, storage hiccup), so that save is never overwritten.
            // A corrupt save with no usable backup cannot recover by itself: start over, keep the file as .corrupt.
            WritesBlocked = unreadable || (backup == null && backupUnreadable);
            DiscardedCorrupt = !missing && !WritesBlocked && backup == null;
            return backup;
        }

        public void Write(SaveData data, bool flushToDisk)
        {
            if (WritesBlocked)
                throw new InvalidOperationException("The existing save requires recovery.");

            string temp = path + ".tmp";
            using (var file = File.Create(temp))
            {
                using var writer = new StreamWriter(file);
                writer.Write(SaveSerializer.Serialize(data));
                writer.Flush();
                if (flushToDisk)
                    file.Flush(true);
            }

            if (File.Exists(path))
                File.Replace(temp, path, primaryValid ? path + ".bak" : path + ".corrupt");
            else
                File.Move(temp, path);
            primaryValid = true;
        }

        /// <summary>The last unexpected error while reading a save (null when none); for the log.</summary>
        public string LastError { get; private set; }

        private SaveData Read(string file, out bool missing, out bool unreadable)
        {
            missing = false;
            unreadable = false;
            for (int attempt = 0; attempt < 3; attempt++)
            {
                try
                {
                    return SaveSerializer.Deserialize(File.ReadAllText(file));
                }
                catch (FileNotFoundException) { missing = true; return null; }
                catch (DirectoryNotFoundException) { missing = true; return null; }
                catch (UnauthorizedAccessException) { break; }
                catch (IOException)
                {
                    if (attempt < 2)
                        Thread.Sleep(50);
                }
                catch (Exception e)
                {
                    // Not a damaged file (that returns null above) but the reader itself failing, e.g. code
                    // stripped from a build. Keep the save untouched instead of crashing or starting over.
                    LastError = e.ToString();
                    break;
                }
            }
            unreadable = true;
            return null;
        }
    }
}
