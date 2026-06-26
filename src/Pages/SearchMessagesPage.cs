// Copyright (c) Microsoft Corporation
// The Microsoft Corporation licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.CommandPalette.Extensions;
using Microsoft.CommandPalette.Extensions.Toolkit;

namespace BeeperForCommandPalette.Pages;

// Sender filter for the message search page.
internal sealed partial class SenderFilters : Filters
{
    public override IFilterItem[] GetFilters() => new IFilterItem[]
    {
        new Filter { Id = "all", Name = "All messages", Icon = BeeperIcons.Chat },
        new Filter { Id = "me", Name = "From me", Icon = BeeperIcons.Send },
        new Filter { Id = "others", Name = "From others", Icon = BeeperIcons.Contact },
    };
}

// Top-level "Search Recent Messages" command, backed by /v1/messages/search.
internal sealed partial class SearchMessagesPage : BeeperListPageBase
{
    private const int MessageLimit = 50;

    private readonly SenderFilters _filters = new();
    private string? _lastFilterId;

    public SearchMessagesPage(BeeperContext ctx)
        : base(ctx)
    {
        Title = "Search Recent Messages";
        Name = "Search Recent Messages";
        Icon = BeeperIcons.Chat;
        ShowDetails = true;
        PlaceholderText = "Search messages…";

        _filters.CurrentFilterId = "all";
        _lastFilterId = _filters.CurrentFilterId;
        Filters = _filters;
    }

    protected override int DebounceMs => 300;

    protected override void OnBeforeGetItems()
    {
        var id = _filters.CurrentFilterId;
        if (id != _lastFilterId)
        {
            _lastFilterId = id;
            Reload();
        }
    }

    protected override async Task<IListItem[]> LoadItemsAsync(string search, CancellationToken ct)
    {
        var sender = _filters.CurrentFilterId switch
        {
            "me" => "me",
            "others" => "others",
            _ => null,
        };

        var response = await Ctx.Client.SearchMessagesAsync(
            query: string.IsNullOrWhiteSpace(search) ? null : search,
            sender: sender,
            limit: MessageLimit,
            ct: ct).ConfigureAwait(false);

        var items = new List<IListItem>(response.Items.Count);
        foreach (var message in response.Items)
        {
            items.Add(BeeperItems.BuildMessageItem(Ctx, message, chatTitle: null, showChat: false));
        }

        return items.ToArray();
    }

    protected override ICommandItem EmptyState() => new ListItem(new NoOpCommand())
    {
        Title = "No messages found",
        Icon = BeeperIcons.Chat,
    };
}
