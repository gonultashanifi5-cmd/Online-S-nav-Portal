using AutoMapper;
using OnlineSinavPortali.Models;
using OnlineSinavPortali.ViewModels;

namespace OnlineSinavPortali.Mapping;

public sealed class MapProfile : Profile
{
    public MapProfile()
    {
        CreateMap<Course, CourseFormViewModel>();
        CreateMap<CourseFormViewModel, Course>()
            .ForMember(course => course.Id, option => option.Ignore())
            .ForMember(course => course.Exams, option => option.Ignore())
            .ForMember(course => course.Code, option => option.MapFrom(form => form.Code.Trim().ToUpperInvariant()))
            .ForMember(course => course.Name, option => option.MapFrom(form => form.Name.Trim()));
        CreateProjection<Course, CourseRow>()
            .ForCtorParam(nameof(CourseRow.ExamCount), option => option.MapFrom(course => course.Exams.Count));

        CreateMap<Exam, ExamFormViewModel>()
            .ForMember(form => form.Courses, option => option.Ignore());
        CreateMap<ExamFormViewModel, Exam>()
            .ForMember(exam => exam.Id, option => option.Ignore())
            .ForMember(exam => exam.Course, option => option.Ignore())
            .ForMember(exam => exam.Questions, option => option.Ignore())
            .ForMember(exam => exam.Title, option => option.MapFrom(form => form.Title.Trim()));
        CreateProjection<Exam, ExamRow>()
            .ForCtorParam(nameof(ExamRow.CourseName), option => option.MapFrom(exam => exam.Course.Name))
            .ForCtorParam(nameof(ExamRow.QuestionCount), option => option.MapFrom(exam => exam.Questions.Count));

        CreateMap<QuestionFormViewModel, Question>()
            .ForMember(question => question.Id, option => option.Ignore())
            .ForMember(question => question.ExamId, option => option.Ignore())
            .ForMember(question => question.Exam, option => option.Ignore())
            .ForMember(question => question.Options, option => option.Ignore())
            .ForMember(question => question.Photo, option => option.Ignore())
            .ForMember(question => question.Text, option => option.MapFrom(form => form.Text.Trim()));
        CreateMap<OptionInput, Option>()
            .ForMember(choice => choice.Id, option => option.Ignore())
            .ForMember(choice => choice.QuestionId, option => option.Ignore())
            .ForMember(choice => choice.Question, option => option.Ignore())
            .ForMember(choice => choice.Position, option => option.Ignore())
            .ForMember(choice => choice.Text, option => option.MapFrom(input => input.Text.Trim()));
        CreateProjection<Question, QuestionRow>()
            .ForCtorParam(nameof(QuestionRow.HasPhoto), option => option.MapFrom(question => question.Photo != null))
            .ForCtorParam(nameof(QuestionRow.Options), option => option.MapFrom(question =>
                question.Options.OrderBy(choice => choice.Position).Select(choice => choice.Text).ToList()));
    }
}
