// Copyright (c) Microsoft Corporation
// The Microsoft Corporation licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System.Collections.Generic;
using BeeperForCommandPalette.Commands;
using BeeperForCommandPalette.Pages;
using Microsoft.CommandPalette.Extensions;
using Microsoft.CommandPalette.Extensions.Toolkit;

namespace BeeperForCommandPalette;

public partial class BeeperForCommandPaletteCommandsProvider : CommandProvider
{
    private readonly BeeperContext _ctx;

    public BeeperForCommandPaletteCommandsProvider()
    {
        Id = "BeeperForCommandPalette";
        DisplayName = "Beeper";
        Icon = BeeperIcons.App;

        _ctx = new BeeperContext();
        Settings = _ctx.Settings.Settings;
        _ctx.AuthChanged += OnAuthChanged;
    }

    public override ICommandItem[] TopLevelCommands()
    {
        var commands = new List<ICommandItem>
        {
            new CommandItem(new RecentChatsPage(_ctx))
            {
                Title = "Beeper: Recent Chats",
                Subtitle = "Browse recent chats from Beeper Desktop",
                Icon = BeeperIcons.Chat,
            },
            new CommandItem(new UnreadChatsPage(_ctx))
            {
                Title = "Beeper: Unread Chats",
                Subtitle = "See chats with unread messages",
                Icon = BeeperIcons.Unread,
            },
            new CommandItem(new ContactsPage(_ctx))
            {
                Title = "Beeper: Contacts",
                Subtitle = "Search contacts and start a chat",
                Icon = BeeperIcons.Contact,
            },
            new CommandItem(new SearchMessagesPage(_ctx))
            {
                Title = "Beeper: Search Recent Messages",
                Subtitle = "Search messages across your chats",
                Icon = BeeperIcons.Chat,
            },
            new CommandItem(new AccountsPage(_ctx))
            {
                Title = "Beeper: Connected Accounts",
                Subtitle = "View all connected messaging services",
                Icon = BeeperIcons.Account,
            },
            new CommandItem(new OpenBeeperCommand(_ctx))
            {
                Title = "Beeper: Open Beeper",
                Subtitle = "Bring Beeper Desktop to the foreground",
                Icon = BeeperIcons.Open,
            },
        };

        if (_ctx.IsSignedIn)
        {
            commands.Add(new CommandItem(new SignOutCommand(_ctx))
            {
                Title = "Beeper: Sign Out",
                Subtitle = "Disconnect this extension from Beeper Desktop",
                Icon = BeeperIcons.SignOut,
            });
        }
        else
        {
            commands.Insert(0, new CommandItem(new SignInCommand(_ctx))
            {
                Title = "Beeper: Sign In",
                Subtitle = "Authorize this extension to access Beeper Desktop",
                Icon = BeeperIcons.SignIn,
            });
        }

        return commands.ToArray();
    }

    public override void InitializeWithHost(IExtensionHost host)
    {
        ExtensionHost.Initialize(host);
        base.InitializeWithHost(host);
    }

    private void OnAuthChanged() => RaiseItemsChanged(0);
}
