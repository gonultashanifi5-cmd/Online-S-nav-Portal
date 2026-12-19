using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using OnlineSinavPortali.Authentication;
using OnlineSinavPortali.Models;
using OnlineSinavPortali.Repositories;
using OnlineSinavPortali.ViewModels;

namespace OnlineSinavPortali.Controllers;

[Authorize(Policy = PortalPolicies.ManageQuestions)]
public sealed class ExamsController(
    GenericRepository<Exam> exams,
    GenericRepository<Course> courses,
    QuestionRepository questions,
    StudentExamRepository studentExams,
    IMapper mapper) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index() =>
        View(await mapper.ProjectTo<ExamRow>(exams.Query().OrderByDescending(exam => exam.Id)).ToListAsync());

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var exam = await mapper.ProjectTo<ExamRow>(exams.Query().Where(exam => exam.Id == id)).SingleOrDefaultAsync();
        if (exam is null)
        {
            return NotFound();
        }

        var rows = await questions.ListForExamAsync(id);
        return View(new ExamDetailsViewModel(exam, new QuestionFormViewModel(), rows));
    }

    [HttpGet]
    [Authorize(Roles = Models.User.AdminRole)]
    public async Task<IActionResult> Assign(int id)
    {
        var model = await studentExams.GetAssignmentsAsync(id);
        return model is null ? NotFound() : View(model);
    }

    [HttpPost]
    [Authorize(Roles = Models.User.AdminRole)]
    public async Task<IActionResult> Assign(int id, int studentId)
    {
        if (await studentExams.AssignAsync(id, studentId))
        {
            TempData["Success"] = "Sınav öğrenciye atandı.";
        }
        else
        {
            TempData["Error"] = "Atama yapılamadı. Sınavda soru ve seçilen öğrencinin aktif hesabı olmalı.";
        }

        return RedirectToAction(nameof(Assign), new { id });
    }

    [HttpPost]
    [Authorize(Roles = Models.User.AdminRole)]
    public async Task<IActionResult> RemoveAssignment(int id, int studentId)
    {
        await studentExams.RemoveAssignmentAsync(id, studentId);
        return RedirectToAction(nameof(Assign), new { id });
    }

    [HttpGet]
    [Authorize(Roles = Models.User.AdminRole)]
    public async Task<IActionResult> Form(int id = 0)
    {
        var exam = id == 0 ? new Exam { DurationMinutes = 40 } : await exams.GetByIdAsync(id);
        if (exam is null)
        {
            return NotFound();
        }

        return View(await WithCoursesAsync(mapper.Map<ExamFormViewModel>(exam)));
    }

    [HttpPost]
    [Authorize(Roles = Models.User.AdminRole)]
    public async Task<IActionResult> Save(ExamFormViewModel model)
    {
        if (ModelState.IsValid && !await courses.Query().AnyAsync(course => course.Id == model.CourseId))
        {
            ModelState.AddModelError(nameof(model.CourseId), "Listeden geçerli bir ders seçin.");
        }

        if (ModelState.IsValid && model.IsPublished &&
            !await questions.Query().AnyAsync(question => question.ExamId == model.Id))
        {
            ModelState.AddModelError(nameof(model.IsPublished), "Sınavı öğrencilere açmadan önce en az bir soru ekleyin.");
        }

        if (!ModelState.IsValid)
        {
            return View(nameof(Form), await WithCoursesAsync(model));
        }

        var exam = model.Id == 0 ? new Exam() : await exams.GetByIdAsync(model.Id);
        if (exam is null)
        {
            return NotFound();
        }

        mapper.Map(model, exam);
        try
        {
            if (model.Id == 0)
            {
                await exams.AddAsync(exam);
            }
            else
            {
                await exams.SaveAsync();
            }
        }
        catch (DbUpdateException exception) when (exception.InnerException is SqlException { Number: 547 })
        {
            ModelState.AddModelError(nameof(model.CourseId), "Seçilen ders silindi. Başka bir ders seçin.");
            return View(nameof(Form), await WithCoursesAsync(model));
        }

        TempData["Success"] = "Sınav kaydedildi.";
        return RedirectToAction(nameof(Details), new { id = exam.Id });
    }

    [HttpPost]
    [Authorize(Roles = Models.User.AdminRole)]
    public async Task<IActionResult> Delete(int id)
    {
        var exam = await exams.GetByIdAsync(id);
        if (exam is null)
        {
            return NotFound();
        }

        try
        {
            await exams.DeleteAsync(exam);
        }
        catch (DbUpdateConcurrencyException)
        {
            return NotFound();
        }
        TempData["Success"] = "Sınav ve bağlı soruları silindi.";
        return RedirectToAction(nameof(Index));
    }

    private async Task<ExamFormViewModel> WithCoursesAsync(ExamFormViewModel model)
    {
        model.Courses = await courses.Query().OrderBy(course => course.Code)
            .Select(course => new SelectListItem(course.Code + " · " + course.Name, course.Id.ToString()))
            .ToListAsync();
        return model;
    }
}
