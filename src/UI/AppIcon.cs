using System;
using System.IO;
using System.Reflection;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace HostsEditor.UI
{
    public static class AppIcon
    {
        private static ImageSource _cachedIcon;
        private static ImageSource _cachedHeaderIcon;

        public static ImageSource GetWindowIcon()
        {
            return GetHeaderIcon();
        }

        public static ImageSource GetHeaderIcon()
        {
            if (_cachedHeaderIcon != null) return _cachedHeaderIcon;

            try
            {
                Assembly asm = Assembly.GetExecutingAssembly();
                using (Stream stream = asm.GetManifestResourceStream("HostsEditor.app.ico"))
                {
                    if (stream != null)
                    {
                        MemoryStream ms = new MemoryStream();
                        stream.CopyTo(ms);
                        ms.Position = 0;

                        IconBitmapDecoder decoder = new IconBitmapDecoder(
                            ms,
                            BitmapCreateOptions.PreservePixelFormat,
                            BitmapCacheOption.OnLoad);

                        // Pick the highest-resolution frame (256x256) for crisp HiDPI titlebar, taskbar, and header rendering
                        BitmapFrame best = null;
                        foreach (BitmapFrame frame in decoder.Frames)
                        {
                            if (best == null || frame.PixelWidth > best.PixelWidth)
                            {
                                best = frame;
                            }
                        }

                        if (best != null)
                        {
                            best.Freeze();
                            _cachedHeaderIcon = best;
                            _cachedIcon = best;
                            return _cachedHeaderIcon;
                        }
                    }
                }
            }
            catch
            {
                // Ignore if resource is not embedded
            }

            return null;
        }
    }
}
