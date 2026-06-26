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

// Top-level "Contacts" command. Searches contacts across all connected accounts
// and lets the user start a chat.
internal sealed partial class ContactsPage : BeeperListPageBase
{
    private List<BeeperAccount>? _accounts;

    public ContactsPage(BeeperContext ctx)
        : base(ctx)
    {
        Title = "Contacts";
        Name = "Contacts";
        Icon = BeeperIcons.Contact;
        PlaceholderText = "Search contacts…";
    }

    protected override int DebounceMs => 300;

    protected override async Task<IListItem[]> LoadItemsAsync(string search, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(search))
        {
            return Array.Empty<IListItem>();
        }

        _accounts ??= await Ctx.Client.ListAccountsAsync(ct).ConfigureAwait(false);

        var items = new List<IListItem>();
        var seen = new HashSet<string>(StringComparer.Ordinal);

        foreach (var account in _accounts)
        {
            ct.ThrowIfCancellationRequested();

            List<BeeperUser> users;
            try
            {
                users = await Ctx.Client.SearchContactsAsync(account.AccountID, search, ct).ConfigureAwait(false);
            }
            catch (BeeperApiException ex) when (ex.Unauthorized || ex.NotConnected)
            {
                throw;
            }
            catch (BeeperApiException)
            {
                // A single account's contact search failing shouldn't break the others.
                continue;
            }

            foreach (var user in users)
            {
                if (seen.Add(account.AccountID + "|" + user.Id))
                {
                    items.Add(BeeperItems.BuildContactItem(Ctx, account.AccountID, user));
                }
            }
        }

        return items.ToArray();
    }

    protected override ICommandItem EmptyState()
    {
        if (string.IsNullOrWhiteSpace(SearchText))
        {
            return new ListItem(new NoOpCommand())
            {
                Title = "Search your contacts",
                Subtitle = "Type a name to search across your connected accounts.",
                Icon = BeeperIcons.Contact,
            };
        }

        return new ListItem(new NoOpCommand())
        {
            Title = "No contacts found",
            Icon = BeeperIcons.Contact,
        };
    }
}
