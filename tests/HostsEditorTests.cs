using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading;
using HostsEditor.Models;
using HostsEditor.Services;

namespace HostsEditor.Tests
{
    internal static class Program
    {
        private static int _passed = 0;
        private static int _failed = 0;

        public static int Main(string[] args)
        {
            Console.WriteLine("Running Windows Hosts Editor test suite...");
            Console.WriteLine("==========================================");

            RunTest("Parse real Windows hosts format & preserve headers/markers", TestParseWindowsHosts);
            RunTest("Add, edit, comment, toggle, delete & round-trip without BOM", TestCrudAndRoundTrip);
            RunTest("Backup rotation retains 2 previous versions & deletes earliest", TestBackupRotationRetainsTwo);
            RunTest("Restore oldest retained backup preserves content & rotates safely", TestRestoreOldestBackup);
            RunTest("Entry validation (IPv4, IPv6, invalid inputs, comment cleanup)", TestValidation);
            RunTest("Native DNS flush executes successfully", TestDnsFlush);

            Console.WriteLine("==========================================");
            Console.WriteLine("Results: {0} passed, {1} failed", _passed, _failed);
            return _failed == 0 ? 0 : 1;
        }

        private static void RunTest(string name, Action test)
        {
            try
            {
                test();
                _passed++;
                Console.WriteLine("[PASS] " + name);
            }
            catch (Exception ex)
            {
                _failed++;
                Console.WriteLine("[FAIL] " + name);
                Console.WriteLine("       " + ex.Message);
            }
        }

        private static void Assert(bool condition, string message)
        {
            if (!condition)
                throw new Exception("Assertion failed: " + message);
        }

        private static void AssertEqual<T>(T expected, T actual, string label)
        {
            if (!Equals(expected, actual))
                throw new Exception(string.Format("{0}: expected '{1}', got '{2}'", label, expected, actual));
        }

        private static void TestParseWindowsHosts()
        {
            string sample =
                "# Copyright (c) 1993-2009 Microsoft Corp.\r\n" +
                "#\r\n" +
                "# For example:\r\n" +
                "#      102.54.94.97     rhino.acme.com          # source server\r\n" +
                "#       38.25.63.10     x.acme.com              # x client host\r\n" +
                "\r\n" +
                "# localhost name resolution is handled within DNS itself.\r\n" +
                "127.0.0.1       localhost\r\n" +
                "#\t::1             localhost\r\n" +
                "\r\n" +
                "192.168.1.38 wordpress.local\r\n" +
                "192.168.1.38 sasc-published-site.local # SASC Site on development server\r\n" +
                "\r\n" +
                "## Local - Start ##\r\n" +
                "## Local - End ##\r\n";

            HostsFileService svc = new HostsFileService();
            HostsDocument doc = svc.Parse(sample);
            List<HostsEntry> entries = doc.GetEntries();

            // Should parse 4 real entries and NOT Microsoft's indented header examples or ## section markers
            AssertEqual(4, entries.Count, "Parsed entry count");

            AssertEqual(true, entries[0].IsEnabled, "Entry 0 enabled");
            AssertEqual("127.0.0.1", entries[0].IpAddress, "Entry 0 IP");
            AssertEqual("localhost", entries[0].Hostnames, "Entry 0 host");
            AssertEqual("", entries[0].Comment, "Entry 0 comment");

            AssertEqual(false, entries[1].IsEnabled, "Entry 1 disabled");
            AssertEqual("::1", entries[1].IpAddress, "Entry 1 IP");
            AssertEqual("localhost", entries[1].Hostnames, "Entry 1 host");

            AssertEqual(true, entries[2].IsEnabled, "Entry 2 enabled");
            AssertEqual("192.168.1.38", entries[2].IpAddress, "Entry 2 IP");
            AssertEqual("wordpress.local", entries[2].Hostnames, "Entry 2 host");

            AssertEqual(true, entries[3].IsEnabled, "Entry 3 enabled");
            AssertEqual("sasc-published-site.local", entries[3].Hostnames, "Entry 3 host");
            AssertEqual("SASC Site on development server", entries[3].Comment, "Entry 3 comment");

            string serialized = svc.Serialize(doc);
            Assert(serialized.Contains("#      102.54.94.97     rhino.acme.com          # source server"), "Microsoft example preserved");
            Assert(serialized.Contains("## Local - Start ##"), "Section start preserved");
            Assert(serialized.Contains("## Local - End ##"), "Section end preserved");
        }

        private static void TestCrudAndRoundTrip()
        {
            string tempDir = CreateTempDir();
            try
            {
                string hostsPath = Path.Combine(tempDir, "hosts");
                HostsFileService svc = new HostsFileService();
                HostsDocument doc = svc.Parse("# Header comment\r\n127.0.0.1 localhost # loopback\r\n");

                // Add
                HostsEntry added = new HostsEntry(true, "10.0.0.5", "api.dev.local   www.api.dev.local", "# Staging API");
                doc.AddEntry(added);

                // Edit existing
                HostsEntry first = doc.GetEntries()[0];
                first.Comment = "Updated loopback note";
                first.IsEnabled = false;

                // Add & delete
                HostsEntry toDelete = new HostsEntry(true, "10.0.0.99", "temp.local", "temporary");
                doc.AddEntry(toDelete);
                Assert(doc.RemoveEntry(toDelete), "RemoveEntry returned true");

                svc.Save(hostsPath, doc);

                // Verify NO UTF-8 BOM
                byte[] bytes = File.ReadAllBytes(hostsPath);
                Assert(!(bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF), "No UTF-8 BOM");

                // Reload and verify
                HostsDocument reloaded = svc.Load(hostsPath);
                List<HostsEntry> entries = reloaded.GetEntries();
                AssertEqual(2, entries.Count, "Reloaded count");

                AssertEqual(false, entries[0].IsEnabled, "Edited entry disabled");
                AssertEqual("Updated loopback note", entries[0].Comment, "Edited comment");

                AssertEqual(true, entries[1].IsEnabled, "Added entry enabled");
                AssertEqual("10.0.0.5", entries[1].IpAddress, "Added IP");
                AssertEqual("api.dev.local www.api.dev.local", entries[1].Hostnames, "Normalized hostnames");
                AssertEqual("Staging API", entries[1].Comment, "Leading # stripped from comment");
            }
            finally
            {
                CleanupDir(tempDir);
            }
        }

        private static void TestBackupRotationRetainsTwo()
        {
            string tempDir = CreateTempDir();
            try
            {
                string hostsPath = Path.Combine(tempDir, "hosts");
                string backupDir = Path.Combine(tempDir, "backups");
                BackupManager mgr = new BackupManager(backupDir, 2);

                // Version 1 on disk -> Backup 1
                File.WriteAllText(hostsPath, "127.0.0.1 v1.local\r\n");
                BackupResult r1 = mgr.CreateBackup(hostsPath);
                AssertEqual(1, r1.RetainedCount, "After 1st backup");
                AssertEqual(0, r1.DeletedBackupPaths.Count, "No deletions on 1st backup");

                Thread.Sleep(15);

                // Version 2 on disk -> Backup 2
                File.WriteAllText(hostsPath, "127.0.0.1 v2.local\r\n");
                BackupResult r2 = mgr.CreateBackup(hostsPath);
                AssertEqual(2, r2.RetainedCount, "After 2nd backup");
                AssertEqual(0, r2.DeletedBackupPaths.Count, "No deletions on 2nd backup");

                Thread.Sleep(15);

                // Version 3 on disk -> Backup 3 (v1 must be deleted, v2 & v3 retained)
                File.WriteAllText(hostsPath, "127.0.0.1 v3.local\r\n");
                BackupResult r3 = mgr.CreateBackup(hostsPath);
                AssertEqual(2, r3.RetainedCount, "After 3rd backup, retain exactly 2");
                AssertEqual(1, r3.DeletedBackupPaths.Count, "Earliest backup deleted on 3rd save");
                AssertEqual(r1.CreatedBackupPath, r3.DeletedBackupPaths[0], "Deleted file is v1 (earliest)");

                List<BackupInfo> listAfter3 = mgr.ListBackups();
                AssertEqual(2, listAfter3.Count, "ListBackups returns 2");
                Assert(mgr.ReadBackupContent(listAfter3[0].FullPath).Contains("v3.local"), "Newest backup is v3");
                Assert(mgr.ReadBackupContent(listAfter3[1].FullPath).Contains("v2.local"), "Previous backup is v2");

                Thread.Sleep(15);

                // Version 4 on disk -> Backup 4 (v2 must be deleted, v3 & v4 retained)
                File.WriteAllText(hostsPath, "127.0.0.1 v4.local\r\n");
                BackupResult r4 = mgr.CreateBackup(hostsPath);
                AssertEqual(2, r4.RetainedCount, "After 4th backup, retain exactly 2");
                AssertEqual(1, r4.DeletedBackupPaths.Count, "Earliest backup deleted on 4th save");
                AssertEqual(r2.CreatedBackupPath, r4.DeletedBackupPaths[0], "Deleted file is v2 (earliest)");

                List<BackupInfo> listAfter4 = mgr.ListBackups();
                Assert(mgr.ReadBackupContent(listAfter4[0].FullPath).Contains("v4.local"), "Newest backup is v4");
                Assert(mgr.ReadBackupContent(listAfter4[1].FullPath).Contains("v3.local"), "Previous backup is v3");
            }
            finally
            {
                CleanupDir(tempDir);
            }
        }

        private static void TestRestoreOldestBackup()
        {
            string tempDir = CreateTempDir();
            try
            {
                string hostsPath = Path.Combine(tempDir, "hosts");
                string backupDir = Path.Combine(tempDir, "backups");
                BackupManager mgr = new BackupManager(backupDir, 2);

                File.WriteAllText(hostsPath, "127.0.0.1 old.local # oldest\r\n");
                mgr.CreateBackup(hostsPath);
                Thread.Sleep(15);

                File.WriteAllText(hostsPath, "127.0.0.1 mid.local # middle\r\n");
                mgr.CreateBackup(hostsPath);
                Thread.Sleep(15);

                // Current live file is now "current.local"
                File.WriteAllText(hostsPath, "127.0.0.1 current.local # live\r\n");

                // Backups are [mid, old]; restore "old" (the earliest backup that rotation will prune!)
                List<BackupInfo> beforeRestore = mgr.ListBackups();
                AssertEqual(2, beforeRestore.Count, "2 backups before restore");
                string oldestPath = beforeRestore[1].FullPath;

                BackupResult restoreRes = mgr.RestoreBackup(oldestPath, hostsPath);
                AssertEqual(2, restoreRes.RetainedCount, "Still retains 2 backups after restore");

                string liveContent = File.ReadAllText(hostsPath);
                Assert(liveContent.Contains("old.local"), "Live hosts file restored to oldest backup");

                List<BackupInfo> afterRestore = mgr.ListBackups();
                Assert(mgr.ReadBackupContent(afterRestore[0].FullPath).Contains("current.local"), "Pre-restore live version backed up as newest");
                Assert(mgr.ReadBackupContent(afterRestore[1].FullPath).Contains("mid.local"), "Middle backup retained as previous");
            }
            finally
            {
                CleanupDir(tempDir);
            }
        }

        private static void TestValidation()
        {
            AssertEqual<string>(null, HostsEntry.Validate("127.0.0.1", "localhost"), "Valid IPv4");
            AssertEqual<string>(null, HostsEntry.Validate("::1", "localhost ip6.local"), "Valid IPv6 + multiple hosts");
            Assert(HostsEntry.Validate("999.999.999.999", "localhost") != null, "Invalid IP rejected");
            Assert(HostsEntry.Validate("", "localhost") != null, "Empty IP rejected");
            Assert(HostsEntry.Validate("127.0.0.1", "") != null, "Empty hostname rejected");
            Assert(HostsEntry.Validate("127.0.0.1", "bad#host") != null, "Hash in hostname rejected");
            AssertEqual("My note", HostsEntry.NormalizeComment("  #   My note\r\n"), "Comment normalized cleanly");
        }

        private static void TestDnsFlush()
        {
            DnsFlushService dns = new DnsFlushService();
            DnsFlushResult res = dns.FlushDns();
            Assert(res.Success, "DNS flush succeeded: " + res.Message);
            Console.WriteLine("       -> " + res.Method + ": " + res.Message);
        }

        private static string CreateTempDir()
        {
            string dir = Path.Combine(Path.GetTempPath(), "HostsEditorTests_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            return dir;
        }

        private static void CleanupDir(string dir)
        {
            try
            {
                if (Directory.Exists(dir)) Directory.Delete(dir, true);
            }
            catch { }
        }
    }
}
