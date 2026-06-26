// Copyright (c) Microsoft Corporation
// The Microsoft Corporation licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System;
using System.Threading;
using System.Threading.Tasks;
using BeeperForCommandPalette.Api;
using Microsoft.CommandPalette.Extensions;
using Microsoft.CommandPalette.Extensions.Toolkit;

namespace BeeperForCommandPalette;

// Helpers for running an asynchronous API action from a synchronous command
// Invoke() and surfacing the outcome as a toast.
internal static class CommandActions
{
    public static ICommandResult Run(Func<CancellationToken, Task> action, string successMessage)
    {
        try
        {
            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(30));
            action(cts.Token).GetAwaiter().GetResult();
            return CommandResult.ShowToast(successMessage);
        }
        catch (BeeperApiException ex)
        {
            return CommandResult.ShowToast(ex.Message);
        }
        catch (OperationCanceledException)
        {
            return CommandResult.ShowToast("The request timed out.");
        }
        catch (Exception ex)
        {
            return CommandResult.ShowToast("Error: " + ex.Message);
        }
    }
}
