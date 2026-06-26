// Copyright (c) Microsoft Corporation
// The Microsoft Corporation licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace BeeperForCommandPalette.Api;

// Source-generated JSON metadata. The project is AOT-compatible and trimmed in
// Release, so all (de)serialization must go through this context rather than
// reflection-based System.Text.Json.
[JsonSourceGenerationOptions(
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(BeeperUser))]
[JsonSerializable(typeof(BeeperAccount))]
[JsonSerializable(typeof(List<BeeperAccount>))]
[JsonSerializable(typeof(BeeperChat))]
[JsonSerializable(typeof(BeeperMessage))]
[JsonSerializable(typeof(BeeperReaction))]
[JsonSerializable(typeof(BeeperAttachment))]
[JsonSerializable(typeof(CursorResponse<BeeperChat>))]
[JsonSerializable(typeof(CursorResponse<BeeperMessage>))]
[JsonSerializable(typeof(CursorResponse<BeeperUser>))]
[JsonSerializable(typeof(ContactSearchResponse))]
[JsonSerializable(typeof(FocusResponse))]
[JsonSerializable(typeof(InfoResponse))]
[JsonSerializable(typeof(MessageSendResponse))]
[JsonSerializable(typeof(BeeperApiError))]
[JsonSerializable(typeof(FocusBody))]
[JsonSerializable(typeof(ArchiveBody))]
[JsonSerializable(typeof(SendMessageBody))]
[JsonSerializable(typeof(EditMessageBody))]
[JsonSerializable(typeof(ReminderBody))]
[JsonSerializable(typeof(CreateChatBody))]
[JsonSerializable(typeof(ChatStartBody))]
[JsonSerializable(typeof(AddReactionBody))]
[JsonSerializable(typeof(AssetUploadResponse))]
[JsonSerializable(typeof(AssetDownloadBody))]
[JsonSerializable(typeof(AssetDownloadResponse))]
[JsonSerializable(typeof(Dictionary<string, object>))]
public sealed partial class BeeperJsonContext : JsonSerializerContext
{
}
