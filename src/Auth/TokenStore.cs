// Copyright (c) Microsoft Corporation
// The Microsoft Corporation licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace BeeperForCommandPalette.Auth;

// Persists the OAuth token set encrypted at rest with DPAPI (per-user scope).
internal sealed class TokenStore
{
    private readonly string _filePath;
    private readonly object _lock = new();

    public TokenStore(string filePath)
    {
        _filePath = filePath;
    }

    public TokenSet? Load()
    {
        lock (_lock)
        {
            try
            {
                if (!File.Exists(_filePath))
                {
                    return null;
                }

                var encrypted = File.ReadAllBytes(_filePath);
                if (encrypted.Length == 0)
                {
                    return null;
                }

                var plain = ProtectedData.Unprotect(encrypted, null, DataProtectionScope.CurrentUser);
                var json = Encoding.UTF8.GetString(plain);
                return JsonSerializer.Deserialize(json, AuthJsonContext.Default.TokenSet);
            }
            catch (Exception)
            {
                return null;
            }
        }
    }

    public void Save(TokenSet tokens)
    {
        lock (_lock)
        {
            try
            {
                var json = JsonSerializer.Serialize(tokens, AuthJsonContext.Default.TokenSet);
                var plain = Encoding.UTF8.GetBytes(json);
                var encrypted = ProtectedData.Protect(plain, null, DataProtectionScope.CurrentUser);
                File.WriteAllBytes(_filePath, encrypted);
            }
            catch (Exception)
            {
                // Best effort; a failed save just means the user re-authenticates later.
            }
        }
    }

    public void Clear()
    {
        lock (_lock)
        {
            try
            {
                if (File.Exists(_filePath))
                {
                    File.Delete(_filePath);
                }
            }
            catch (Exception)
            {
                // Ignore.
            }
        }
    }
}
