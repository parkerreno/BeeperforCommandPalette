// Copyright (c) Microsoft Corporation
// The Microsoft Corporation licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System;
using System.Threading;
using System.Threading.Tasks;
using BeeperForCommandPalette.Api;
using Microsoft.CommandPalette.Extensions;
using Microsoft.CommandPalette.Extensions.Toolkit;

namespace BeeperForCommandPalette.Commands;

// Brings Beeper Desktop to the foreground, optionally jumping to a chat/message.
internal sealed partial class OpenBeeperCommand : InvokableCommand
{
    private readonly BeeperContext _ctx;
    private readonly string? _chatId;
    private readonly string? _messageId;

    public OpenBeeperCommand(BeeperContext ctx, string? chatId = null, string? messageId = null, string? name = null)
    {
        _ctx = ctx;
        _chatId = chatId;
        _messageId = messageId;
        Name = name ?? "Open Beeper";
        Icon = BeeperIcons.Open;
    }

    public override ICommandResult Invoke()
    {
        return CommandActions.Run(
            ct => _ctx.Client.FocusAsync(new FocusBody { ChatID = _chatId, MessageID = _messageId }, ct),
            "Opened Beeper");
    }
}

// Starts the interactive OAuth sign-in flow in the background and reports the
// result via a toast, so the palette stays responsive while the browser opens.
internal sealed partial class SignInCommand : InvokableCommand
{
    private readonly BeeperContext _ctx;

    public SignInCommand(BeeperContext ctx)
    {
        _ctx = ctx;
        Name = "Sign in to Beeper";
        Icon = BeeperIcons.SignIn;
    }

    public override ICommandResult Invoke()
    {
        _ = Task.Run(async () =>
        {
            try
            {
                using var cts = new CancellationTokenSource(TimeSpan.FromMinutes(4));
                await _ctx.Client.SignInAsync(cts.Token).ConfigureAwait(false);
                _ctx.NotifyAuthChanged();
                new ToastStatusMessage("Signed in to Beeper").Show();
            }
            catch (Exception ex)
            {
                new ToastStatusMessage("Beeper sign-in failed: " + ex.Message).Show();
            }
        });

        return CommandResult.ShowToast("Opening your browser to sign in to Beeper…");
    }
}

// Clears stored tokens.
internal sealed partial class SignOutCommand : InvokableCommand
{
    private readonly BeeperContext _ctx;

    public SignOutCommand(BeeperContext ctx)
    {
        _ctx = ctx;
        Name = "Sign out of Beeper";
        Icon = BeeperIcons.SignOut;
    }

    public override ICommandResult Invoke()
    {
        _ctx.Client.SignOut();
        _ctx.NotifyAuthChanged();
        return CommandResult.ShowToast("Signed out of Beeper");
    }
}
