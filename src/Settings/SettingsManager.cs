// Copyright (c) Microsoft Corporation
// The Microsoft Corporation licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using Microsoft.CommandPalette.Extensions.Toolkit;

namespace BeeperForCommandPalette.Settings;

// Persists user-configurable extension settings to settings.json in the app's
// local state folder.
internal sealed class SettingsManager : JsonSettingsManager
{
    private const string DefaultBaseUrl = "http://localhost:23373";

    private readonly TextSetting _baseUrl = new(
        "baseUrl",
        "Beeper Desktop API base URL",
        "The base URL of the local Beeper Desktop API. Default: http://localhost:23373",
        DefaultBaseUrl);

    public SettingsManager()
    {
        FilePath = AppPaths.SettingsFilePath;

        Settings.Add(_baseUrl);

        LoadSettings();

        Settings.SettingsChanged += (_, _) => SaveSettings();
    }

    // Normalized base URL (trailing slash removed), falling back to the default
    // when the user clears the field.
    public string BaseUrl
    {
        get
        {
            var value = _baseUrl.Value;
            if (string.IsNullOrWhiteSpace(value))
            {
                return DefaultBaseUrl;
            }

            return value.Trim().TrimEnd('/');
        }
    }
}
