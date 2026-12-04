using Medical.Application.Abstractions.Authentication;
using Medical.Application.Abstractions.Messaging;

namespace Medical.Application.Features.Schedules.DeleteSchedule;

[RequireRoles(Roles.Doctor, Roles.Administrator)]
public sealed record DeleteScheduleCommand(Guid ScheduleId) : ICommand;
