// Copyright (c) Microsoft Corporation
// The Microsoft Corporation licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System.Text.Json;

namespace BeeperForCommandPalette.Commands;

// Helpers for building Adaptive Card JSON without reflection-based serialization,
// keeping the extension AOT/trim-safe.
internal static class CardHelper
{
    // Returns the JSON-escaped form of a string (without surrounding quotes), safe
    // to embed inside a double-quoted JSON string literal.
    public static string Escape(string? value) => JsonEncodedText.Encode(value ?? string.Empty).ToString();
}
