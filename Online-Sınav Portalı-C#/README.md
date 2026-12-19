# Online Sınav Portalı

Ara sınav projesi, dersleri ve çoktan seçmeli sınavları yönetmek için hazırlanmış bir ASP.NET Core MVC uygulamasıdır. Yönetici giriş yaptıktan sonra ders, sınav ve soru ekleyebilir, düzenleyebilir ve silebilir. Soru işlemleri sınav detay ekranında AJAX ile çalışır.

## Visual Studio’da çalıştırma

1. Visual Studio 2026’da `OnlineSinavPortali.sln` dosyasını açın. Proje .NET 10 SDK ve **ASP.NET and web development** iş yükünü kullanır.
2. SQL Server’ın çalıştığından emin olun. Varsayılan bağlantı yerel SQL Server’a Windows kimliğiyle bağlanır. Başka bir sunucu veya bir LocalDB örneği kullanıyorsanız `ConnectionStrings:SqlServer` değerini **Manage User Secrets** üzerinden ayarlayabilirsiniz.
3. Veritabanını ilk kez kurarken veya mevcut şemayı güncellerken **Tools → NuGet Package Manager → Package Manager Console** menüsünü açın. Varsayılan proje olarak `OnlineSinavPortali` seçip `Update-Database` komutunu çalıştırın.
4. Solution Explorer’da `OnlineSinavPortali` projesine sağ tıklayıp **Manage User Secrets** menüsünü açın. İlk yönetici henüz yoksa `AdminSetup` alanına kullanıcı adı ve parola girin. Parola 8–24 karakter olmalı ve en az bir büyük harf ile bir rakam içermeli. Yalnızca harf ve rakam kullanın. Bu dosya kaynak kod deposunun dışında tutulur.

   ```json
   {
     "AdminSetup": {
       "UserName": "admin",
       "Password": "<kendi-parolanızı-yazın>"
     }
   }
   ```

5. **F5** ile `OnlineSinavPortali` HTTPS profilini başlatın. İlk çalıştırmada geliştirme ortamı kullanıcıyı oluşturur ve veritabanına parolanın özetini yazar.

Yönetici parolasını güncellemek için giriş yaptıktan sonra sol menüde **Parolayı değiştir** bağlantısını açın. Mevcut parolayı ve yeni parolayı girip kaydedin. İşlemden sonra yeni parolanızla giriş yapın. **Manage User Secrets** ayarları ilk hesabı oluşturmak için kullanılır.

## Genel ana sayfa

Sitenin ana adresi portalın tanıtımını, örnek ders paketlerini, çözülebilen örnek soruları ve kurgusal sonuç senaryolarını gösterir. **Giriş yap** bağlantısı ortak oturum açma sayfasını açar. Oturum açmış kullanıcı **Panele git** bağlantısıyla rolüne uygun ekrana ulaşır.

## Üyelik ve yetkilendirme

- **Öğrenci**, yöneticisinin oluşturduğu hesapla giriş yapıp öğrenci paneline erişebilir.
- **Öğretmen**, **Soru yönetimi** listesinden bir sınav seçip soru ekleyebilir ve mevcut soruları düzenleyebilir.
- **Yönetici**, ders ve sınavları yönetebilir, soru ekleyip düzenleyebilir ve silebilir. **Üyeler** ekranından hesapları arayabilir, kayıt ve son giriş zamanlarını görebilir. **Yeni üye ekle** formunda Öğretmen veya Öğrenci rolünü seçebilir. **Yetkilendir** bağlantısıyla diğer üyelerin rolünü veya durumunu güncelleyebilir.
- ASP.NET Core Identity, hesap oluşturma ve parola kontrolünde kullanılır. Her istekte hesabın güncel rolü ve durumu denetlenir. Rol veya durum değiştiğinde açık oturum kapanır. Bir yönetici kendi rolünü ve durumunu bu ekrandan değiştiremez.

## Sınav sonuçları

1. Yönetici sınava soru ekledikten sonra **Sınav ata** ile belirli bir öğrenciye atayabilir veya **Sınavı düzenle → Sınavı öğrencilere aç** seçeneğiyle sınavı herkese açabilir.
2. Öğrenci sınav kataloğunu ders bazında filtreleyebilir ve sınava başlamadan önce soru sayısını ve süreyi inceleyebilir. Cevaplar seçildikçe kaydedilir. Süre dolunca sistem kaydedilen cevapları otomatik teslim eder. Her öğrenci bir sınavı bir kez teslim edebilir.
3. Teslimden sonra sonuç ekranı alınan puanı, toplam puanı, başarı oranını ve doğru, yanlış, boş sayılarını gösterir. **Sonuçlarım** bölümünden sonuçlar ve ortalama başarı tekrar görüntülenebilir.

Alınan puan, doğru cevaplanan soruların puanlarının toplamıdır. Başarı oranı, alınan puanın toplam puana bölünüp 100 ile çarpılmasıyla hesaplanır. Yanlış ve boş cevaplar puan kazandırmaz. Puanlama sınav başlangıcında öğrenciye gösterilen soru sürümüne göre yapılır.

## Canlı sınav akışı

Yönetici **Genel Bakış** ekranında devam eden deneme sayısını, tamamlanan deneme sayısını ve son teslimleri görür. Öğrenci sınava başladığında veya manuel ya da otomatik teslim gerçekleştiğinde SignalR tarayıcıya bildirim gönderir ve bölüm sayfa yenilenmeden güncellenir. Puanlar yalnızca yönetici erişimine açık uçtan alınır.

## Proje yapısı

| Klasör | Görevi |
| --- | --- |
| `Models` | Veritabanı tabloları ve tabloların ilişkileri |
| `ViewModels` | Form alanları, doğrulama kuralları ve ekran verileri |
| `Repositories` | Ortak veri işlemleri ve sınava ait soru sorguları |
| `Controllers` | Giriş, yetkilendirme, yönetim ekranları ve AJAX uçları |
| `Views` | Razor sayfaları, yönetici paneli ve soru formu |
| `Migrations` | SQL Server şemasının sürümlü değişiklikleri |
| `wwwroot/js/questions.js` | Soru formunu gönderme ve listeyi yenileme |

`uy01` ders örneğindeki MVC, `AppDbContext`, `GenericRepository<T>` ve yönetici yerleşimi yapısı bu projeye uyarlandı. Razor sayfaları arşivdeki Bootstrap 5.1.0 ve ortak site stillerini kullanır. Veritabanı şeması SQL Server için Entity Framework Core Code First migration’larıyla oluşturulur.

## Piyasa örnekleri

- Microsoft Forms, çoktan seçmeli sorularda doğru cevap ve puan belirlemeye izin verir. Portalın yönetici ekranında her sorunun dört seçeneği, bir doğru cevabı ve bir puan değeri bulunur. [Microsoft Forms sınav oluşturma kılavuzu](https://support.microsoft.com/en-us/forms/create-a-quiz-with-microsoft-forms)
- Moodle, süre sınırı ve öğrenci için geri sayım sunar. Portalda yönetici sınav süresini dakika olarak kaydeder. Öğrenci ekranı bu süreyi geri sayım için kullanır ve sunucu teslim süresini denetler. [Moodle sınav ayarları](https://docs.moodle.org/501/en/Quiz_settings)

## Teslim kapsamı

- **Ara sınav** için veritabanı tasarımı, model ve ViewModel’ler, SQL Server bağlantısı, migration, repository deseni, yönetici paneli, cookie ile giriş ve yetkilendirme, yönetim sayfaları ve AJAX soru işlemleri hazır. GitHub’a kaynak kod yüklemesi teslim adımı olarak bekliyor.
- **Final** için üye kaydı, rol bazlı erişim, sınava katılma ve sonuç görüntüleme eklendi. Sınav süresi, otomatik teslim ve yönetici panelinde SignalR ile canlı sınav akışı eklendi. GitHub güncellemesi teslim adımıdır.
- **Proje sonunda** genel yapıyı, temel kodları ve uygulamanın işleyişini gösteren en fazla 5 dakikalık bir tanıtım videosu hazırlanıp YouTube’a yüklenecek.
