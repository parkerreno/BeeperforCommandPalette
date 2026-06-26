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

// Top-level "Connected Accounts" command. Accounts are fetched once and filtered
// locally as the user types.
internal sealed partial class AccountsPage : BeeperListPageBase
{
    private List<BeeperAccount>? _cache;

    public AccountsPage(BeeperContext ctx)
        : base(ctx)
    {
        Title = "Connected Accounts";
        Name = "Connected Accounts";
        Icon = BeeperIcons.Account;
        ShowDetails = true;
        PlaceholderText = "Filter accounts…";
    }

    protected override int DebounceMs => 0;

    protected override async Task<IListItem[]> LoadItemsAsync(string search, CancellationToken ct)
    {
        _cache ??= await Ctx.Client.ListAccountsAsync(ct).ConfigureAwait(false);

        var items = new List<IListItem>();
        foreach (var account in _cache)
        {
            if (!string.IsNullOrEmpty(search) && !MatchesSearch(account, search))
            {
                continue;
            }

            items.Add(BeeperItems.BuildAccountItem(Ctx, account));
        }

        return items.ToArray();
    }

    protected override ICommandItem EmptyState() => new ListItem(new NoOpCommand())
    {
        Title = "No connected accounts",
        Subtitle = "Connect a chat network in Beeper Desktop.",
        Icon = BeeperIcons.Account,
    };

    private static bool MatchesSearch(BeeperAccount account, string search)
    {
        return Contains(account.Network, search)
            || Contains(account.AccountID, search)
            || Contains(account.Bridge?.Type, search)
            || (account.User is not null && Contains(BeeperFormat.DisplayName(account.User), search));
    }

    private static bool Contains(string? value, string search) =>
        value is not null && value.Contains(search, StringComparison.OrdinalIgnoreCase);
}
