using System;
using System.Collections.Generic;

namespace HostsEditor.Models
{
    public enum HostsLineKind
    {
        RawLine,
        Entry
    }

    public class HostsLine
    {
        public HostsLineKind Kind { get; private set; }
        public string RawText { get; set; }
        public HostsEntry Entry { get; private set; }

        public static HostsLine CreateRaw(string text)
        {
            HostsLine line = new HostsLine();
            line.Kind = HostsLineKind.RawLine;
            line.RawText = text ?? string.Empty;
            return line;
        }

        public static HostsLine CreateEntry(HostsEntry entry)
        {
            HostsLine line = new HostsLine();
            line.Kind = HostsLineKind.Entry;
            line.Entry = entry;
            return line;
        }
    }

    public class HostsDocument
    {
        private readonly List<HostsLine> _lines = new List<HostsLine>();

        public List<HostsLine> Lines
        {
            get { return _lines; }
        }

        public List<HostsEntry> GetEntries()
        {
            List<HostsEntry> entries = new List<HostsEntry>();
            foreach (HostsLine line in _lines)
            {
                if (line.Kind == HostsLineKind.Entry && line.Entry != null)
                {
                    entries.Add(line.Entry);
                }
            }
            return entries;
        }

        public void AddEntry(HostsEntry entry)
        {
            if (entry == null) throw new ArgumentNullException("entry");
            _lines.Add(HostsLine.CreateEntry(entry));
        }

        public bool RemoveEntry(HostsEntry entry)
        {
            if (entry == null) return false;
            for (int i = 0; i < _lines.Count; i++)
            {
                if (_lines[i].Kind == HostsLineKind.Entry && ReferenceEquals(_lines[i].Entry, entry))
                {
                    _lines.RemoveAt(i);
                    return true;
                }
            }
            return false;
        }
    }
}
