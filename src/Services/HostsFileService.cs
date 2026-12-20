using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Text;
using HostsEditor.Models;

namespace HostsEditor.Services
{
    public class HostsFileService
    {
        public static string DefaultHostsPath
        {
            get
            {
                return Path.Combine(Environment.SystemDirectory, @"drivers\etc\hosts");
            }
        }

        public HostsDocument Load(string filePath)
        {
            if (string.IsNullOrWhiteSpace(filePath))
                throw new ArgumentException("Hosts file path is required.", "filePath");

            if (!File.Exists(filePath))
            {
                return new HostsDocument();
            }

            string content = File.ReadAllText(filePath, Encoding.UTF8);
            return Parse(content);
        }

        public HostsDocument Parse(string content)
        {
            HostsDocument doc = new HostsDocument();
            if (string.IsNullOrEmpty(content))
            {
                return doc;
            }

            // Strip UTF-8 BOM if present
            if (content.Length > 0 && content[0] == '\uFEFF')
            {
                content = content.Substring(1);
            }

            string normalized = content.Replace("\r\n", "\n").Replace("\r", "\n");
            string[] rawLines = normalized.Split('\n');

            // Avoid creating a phantom trailing empty raw line when file ends with newline
            int count = rawLines.Length;
            if (count > 0 && rawLines[count - 1].Length == 0 && normalized.EndsWith("\n"))
            {
                count--;
            }

            for (int i = 0; i < count; i++)
            {
                string line = rawLines[i];
                HostsEntry parsedEntry;
                if (TryParseLine(line, out parsedEntry))
                {
                    doc.Lines.Add(HostsLine.CreateEntry(parsedEntry));
                }
                else
                {
                    doc.Lines.Add(HostsLine.CreateRaw(line));
                }
            }

            return doc;
        }

        public bool TryParseLine(string line, out HostsEntry entry)
        {
            entry = null;
            if (string.IsNullOrWhiteSpace(line))
            {
                return false;
            }

            string trimmedStart = line.TrimStart();
            bool isEnabled = true;
            string body = trimmedStart;

            if (trimmedStart.StartsWith("#"))
            {
                // Ignore double-hash section markers like "## Local - Start ##"
                if (trimmedStart.StartsWith("##"))
                {
                    return false;
                }

                // Only treat as a disabled entry when '#' is followed by at most 1 space or 1 tab.
                // This avoids capturing Microsoft's indented header examples like "#      102.54.94.97  rhino.acme.com".
                string afterHash = trimmedStart.Substring(1);
                if (afterHash.Length == 0)
                {
                    return false;
                }

                if (afterHash[0] == ' ' || afterHash[0] == '\t')
                {
                    if (afterHash.Length < 2 || afterHash[1] == ' ' || afterHash[1] == '\t')
                    {
                        return false;
                    }
                    body = afterHash.Substring(1);
                }
                else
                {
                    body = afterHash;
                }

                isEnabled = false;
            }

            string comment = string.Empty;
            int hashIdx = body.IndexOf('#');
            string mappingPart = body;
            if (hashIdx >= 0)
            {
                mappingPart = body.Substring(0, hashIdx);
                comment = body.Substring(hashIdx + 1).Trim();
            }

            string[] tokens = mappingPart.Split(new char[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
            if (tokens.Length < 2)
            {
                return false;
            }

            string ipCandidate = tokens[0];
            IPAddress parsedIp;
            if (!IPAddress.TryParse(ipCandidate, out parsedIp))
            {
                return false;
            }

            // Require at least one dot (IPv4) or colon (IPv6) so standalone integers like "10" aren't parsed as IPs
            if (!ipCandidate.Contains(".") && !ipCandidate.Contains(":"))
            {
                return false;
            }

            List<string> hostList = new List<string>();
            for (int i = 1; i < tokens.Length; i++)
            {
                hostList.Add(tokens[i]);
            }
            string hostnames = string.Join(" ", hostList.ToArray());

            if (HostsEntry.Validate(ipCandidate, hostnames) != null)
            {
                return false;
            }

            entry = new HostsEntry(isEnabled, ipCandidate, hostnames, comment);
            return true;
        }

        public string Serialize(HostsDocument doc)
        {
            if (doc == null) throw new ArgumentNullException("doc");

            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < doc.Lines.Count; i++)
            {
                HostsLine line = doc.Lines[i];
                if (line.Kind == HostsLineKind.Entry && line.Entry != null)
                {
                    sb.Append(line.Entry.FormatLine());
                }
                else
                {
                    sb.Append(line.RawText ?? string.Empty);
                }
                sb.Append("\r\n");
            }
            return sb.ToString();
        }

        public void Save(string filePath, HostsDocument doc)
        {
            if (string.IsNullOrWhiteSpace(filePath))
                throw new ArgumentException("Hosts file path is required.", "filePath");

            string directory = Path.GetDirectoryName(filePath);
            if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
            {
                Directory.CreateDirectory(directory);
            }

            if (File.Exists(filePath))
            {
                FileAttributes attrs = File.GetAttributes(filePath);
                if ((attrs & FileAttributes.ReadOnly) == FileAttributes.ReadOnly)
                {
                    File.SetAttributes(filePath, attrs & ~FileAttributes.ReadOnly);
                }
            }

            string serialized = Serialize(doc);
            // Windows hosts file MUST be written without a UTF-8 BOM
            UTF8Encoding utf8NoBom = new UTF8Encoding(false);
            File.WriteAllText(filePath, serialized, utf8NoBom);
        }
    }
}
