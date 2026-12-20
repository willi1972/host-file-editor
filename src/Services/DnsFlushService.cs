using System;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace HostsEditor.Services
{
    public class DnsFlushResult
    {
        public bool Success { get; set; }
        public string Method { get; set; }
        public string Message { get; set; }

        public DnsFlushResult(bool success, string method, string message)
        {
            Success = success;
            Method = method;
            Message = message;
        }
    }

    public class DnsFlushService
    {
        [DllImport("dnsapi.dll", EntryPoint = "DnsFlushResolverCache", SetLastError = true)]
        private static extern bool DnsFlushResolverCache();

        public DnsFlushResult FlushDns()
        {
            try
            {
                bool ok = DnsFlushResolverCache();
                if (ok)
                {
                    return new DnsFlushResult(
                        true,
                        "Win32 DnsFlushResolverCache",
                        "Windows DNS resolver cache flushed successfully.");
                }
            }
            catch
            {
                // Fall back to ipconfig /flushdns
            }

            return FlushViaIpConfig();
        }

        private DnsFlushResult FlushViaIpConfig()
        {
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo();
                psi.FileName = "ipconfig.exe";
                psi.Arguments = "/flushdns";
                psi.CreateNoWindow = true;
                psi.UseShellExecute = false;
                psi.RedirectStandardOutput = true;
                psi.RedirectStandardError = true;

                using (Process proc = Process.Start(psi))
                {
                    if (proc == null)
                    {
                        return new DnsFlushResult(false, "ipconfig /flushdns", "Could not start ipconfig.exe.");
                    }

                    string stdout = proc.StandardOutput.ReadToEnd();
                    string stderr = proc.StandardError.ReadToEnd();
                    proc.WaitForExit(10000);

                    if (proc.ExitCode == 0)
                    {
                        string msg = string.IsNullOrWhiteSpace(stdout)
                            ? "DNS resolver cache flushed successfully."
                            : stdout.Trim();
                        return new DnsFlushResult(true, "ipconfig /flushdns", msg);
                    }
                    else
                    {
                        string err = string.IsNullOrWhiteSpace(stderr) ? stdout : stderr;
                        return new DnsFlushResult(
                            false,
                            "ipconfig /flushdns",
                            string.Format("ipconfig exited with code {0}: {1}", proc.ExitCode, (err ?? string.Empty).Trim()));
                    }
                }
            }
            catch (Exception ex)
            {
                return new DnsFlushResult(false, "ipconfig /flushdns", "Failed to flush DNS: " + ex.Message);
            }
        }
    }
}
