// Copyright (c) Microsoft Corporation
// The Microsoft Corporation licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System;
using System.Text.Json;
using BeeperForCommandPalette.Api;
using Microsoft.CommandPalette.Extensions;
using Microsoft.CommandPalette.Extensions.Toolkit;

namespace BeeperForCommandPalette.Commands;

internal enum ComposeMode
{
    Send,
    Reply,
    Edit,
}

// A page wrapping an Adaptive Card form to compose, reply to, or edit a message.
internal sealed partial class ComposeMessagePage : ContentPage
{
    private readonly ComposeForm _form;

    public ComposeMessagePage(
        BeeperContext ctx, string chatId, ComposeMode mode, string? messageId, string? initialText, string pageTitle)
    {
        _form = new ComposeForm(ctx, chatId, mode, messageId, initialText, pageTitle);
        Title = pageTitle;
        Name = pageTitle;
        Icon = mode switch
        {
            ComposeMode.Edit => BeeperIcons.Edit,
            ComposeMode.Reply => BeeperIcons.Reply,
            _ => BeeperIcons.Send,
        };
    }

    public override IContent[] GetContent() => new IContent[] { _form };
}

internal sealed partial class ComposeForm : FormContent
{
    private readonly BeeperContext _ctx;
    private readonly string _chatId;
    private readonly ComposeMode _mode;
    private readonly string? _messageId;

    public ComposeForm(
        BeeperContext ctx, string chatId, ComposeMode mode, string? messageId, string? initialText, string title)
    {
        _ctx = ctx;
        _chatId = chatId;
        _mode = mode;
        _messageId = messageId;

        var submitLabel = mode == ComposeMode.Edit ? "Save" : "Send";
        var placeholder = mode == ComposeMode.Edit ? "Edit your message…" : "Type a message…";
        TemplateJson = BuildCard(title, placeholder, initialText ?? string.Empty, submitLabel);
    }

    public override ICommandResult SubmitForm(string inputs)
    {
        var text = ExtractString(inputs, "message");
        if (string.IsNullOrWhiteSpace(text))
        {
            return CommandResult.ShowToast("Message can't be empty.");
        }

        return CommandActions.Run(
            async ct =>
            {
                switch (_mode)
                {
                    case ComposeMode.Edit:
                        await _ctx.Client.EditMessageAsync(_chatId, _messageId!, text, ct).ConfigureAwait(false);
                        break;
                    case ComposeMode.Reply:
                        await _ctx.Client.SendMessageAsync(
                            _chatId, new SendMessageBody { Text = text, ReplyToMessageID = _messageId }, ct).ConfigureAwait(false);
                        break;
                    default:
                        await _ctx.Client.SendMessageAsync(
                            _chatId, new SendMessageBody { Text = text }, ct).ConfigureAwait(false);
                        break;
                }
            },
            _mode == ComposeMode.Edit ? "Message saved" : "Message sent");
    }

    internal static string ExtractString(string inputs, string key)
    {
        try
        {
            using var doc = JsonDocument.Parse(inputs);
            if (doc.RootElement.ValueKind == JsonValueKind.Object &&
                doc.RootElement.TryGetProperty(key, out var element))
            {
                return element.ValueKind == JsonValueKind.String ? element.GetString() ?? string.Empty : element.ToString();
            }
        }
        catch (JsonException)
        {
            // Fall through to empty.
        }

        return string.Empty;
    }

    private static string BuildCard(string title, string placeholder, string initialText, string submitLabel)
    {
        return $$"""
        {"$schema":"http://adaptivecards.io/schemas/adaptive-card.json","type":"AdaptiveCard","version":"1.5","body":[{"type":"TextBlock","text":"{{CardHelper.Escape(title)}}","size":"Medium","weight":"Bolder","wrap":true},{"type":"Input.Text","id":"message","placeholder":"{{CardHelper.Escape(placeholder)}}","isMultiline":true,"value":"{{CardHelper.Escape(initialText)}}"}],"actions":[{"type":"Action.Submit","title":"{{CardHelper.Escape(submitLabel)}}"}]}
        """;
    }
}
