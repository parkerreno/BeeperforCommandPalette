// Copyright (c) Microsoft Corporation
// The Microsoft Corporation licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace BeeperForCommandPalette.Api;

// Data transfer objects for the Beeper Desktop API. Property names map to the
// API's camelCase JSON via the CamelCase naming policy configured on
// BeeperJsonContext. Fields the extension does not use are intentionally omitted.

public sealed class BeeperUser
{
    public string Id { get; set; } = string.Empty;

    public string? FullName { get; set; }

    public string? Username { get; set; }

    public string? ImgURL { get; set; }

    public bool? IsSelf { get; set; }

    public string? Email { get; set; }

    public string? PhoneNumber { get; set; }

    public bool? CannotMessage { get; set; }
}

public sealed class BeeperBridge
{
    public string? Id { get; set; }

    public string? Provider { get; set; }

    public string? Type { get; set; }
}

public sealed class BeeperAccount
{
    public string AccountID { get; set; } = string.Empty;

    public string? Network { get; set; }

    public BeeperUser? User { get; set; }

    public BeeperBridge? Bridge { get; set; }
}

public sealed class BeeperParticipants
{
    public bool HasMore { get; set; }

    public int Total { get; set; }

    public List<BeeperUser> Items { get; set; } = new();
}

public sealed class BeeperReminder
{
    public string? RemindAt { get; set; }

    public bool? DismissOnIncomingMessage { get; set; }
}

public sealed class BeeperChat
{
    public string Id { get; set; } = string.Empty;

    public string AccountID { get; set; } = string.Empty;

    public string? Network { get; set; }

    public string? Title { get; set; }

    public string? Type { get; set; }

    public int UnreadCount { get; set; }

    public int? UnreadMentionsCount { get; set; }

    public BeeperParticipants? Participants { get; set; }

    public string? ImgURL { get; set; }

    public bool? IsArchived { get; set; }

    public bool? IsMuted { get; set; }

    public bool? IsPinned { get; set; }

    public bool? IsLowPriority { get; set; }

    public bool? IsReadOnly { get; set; }

    public bool? IsMarkedUnread { get; set; }

    public string? LastActivity { get; set; }

    public BeeperReminder? Reminder { get; set; }
}

public sealed class BeeperAttachmentSize
{
    public int? Width { get; set; }

    public int? Height { get; set; }
}

public sealed class BeeperAttachment
{
    public string? Type { get; set; }

    public string? Id { get; set; }

    public string? FileName { get; set; }

    public string? MimeType { get; set; }

    public string? SrcURL { get; set; }

    public long? FileSize { get; set; }

    public bool? IsGif { get; set; }

    public bool? IsSticker { get; set; }

    public bool? IsVoiceNote { get; set; }

    public double? Duration { get; set; }

    public string? PosterImg { get; set; }

    public BeeperAttachmentSize? Size { get; set; }
}

public sealed class BeeperReaction
{
    public string Id { get; set; } = string.Empty;

    public string? ParticipantID { get; set; }

    public string ReactionKey { get; set; } = string.Empty;

    public bool? Emoji { get; set; }

    public string? ImgURL { get; set; }
}

public sealed class BeeperMessage
{
    public string Id { get; set; } = string.Empty;

    public string AccountID { get; set; } = string.Empty;

    public string ChatID { get; set; } = string.Empty;

    public string? SenderID { get; set; }

    public string? SenderName { get; set; }

    public string? SortKey { get; set; }

    public string? Timestamp { get; set; }

    public string? Text { get; set; }

    public bool? IsSender { get; set; }

    public bool? IsUnread { get; set; }

    public bool? IsDeleted { get; set; }

    public string? Type { get; set; }

    public string? EditedTimestamp { get; set; }

    public string? LinkedMessageID { get; set; }

    public List<BeeperAttachment>? Attachments { get; set; }

    public List<BeeperReaction>? Reactions { get; set; }
}

// Cursor-paginated response envelope used by /v1/chats/search, /v1/messages/search,
// /v1/chats/{id}/messages, and /v1/accounts/{id}/contacts/list.
public sealed class CursorResponse<T>
{
    public List<T> Items { get; set; } = new();

    public bool HasMore { get; set; }

    public string? OldestCursor { get; set; }

    public string? NewestCursor { get; set; }
}

// /v1/accounts/{id}/contacts (search) returns { items: User[] }.
public sealed class ContactSearchResponse
{
    public List<BeeperUser> Items { get; set; } = new();
}

public sealed class FocusResponse
{
    public bool Success { get; set; }
}

public sealed class InfoResponse
{
    public string? Version { get; set; }
}

public sealed class MessageSendResponse
{
    public string? ChatID { get; set; }

    public string? PendingMessageID { get; set; }
}

public sealed class BeeperApiError
{
    public string? Code { get; set; }

    public string? Message { get; set; }

    public string? Error { get; set; }
}

// ---- Request bodies ----

public sealed class FocusBody
{
    public string? ChatID { get; set; }

    public string? MessageID { get; set; }

    public string? DraftText { get; set; }

    public string? DraftAttachmentPath { get; set; }
}

public sealed class ArchiveBody
{
    public bool Archived { get; set; }
}

public sealed class SendMessageAttachment
{
    public string UploadID { get; set; } = string.Empty;

    public string? FileName { get; set; }

    public string? MimeType { get; set; }

    public string? Type { get; set; }
}

public sealed class SendMessageBody
{
    public string? Text { get; set; }

    public string? ReplyToMessageID { get; set; }

    public SendMessageAttachment? Attachment { get; set; }
}

public sealed class EditMessageBody
{
    public string Text { get; set; } = string.Empty;
}

public sealed class ReminderConfig
{
    public string RemindAt { get; set; } = string.Empty;

    public bool? DismissOnIncomingMessage { get; set; }
}

public sealed class ReminderBody
{
    public ReminderConfig Reminder { get; set; } = new();
}

public sealed class CreateChatBody
{
    public string AccountID { get; set; } = string.Empty;

    public List<string> ParticipantIDs { get; set; } = new();

    public string Type { get; set; } = "single";

    public string? Title { get; set; }

    public string? MessageText { get; set; }
}

public sealed class ChatStartUser
{
    public string Id { get; set; } = string.Empty;
}

public sealed class ChatStartBody
{
    public string AccountID { get; set; } = string.Empty;

    public ChatStartUser User { get; set; } = new();
}

public sealed class AddReactionBody
{
    public string ReactionKey { get; set; } = string.Empty;
}

public sealed class AssetUploadResponse
{
    public string UploadID { get; set; } = string.Empty;

    public string? MimeType { get; set; }

    public string? FileName { get; set; }

    public long? FileSize { get; set; }

    public int? Width { get; set; }

    public int? Height { get; set; }

    public string? SrcURL { get; set; }
}

public sealed class AssetDownloadBody
{
    public string Url { get; set; } = string.Empty;
}

public sealed class AssetDownloadResponse
{
    public string? SrcURL { get; set; }
}
