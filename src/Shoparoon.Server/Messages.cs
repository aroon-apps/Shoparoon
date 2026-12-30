using System.Resources;

namespace Shoparoon.Server;

internal static class Messages
{
    private static readonly ResourceManager _resources = new("Shoparoon.Server.Messages", typeof(Messages).Assembly);

    internal static string InvitationSubject => _resources.GetString(nameof(InvitationSubject))!;
    internal static string InvitationBody => _resources.GetString(nameof(InvitationBody))!;
    internal static string ListSubject => _resources.GetString(nameof(ListSubject))!;
    internal static string ListBody => _resources.GetString(nameof(ListBody))!;
}