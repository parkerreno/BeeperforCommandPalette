// Copyright (c) Microsoft Corporation
// The Microsoft Corporation licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System;
using System.Diagnostics;
using BeeperForCommandPalette.Api;
using Microsoft.CommandPalette.Extensions;
using Microsoft.CommandPalette.Extensions.Toolkit;

namespace BeeperForCommandPalette.Commands;

// Archives or unarchives a chat.
internal sealed partial class ArchiveChatCommand : InvokableCommand
{
    private readonly BeeperContext _ctx;
    private readonly string _chatId;
    private readonly bool _archived;

    public ArchiveChatCommand(BeeperContext ctx, string chatId, bool archived)
    {
        _ctx = ctx;
        _chatId = chatId;
        _archived = archived;
        Name = archived ? "Archive chat" : "Unarchive chat";
        Icon = BeeperIcons.Archive;
    }

    public override ICommandResult Invoke() => CommandActions.Run(
        ct => _ctx.Client.ArchiveChatAsync(_chatId, _archived, ct),
        _archived ? "Chat archived" : "Chat unarchived");
}

// Marks a chat read or unread.
internal sealed partial class MarkChatReadCommand : InvokableCommand
{
    private readonly BeeperContext _ctx;
    private readonly string _chatId;
    private readonly bool _read;

    public MarkChatReadCommand(BeeperContext ctx, string chatId, bool read)
    {
        _ctx = ctx;
        _chatId = chatId;
        _read = read;
        Name = read ? "Mark as read" : "Mark as unread";
        Icon = read ? BeeperIcons.MarkRead : BeeperIcons.MarkUnread;
    }

    public override ICommandResult Invoke() => CommandActions.Run(
        ct => _read ? _ctx.Client.MarkReadAsync(_chatId, ct) : _ctx.Client.MarkUnreadAsync(_chatId, ct),
        _read ? "Marked as read" : "Marked as unread");
}

// Clears a chat's reminder.
internal sealed partial class DeleteReminderCommand : InvokableCommand
{
    private readonly BeeperContext _ctx;
    private readonly string _chatId;

    public DeleteReminderCommand(BeeperContext ctx, string chatId)
    {
        _ctx = ctx;
        _chatId = chatId;
        Name = "Remove reminder";
        Icon = BeeperIcons.Reminder;
    }

    public override ICommandResult Invoke() => CommandActions.Run(
        ct => _ctx.Client.DeleteReminderAsync(_chatId, ct),
        "Reminder removed");
}

// Adds an emoji reaction to a message.
internal sealed partial class AddReactionCommand : InvokableCommand
{
    private readonly BeeperContext _ctx;
    private readonly string _chatId;
    private readonly string _messageId;
    private readonly string _emoji;

    public AddReactionCommand(BeeperContext ctx, string chatId, string messageId, string emoji)
    {
        _ctx = ctx;
        _chatId = chatId;
        _messageId = messageId;
        _emoji = emoji;
        Name = $"React {emoji}";
        Icon = BeeperIcons.Reaction;
    }

    public override ICommandResult Invoke() => CommandActions.Run(
        ct => _ctx.Client.AddReactionAsync(_chatId, _messageId, _emoji, ct),
        $"Reacted {_emoji}");
}

// Removes one of the user's reactions from a message.
internal sealed partial class RemoveReactionCommand : InvokableCommand
{
    private readonly BeeperContext _ctx;
    private readonly string _chatId;
    private readonly string _messageId;
    private readonly string _reactionKey;

    public RemoveReactionCommand(BeeperContext ctx, string chatId, string messageId, string reactionKey)
    {
        _ctx = ctx;
        _chatId = chatId;
        _messageId = messageId;
        _reactionKey = reactionKey;
        Name = $"Remove reaction {reactionKey}";
        Icon = BeeperIcons.Reaction;
    }

    public override ICommandResult Invoke() => CommandActions.Run(
        ct => _ctx.Client.RemoveReactionAsync(_chatId, _messageId, _reactionKey, ct),
        "Reaction removed");
}

// Deletes a message (asks for confirmation via the toast result).
internal sealed partial class DeleteMessageCommand : InvokableCommand
{
    private readonly BeeperContext _ctx;
    private readonly string _chatId;
    private readonly string _messageId;

    public DeleteMessageCommand(BeeperContext ctx, string chatId, string messageId)
    {
        _ctx = ctx;
        _chatId = chatId;
        _messageId = messageId;
        Name = "Delete message";
        Icon = BeeperIcons.Delete;
    }

    public override ICommandResult Invoke() => CommandActions.Run(
        ct => _ctx.Client.DeleteMessageAsync(_chatId, _messageId, ct),
        "Message deleted");
}

// Resolves a contact and opens a direct chat with them in Beeper.
internal sealed partial class StartChatCommand : InvokableCommand
{
    private readonly BeeperContext _ctx;
    private readonly string _accountId;
    private readonly string _userId;

    public StartChatCommand(BeeperContext ctx, string accountId, string userId)
    {
        _ctx = ctx;
        _accountId = accountId;
        _userId = userId;
        Name = "Start chat in Beeper";
        Icon = BeeperIcons.Send;
    }

    public override ICommandResult Invoke() => CommandActions.Run(
        async ct =>
        {
            var chat = await _ctx.Client.StartChatAsync(_accountId, _userId, ct).ConfigureAwait(false);
            await _ctx.Client.FocusAsync(new FocusBody { ChatID = chat.Id }, ct).ConfigureAwait(false);
        },
        "Opened chat in Beeper");
}

// Downloads a message attachment to a local file and reveals it in Explorer.
internal sealed partial class DownloadAttachmentCommand : InvokableCommand
{
    private readonly BeeperContext _ctx;
    private readonly string _url;

    public DownloadAttachmentCommand(BeeperContext ctx, string url, string? fileName)
    {
        _ctx = ctx;
        _url = url;
        Name = string.IsNullOrEmpty(fileName) ? "Download attachment" : $"Download {fileName}";
        Icon = BeeperIcons.Download;
    }

    public override ICommandResult Invoke() => CommandActions.Run(
        async ct =>
        {
            var response = await _ctx.Client.DownloadAssetAsync(_url, ct).ConfigureAwait(false);
            var path = ResolveLocalPath(response.SrcURL);
            if (path is not null)
            {
                RevealInExplorer(path);
            }
        },
        "Attachment downloaded");

    private static string? ResolveLocalPath(string? srcUrl)
    {
        if (string.IsNullOrEmpty(srcUrl))
        {
            return null;
        }

        if (srcUrl.StartsWith("file://", StringComparison.OrdinalIgnoreCase) &&
            Uri.TryCreate(srcUrl, UriKind.Absolute, out var uri))
        {
            return uri.LocalPath;
        }

        return srcUrl;
    }

    private static void RevealInExplorer(string path)
    {
        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = "explorer.exe",
                Arguments = $"/select,\"{path}\"",
                UseShellExecute = true,
            });
        }
        catch (Exception)
        {
            // Best effort; the file is still downloaded even if reveal fails.
        }
    }
}
