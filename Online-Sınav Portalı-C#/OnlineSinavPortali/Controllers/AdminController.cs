using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OnlineSinavPortali.Models;
using OnlineSinavPortali.Repositories;
using OnlineSinavPortali.ViewModels;

namespace OnlineSinavPortali.Controllers;

[Authorize(Roles = Models.User.AdminRole)]
public sealed class AdminController(
    GenericRepository<Course> courses,
    GenericRepository<Exam> exams,
    QuestionRepository questions,
    ExamActivityRepository activity,
    IMapper mapper) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var courseCount = await courses.Query().CountAsync();
        var examCount = await exams.Query().CountAsync();
        var questionCount = await questions.Query().CountAsync();
        var recent = await mapper.ProjectTo<ExamRow>(exams.Query().OrderByDescending(exam => exam.Id).Take(5))
            .ToListAsync();

        return View(new DashboardViewModel(courseCount, examCount, questionCount, recent, await activity.GetSnapshotAsync()));
    }

    [HttpGet]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> LiveActivity() => PartialView("_ExamActivity", await activity.GetSnapshotAsync());
}
