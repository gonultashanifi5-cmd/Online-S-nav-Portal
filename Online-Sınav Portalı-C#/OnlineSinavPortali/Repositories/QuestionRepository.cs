using AutoMapper;
using Microsoft.EntityFrameworkCore;
using OnlineSinavPortali.Models;
using OnlineSinavPortali.ViewModels;

namespace OnlineSinavPortali.Repositories;

public sealed class QuestionRepository(AppDbContext context, IMapper mapper) : GenericRepository<Question>(context)
{
    public Task<List<QuestionRow>> ListForExamAsync(int examId) =>
        mapper.ProjectTo<QuestionRow>(Query().Where(question => question.ExamId == examId).OrderBy(question => question.Id))
            .ToListAsync();

    public Task<QuestionRow?> GetRowForExamAsync(int examId, int questionId) =>
        mapper.ProjectTo<QuestionRow>(Query().Where(question => question.ExamId == examId && question.Id == questionId))
            .SingleOrDefaultAsync();

    public Task<Question?> GetForExamAsync(int examId, int questionId) => Entities
        .Include(question => question.Options)
        .SingleOrDefaultAsync(question => question.Id == questionId && question.ExamId == examId);

    public Task<QuestionPhoto?> GetPhotoForExamAsync(int examId, int questionId) => Query()
        .Where(question => question.Id == questionId && question.ExamId == examId)
        .Select(question => question.Photo)
        .SingleOrDefaultAsync();

    public Task LoadPhotoAsync(Question question) => Context.Entry(question).Reference(item => item.Photo).LoadAsync();
}
