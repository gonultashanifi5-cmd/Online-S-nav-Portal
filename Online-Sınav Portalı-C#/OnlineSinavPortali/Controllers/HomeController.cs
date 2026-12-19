using Microsoft.AspNetCore.Mvc;
using OnlineSinavPortali.ViewModels;

namespace OnlineSinavPortali.Controllers;

[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class HomeController : Controller
{
    private static readonly HomeViewModel SampleContent = new(
    [
        new HomePackage("csharp", "C# Temelleri", "Programlamaya giriş konularını pekiştir.",
            ["Veri tipleri", "Koşullar", "Döngüler"],
            "C#’ta sabit bir değer hangi anahtar sözcükle tanımlanır?",
            ["const", "var", "if", "return"], 0,
            "const anahtar sözcüğü derleme zamanında bilinen bir sabit tanımlar."),
        new HomePackage("sql", "SQL ve Veritabanı", "Temel sorguları ve tablo ilişkilerini gözden geçir.",
            ["SELECT sorguları", "Filtreleme", "Tablo ilişkileri"],
            "Bir SELECT sorgusunda satırları koşula göre filtrelemek için hangi ifade kullanılır?",
            ["ORDER BY", "GROUP BY", "WHERE", "INSERT"], 2,
            "WHERE yalnızca belirtilen koşulu sağlayan satırları seçer."),
        new HomePackage("mvc", "ASP.NET Core MVC", "Web uygulamasında isteklerin nasıl işlendiğini öğren.",
            ["Model ve ViewModel", "Controller", "Razor görünümleri"],
            "MVC’de gelen bir isteğe karşılık hangi ekranın gösterileceğine hangi bileşen karar verir?",
            ["Model", "View", "ViewModel", "Controller"], 3,
            "Controller isteği işler ve uygun sonucu, örneğin bir Razor görünümünü döndürür.")
    ],
    [
        new HomeDemoResult("C# Temelleri", 8, 2, 0),
        new HomeDemoResult("SQL ve Veritabanı", 9, 0, 1),
        new HomeDemoResult("ASP.NET Core MVC", 7, 2, 1)
    ]);

    [HttpGet]
    public IActionResult Index() => View(SampleContent);
}
