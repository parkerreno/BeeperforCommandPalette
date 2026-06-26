// Copyright (c) Microsoft Corporation
// The Microsoft Corporation licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using Microsoft.CommandPalette.Extensions.Toolkit;

namespace BeeperForCommandPalette;

// Centralized Segoe Fluent / MDL2 glyph icons used throughout the extension.
internal static class BeeperIcons
{
    public static IconInfo App => IconHelpers.FromRelativePath("Assets\\StoreLogo.png");

    public static IconInfo Chat { get; } = new("\uE8BD");        // Message

    public static IconInfo Group { get; } = new("\uE716");       // People

    public static IconInfo Contact { get; } = new("\uE77B");     // Contact

    public static IconInfo Account { get; } = new("\uE8D7");     // ContactInfo

    public static IconInfo Send { get; } = new("\uE724");        // Send

    public static IconInfo Reply { get; } = new("\uE8CA");       // MailReply

    public static IconInfo Edit { get; } = new("\uE70F");        // Edit

    public static IconInfo Delete { get; } = new("\uE74D");      // Delete

    public static IconInfo Open { get; } = new("\uE8A7");        // OpenInNewWindow

    public static IconInfo Archive { get; } = new("\uE7B8");     // Archive

    public static IconInfo Unarchive { get; } = new("\uE7B8");   // Archive

    public static IconInfo MarkRead { get; } = new("\uE73E");    // CheckMark

    public static IconInfo MarkUnread { get; } = new("\uE891");  // FilledCircle

    public static IconInfo Reminder { get; } = new("\uE787");    // Calendar

    public static IconInfo Reaction { get; } = new("\uE76E");    // Emoji2

    public static IconInfo Attachment { get; } = new("\uE723");  // Attach

    public static IconInfo Download { get; } = new("\uE896");    // Download

    public static IconInfo SignIn { get; } = new("\uE8FA");      // Permissions

    public static IconInfo SignOut { get; } = new("\uE7E8");     // SignOut / PowerButton

    public static IconInfo Settings { get; } = new("\uE713");    // Settings

    public static IconInfo Refresh { get; } = new("\uE72C");     // Refresh

    public static IconInfo Warning { get; } = new("\uE7BA");     // Warning

    public static IconInfo Unread { get; } = new("\uEA8F");      // UnreadMail / badge
}
