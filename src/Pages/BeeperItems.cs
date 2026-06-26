// Copyright (c) Microsoft Corporation
// The Microsoft Corporation licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System.Collections.Generic;
using System.Text;
using BeeperForCommandPalette.Api;
using BeeperForCommandPalette.Commands;
using Microsoft.CommandPalette.Extensions;
using Microsoft.CommandPalette.Extensions.Toolkit;

namespace BeeperForCommandPalette.Pages;

// Builds Command Palette list items (with context menus and detail panes) from
// Beeper API models.
internal static class BeeperItems
{
    public static ListItem BuildChatItem(BeeperContext ctx, BeeperChat chat)
    {
        var title = BeeperFormat.FirstNonEmpty(chat.Title, "Untitled chat");
        var icon = chat.Type == "group" ? BeeperIcons.Group : BeeperIcons.Chat;
        var unread = chat.UnreadCount > 0 || chat.IsMarkedUnread == true;

        var subtitle = new List<string>();
        if (!string.IsNullOrEmpty(chat.Network))
        {
            subtitle.Add(chat.Network!);
        }

        var lastActivity = BeeperFormat.TimeAgo(chat.LastActivity);
        if (!string.IsNullOrEmpty(lastActivity))
        {
            subtitle.Add(lastActivity);
        }

        var tags = new List<ITag>();
        if (chat.UnreadCount > 0)
        {
            tags.Add(new Tag($"{chat.UnreadCount} unread"));
        }
        else if (chat.IsMarkedUnread == true)
        {
            tags.Add(new Tag("Unread"));
        }

        if (chat.IsMuted == true)
        {
            tags.Add(new Tag("Muted"));
        }

        if (chat.IsArchived == true)
        {
            tags.Add(new Tag("Archived"));
        }

        if (chat.IsPinned == true)
        {
            tags.Add(new Tag("Pinned"));
        }

        if (chat.Reminder is not null)
        {
            tags.Add(new Tag("Reminder"));
        }

        var more = new List<IContextItem>
        {
            new CommandContextItem(new ChatMessagesPage(ctx, chat)),
            new CommandContextItem(new ComposeMessagePage(ctx, chat.Id, ComposeMode.Send, null, null, $"Message {title}")),
            new CommandContextItem(new SetReminderPage(ctx, chat.Id, title)),
        };

        if (chat.Reminder is not null)
        {
            more.Add(new CommandContextItem(new DeleteReminderCommand(ctx, chat.Id)));
        }

        more.Add(new CommandContextItem(new MarkChatReadCommand(ctx, chat.Id, unread)));
        more.Add(new CommandContextItem(new ArchiveChatCommand(ctx, chat.Id, chat.IsArchived != true)));
        more.Add(new CommandContextItem(new CopyTextCommand(title) { Name = "Copy chat name" }));

        return new ListItem(new OpenBeeperCommand(ctx, chat.Id, name: "Open in Beeper"))
        {
            Title = title,
            Subtitle = string.Join(" · ", subtitle),
            Icon = icon,
            Tags = tags.ToArray(),
            Details = new Details { Title = title, Body = BuildChatDetails(chat) },
            MoreCommands = more.ToArray(),
        };
    }

    public static ListItem BuildMessageItem(BeeperContext ctx, BeeperMessage message, string? chatTitle, bool showChat)
    {
        var preview = BeeperFormat.MessagePreview(message);
        var sender = message.IsSender == true ? "You" : BeeperFormat.FirstNonEmpty(message.SenderName, "Unknown");
        var time = BeeperFormat.TimeAgo(message.Timestamp);

        var subtitle = new List<string> { sender };
        if (showChat && !string.IsNullOrEmpty(chatTitle))
        {
            subtitle.Add(chatTitle!);
        }

        if (!string.IsNullOrEmpty(time))
        {
            subtitle.Add(time);
        }

        var more = new List<IContextItem>
        {
            new CommandContextItem(new ComposeMessagePage(ctx, message.ChatID, ComposeMode.Reply, message.Id, null, "Reply")),
        };

        if (message.IsSender == true && !string.IsNullOrEmpty(message.Text))
        {
            more.Add(new CommandContextItem(
                new ComposeMessagePage(ctx, message.ChatID, ComposeMode.Edit, message.Id, BeeperFormat.StripHtml(message.Text), "Edit message")));
        }

        more.Add(new CommandContextItem(new AddReactionCommand(ctx, message.ChatID, message.Id, "👍")));
        more.Add(new CommandContextItem(new AddReactionCommand(ctx, message.ChatID, message.Id, "❤️")));
        more.Add(new CommandContextItem(new AddReactionCommand(ctx, message.ChatID, message.Id, "😂")));

        if (message.Attachments is not null)
        {
            foreach (var attachment in message.Attachments)
            {
                var url = BeeperFormat.FirstNonEmpty(attachment.SrcURL, attachment.Id);
                if (!string.IsNullOrEmpty(url))
                {
                    more.Add(new CommandContextItem(new DownloadAttachmentCommand(ctx, url, attachment.FileName)));
                }
            }
        }

        if (!string.IsNullOrEmpty(message.Text))
        {
            more.Add(new CommandContextItem(new CopyTextCommand(BeeperFormat.StripHtml(message.Text)) { Name = "Copy text" }));
        }

        if (message.IsSender == true)
        {
            more.Add(new CommandContextItem(new DeleteMessageCommand(ctx, message.ChatID, message.Id)) { IsCritical = true });
        }

        return new ListItem(new OpenBeeperCommand(ctx, message.ChatID, message.Id, "Open in Beeper"))
        {
            Title = string.IsNullOrEmpty(preview) ? "(no preview)" : preview,
            Subtitle = string.Join(" · ", subtitle),
            Icon = message.IsSender == true ? BeeperIcons.Send : BeeperIcons.Chat,
            Details = new Details { Title = sender, Body = BuildMessageDetails(message) },
            MoreCommands = more.ToArray(),
        };
    }

    public static ListItem BuildContactItem(BeeperContext ctx, string accountId, BeeperUser user)
    {
        var title = BeeperFormat.DisplayName(user);

        var subtitle = new List<string>();
        if (!string.IsNullOrEmpty(user.Username) && user.Username != title)
        {
            subtitle.Add("@" + user.Username);
        }

        if (!string.IsNullOrEmpty(user.PhoneNumber))
        {
            subtitle.Add(user.PhoneNumber!);
        }

        if (!string.IsNullOrEmpty(user.Email))
        {
            subtitle.Add(user.Email!);
        }

        var more = new List<IContextItem>
        {
            new CommandContextItem(new OpenBeeperCommand(ctx, name: "Open Beeper")),
            new CommandContextItem(new CopyTextCommand(user.Id) { Name = "Copy user ID" }),
        };

        if (!string.IsNullOrEmpty(user.Username))
        {
            more.Add(new CommandContextItem(new CopyTextCommand(user.Username!) { Name = "Copy username" }));
        }

        return new ListItem(new StartChatCommand(ctx, accountId, user.Id))
        {
            Title = title,
            Subtitle = string.Join(" · ", subtitle),
            Icon = BeeperIcons.Contact,
            MoreCommands = more.ToArray(),
        };
    }

    public static ListItem BuildAccountItem(BeeperContext ctx, BeeperAccount account)
    {
        var title = BeeperFormat.FirstNonEmpty(account.Network, account.Bridge?.Type, account.AccountID);

        var subtitle = new List<string>();
        if (account.User is not null)
        {
            var name = BeeperFormat.DisplayName(account.User);
            if (!string.IsNullOrEmpty(name))
            {
                subtitle.Add(name);
            }
        }

        if (!string.IsNullOrEmpty(account.Bridge?.Provider))
        {
            subtitle.Add(account.Bridge!.Provider!);
        }

        var more = new List<IContextItem>
        {
            new CommandContextItem(new OpenBeeperCommand(ctx, name: "Open Beeper")),
        };

        return new ListItem(new CopyTextCommand(account.AccountID) { Name = "Copy account ID" })
        {
            Title = title,
            Subtitle = string.Join(" · ", subtitle),
            Icon = BeeperIcons.Account,
            Details = new Details { Title = title, Body = BuildAccountDetails(account) },
            MoreCommands = more.ToArray(),
        };
    }

    private static string BuildChatDetails(BeeperChat chat)
    {
        var sb = new StringBuilder();
        sb.Append("**").Append(BeeperFormat.FirstNonEmpty(chat.Title, "Untitled chat")).Append("**\n\n");

        if (!string.IsNullOrEmpty(chat.Network))
        {
            sb.Append("Network: ").Append(chat.Network).Append("\n\n");
        }

        sb.Append("Type: ").Append(chat.Type == "group" ? "Group" : "Direct message").Append("\n\n");
        sb.Append("Unread: ").Append(chat.UnreadCount).Append("\n\n");

        if (chat.Participants is { Items.Count: > 0 })
        {
            var names = new List<string>();
            foreach (var participant in chat.Participants.Items)
            {
                names.Add(BeeperFormat.DisplayName(participant));
                if (names.Count >= 8)
                {
                    break;
                }
            }

            sb.Append("Participants: ").Append(string.Join(", ", names));
            if (chat.Participants.Total > names.Count)
            {
                sb.Append(" (+").Append(chat.Participants.Total - names.Count).Append(" more)");
            }

            sb.Append("\n\n");
        }

        if (chat.Reminder is not null)
        {
            sb.Append("Reminder: ").Append(BeeperFormat.FormatTimestamp(chat.Reminder.RemindAt)).Append("\n\n");
        }

        return sb.ToString();
    }

    private static string BuildMessageDetails(BeeperMessage message)
    {
        var sb = new StringBuilder();
        var text = BeeperFormat.StripHtml(message.Text);
        if (!string.IsNullOrEmpty(text))
        {
            sb.Append(text).Append("\n\n");
        }

        sb.Append("From: ").Append(message.IsSender == true ? "You" : BeeperFormat.FirstNonEmpty(message.SenderName, "Unknown")).Append("\n\n");

        var when = BeeperFormat.FormatTimestamp(message.Timestamp);
        if (!string.IsNullOrEmpty(when))
        {
            sb.Append("Sent: ").Append(when).Append("\n\n");
        }

        if (message.EditedTimestamp is not null)
        {
            sb.Append("_Edited_\n\n");
        }

        if (message.Attachments is { Count: > 0 })
        {
            foreach (var attachment in message.Attachments)
            {
                sb.Append("📎 ").Append(BeeperFormat.DescribeAttachment(attachment)).Append("\n\n");
            }
        }

        if (message.Reactions is { Count: > 0 })
        {
            var reactions = new List<string>();
            foreach (var reaction in message.Reactions)
            {
                reactions.Add(reaction.ReactionKey);
            }

            sb.Append("Reactions: ").Append(string.Join(" ", reactions));
        }

        return sb.ToString();
    }

    private static string BuildAccountDetails(BeeperAccount account)
    {
        var sb = new StringBuilder();
        sb.Append("**").Append(BeeperFormat.FirstNonEmpty(account.Network, account.AccountID)).Append("**\n\n");
        sb.Append("Account ID: `").Append(account.AccountID).Append("`\n\n");

        if (account.Bridge is not null)
        {
            if (!string.IsNullOrEmpty(account.Bridge.Type))
            {
                sb.Append("Bridge: ").Append(account.Bridge.Type).Append("\n\n");
            }

            if (!string.IsNullOrEmpty(account.Bridge.Provider))
            {
                sb.Append("Provider: ").Append(account.Bridge.Provider).Append("\n\n");
            }
        }

        if (account.User is not null)
        {
            sb.Append("Signed in as: ").Append(BeeperFormat.DisplayName(account.User));
        }

        return sb.ToString();
    }
}
