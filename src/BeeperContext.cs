// Copyright (c) Microsoft Corporation
// The Microsoft Corporation licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System;
using BeeperForCommandPalette.Api;
using BeeperForCommandPalette.Auth;
using BeeperForCommandPalette.Settings;

namespace BeeperForCommandPalette;

// Shared services for the extension: settings, auth, and the API client. A single
// instance is created by the commands provider and passed to every page/command.
internal sealed class BeeperContext
{
    public BeeperContext()
    {
        Settings = new SettingsManager();
        OAuth = new PkceOAuthService(new TokenStore(AppPaths.TokenFilePath));
        Client = new BeeperClient(Settings, OAuth);
    }

    // Raised after the signed-in state changes so the provider can refresh its
    // top-level commands and any open pages can react.
    public event Action? AuthChanged;

    public SettingsManager Settings { get; }

    public PkceOAuthService OAuth { get; }

    public BeeperClient Client { get; }

    public bool IsSignedIn => Client.IsSignedIn;

    public void NotifyAuthChanged() => AuthChanged?.Invoke();
}
