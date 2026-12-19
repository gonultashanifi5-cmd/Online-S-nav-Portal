using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using OnlineSinavPortali.Models;

namespace OnlineSinavPortali.Hubs;

[Authorize(Roles = User.AdminRole)]
public sealed class ExamActivityHub : Hub<IExamActivityClient>
{
}

public interface IExamActivityClient
{
    Task ActivityChanged();
}
