using System.Resources;

namespace Shoparoon.Server;

internal static class Messages
{
    private static readonly ResourceManager Resources = new("Shoparoon.Server.Messages", typeof(Messages).Assembly);
    internal static string InvitationSubject => Resources.GetString(nameof(InvitationSubject))!;
    internal static string InvitationBody => Resources.GetString(nameof(InvitationBody))!;
}
