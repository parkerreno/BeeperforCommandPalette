// Copyright (c) Microsoft Corporation
// The Microsoft Corporation licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System;
using System.Threading;
using System.Threading.Tasks;
using BeeperForCommandPalette.Api;
using BeeperForCommandPalette.Commands;
using Microsoft.CommandPalette.Extensions;
using Microsoft.CommandPalette.Extensions.Toolkit;

namespace BeeperForCommandPalette.Pages;

// Base class for the extension's list pages. Loads data asynchronously on first
// render and on search changes (debounced), manages the loading indicator, and
// renders friendly empty / not-signed-in / not-connected states.
[System.Diagnostics.CodeAnalysis.SuppressMessage(
    "Reliability",
    "CA1001:Types that own disposable fields should be disposable",
    Justification = "The CancellationTokenSource is replaced and disposed on each load; the page is owned by the host for the lifetime of the extension.")]
internal abstract partial class BeeperListPageBase : DynamicListPage
{
    private readonly object _gate = new();
    private IListItem[] _items = Array.Empty<IListItem>();
    private CancellationTokenSource? _cts;
    private bool _loadStarted;

    protected BeeperListPageBase(BeeperContext ctx)
    {
        Ctx = ctx;
    }

    protected BeeperContext Ctx { get; }

    protected virtual int DebounceMs => 200;

    public override IListItem[] GetItems()
    {
        OnBeforeGetItems();

        if (!_loadStarted)
        {
            _loadStarted = true;
            TriggerLoad(SearchText ?? string.Empty);
        }

        return _items;
    }

    // Hook for subclasses to react to external state (e.g., filter changes) on the
    // host's render pass. Kept cheap as GetItems is a hot path.
    protected virtual void OnBeforeGetItems()
    {
    }

    public override void UpdateSearchText(string oldSearch, string newSearch)
    {
        _loadStarted = true;
        TriggerLoad(newSearch);
    }

    // Re-runs the current query (used by retry actions and external refreshes).
    public void Reload() => TriggerLoad(SearchText ?? string.Empty);

    protected abstract Task<IListItem[]> LoadItemsAsync(string search, CancellationToken ct);

    protected virtual ICommandItem EmptyState() =>
        new ListItem(new NoOpCommand()) { Title = "No results", Icon = BeeperIcons.App };

    private void TriggerLoad(string search)
    {
        CancellationTokenSource cts;
        lock (_gate)
        {
            _cts?.Cancel();
            _cts?.Dispose();
            _cts = new CancellationTokenSource();
            cts = _cts;
        }

        var token = cts.Token;
        IsLoading = true;

        _ = Task.Run(async () =>
        {
            try
            {
                if (DebounceMs > 0)
                {
                    await Task.Delay(DebounceMs, token).ConfigureAwait(false);
                }

                var items = await LoadItemsAsync(search, token).ConfigureAwait(false);
                if (token.IsCancellationRequested)
                {
                    return;
                }

                _items = items;
                EmptyContent = items.Length == 0 ? EmptyState() : null!;
                IsLoading = false;
                RaiseItemsChanged(items.Length);
            }
            catch (OperationCanceledException)
            {
                // Superseded by a newer query.
            }
            catch (BeeperApiException ex)
            {
                if (token.IsCancellationRequested)
                {
                    return;
                }

                _items = Array.Empty<IListItem>();
                EmptyContent = ErrorState(ex);
                IsLoading = false;
                RaiseItemsChanged(0);
            }
            catch (Exception ex)
            {
                if (token.IsCancellationRequested)
                {
                    return;
                }

                _items = Array.Empty<IListItem>();
                EmptyContent = ErrorState(new BeeperApiException(ex.Message));
                IsLoading = false;
                RaiseItemsChanged(0);
            }
        });
    }

    private ListItem ErrorState(BeeperApiException ex)
    {
        if (ex.Unauthorized)
        {
            return new ListItem(new SignInCommand(Ctx))
            {
                Title = "Sign in to Beeper",
                Subtitle = "Authorize this extension to access your Beeper Desktop.",
                Icon = BeeperIcons.SignIn,
            };
        }

        var title = ex.NotConnected ? "Beeper Desktop isn't reachable" : "Something went wrong";
        return new ListItem(new AnonymousCommand(Reload) { Result = CommandResult.KeepOpen() })
        {
            Title = title,
            Subtitle = ex.Message,
            Icon = BeeperIcons.Warning,
        };
    }
}
