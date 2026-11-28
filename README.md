# CodeClash 🚀

**CodeClash** е уеб платформа на **ASP.NET Core 9.0 MVC** за организиране и управление на състезания по програмиране, хакатони и ИТ олимпиади. Приложението следва чиста **N-tier архитектура** и управлява целия състезателен цикъл: обявяване на събития, регистрация на отбори и състезатели, предаване на проекти с GitHub и Live Demo връзки, многокритериално оценяване от жури, административен панел и автоматично класиране.

---

## 🏗️ N-Tier Архитектура на решението

Проектът е разделен на независими слоеве със строго спазване на принципа за разделение на отговорностите (*Separation of Concerns*) и *Dependency Injection*:

```text
CodeClash.sln
├── CodeClash.Common              # Общи константи на приложението и правила за валидация
├── CodeClash.Data.Models         # Entity модели (ApplicationUser, Competition, Team, TeamMember, ProjectSubmission, JudgeReview)
├── CodeClash.Data                # ApplicationDbContext (IdentityDbContext) и DbInitializer за начално зареждане
├── CodeClash.Web.ViewModels      # ViewModel-и и InputModel-и с DataAnnotations валидации
├── CodeClash.Services.Data       # Бизнес логика и интерфейси (ICompetitionService, ITeamService, ISubmissionService, ILeaderboardService)
├── CodeClash.Services.Tests      # Автоматизирани NUnit тестове с EF Core InMemory база данни
└── CodeClash                     # ASP.NET Core 9.0 MVC уеб приложение, контролери, Razor изгледи и Admin Area
🛠️ Технологичен стекПлатформа: .NET 9 (ASP.NET Core MVC)Автентикация и авторизация: ASP.NET Core Identity с ролеви достъп (Administrator, Judge, User)ORM & База данни: Entity Framework Core 9.0 & Microsoft SQL Server (Docker / LocalDB)Тестване: NUnit 4 & Microsoft.EntityFrameworkCore.InMemoryПотребителски интерфейс: Bootstrap 5, Razor Views, Client-side & Server-side валидацияСреда за разработка: JetBrains Rider / Visual Studio (macOS & Windows)Контрол на версиите: Git & GitHub📌 Основни модули и функционалности1. Начално табло (Home Dashboard)Преглед на актуалните отворени състезания и топ 5 класирани отбора в реално време.Персонализирани страници за грешки (404 Not Found и 500 Internal Server Error).2. Състезания (Competitions)Пълен CRUD цикъл с ролева защита (създаване и редакция само от Administrator).Търсене по ключова дума, филтриране по статус („Само отворени за регистрация“) и сървърна пагинация.Управление на максималния брой членове в отбор (MaxTeamMembers) и статуса за записване (IsOpenForRegistration).3. Отбори и участници (Team)Регистрация на отбори от автентикирани потребители, обвързана с техния профил.Добавяне на състезатели (TeamMember — три имена, училище/ВУЗ, клас) с автоматична проверка на лимита за брой участници в състезанието.4. Предаване на проекти и оценяване (ProjectSubmissions)Прикачване и актуализация на проектно решение (заглавие, валидиран GitHub URL, Live Demo URL и резюме).Специализиран панел за рецензии от потребители с роля Judge или Administrator (точки 0–100 и текстова обратна връзка).Автоматично преизчисляване на средния резултат на проекта при всяка нова рецензия от член на журито.5. Класиране (Leaderboard)Динамично класиране в низходящ ред по средна оценка от журито и време на предаване.Филтриране по конкретно състезание и директни връзки към отборите и GitHub хранилищата.6. Административен панел (Areas/Admin)Защитена зона ([Area("Admin")], [Authorize(Roles = "Administrator")]).Статистика в реално време за потребители, състезания и отбори.Назначаване и премахване на роля Judge на регистрирани потребители и модерация на състезания.🗄️ Схема на базата данниPlaintext[ ApplicationUsers ] 1 ───────< N [ Teams ] >─────── 1 [ Competitions ]
         │                            │
         │                            ├── 1 : N ──> [ TeamMembers ]
         │                            └── 1 : 1 ──> [ ProjectSubmissions ]
         │                                                   │
         └─────────────────────── 1 : N ──> [ JudgeReviews ] <┘
⚙️ Инсталация и локално стартиранеПредварителни изисквания.NET 9 SDKMicrosoft SQL Server (локална инсталация или Docker контейнер mcr.microsoft.com/mssql/server:2022-latest)Инструкции за пусканеКлониране на хранилището:Bashgit clone [https://github.com/TsenkovP/CodeClash.git](https://github.com/TsenkovP/CodeClash.git)
cd CodeClash
Настройка на връзката с базата данни (CodeClash/appsettings.json):JSON"ConnectionStrings": {
  "DefaultConnection": "Server=localhost,1433;Database=CodeClashDb;User Id=sa;Password=<YourStrongPassword>;TrustServerCertificate=True;"
}
Възстановяване на пакетите, изпълнение на тестовете и стартиране:Bashdotnet restore
dotnet test
dotnet run --project CodeClash
(При първо стартиране DbInitializer автоматично създава базата данни, ролите и началните записи.)Отворете в браузър:
Навигирайте до http://localhost:5064.🔐 Тестови акаунти (Seed Data)При инициализация на базата данни автоматично се създават следните акаунти за тестване на различните нива на достъп:РоляИмейлПаролаПраваAdministratoradmin@codeclash.bgAdmin123!Пълен достъп, Admin панел, управление на състезания и ролиJudgejudge@codeclash.bgJudge123!Преглед и оценяване на предадени проекти📋 План за бъдещо надграждане[x] Разделяне на проекта на N-tier архитектура (Common, Data, Data.Models, Services.Data, Web.ViewModels, Web).[x] Управление на роли и права чрез ASP.NET Core Identity и Admin Area.[x] Обобщено информационно табло на началната страница (Home Dashboard) и NUnit тестове.[ ] Автоматизирана проверка на метаданни от GitHub хранилищата през GitHub REST API.[ ] Експорт на официалните протоколи от класирането в PDF и Excel формат.📄 ЛицензПроектът се разпространява под лиценз MIT.
