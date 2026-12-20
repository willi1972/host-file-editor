using System;
using System.ComponentModel;
using System.Net;
using System.Text.RegularExpressions;

namespace HostsEditor.Models
{
    public class HostsEntry : INotifyPropertyChanged
    {
        private bool _isEnabled;
        private string _ipAddress;
        private string _hostnames;
        private string _comment;

        public event PropertyChangedEventHandler PropertyChanged;

        public HostsEntry()
        {
            _isEnabled = true;
            _ipAddress = string.Empty;
            _hostnames = string.Empty;
            _comment = string.Empty;
        }

        public HostsEntry(bool isEnabled, string ipAddress, string hostnames, string comment)
        {
            _isEnabled = isEnabled;
            _ipAddress = (ipAddress ?? string.Empty).Trim();
            _hostnames = NormalizeHostnames(hostnames);
            _comment = NormalizeComment(comment);
        }

        public bool IsEnabled
        {
            get { return _isEnabled; }
            set
            {
                if (_isEnabled != value)
                {
                    _isEnabled = value;
                    OnPropertyChanged("IsEnabled");
                    OnPropertyChanged("StatusText");
                }
            }
        }

        public string IpAddress
        {
            get { return _ipAddress; }
            set
            {
                string v = (value ?? string.Empty).Trim();
                if (_ipAddress != v)
                {
                    _ipAddress = v;
                    OnPropertyChanged("IpAddress");
                }
            }
        }

        public string Hostnames
        {
            get { return _hostnames; }
            set
            {
                string v = NormalizeHostnames(value);
                if (_hostnames != v)
                {
                    _hostnames = v;
                    OnPropertyChanged("Hostnames");
                }
            }
        }

        public string Comment
        {
            get { return _comment; }
            set
            {
                string v = NormalizeComment(value);
                if (_comment != v)
                {
                    _comment = v;
                    OnPropertyChanged("Comment");
                }
            }
        }

        public string StatusText
        {
            get { return _isEnabled ? "Active" : "Disabled"; }
        }

        public HostsEntry Clone()
        {
            return new HostsEntry(_isEnabled, _ipAddress, _hostnames, _comment);
        }

        public static string NormalizeHostnames(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw))
                return string.Empty;

            string[] parts = raw.Split(new char[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
            return string.Join(" ", parts);
        }

        public static string NormalizeComment(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw))
                return string.Empty;

            string trimmed = raw.Trim();
            // Strip a single leading '#' if the user typed one
            if (trimmed.StartsWith("#"))
                trimmed = trimmed.Substring(1).TrimStart();

            // Keep comments single-line so they never break hosts file syntax
            trimmed = trimmed.Replace("\r", " ").Replace("\n", " ");
            return trimmed;
        }

        public static string Validate(string ipAddress, string hostnames)
        {
            string ip = (ipAddress ?? string.Empty).Trim();
            if (string.IsNullOrEmpty(ip))
                return "IP address is required.";

            IPAddress parsedIp;
            if (!IPAddress.TryParse(ip, out parsedIp))
                return "Please enter a valid IPv4 or IPv6 address (e.g. 127.0.0.1 or ::1).";

            string hosts = NormalizeHostnames(hostnames);
            if (string.IsNullOrEmpty(hosts))
                return "At least one hostname is required.";

            string[] tokens = hosts.Split(new char[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            Regex hostRegex = new Regex(@"^[A-Za-z0-9]([A-Za-z0-9\-_\.]*[A-Za-z0-9])?$", RegexOptions.Compiled);
            foreach (string token in tokens)
            {
                if (token.Contains("#"))
                    return "Hostnames cannot contain '#' characters. Put notes in the Comment field.";
                if (token.Length > 253 || !hostRegex.IsMatch(token))
                    return string.Format("'{0}' is not a valid hostname.", token);
            }

            return null;
        }

        public string FormatLine()
        {
            string prefix = _isEnabled ? string.Empty : "# ";
            string ipPadded = _ipAddress.Length < 15 ? _ipAddress.PadRight(15) : _ipAddress;
            string core = string.Format("{0}{1} {2}", prefix, ipPadded, _hostnames);

            if (!string.IsNullOrEmpty(_comment))
            {
                return string.Format("{0} # {1}", core, _comment);
            }

            return core;
        }

        protected void OnPropertyChanged(string propertyName)
        {
            PropertyChangedEventHandler handler = PropertyChanged;
            if (handler != null)
            {
                handler(this, new PropertyChangedEventArgs(propertyName));
            }
        }
    }
}
