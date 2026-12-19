namespace OnlineSinavPortali.ViewModels;

public sealed record HomeViewModel(IReadOnlyList<HomePackage> Packages, IReadOnlyList<HomeDemoResult> DemoResults);

public sealed record HomePackage(string Id, string Title, string Description, IReadOnlyList<string> Topics,
    string Question, IReadOnlyList<string> Options, int CorrectOption, string Explanation);

public sealed record HomeDemoResult(string Title, int Correct, int Wrong, int Blank)
{
    public int Score => Correct * 100 / (Correct + Wrong + Blank);
}
