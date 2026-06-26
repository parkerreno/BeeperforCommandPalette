// Copyright (c) Microsoft Corporation
// The Microsoft Corporation licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System;
using System.IO;

namespace BeeperForCommandPalette;

// Resolves a writable per-user folder for settings and token storage. Prefers the
// packaged app's LocalState folder, falling back to %LOCALAPPDATA% when running
// without package identity (e.g., unit/manual runs).
internal static class AppPaths
{
    private static readonly Lazy<string> StateFolderLazy = new(ResolveStateFolder);

    public static string StateFolder => StateFolderLazy.Value;

    public static string SettingsFilePath => Path.Combine(StateFolder, "settings.json");

    public static string TokenFilePath => Path.Combine(StateFolder, "tokens.bin");

    private static string ResolveStateFolder()
    {
        string folder;
        try
        {
            folder = Windows.Storage.ApplicationData.Current.LocalFolder.Path;
        }
        catch (Exception)
        {
            folder = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "BeeperForCommandPalette");
        }

        try
        {
            Directory.CreateDirectory(folder);
        }
        catch (Exception)
        {
            // Best effort; callers handle IO failures.
        }

        return folder;
    }
}
