using System;
using System.Collections.Generic;
using System.Reflection;
using SkiaSharp;

namespace SpaceInvaders.Rendering
{
    // Общий кэш декодированных спрайтов из EmbeddedResource (исключает дубли загрузки и лишние декодирования)
    public class SpriteCache
    {
        public static SpriteCache Shared { get; } = new SpriteCache();

        private readonly Dictionary<string, SKBitmap> _bitmaps = new Dictionary<string, SKBitmap>();
        private readonly object _sync = new object();
        private readonly Assembly _assembly = typeof(SpriteCache).GetTypeInfo().Assembly;

        public SKBitmap Get(string resourceName)
        {
            if (string.IsNullOrEmpty(resourceName))
            {
                return null;
            }

            lock (_sync)
            {
                if (_bitmaps.TryGetValue(resourceName, out var cached))
                {
                    return cached;
                }
            }

            SKBitmap decoded = DecodeFromResource(resourceName);
            if (decoded == null)
            {
                return null;
            }

            lock (_sync)
            {
                if (_bitmaps.TryGetValue(resourceName, out var existing))
                {
                    decoded.Dispose();
                    return existing;
                }

                _bitmaps[resourceName] = decoded;
                return decoded;
            }
        }

        private SKBitmap DecodeFromResource(string resourceName)
        {
            try
            {
                using (var stream = _assembly.GetManifestResourceStream(resourceName))
                {
                    return stream != null ? SKBitmap.Decode(stream) : null;
                }
            }
            catch (Exception)
            {
                return null;
            }
        }
    }
}
