#if BROWSER
using System;
using System.Runtime.InteropServices.JavaScript;
using System.Runtime.Versioning;
using System.Threading.Tasks;

namespace GameProject {
    /// <summary>
    /// What the game asks of the page it runs in. Every function here is defined by the script
    /// in `index.html`.
    /// </summary>
    [SupportedOSPlatform("browser")]
    public static partial class BrowserHost {
        /// <summary>Device pixels the browser packs into a CSS pixel.</summary>
        [JSImport("globalThis.mittenUiScale")]
        public static partial double UiScale();

        /// <summary>Whether the main pointer is a finger.</summary>
        [JSImport("globalThis.mittenIsTouchFirst")]
        public static partial bool IsTouchFirst();

        /// <summary>Reads every stored drawing into memory, so that <see cref="Read"/> can
        /// answer synchronously. Has to finish before the game is built.</summary>
        [JSImport("globalThis.mittenLoad")]
        public static partial Task Load();

        [JSImport("globalThis.mittenRead")]
        public static partial string? Read(string name);

        [JSImport("globalThis.mittenWrite")]
        public static partial void Write(string name, string text);

        /// <summary>Hands the page what to call when it wants the drawing written out.</summary>
        [JSImport("globalThis.mittenOnSave")]
        public static partial void OnSave([JSMarshalAs<JSType.Function>] Action save);
    }
}
#endif
