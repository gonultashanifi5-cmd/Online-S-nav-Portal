<p align="center">
  <img src="Online-S%C4%B1nav%20Portal%C4%B1-C%23/OnlineSinavPortali/wwwroot/images/gonultas-on-light.png" alt="Gönültaş Sınav Kurumları" width="300">
</p>

# Gönültaş | Online Sınav Portalı

İnternet Programcılığı I dersi final projesi kapsamında geliştirilen, ASP.NET Core MVC tabanlı bir online sınav platformudur. Dersler, sınavlar, sorular ve kullanıcılar merkezi bir yönetim panelinden yönetilir. Öğrenciler kendilerine açılan veya atanan sınavlara katılabilir, süreyi takip edebilir ve sonuçlarını inceleyebilir.

## Özellikler

### Genel kullanıcı arayüzü

- Mobil uyumlu ana sayfa, örnek sınav paketleri ve etkileşimli örnek sorular.
- Üyelik gerektirmeden çözülebilen mini deneme ve örnek başarı senaryoları.
- Kullanıcı rolüne göre ilgili panele yönlendiren ortak giriş ekranı.

### Yönetici ve öğretmen paneli

- Yönetici tarafından ders, sınav ve kullanıcı yönetimi.
- Öğretmen ve yönetici tarafından çoktan seçmeli, puanlı ve görselli soru ekleme ve düzenleme.
- Sınavları yayımlama veya belirli öğrencilere atama.
- Üye arama, hesap durumu ve rol yönetimi.
- SignalR ile canlı sınav akışı ve son teslimlerin takibi.

### Öğrenci paneli

- Katılınabilecek, devam eden ve tamamlanan sınavların görüntülenmesi.
- Geri sayım, soru listesi ve cevaplanan soru sayısının anlık gösterimi.
- AJAX ile otomatik cevap kaydı ve süre sonunda otomatik teslim.
- Alınan puan, başarı yüzdesi, doğru, yanlış ve boş cevap sayıları.
- Geçmiş sınav sonuçlarına erişim.

## Kullanılan teknolojiler

| Teknoloji | Kullanım alanı |
| --- | --- |
| C# / .NET 10 | Uygulama altyapısı |
| ASP.NET Core MVC & Razor | Controller, Model, View ve ViewModel yapısı |
| Entity Framework Core 10 | Code First, ilişkisel veri modeli ve migration işlemleri |
| Microsoft SQL Server | Veritabanı |
| ASP.NET Core Identity & Cookie Authentication | Üyelik, oturum açma ve rol bazlı yetkilendirme |
| SignalR | Yönetici panelinde canlı sınav bildirimleri |
| JavaScript / Fetch API | AJAX ile soru işlemleri, cevap kaydı ve mini deneme |
| Bootstrap 5.1 & CSS | Mobil uyumlu arayüz |
| AutoMapper | Model ve ViewModel dönüşümleri |

## Proje yapısı

```text
Online-S-nav-Portal/
└── Online-Sınav Portalı-C#/
    ├── OnlineSinavPortali.sln
    └── OnlineSinavPortali/
        ├── Authentication/
        ├── Controllers/
        ├── Hubs/
        ├── Mapping/
        ├── Migrations/
        ├── Models/
        ├── Repositories/
        ├── Services/
        ├── ViewModels/
        ├── Views/
        ├── wwwroot/
        └── Program.cs
```

Veri erişimi `GenericRepository<T>` ve sınava özel repository sınıfları üzerinden sağlanır. Veritabanında dersler, sınavlar, sorular, seçenekler, kullanıcılar, sınav atamaları ve sınav denemeleri ilişkisel olarak tutulur.

## Kurulum ve çalıştırma

### Gereksinimler

- Visual Studio 2026 ve **ASP.NET and web development** iş yükü.
- .NET 10 SDK.
- Microsoft SQL Server veya SQL Server LocalDB.

### Adımlar

1. Depoyu klonlayın veya ZIP olarak indirin.
2. [OnlineSinavPortali.sln](Online-S%C4%B1nav%20Portal%C4%B1-C%23/OnlineSinavPortali.sln) dosyasını Visual Studio ile açın.
3. SQL Server’ı çalıştırın. Varsayılan bağlantı yerel SQL Server üzerinde `OnlineSinavPortali` veritabanına Windows kimlik doğrulamasıyla erişir. Farklı bir sunucu kullanıyorsanız `ConnectionStrings:SqlServer` ayarını güncelleyin.
4. **Tools → NuGet Package Manager → Package Manager Console** bölümünü açın. Varsayılan proje `OnlineSinavPortali` iken aşağıdaki komutu çalıştırın.

   ```powershell
   Update-Database
   ```

5. İlk yönetici hesabını oluşturmak için projeye sağ tıklayıp **Manage User Secrets** bölümünü açın. Kendi kullanıcı adınızı ve parolanızı girin.

   ```json
   {
     "AdminSetup": {
       "UserName": "admin",
       "Password": "<kendi-parolanızı-yazın>"
     }
   }
   ```

   Parola 8–24 karakter uzunluğunda, yalnızca harf ve rakamlardan oluşmalı, en az bir büyük harf ve bir rakam içermelidir.

6. F5 ile HTTPS profilini başlatın ve oluşturduğunuz yönetici hesabıyla giriş yapın. Geliştirme ortamındaki ilk çalıştırmada yönetici hesabı oluşturulur.

## Roller ve sınav işleyişi

| Rol | Yetkiler |
| --- | --- |
| Yönetici (Admin) | Ders, sınav, soru ve üye yönetimi, sınav atama, canlı sınav takibi |
| Öğretmen (Teacher) | Sınav sorularını ekleme ve düzenleme |
| Öğrenci (Student) | Yetkilendirildiği sınavları çözme ve sonuçlarını görüntüleme |

Öğrenci sınava başladığında süre işlemeye başlar. Seçilen cevaplar sunucuya kaydedilir. Sürenin dolması veya öğrencinin teslim etmesiyle puan hesaplanır. Doğru cevaplar ilgili soru puanını kazandırır, yanlış ve boş cevaplar sıfır puandır. Başarı oranı, alınan puanın toplam puana bölünmesiyle hesaplanır.

## Final projesi kapsamı

- [x] Veritabanı tasarımı, Model ve ViewModel oluşturulması
- [x] SQL Server bağlantısı ve migration işlemleri
- [x] Repository deseni
- [x] Yönetici paneli tasarımı ve kodlanması
- [x] Cookie bazlı oturum açma ve yetkilendirme
- [x] AJAX kullanımı
- [x] Genel kullanıcı arayüzü ve öğrenci sayfaları
- [x] Yönetici panelinde SignalR
- [x] ASP.NET Core Identity üyelik sistemi
- [x] Rol yönetimi
- [x] Proje kaynak kodlarının GitHub’a yüklenmesi

## Geliştirici

**Hanifi Gönültaş** — İnternet Programcılığı I | Online Sınav Portalı Final Projesi
