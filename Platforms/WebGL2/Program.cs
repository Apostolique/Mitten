using System;
using System.Runtime.Versioning;
using Apos.Tablet;
using GameProject;
using MonoGame.Runtime.Browser.WebGL2;

[assembly: SupportedOSPlatform("browser")]

// The game reads the drawing inside `LoadContent`, which can't wait on anything, so every
// stored file is in memory before the game is built. Building it is what reads the settings.
await BrowserHost.Load();
Store.Read = BrowserHost.Read;
Store.Write = BrowserHost.Write;

GameRoot.UiScale = Math.Clamp((float)BrowserHost.UiScale(), 1f, 8f);
GameRoot.Pen = await TabletInput.OpenBrowserAsync("canvas");

var game = new GameRoot();
BrowserHost.OnSave(game.SaveNow);
await BrowserGame.RunAsync(game);
