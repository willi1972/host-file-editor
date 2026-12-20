using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace HostsEditor.Services
{
    public class BackupInfo
    {
        public string FileName { get; set; }
        public string FullPath { get; set; }
        public DateTime CreatedLocal { get; set; }
        public long FileSizeBytes { get; set; }
        public int EntryCount { get; set; }

        public string DisplayTimestamp
        {
            get { return CreatedLocal.ToString("yyyy-MM-dd HH:mm:ss"); }
        }

        public string DisplaySize
        {
            get
            {
                if (FileSizeBytes < 1024)
                    return string.Format("{0} B", FileSizeBytes);
                return string.Format("{0:0.0} KB", FileSizeBytes / 1024.0);
            }
        }
    }

    public class BackupResult
    {
        public string CreatedBackupPath { get; set; }
        public List<string> DeletedBackupPaths { get; set; }
        public int RetainedCount { get; set; }

        public BackupResult()
        {
            DeletedBackupPaths = new List<string>();
        }
    }

    public class BackupManager
    {
        public const int DefaultMaxRetainedBackups = 2;

        private readonly string _backupDirectory;
        private readonly int _maxRetainedBackups;

        public string BackupDirectory
        {
            get { return _backupDirectory; }
        }

        public int MaxRetainedBackups
        {
            get { return _maxRetainedBackups; }
        }

        public static string DefaultBackupDirectory
        {
            get
            {
                return Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
                    "HostsEditor",
                    "Backups");
            }
        }

        public BackupManager()
            : this(DefaultBackupDirectory, DefaultMaxRetainedBackups)
        {
        }

        public BackupManager(string backupDirectory, int maxRetainedBackups)
        {
            if (string.IsNullOrWhiteSpace(backupDirectory))
                throw new ArgumentException("Backup directory is required.", "backupDirectory");
            if (maxRetainedBackups < 1)
                throw new ArgumentOutOfRangeException("maxRetainedBackups", "Must retain at least 1 backup.");

            _backupDirectory = backupDirectory;
            _maxRetainedBackups = maxRetainedBackups;
        }

        /// <summary>
        /// Creates a timestamped backup copy of the source hosts file, then deletes
        /// the earliest backup(s) whenever more than MaxRetainedBackups (default: 2) exist.
        /// </summary>
        public BackupResult CreateBackup(string sourceHostsPath)
        {
            BackupResult result = new BackupResult();

            if (string.IsNullOrWhiteSpace(sourceHostsPath) || !File.Exists(sourceHostsPath))
            {
                result.RetainedCount = GetOrderedBackupFilesAscending().Count;
                return result;
            }

            if (!Directory.Exists(_backupDirectory))
            {
                Directory.CreateDirectory(_backupDirectory);
            }

            string baseStamp = DateTime.Now.ToString("yyyyMMdd_HHmmss_fff");
            string backupFileName = string.Format("hosts_{0}_00.bak", baseStamp);
            string backupPath = Path.Combine(_backupDirectory, backupFileName);

            int seq = 1;
            while (File.Exists(backupPath))
            {
                backupFileName = string.Format("hosts_{0}_{1:D2}.bak", baseStamp, seq);
                backupPath = Path.Combine(_backupDirectory, backupFileName);
                seq++;
            }

            // Write new backup copy first before pruning any older backups (crash-safe)
            File.Copy(sourceHostsPath, backupPath, false);
            result.CreatedBackupPath = backupPath;

            // Prune earliest backup(s) so at most MaxRetainedBackups previous versions remain
            List<string> orderedFiles = GetOrderedBackupFilesAscending();
            while (orderedFiles.Count > _maxRetainedBackups)
            {
                string earliest = orderedFiles[0];
                orderedFiles.RemoveAt(0);
                try
                {
                    File.Delete(earliest);
                    result.DeletedBackupPaths.Add(earliest);
                }
                catch
                {
                    // If locked/in-use, stop trying to delete this file to avoid infinite loop
                }
            }

            result.RetainedCount = orderedFiles.Count;
            return result;
        }

        public List<BackupInfo> ListBackups()
        {
            List<BackupInfo> list = new List<BackupInfo>();
            if (!Directory.Exists(_backupDirectory))
            {
                return list;
            }

            HostsFileService parser = new HostsFileService();
            List<string> orderedAsc = GetOrderedBackupFilesAscending();
            // Present newest first in UI
            for (int i = orderedAsc.Count - 1; i >= 0; i--)
            {
                string path = orderedAsc[i];
                try
                {
                    FileInfo fi = new FileInfo(path);
                    int entryCount = 0;
                    try
                    {
                        entryCount = parser.Load(path).GetEntries().Count;
                    }
                    catch
                    {
                        entryCount = 0;
                    }

                    BackupInfo info = new BackupInfo();
                    info.FileName = fi.Name;
                    info.FullPath = fi.FullName;
                    info.CreatedLocal = fi.LastWriteTime;
                    info.FileSizeBytes = fi.Length;
                    info.EntryCount = entryCount;
                    list.Add(info);
                }
                catch
                {
                    // Ignore unreadable entries
                }
            }

            return list;
        }

        public string ReadBackupContent(string backupFilePath)
        {
            if (string.IsNullOrWhiteSpace(backupFilePath) || !File.Exists(backupFilePath))
                return string.Empty;

            return File.ReadAllText(backupFilePath, Encoding.UTF8);
        }

        /// <summary>
        /// Restores a selected backup into the target hosts file.
        /// Backs up the current hosts file first (rotating to retain 2 previous versions).
        /// </summary>
        public BackupResult RestoreBackup(string backupFilePath, string targetHostsPath)
        {
            if (string.IsNullOrWhiteSpace(backupFilePath) || !File.Exists(backupFilePath))
                throw new FileNotFoundException("Backup file could not be found.", backupFilePath);

            // Read backup bytes into memory FIRST in case rotation deletes the oldest backup file!
            byte[] backupBytes = File.ReadAllBytes(backupFilePath);

            // Back up the current hosts file before overwriting it
            BackupResult backupResult = CreateBackup(targetHostsPath);

            string targetDir = Path.GetDirectoryName(targetHostsPath);
            if (!string.IsNullOrEmpty(targetDir) && !Directory.Exists(targetDir))
            {
                Directory.CreateDirectory(targetDir);
            }

            if (File.Exists(targetHostsPath))
            {
                FileAttributes attrs = File.GetAttributes(targetHostsPath);
                if ((attrs & FileAttributes.ReadOnly) == FileAttributes.ReadOnly)
                {
                    File.SetAttributes(targetHostsPath, attrs & ~FileAttributes.ReadOnly);
                }
            }

            File.WriteAllBytes(targetHostsPath, backupBytes);
            return backupResult;
        }

        private List<string> GetOrderedBackupFilesAscending()
        {
            List<string> files = new List<string>();
            if (!Directory.Exists(_backupDirectory))
            {
                return files;
            }

            string[] found = Directory.GetFiles(_backupDirectory, "hosts_*.bak", SearchOption.TopDirectoryOnly);
            files.AddRange(found);
            // Filenames use lexicographically sortable timestamps: hosts_yyyyMMdd_HHmmss_fff_nn.bak
            files.Sort(StringComparer.OrdinalIgnoreCase);
            return files;
        }
    }
}
