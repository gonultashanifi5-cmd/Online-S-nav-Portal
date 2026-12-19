using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OnlineSinavPortali.Repositories;
using OnlineSinavPortali.ViewModels;

namespace OnlineSinavPortali.Controllers;

[Authorize(Roles = Models.User.StudentRole)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class StudentController(StudentExamRepository exams) : Controller
{
    private int StudentId => int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : 0;

    [HttpGet]
    public async Task<IActionResult> Index(int? courseId)
    {
        var dashboard = await exams.GetDashboardAsync(StudentId);
        return View(dashboard with { SelectedCourseId = courseId });
    }

    [HttpGet]
    public async Task<IActionResult> Preview(int id)
    {
        if (await exams.FindAttemptIdAsync(StudentId, id) is int attemptId)
        {
            return RedirectToAction(nameof(Take), new { id = attemptId });
        }

        var exam = await exams.GetAvailableExamAsync(StudentId, id);
        return exam is null ? NotFound() : View(exam);
    }

    [HttpGet]
    public async Task<IActionResult> Results() => View(await exams.GetCompletedAttemptsAsync(StudentId));

    [HttpPost]
    public async Task<IActionResult> Start(int id)
    {
        return await exams.StartAsync(StudentId, id) is int attemptId
            ? RedirectToAction(nameof(Take), new { id = attemptId })
            : NotFound();
    }

    [HttpGet]
    public async Task<IActionResult> Take(int id)
    {
        var attempt = await exams.GetAttemptAsync(StudentId, id);
        if (attempt is null)
        {
            return NotFound();
        }

        if (attempt.SubmittedAtUtc.HasValue || await exams.EnsureDeadlineAsync(StudentId, id) is not { } deadline)
        {
            return RedirectToAction(nameof(Result), new { id });
        }

        return View(new StudentExamViewModel(id, attempt.Title, attempt.CourseName, deadline,
            await exams.GetQuestionsAsync(StudentId, id)));
    }

    [HttpPost]
    public async Task<IActionResult> SaveAnswer(int id, int questionId, int option)
    {
        if (!ModelState.IsValid || questionId <= 0 || option is < 0 or > 4)
        {
            return BadRequest();
        }

        if (await exams.SaveAnswerAsync(StudentId, id, questionId, option))
        {
            return NoContent();
        }

        return await exams.GetAttemptAsync(StudentId, id) switch
        {
            null => NotFound(),
            { SubmittedAtUtc: not null } => StatusCode(StatusCodes.Status410Gone),
            _ => Conflict()
        };
    }

    [HttpPost]
    public async Task<IActionResult> Submit(int id, [FromForm(Name = "answers")] Dictionary<int, int>? answers)
    {
        var attempt = await exams.GetAttemptAsync(StudentId, id);
        if (attempt is null)
        {
            return NotFound();
        }

        if (!attempt.SubmittedAtUtc.HasValue)
        {
            await exams.EnsureDeadlineAsync(StudentId, id);
            if (!ModelState.IsValid || !await exams.SubmitAsync(StudentId, id, answers ?? []))
            {
                return BadRequest();
            }
        }

        return RedirectToAction(nameof(Result), new { id });
    }

    [HttpGet]
    public async Task<IActionResult> Result(int id)
    {
        var attempt = await exams.GetAttemptAsync(StudentId, id);
        if (attempt is null)
        {
            return NotFound();
        }

        return attempt.SubmittedAtUtc.HasValue ? View(attempt) : RedirectToAction(nameof(Take), new { id });
    }

    [HttpGet]
    public async Task<IActionResult> Photo(int id, int questionId)
    {
        var photo = await exams.GetPhotoAsync(StudentId, id, questionId);
        if (photo is null)
        {
            return NotFound();
        }

        Response.Headers["X-Content-Type-Options"] = "nosniff";
        return File(photo.Data, photo.ContentType);
    }
}
