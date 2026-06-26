// Copyright (c) Microsoft Corporation
// The Microsoft Corporation licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System;
using System.Globalization;
using Microsoft.CommandPalette.Extensions;
using Microsoft.CommandPalette.Extensions.Toolkit;

namespace BeeperForCommandPalette.Commands;

// A page wrapping an Adaptive Card form for setting a chat reminder.
internal sealed partial class SetReminderPage : ContentPage
{
    private readonly ReminderForm _form;

    public SetReminderPage(BeeperContext ctx, string chatId, string chatTitle)
    {
        _form = new ReminderForm(ctx, chatId, chatTitle);
        Title = "Set reminder";
        Name = "Set reminder";
        Icon = BeeperIcons.Reminder;
    }

    public override IContent[] GetContent() => new IContent[] { _form };
}

internal sealed partial class ReminderForm : FormContent
{
    private readonly BeeperContext _ctx;
    private readonly string _chatId;

    public ReminderForm(BeeperContext ctx, string chatId, string chatTitle)
    {
        _ctx = ctx;
        _chatId = chatId;

        var tomorrow = DateTimeOffset.Now.AddDays(1);
        TemplateJson = BuildCard(chatTitle, tomorrow.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), "09:00");
    }

    public override ICommandResult SubmitForm(string inputs)
    {
        var date = ComposeForm.ExtractString(inputs, "date");
        var time = ComposeForm.ExtractString(inputs, "time");
        var dismiss = string.Equals(ComposeForm.ExtractString(inputs, "dismiss"), "true", StringComparison.OrdinalIgnoreCase);

        if (string.IsNullOrWhiteSpace(date))
        {
            return CommandResult.ShowToast("Please choose a date for the reminder.");
        }

        if (string.IsNullOrWhiteSpace(time))
        {
            time = "09:00";
        }

        if (!DateTime.TryParse(
                date + " " + time, CultureInfo.InvariantCulture, DateTimeStyles.AssumeLocal, out var when))
        {
            return CommandResult.ShowToast("Couldn't understand that date and time.");
        }

        var remindAt = new DateTimeOffset(when);
        if (remindAt <= DateTimeOffset.Now)
        {
            return CommandResult.ShowToast("Pick a time in the future.");
        }

        return CommandActions.Run(
            ct => _ctx.Client.CreateReminderAsync(_chatId, remindAt, dismiss, ct),
            "Reminder set");
    }

    private static string BuildCard(string chatTitle, string defaultDate, string defaultTime)
    {
        var heading = $"Remind me about \u201C{chatTitle}\u201D";
        return $$"""
        {"$schema":"http://adaptivecards.io/schemas/adaptive-card.json","type":"AdaptiveCard","version":"1.5","body":[{"type":"TextBlock","text":"{{CardHelper.Escape(heading)}}","size":"Medium","weight":"Bolder","wrap":true},{"type":"Input.Date","id":"date","label":"Date","value":"{{CardHelper.Escape(defaultDate)}}"},{"type":"Input.Time","id":"time","label":"Time","value":"{{CardHelper.Escape(defaultTime)}}"},{"type":"Input.Toggle","id":"dismiss","title":"Cancel if someone messages first","valueOn":"true","valueOff":"false","value":"false"}],"actions":[{"type":"Action.Submit","title":"Set reminder"}]}
        """;
    }
}
