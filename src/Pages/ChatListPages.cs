// Copyright (c) Microsoft Corporation
// The Microsoft Corporation licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.CommandPalette.Extensions;
using Microsoft.CommandPalette.Extensions.Toolkit;

namespace BeeperForCommandPalette.Pages;

// Shared implementation for chat list pages backed by /v1/chats/search.
internal abstract partial class ChatListPageBase : BeeperListPageBase
{
    private const int ChatLimit = 50;

    protected ChatListPageBase(BeeperContext ctx)
        : base(ctx)
    {
        ShowDetails = true;
    }

    protected virtual bool UnreadOnly => false;

    protected override async Task<IListItem[]> LoadItemsAsync(string search, CancellationToken ct)
    {
        var response = await Ctx.Client.SearchChatsAsync(
            query: string.IsNullOrWhiteSpace(search) ? null : search,
            inbox: "primary",
            unreadOnly: UnreadOnly ? true : null,
            limit: ChatLimit,
            ct: ct).ConfigureAwait(false);

        var items = new List<IListItem>(response.Items.Count);
        foreach (var chat in response.Items)
        {
            items.Add(BeeperItems.BuildChatItem(Ctx, chat));
        }

        return items.ToArray();
    }
}

// Top-level "Recent Chats" command.
internal sealed partial class RecentChatsPage : ChatListPageBase
{
    public RecentChatsPage(BeeperContext ctx)
        : base(ctx)
    {
        Title = "Recent Chats";
        Name = "Recent Chats";
        Icon = BeeperIcons.Chat;
        PlaceholderText = "Search chats…";
    }

    protected override ICommandItem EmptyState() => new ListItem(new NoOpCommand())
    {
        Title = "No chats found",
        Icon = BeeperIcons.Chat,
    };
}

// Top-level "Unread Chats" command.
internal sealed partial class UnreadChatsPage : ChatListPageBase
{
    public UnreadChatsPage(BeeperContext ctx)
        : base(ctx)
    {
        Title = "Unread Chats";
        Name = "Unread Chats";
        Icon = BeeperIcons.Unread;
        PlaceholderText = "Search unread chats…";
    }

    protected override bool UnreadOnly => true;

    protected override ICommandItem EmptyState() => new ListItem(new NoOpCommand())
    {
        Title = "You're all caught up",
        Subtitle = "No unread chats.",
        Icon = BeeperIcons.MarkRead,
    };
}
