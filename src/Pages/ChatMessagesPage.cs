// Copyright (c) Microsoft Corporation
// The Microsoft Corporation licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using BeeperForCommandPalette.Api;
using Microsoft.CommandPalette.Extensions;
using Microsoft.CommandPalette.Extensions.Toolkit;

namespace BeeperForCommandPalette.Pages;

// Drill-in view of a single chat's recent messages. Messages are fetched once and
// filtered locally as the user types.
internal sealed partial class ChatMessagesPage : BeeperListPageBase
{
    private const int MessageLimit = 50;

    private readonly BeeperChat _chat;
    private List<BeeperMessage>? _cache;

    public ChatMessagesPage(BeeperContext ctx, BeeperChat chat)
        : base(ctx)
    {
        _chat = chat;
        Title = BeeperFormat.FirstNonEmpty(chat.Title, "Chat");
        Name = "View messages";
        Icon = chat.Type == "group" ? BeeperIcons.Group : BeeperIcons.Chat;
        ShowDetails = true;
        PlaceholderText = "Filter messages…";
    }

    protected override int DebounceMs => 0;

    protected override async Task<IListItem[]> LoadItemsAsync(string search, CancellationToken ct)
    {
        if (_cache is null)
        {
            var response = await Ctx.Client.ListChatMessagesAsync(_chat.Id, MessageLimit, ct).ConfigureAwait(false);
            _cache = response.Items;
        }

        var items = new List<IListItem>();

        // Newest first.
        for (var i = _cache.Count - 1; i >= 0; i--)
        {
            var message = _cache[i];
            if (!string.IsNullOrEmpty(search) && !MatchesSearch(message, search))
            {
                continue;
            }

            items.Add(BeeperItems.BuildMessageItem(Ctx, message, _chat.Title, showChat: false));
        }

        return items.ToArray();
    }

    protected override ICommandItem EmptyState() => new ListItem(new NoOpCommand())
    {
        Title = "No messages",
        Icon = BeeperIcons.Chat,
    };

    private static bool MatchesSearch(BeeperMessage message, string search)
    {
        var text = BeeperFormat.StripHtml(message.Text);
        if (text.Contains(search, StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        return message.SenderName is not null &&
            message.SenderName.Contains(search, StringComparison.OrdinalIgnoreCase);
    }
}
