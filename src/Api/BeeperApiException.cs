// Copyright (c) Microsoft Corporation
// The Microsoft Corporation licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System;

namespace BeeperForCommandPalette.Api;

// Represents a failure talking to the Beeper Desktop API. Distinguishes the two
// states the UI needs to react to differently: the local API being unreachable
// (Beeper not running / API disabled) versus an authentication failure.
public sealed class BeeperApiException : Exception
{
    public BeeperApiException(string message, bool notConnected = false, bool unauthorized = false, int statusCode = 0)
        : base(message)
    {
        NotConnected = notConnected;
        Unauthorized = unauthorized;
        StatusCode = statusCode;
    }

    public bool NotConnected { get; }

    public bool Unauthorized { get; }

    public int StatusCode { get; }
}
