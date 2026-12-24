using System;
using System.Runtime.InteropServices;

namespace GameProject {
    public static class Program {
        [STAThread]
        static void Main() {
            // The vendored SDL2 binding imports "SDL2", while MonoGame ships the native library
            // under its full name next to the executable on Linux and macOS.
            string? sdl = OperatingSystem.IsLinux() ? "libSDL2-2.0.so.0"
                : OperatingSystem.IsMacOS() ? "libSDL2-2.0.0.dylib"
                : null;
            if (sdl != null) {
                NativeLibrary.SetDllImportResolver(typeof(Program).Assembly, (name, assembly, searchPath) =>
                    name == "SDL2" ? NativeLibrary.Load(sdl, assembly, searchPath) : IntPtr.Zero);
            }
            using var game = new GameRoot();
            game.Run();
        }
    }
}
