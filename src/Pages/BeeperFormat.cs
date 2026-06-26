// Copyright (c) Microsoft Corporation
// The Microsoft Corporation licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System;
using System.Globalization;
using System.Net;
using System.Text.RegularExpressions;
using BeeperForCommandPalette.Api;

namespace BeeperForCommandPalette.Pages;

// Text formatting helpers for presenting Beeper data in list items.
internal static partial class BeeperFormat
{
    [GeneratedRegex("<[^>]+>")]
    private static partial Regex HtmlTagRegex();

    [GeneratedRegex("\\s+")]
    private static partial Regex WhitespaceRegex();

    // Converts an ISO 8601 timestamp into a short relative description.
    public static string TimeAgo(string? iso)
    {
        if (string.IsNullOrEmpty(iso) ||
            !DateTimeOffset.TryParse(iso, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var t))
        {
            return string.Empty;
        }

        var delta = DateTimeOffset.UtcNow - t.ToUniversalTime();
        if (delta < TimeSpan.Zero)
        {
            delta = TimeSpan.Zero;
        }

        if (delta.TotalSeconds < 60)
        {
            return "just now";
        }

        if (delta.TotalMinutes < 60)
        {
            return $"{(int)delta.TotalMinutes}m ago";
        }

        if (delta.TotalHours < 24)
        {
            return $"{(int)delta.TotalHours}h ago";
        }

        if (delta.TotalDays < 7)
        {
            return $"{(int)delta.TotalDays}d ago";
        }

        return t.ToLocalTime().ToString("MMM d", CultureInfo.InvariantCulture);
    }

    public static string FormatTimestamp(string? iso)
    {
        if (string.IsNullOrEmpty(iso) ||
            !DateTimeOffset.TryParse(iso, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var t))
        {
            return string.Empty;
        }

        return t.ToLocalTime().ToString("MMM d, yyyy h:mm tt", CultureInfo.InvariantCulture);
    }

    // Strips Matrix HTML and collapses whitespace into a single-line string.
    public static string StripHtml(string? html)
    {
        if (string.IsNullOrEmpty(html))
        {
            return string.Empty;
        }

        var noTags = HtmlTagRegex().Replace(html, " ");
        var decoded = WebUtility.HtmlDecode(noTags);
        return WhitespaceRegex().Replace(decoded, " ").Trim();
    }

    // A single-line preview of a message, falling back to an attachment/type label.
    public static string MessagePreview(BeeperMessage message)
    {
        if (message.IsDeleted == true)
        {
            return "(deleted message)";
        }

        var text = StripHtml(message.Text);
        if (!string.IsNullOrEmpty(text))
        {
            return text;
        }

        if (message.Attachments is { Count: > 0 })
        {
            return DescribeAttachment(message.Attachments[0]);
        }

        return message.Type switch
        {
            "IMAGE" => "🖼 Image",
            "VIDEO" => "🎥 Video",
            "VOICE" => "🎙 Voice message",
            "AUDIO" => "🔊 Audio",
            "FILE" => "📎 File",
            "STICKER" => "Sticker",
            "LOCATION" => "📍 Location",
            "REACTION" => "Reaction",
            _ => "(no preview)",
        };
    }

    public static string DescribeAttachment(BeeperAttachment attachment)
    {
        if (attachment.IsVoiceNote == true)
        {
            return "🎙 Voice message";
        }

        if (attachment.IsSticker == true)
        {
            return "Sticker";
        }

        if (attachment.IsGif == true)
        {
            return "GIF";
        }

        var label = attachment.Type switch
        {
            "img" => "🖼 Image",
            "video" => "🎥 Video",
            "audio" => "🔊 Audio",
            _ => "📎 File",
        };

        return string.IsNullOrEmpty(attachment.FileName) ? label : $"{label} · {attachment.FileName}";
    }

    public static string DisplayName(BeeperUser user) =>
        FirstNonEmpty(user.FullName, user.Username, user.PhoneNumber, user.Email, user.Id);

    public static string FirstNonEmpty(params string?[] values)
    {
        foreach (var value in values)
        {
            if (!string.IsNullOrWhiteSpace(value))
            {
                return value!;
            }
        }

        return string.Empty;
    }
}
