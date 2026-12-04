using System.Text;
using Medical.Application.Abstractions.Notifications;

namespace Medical.Application.Tests.Fakes;

internal sealed class FakeCalendarInviteWriter : ICalendarInviteWriter
{
    public List<CalendarInvite> Written { get; } = [];

    public byte[] Write(CalendarInvite invite)
    {
        Written.Add(invite);
        return Encoding.UTF8.GetBytes(invite.ToString());
    }
}
