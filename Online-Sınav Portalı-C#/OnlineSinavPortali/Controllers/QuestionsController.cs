using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using OnlineSinavPortali.Authentication;
using OnlineSinavPortali.Models;
using OnlineSinavPortali.Repositories;
using OnlineSinavPortali.ViewModels;

namespace OnlineSinavPortali.Controllers;

[ApiController]
[Authorize(Policy = PortalPolicies.ManageQuestions)]
[Route("admin/exams/{examId:int}/questions")]
public sealed class QuestionsController(
    GenericRepository<Exam> exams,
    QuestionRepository questions,
    IMapper mapper) : Controller
{
    [HttpGet]
    public async Task<IActionResult> List(int examId)
    {
        if (!await exams.Query().AnyAsync(exam => exam.Id == examId))
        {
            return NotFound();
        }

        var rows = await questions.ListForExamAsync(examId);
        return PartialView("_QuestionList", rows);
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Get(int examId, int id)
    {
        var question = await questions.GetRowForExamAsync(examId, id);
        return question is null ? NotFound() : Ok(question);
    }

    [HttpGet("{id:int}/photo")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Photo(int examId, int id)
    {
        var photo = await questions.GetPhotoForExamAsync(examId, id);
        if (photo is null)
        {
            return NotFound();
        }

        Response.Headers["X-Content-Type-Options"] = "nosniff";
        return File(photo.Data, photo.ContentType);
    }

    [HttpPost]
    [RequestSizeLimit(QuestionFormViewModel.MaxPhotoBytes + 64 * 1024)]
    public async Task<IActionResult> Save(int examId, [FromForm] QuestionFormViewModel model, CancellationToken cancellationToken)
    {
        if (!await exams.Query().AnyAsync(exam => exam.Id == examId))
        {
            return NotFound();
        }

        var question = model.Id == 0
            ? new Question { ExamId = examId }
            : await questions.GetForExamAsync(examId, model.Id);
        if (question is null)
        {
            return NotFound();
        }

        var photo = await ReadPhotoAsync(model.Photo, cancellationToken);
        if (!ModelState.IsValid)
        {
            return ValidationProblem(ModelState);
        }

        mapper.Map(model, question);
        if (model.Id == 0)
        {
            question.Photo = photo;
            question.Options = mapper.Map<List<Option>>(model.Options);
            for (var index = 0; index < question.Options.Count; index++)
            {
                question.Options[index].Position = index + 1;
            }

            try
            {
                await questions.AddAsync(question);
            }
            catch (DbUpdateException exception) when (exception.InnerException is SqlException { Number: 547 })
            {
                return NotFound();
            }
        }
        else
        {
            if (photo is not null || model.RemovePhoto)
            {
                await questions.LoadPhotoAsync(question);
                if (photo is null || question.Photo is null)
                {
                    question.Photo = photo;
                }
                else
                {
                    question.Photo.Data = photo.Data;
                    question.Photo.ContentType = photo.ContentType;
                }
            }

            foreach (var option in question.Options)
            {
                mapper.Map(model.Options[option.Position - 1], option);
            }

            try
            {
                await questions.SaveAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                return NotFound();
            }
            catch (DbUpdateException exception) when (photo is not null &&
                exception.InnerException is SqlException { Number: 2601 or 2627 })
            {
                return Conflict();
            }
        }

        return Ok();
    }

    [HttpPost("{id:int}/delete")]
    [Authorize(Roles = Models.User.AdminRole)]
    public async Task<IActionResult> Delete(int examId, int id)
    {
        var question = await questions.GetForExamAsync(examId, id);
        if (question is null)
        {
            return NotFound();
        }

        try
        {
            await questions.DeleteAsync(question);
            return Ok();
        }
        catch (DbUpdateConcurrencyException)
        {
            return NotFound();
        }
    }

    private async Task<QuestionPhoto?> ReadPhotoAsync(IFormFile? file, CancellationToken cancellationToken)
    {
        if (file is null)
        {
            return null;
        }

        if (file.Length == 0 || file.Length > QuestionFormViewModel.MaxPhotoBytes)
        {
            ModelState.AddModelError(nameof(QuestionFormViewModel.Photo), "Boş olmayan ve en fazla 2 MB boyutunda bir fotoğraf seçin.");
            return null;
        }

        var data = new byte[(int)file.Length];
        await using var stream = file.OpenReadStream();
        await stream.ReadExactlyAsync(data, cancellationToken);
        var contentType = GetPhotoContentType(data);
        if (contentType is null)
        {
            ModelState.AddModelError(nameof(QuestionFormViewModel.Photo), "JPG, PNG veya WebP biçiminde bir fotoğraf seçin.");
            return null;
        }

        return new QuestionPhoto { Data = data, ContentType = contentType };
    }

    private static string? GetPhotoContentType(ReadOnlySpan<byte> data)
    {
        if (data.StartsWith((ReadOnlySpan<byte>)[0xff, 0xd8, 0xff]))
        {
            return "image/jpeg";
        }

        if (data.StartsWith((ReadOnlySpan<byte>)[0x89, 0x50, 0x4e, 0x47, 0x0d, 0x0a, 0x1a, 0x0a]))
        {
            return "image/png";
        }

        return data.Length >= 16 && data.StartsWith("RIFF"u8) && data[8..].StartsWith("WEBP"u8)
            ? "image/webp"
            : null;
    }
}
