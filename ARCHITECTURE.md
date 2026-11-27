# Архітектура ProjectK

Мапа системи: з чого вона складається, куди йде запит і де що шукати. Правила («як писати новий
код») — у [CONTRIBUTING.md](CONTRIBUTING.md); цей файл описує, **що вже є**.

---

## Що це за система

Застосунок для управління пластовим куренем: членство, провід (діловодства), реєстр складу, календар і
планування, проби та вмілості, онбординг нових людей.

Ключова відмінність від типової рольової системи: **доступ визначається діловодством, яке людина
тримає**, а не роллю акаунта. Акаунт знає лише, адміністратор це чи ні. Усе решта — «чи може ця
людина редагувати цього члена» — виводиться з діловодства. Тому `LeadershipController` змінює не довідник,
а права.

---

## Складові

```
Frontend/projectk-frontend     Angular 22, standalone, signals, optimus-ui 2 + Tailwind
Backend/ProjectK.Backend       .NET 10, ASP.NET Core, EF Core 10, MediatR
docker/                        одна збірка образу на всі середовища
scripts/                       dev.sh / dev.ps1 — підняти будь-яке середовище локально
```

`ProjectK.Optimization` (закритий двигун підбору дати табору в плануванні — `CampDateProblem`) живе
як зовнішній пакет, не як проєкт у солюшені. Каталог вмілостей, проб і відзначень Лілейка бере із
сервісу каталогу по API (`GET /v1/catalog`, секція `Catalog` в `appsettings`). Каталоги **читаються,
а не редагуються** через застосунок — тому `BadgesCatalogController` і `ProbesCatalogController` не
мають операцій запису.

---

## Бекенд: чотири проєкти

```mermaid
flowchart TB
  API["API<br/>Controllers/&lt;M&gt; · Hosting · Middleware · Filters · Security · Requests · Extensions"]
  BL["BusinessLogic<br/>Modules/&lt;M&gt;: Features · Services · Rules · Models · EventHandlers<br/>Shared · Behaviors"]
  INF["Infrastructure<br/>Persistence · Integrations/&lt;Concept&gt; · BackgroundServices"]
  COM["Common<br/>Entities · Enums · Dtos · Models · Contracts · Events · Rules · Options · Exceptions · Extensions"]
  API --> BL
  API --> INF
  BL --> COM
  INF --> COM
  API --> COM
```

Модульний моноліт: десять модулів — вертикальні зрізи через усі шари (`Controllers/<M>`,
`Modules/<M>`, `Persistence/Repositories/<M>`, `Common/<Вид>/<M>`). `Infrastructure` і
`BusinessLogic` не знають одне про одного: коли бізнес-логіці потрібен зовнішній світ, інтерфейс
оголошується в `Common`, а реалізується в `Infrastructure` (`IUnitOfWork`, `ISpreadsheetWriteService`,
`IEmailService`). Напрям залежностей тримає `ProjectK.Architecture.Tests`.

Теки кожного проєкту (шляхи — від `Backend/ProjectK.Backend/`). Бекенд іде до цієї розкладки
фазами плану ARCH (листопад 2026); колонка «Зараз ще» — те, що до неї не дійшло, і зникає з
останньою фазою.

| Проєкт | Теки | Зараз ще |
|---|---|---|
| `ProjectK.Common` | `Entities/`, `Enums/`, `Dtos/`, `Models/`, `Contracts/`, `Events/`, `Rules/`, `Options/`, `Exceptions/`, `Extensions/` — і нічого більше | — |
| `ProjectK.BusinessLogic` | `Modules/<M>/`, `Shared/` (кеш і публікація подій), `Behaviors/` (конвеєр MediatR), `DependencyInjection.cs` | `Services/` замість `Shared/`; у модулях `Events/` замість `EventHandlers/`, а `Services/` тримає ще й правила, моделі й контракти |
| `ProjectK.Infrastructure` | `Persistence/` (`AppDbContext`, `UnitOfWork`, `Configurations/<M>/`, `Repositories/<M>/`, `Interceptors/`, `Migrations/`, `Seeding/`), `Integrations/<Concept>/`, `BackgroundServices/`, `DependencyInjection.cs` | `CalendarFeedService` серед репозиторіїв і `CatalogService` у `Integrations/Catalog/` — ще з суфіксом `…Store` |
| `ProjectK.API` | `Controllers/<M>/`, `Hosting/`, `Middleware/`, `Filters/`, `Security/`, `Requests/`, `Extensions/`, `Program.cs` | — |

Кожен шар реєструє своє: `AddInfrastructure()` і `AddBusinessLogic()`; `AddProjectDependencies` в API
додає лише хостове (`HttpContextAccessor`, `TimeProvider`, `ICurrentUserContext`) і кличе обидва.

### Common: спершу вид, потім модуль

`Common/<Вид>/<M>/`, простір імен — `ProjectK.Common.<Вид>.<M>`; спільне для всіх модулів — у
підтеці `Shared/`. Один публічний тип — один файл. Лише типи й static-правила: ні I/O, ні
залежностей. Що в якому виді й як звати — [CONTRIBUTING.md](CONTRIBUTING.md#схема-тек-common).

Свідомий виняток — Identity: `AppUser : IdentityUser` лежить у `Common/Entities/IdentityModule`, тож
`Common` тягне `Microsoft.AspNetCore.Identity.EntityFrameworkCore`. Чому так і чому далі не
розширюється — у [CONTRIBUTING.md](CONTRIBUTING.md#шари).

### Модулі

Однакові по обидва боки межі — і в `BusinessLogic/Modules/`, і в `API/Controllers/`. Розміри — на
17 листопада 2026: області (`Features/<Area>/`), запити (`…Command` і `…Query`) і рядки `.cs` у
`BusinessLogic/Modules/<Module>/`.

| Модуль | Області · запити · рядки | Про що |
|---|---|---|
| `IdentityModule` | 16 · 55 · 6,6 тис. | вхід і сесії, MFA, онбординг і список очікування, скидання пароля, перемикання куреня; акаунти: адміністрування, призупинення, безпека й профіль власного акаунта, збережені розкладки дашборда; налаштування інстансу (`SystemSetting`), первинна настройка, демо- і дев-вхід. Тут і рушій прав: `PermissionService`, `PermissionContextService`, `PermissionSetService`, `CurrentPermissionsService`, `ResourcePermissionService` (з частинами `ResourceScopeService`, `SeniorYouthGuardService`, `SignOffRules`). Назовні — двері `IIdentityModule` над гранями рушія. «Мої обовʼязки» (`Features/Duties`) питають `GetDutiesAsync` у дверей вкладки, точкування, куреня й проб. Зміна безпеки обриває всі сесії в `RefreshTokenInvalidationService`, а той публікує `AccountSessionsEnded` — посилання на календар вимикає вже агенда |
| `KurinModule` | 12 · 73 · 9,3 тис. | курінь і все, що людина має в ньому. Сам курінь: картка, емблема, край, політика доступу, чи можуть люди до 18 ділитися карткою, скільки зроблені задачі лишаються на дошці й скільки живе їхній архів (`SetAgendaArchivePolicyCommand`), гуртки й редакції проб, які вони обрали, планування, прохання старшого куреня змінити гілки, теги (хто їх бачить — `SeeTags`, хто ставить — `ManageTags`, чи курінь ними користується — `KurinTagSetup`) і PDF-звіт (`KurinReportDataService`, людей і членства віддає значеннями `IKurinReportRepository`). Людина в курені: членства (прийом, вихід, перехід між гуртками), заявки й запрошення між куренями (`MembershipTransfer`), діловодства та їхня історія (`Leadership`), впорядники (`MentorAssignment`). Реєстр (`Registry`, рядки `MemberListItemModel`), імпорт і вивантаження реєстру (`Import`) та архів куреня (`Archive`: колишні ролі, закриті членства з гуртками, розформовані гуртки, небезпечний режим). Іншим модулям відповідає `IKurinDirectory`, `IKurinTagDirectory`, `IMembershipDirectory` (хто стоїть у курені й у якому гуртку — `KurinMemberModel`) і `IOfficeDirectory`; засновника нового куреня ставить `IKurinFounderWriter`. Каталог помилок один — `KurinErrors` |
| `MemberModule` | 5 · 31 · 4,9 тис. | людина сама по собі: профіль і його перевірка, фото, ступені, відзначення (і закріплені на головній), перестороги, життєпис і його PDF (`Life`), своя картка й посилання на неї (`Card`). Тут живе й «хто я» — `ICurrentMember`. Про курінь модуль не знає: `MemberModel` не несе ні куреня, ні гуртка. Те, що з куреня ще треба картці й життєпису, він читає через контракти куреня; цей борг до LIFE-03 перелічений у baseline `Member_ShouldNotNameTheKurin` |
| `AgendaModule` | 2 · 25 · 4,4 тис. | календар і задачі: події й задачі з призначенням «для кого», категорії, повтори, відповіді «буду / не буду», дошка й архів задач. Правила без стану, які читають і інші модулі, — у `Common/Rules/AgendaModule` (повтори `AgendaRecurrenceRules`, окремі дати серії `AgendaOccurrenceRules`, виконання `AgendaCompletionRules`, видимість `AgendaVisibilityRules`, пояс куреня `KurinTimeZoneRules`, адреси для сповіщень і календаря `AgendaLinkRules`), їхні значення — у `Common/Models/AgendaModule`. Сутності тримають `KurinKey` без навігації на `Kurin`. Гуртки, теги й політику архіву задач агенда читає через `IKurinDirectory` і `IKurinTagDirectory`; призначення, чия ціль зникла (людина, гурток, тег), прибирає сама з подій (`AgendaTargetCleanupEventHandler`). «Мої» задачі й події (`MyAgendaController`) і посилання на календар (`Features/CalendarFeed`, сутність `CalendarFeed`, `ICalendarFeedService`) — теж тут. Іншим модулям відповідає `IAgendaModule` — лише значеннями — і `IAgendaModule`: як людина бачить агенду в кожному своєму курені, для «моїх» сторінок і обовʼязків |
| `ProbesAndBadgesModule` | 5 · 28 · 4,3 тис. | каталоги проб, вмілостей і відзначень (лише читання); які проби склав і які вмілості здобув конкретний член; третя проба; «мій ріст» на головній (`Growth`). Вмілості, які чекають підтвердження, віддає в обовʼязки двері `ProbesAndBadgesModule` |
| `NotificationsModule` | 3 · 10 · 2 тис. | сповіщення (в застосунку, на телефон і поштою), «Повідомити про проблему», код для встановлення на телефон. Нічого, крім сповіщень: сховище файлів, QR, гео-блок і телеметрія — у `Shared`, JWT і рушій прав — в Identity |
| `DuesModule` | 6 · 22 · 4,1 тис. | вкладка: ставки, нарахування, операції гурткової й курінної каси, баланс людини; у старшому курені (без гуртків) рахунок людини в касі куреня (нарахування з `GroupKey = null`), ставки за тегом (`KurinDuesRate.TagKey`, тег запамʼятовує `DuesCharge.RateTagKey`, несплачений квартал переоцінюється), там платить і провід; статті для краю й передачі просто краю; годинник кварталів і формат чисел краю (`DuesKrai`); пільги краю, надані людям, і звіт, скільки вони зняли (`GetKraiConcessionReportQuery`, віддає `KraiController`); «моя вкладка» на головній. Передачі й записи, які чекають підтвердження, віддає в обовʼязки двері `DuesModule` |
| `ScoreModule` | 7 · 22 · 3,2 тис. | точкування: присутність на подіях, бали вручну й автоматично, таблиця гуртків, книга КВ. Події, їхні повторення й категорії бере з `IAgendaModule` (`AgendaEventModel`, `AgendaEventOccurrenceModel`, `AgendaCategoryModel`), а не з таблиць агенди; «мої бали» на головній. Події без відміченої присутності віддає в обовʼязки через двері `IScoreModule.GetDutiesAsync` (`ScoreDutyService`). Перший модуль на шаблоні: двері `ScoreModule`, `Services/` (`ScorePermissionService`, `KurinScoreService`, `ScoreHistoryService`…), `Rules/`, `Models/`, `EventHandlers/`, усе крім запитів — `internal` |
| `KraiModule` | 2 · 11 · 1,2 тис. | краї й профілі країв: які вмілості бачать курені, валюта, часовий пояс, формат чисел, поля картки, куди курені передають вкладку і які пільги дає край; ревізії профілю й відновлення давнішої; які поля прибирає зі своєї картки курінь. Додати й перейменувати край (`CreateKraiCommand`, `RenameKraiCommand`), публічний список для форми заявки (`GetKraiOptionsQuery`); 28 країв засіває міграція |
| `JournalModule` | 1 · 1 · 0,3 тис. | журнал дій куреня: хто, що й коли змінив (`KurinJournalEntry`). Інші модулі пишуть у нього через `IJournalModule` перед своїм `SaveChanges`, читають — через `IUnitOfWork.KurinJournal`; таблицю бачить лише цей модуль |

У `API/Controllers/` є ще три теки без двійника в `BusinessLogic`: `DemoModule`, `DevModule` і
`TestModule` — контролери, які існують лише в окремих середовищах і беруть запити з `IdentityModule`.

У кожному шарі модуль має свою теку: `BusinessLogic/Modules/<M>`, `Common/<Вид>/<M>`,
`Infrastructure/Persistence/Repositories/<M>` і `Infrastructure/Persistence/Configurations/<M>`, `API/Controllers/<M>`.
Тека є лише там, де модулю є що в неї класти. Склад модулів іде за картою з CONTRIBUTING.md
(«Карта модулів»): «моє» живе в модуля, якому воно належить, тож окремого модуля «Me» немає, а
адреси `api/me/...` віддають контролери `My…Controller` у модулях-власниках. Модулі прийшли до цього
виду в `POL-13` і `POL-23` (листопад 2026); адреси, JSON і база від цього не змінились.

**Член ≠ користувач.** Член — це людина; користувач — спосіб увійти. Одне може існувати без
іншого: людину заводять до того, як вона отримає акаунт, і не кожна його отримує.

**Людина ≠ курінь.** `Member` — це людина сама по собі: імʼя, дата народження, проби, вмілості,
рівні, відзнаки, перестороги. Де вона належить, каже окремий запис — `Membership` (курінь, гурток,
вид членства, коли прийшла й коли пішла). Тому людина може бути в кількох куренях одночасно, а вихід
із куреня чи його розпуск не стирає нічого з того, що вона здобула: історія належить їй, а курінь на
цих записах — лише штамп «де це сталося».

### Будова модуля

```
BusinessLogic/Modules/<M>/
    <M>Module.cs                  двері для інших модулів (реалізація I<M>Module з Common/Contracts/<M>)
    <M>Errors.cs                  коди помилок модуля
    Features/<Area>/
        <Verb><Thing>Command.cs   запит + валідатор + хендлер
        Get<Thing>Query.cs        запит + хендлер
        <Area>Mapping.cs          ToDto / ApplyTo цієї області
    Services/                     …Service: логіка з залежностями для кількох сценаріїв
    Rules/                        …Rules: static-рішення, обчислення, підписи
    Models/                       …Model: внутрішні дані модуля, зокрема з чистою поведінкою
    EventHandlers/                …EventHandler: реакції на події
```

Область — іменник предметної області (`Group`, `Agenda`, `Life`), тек-дієслів під нею немає.
Мапінг — явний код (`ToDto`, `ApplyTo`), без бібліотек. Усе в модулі, крім запитів і `<M>Module`, —
`internal`. Що в кожному файлі й що кому можна — у [CONTRIBUTING.md](CONTRIBUTING.md#шаблон-модуля).
Еталоном переходу є `ScoreModule`: решта модулів переїжджає так само, як він.

Так розкладено кожен модуль з фази 7 плану ARCH: теки `Events/` і змішаних `Services/`, де жили
`…Reader`, `…Writer`, `<M>Access` і доменні іменники, більше немає.

### Межі модулів

Модулі не читають таблиць одне одного й не називають хендлерів, служб, мапінгів і каталогів
помилок одне одного. Ціль — два механізми: **один контракт `I<M>Module`** на всі питання й синхронні
записи до модуля і **доменні події** для реакцій «після», над одним `IUnitOfWork`
([CONTRIBUTING.md](CONTRIBUTING.md#межі-модулів)). Нижче — як є сьогодні: у кожного модуля, якого питають, є
`I<M>Module`, і споживачі тримають лише його: вузьких граней більше немає. Чотири правила, кожне з яких перевіряє `ProjectK.Architecture.Tests`:

- **Питання — через контракт.** Усе, що один модуль питає в іншого, проходить через інтерфейс у
  `Common/Contracts/<Module>/` — рівно ті питання, які колись можна буде поставити по мережі.
  `I…Directory` **лише відповідає**: змінювати через нього нічого не можна.
- **Зміна в чужому модулі — через подію.** Модуль, що зробив дію, публікує подію з
  `Common/Events/<Module>/` через `IDomainEventPublisher`, а модуль, чиї дані міняються, обробляє її
  сам у своїй теці `Events/`. Так активація акаунта (`AccountActivated`) заводить людину в
  `MemberModule` (`AccountActivatedEventHandler`), зміна пошти й телефону акаунта (`AccountEmailChanged`,
  `AccountPhoneChanged`) доходить до картки (`AccountContactSyncEventHandler`), видалений тег
  (`KurinTagDeleted`) переоцінює вкладку в `DuesModule` (`KurinTagDeletedEventHandler`), а перехід між
  гуртками (`MembershipMovedToGroup`) записують і вкладка, і точкування. Видалений курінь
  (`KurinDeleted`) і розформований гурток (`GroupDissolved`) закривають провід і членства в
  `KurinModule` (`MembershipCleanupEventHandler`); акаунти, що стояли у видаленому курені, забувають
  його в `IdentityModule` (`KurinDeletedEventHandler`). Видалена людина (`MembersRemoved`),
  розформований гурток і знятий тег (`KurinTagRemoved`) прибирають призначення агенди, де вони були
  ціллю (`AgendaTargetCleanupEventHandler`). Ці події публікуються **до** `SaveChanges` того, хто їх
  оголосив: обробник міняє рядки на тому самому unit of work, і все комітиться одним збереженням.
  Видалення тегу оголошує дві: `KurinTagRemoved` до збереження й `KurinTagDeleted` — після, для
  переоцінки вкладки.
- **Запис у чужому модулі — контрактом запису, коли подія не годиться.** Подію обробляють без
  відповіді, тож коли дія мусить змінити чужі дані в тій самій транзакції й одразу дістати
  результат, модуль-власник відкриває `I…Writer` у `Common/Contracts/<Module>/` і виконує запис
  своїми ж правилами. Таких контрактів три (таблиця нижче), і кожен у doc-коментарі пояснює, чому
  тут не подія.
- **Ключ замість навігації.** Сутність чужого модуля не буває навігаційною властивістю: тримають
  `MemberKey`, а не `Member`. Звʼязок лишається в моделі як `HasOne<T>()` з тим самим ключем і
  правилом видалення, тож база не міняється; `Membership`, `MentorAssignment` і `Member` тримають
  курінь, гурток і акаунт лише ключами, а фільтр закріплень впорядника за розформованим гуртком
  живе в `AppDbContext.OnModelCreating`. Baseline `Entities_ShouldNotNavigateIntoAnotherModule`
  порожній.

| Контракт | Хто відповідає | На що |
|---|---|---|
| `IMemberModule` | мембер | хто ця людина: за ключем, публічним кодом, акаунтом чи поштою; її ступені, дата народження, підтверджені відзначення; кілька людей одним читанням (`GetByKeysAsync`, `GetLookupsAsync`); чинні перестороги, видані куренем (для точкування); хто може стояти за рядками файлу (`FindPossibleMatchesAsync`, для імпорту); старші ступені, що чекають підтвердження, у багатьох людей одним читанням (`GetWaitingLevelsAsync`). Про курінь не відповідає |
| `ICurrentMember` | мембер | хто я: людина за токеном запиту, прочитана раз на запит |
| `IKurinModule` | курінь | двері куреня, один контракт: питання нижче й обовʼязки (`GetDutiesAsync`). Двері беруть свої сервіси як `Lazy<T>`: Identity питає курінь про діловодства, а курінь Identity — про права |
| `IKurinModule` — членства | курінь | де людина належить і належала; хто стоїть у курені й у якому гуртку (`GetMembersInKurinAsync`, запис `KurinMemberModel`) і людина з її останнім членством (`FindInLatestKurinAsync`), з членством у курені, про який питають (`FindInKurinByAccountAsync`), чи в її курені УПЮ, де ведуться проби (`FindInYouthKurinAsync`); скільки людей у курені зараз (`CountCurrentInKurinAsync`, `CountCurrentInKurinsAsync` — `currentUserCount` у картці куреня) |
| `IKurinModule` — діловодства | курінь | які діловодства акаунт тримає в цьому курені; проводи куреня, хто в них зараз сидить і в яких сидить людина — за ключем члена (для календаря) |
| `IKurinModule` — редакція проб гуртка | курінь | яку редакцію проб обрав гурток |
| `IKurinModule` — курінь і гуртки | курінь | назви гуртків куреня; скільки зроблені задачі лишаються на дошці й скільки живе архів (`KurinTaskArchivePolicyModel`) — для календаря |
| `IKurinModule` — теги | курінь | чи курінь користується тегами і як далеко глядач бачить, хто їх носить; теги куреня (`GetTagsAsync`), теги однієї людини (`GetTagKeysOfMemberAsync`), хто носить кожен тег (`GetCarriersAsync`) — для календаря й точкування |
| `IKurinModule` — видимість тегів | курінь | чиї теги бачить глядач, перемикачі тегів куреня (`KurinTagSettingsStateModel`), чи може він ставити теги; заповнює видимі теги в рядках людей |
| `IAgendaModule` | календар | лише значеннями: задачі й події, які бачить глядач, зі станом для нього (`AgendaViewerItemModel`, `AgendaViewerOccurrenceModel`) — для посилання на календар; категорії, подія та її повторення, відповіді на повторення (`AgendaCategoryModel`, `AgendaEventModel`, `AgendaEventOccurrenceModel`) — для точкування |
| `IAgendaModule.GetFor…AccountAsync` | календар | як людина бачить агенду в кожному своєму курені (`AgendaKurinViewerModel`): «мої» задачі й події, обовʼязки |
| `IIdentityModule` | акаунти й права | двері Identity, один контракт: рішення доступу (`CheckAccessAsync`, `CheckCapabilityAsync`), дозволи в курені (`WidestScopeAsync`, `GetCapabilityScopeAsync`), гуртки, які людина веде, політика куреня, маска полів, повторний вхід, заведення акаунта, позначки зміни прав; двері беруть свої сервіси як `Lazy<T>`; імена акаунтів одним читанням (`GetAccountNamesAsync`, для історії профілю краю); чи вимагає інстанс MFA від проводу (`IsPrivilegedMfaRequiredAsync`, для `PrivilegedMfaEnforcementMiddleware`) |
| `IProbesAndBadgesModule` | проби й вмілості | як далеко людина зайшла, підписані точки проби; що в курені підтверджено й підписано (для точкування) |
| `IProbesAndBadgesModule.GetMemberProbeEditionsAsync` | проби й вмілості | де в черзі проб стоїть кожен юнак (для налаштувань редакції) |
| `IBadgesCatalogService`, `IProbesCatalogService`, `IAwardsCatalogService` | каталог | фіксовані довідники вмілостей, проб і відзначень |
| `IDuesModule` | вкладка | які квартали закриті без боргу (для точкування) |
| `IKraiModule` | край | профіль краю чи куреня з усіма значеннями: вмілості, валюта, пояс, формат чисел, поля картки, вкладка (куди передають, пільги) |
| `IKurinJournalRepository` | журнал | записи журналу дій за предметами (історія на картці проби й вмілості) і сторінка журналу з фільтрами; на `IUnitOfWork.KurinJournal`; читати його поза журналом можуть лише проби й вмілості (`JournalBoundaryRules`) |

Контракти запису:

| Контракт | Чий | Хто пише і навіщо |
|---|---|---|
| `IMemberModule.CreateImportedAsync` / `InviteImportedAsync` | мембер | імпорт реєстру: завести нову людину й надіслати їй запрошення — ключ нової людини потрібен одразу, а весь файл лягає однією транзакцією |
| `IKurinModule` — засновник | курінь | активація акаунта засновника: прийняти його в курінь, який відкрило схвалення, і поставити Звʼязковим — до того, як активація відповість сесією з цим куренем і роллю |
| `IAgendaResponseService` (усередині модуля) | календар | відповідь «буду / не буду» з головної: той самий рядок, що й з календаря, збережений у транзакції того, хто відповідає, і одразу у відповіді. Приймає ключі, а не сутність: `AnswerAsync` сам перевіряє подію, видимість і повторення й повертає `AgendaResponseOutcome` |

Межі тримає не домовленість, а `ProjectK.Architecture.Tests`: правила читають IL, тож звернення до
чужого репозиторію чи чужої сутності валить тест навіть тоді, коли воно сховане всередині методу й
ніде не видно в сигнатурах. `Modules_ShouldNotReachIntoEachOther` (`ModuleBoundaryRules`) так само
ловить модуль, що називає чужий хендлер, службу чи мапінг, а ще читає текст: константа коду
помилки вбудовується у виклик і в IL сліду не лишає. Там, де борг ще є, він занесений у baseline
правила — тобто перелічений поіменно, а не непомічений. Обидва baseline-и межі модулів порожні;
борг мембера перед куренем (до LIFE-03) тримає окреме правило `Member_ShouldNotNameTheKurin`.
Сутності правило `Entities_ShouldNotNavigateIntoAnotherModule` читає рефлексією: навігація з однієї
теки `Common/Entities/<Module>` в іншу валить тест.

Таблиці вкладки лежать у спільному `IUnitOfWork`; чужий модуль до них не дістається, бо тест
`Modules_ShouldUseOnlyTheirOwnRepositories` валить звернення до чужого репозиторію. Гуртки, курені й членства вкладка тримає ключами без зовнішніх ключів — історія
грошей переживає видалений гурток.

Точкування теж тримає ключі без зовнішніх ключів. Правила
«лише раз» (одна присутність на людину й дату, одна тарифна позиція на подію) — унікальні індекси в
базі, а не перевірки в обробнику. Переходи між гуртками модуль записує сам із події
`MembershipMovedToGroup` (`ScoreGroupMoveEventHandler`), бо членство памʼятає лише теперішній
гурток.

Мембера будували так, щоб його можна було винести в окремий сервіс: контракт замість репозиторію,
подія замість виклику, ключ замість навігації. Ці правила перевіряються з 0.20.0, і саме тому в
`POL-13` мембер переїхав із `KurinModule` в окремий `MemberModule`, не зачепивши ні адрес, ні JSON,
ні бази. Окремим сервісом він від цього не став: процес і база ті самі.

---

## Словник

**Одне поняття — одне слово**, і слово в коді збігається з тим, як це зветься в інтерфейсі. Чого
немає в словнику, того немає в назвах: нове слово спершу дописується сюди, потім уживається в коді.
Ролі класів (`…Service`, `…Rules`, `…Model`…), дієслова методів і слова, яких у назвах більше не
буде, — у [CONTRIBUTING.md](CONTRIBUTING.md#словник-імен).

Колонка «Зараз ще» — старі назви того самого поняття; після фази 9 плану ARCH вона порожня.
Перейменування не міняє ні бази (`ToTable` зі старою назвою, числа переліків
заморожені), ні JSON (поля DTO ті самі, перейменований член переліку дістає
`[JsonStringEnumMemberName]`). Старі слова тримає `GlossaryRules` — без винятків: тип зі старим словом валить тести.

### Люди й акаунти

| Код | Інтерфейс | Що це | Зараз ще |
|---|---|---|---|
| `Member` | людина, член | людина в Лілейці — одна на все життя; не акаунт | |
| `User` (`AppUser`) | акаунт | спосіб увійти; може не бути в людини | |
| `Session` | сесія | вхід на одному пристрої — таблиця `UserRefreshTokens` лишається | |
| `Role` (`UserRole`) | роль системи | адміністратор / користувач — не роль у курені | |
| `Viewer` | — | той, хто зараз дивиться, з його правами: гурток, теги, чи бачить увесь курінь. Будується раз на запит; від нього залежить, що видно | |
| `Permission` | право | що акаунт може зробити з ресурсом: `PermissionModel` (ресурс, дія, межа), рішення — `PermissionDecisionModel`; рушій — `PermissionService`, `PermissionContextService`, `ResourcePermissionService`; заголовок `X-Access-Stale` лишається | |
| `Author` | «хто зробив» у журналі | акаунт, імʼя й роль, якою дію дозволено — `JournalAuthorModel`; поля `Actor…` у сутностях і DTO лишаються, бо це колонки й JSON | |
| `Waitlist` | заявка на курінь | заява людини відкрити курінь | |
| `AccountInvitation` | лист активації | посилання, щоб завести акаунт | |

### Курінь

| Код | Інтерфейс | Що це | Зараз ще |
|---|---|---|---|
| `Kurin` | курінь | | |
| `Group` | гурток | лише в УПЮ | |
| `Ulad` | улад (УПЮ, УСП, УПС) | поля `Branch…` у сутностях і DTO лишаються, бо це колонки й JSON | |
| `Membership` | членство | людина в курені: вид, гурток, від — до | |
| `MembershipKind.Youth` / `.Staff` | юнацтво й члени / виховний склад | | |
| `MembershipGroupPeriod` | час у гуртку | | |
| `MembershipTransfer` | перехід (запит чи запрошення) | таблиця й ключ `MembershipRequest…` у базі та JSON лишаються | |
| `MembershipTransferKind.Move` / `.AlsoJoin` | «Перевести до нас» / «Прийняти ще й до нас» | у JSON `Move` ще `"Transfer"` | |
| `UladChange` | запит на улади й числа | | |
| `Leadership` | провід (куреня, гуртка, КВ) | `LeadershipType`: `Kurin`, `Group`, `Kv` | |
| `Office` | роль у проводі, яку хтось обіймає | рядок — `Office` (таблиця `LeadershipHistories`), значення — `OfficeModel`; ключ `LeadershipHistoryKey` і навігація `LeadershipHistories` лишаються, бо йдуть у JSON | |
| `OfficeRole` | назва ролі (курінний, писар, Звʼязковий…) | | |
| `MentorAssignment` | впорядник гуртка | | |
| `Tag` | тег куреня | `KurinTag`, `MemberTag` | |
| `Capability` | право в курені, налаштоване куренем | одне право — `KurinCapability`; усі права куреня разом («Права й видимість») — `KurinCapabilitiesModel`; колонка `Kurin.AccessPolicy` і шлях `access-policy` лишаються, бо це база й API | |
| `Scope` | межа права: своє / свій гурток / увесь курінь | право в курені для однієї аудиторії — `CapabilityScope` (з `None`); окремим переліком, бо його значення інакше записані в JSON і в політиці куреня; методи `Reaches…` ще зі старим словом | |
| `Archive` | архів куреня | колишні ролі, членства, розформовані гуртки | |
| `Journal` | журнал дій куреня | | |
| `History` | історія змін одного запису | як `PlastLevelHistory` | |
| `Planning` | планування (зустріч КВ) | `PlanningSession`, `PlanningParticipant` | |
| `Duty` | обовʼязок — що чекає на провід | «Мої обовʼязки» | |

### Людина: ріст і картка

| Код | Інтерфейс | Що це | Зараз ще |
|---|---|---|---|
| `PlastLevel` | ступінь | у JSON каталогу ще `"Degree"` (`CatalogAwardKind.PlastLevel`) | |
| `Probe` | проба | `ProbeProgress`, `ProbePointDto` | |
| `ProbeEdition` | редакція проб | місце людини в редакціях — `MemberProbeEditionModel` (`IsBound`) | |
| `ThirdProbe` | третя проба | `ThirdProbeFile`, `ProbeProject` | |
| `ProbeProjectReach` | охоплення проєкту (гурток, станиця, громада) | пластовий термін — лишається | |
| `Badge` | вмілість | | |
| `Award` | відзначення | каталог «ступені й відзначення» — `Catalog` | |
| `Warning` | пересторога | | |
| `Card` / `CardShare` | картка / посилання на картку | `CardSharing` — правило куреня для неповнолітніх | |
| `LifeStory` / `LifeEntry` | пластовий життєпис / запис у ньому | | |
| `Training` / `Camp` | вишкіл / табір | | |

### Діяльність

| Код | Інтерфейс | Що це | Зараз ще |
|---|---|---|---|
| `AgendaItem` (`.Event` / `.Task`) | подія / задача | | |
| `AgendaAssignment` | «для кого» | `AgendaTargetType`; частина задачі, яку виконує людина, — `AgendaAssignmentPartModel` | |
| `AgendaResponse` | «Іду / Можливо / Не йду» | поле `RsvpRequired` у категорії й DTO лишається, бо це колонка й JSON | |
| `CalendarFeed` | посилання на календар | | |
| `Score` | точкування | `ScoreEntry` — бал вручну, `ScoreItem` — позиція тарифу, `ScoreAttendance` — присутність | |
| `KvBook` | Книга КВ | таблиці й ключі `PrivateScore…` у базі та JSON лишаються | |
| `Dues` | вкладка | | |
| `DuesCharge` | нарахування | | |
| `DuesEntry` | операція: внесок, передача, виправлення | | |
| `DuesRate` | ставка | `GroupDuesRate`, `KurinDuesRate` | |
| `DuesArticle` | стаття вкладки | | |
| `DuesConcession` / `ConcessionGrant` | пільга / надана пільга | | |
| `CashBox` | каса гуртка чи куреня | | |
| `Handover` | передача вкладки вгору | | |
| `Krai` / `KraiProfileDto` | край / профіль краю | | |
| `Notification` | сповіщення | `AppNotification` | |

Предметні іменники, що жили класами-поняттями, стали словами з цих таблиць: `DuesLedger` —
`KurinDuesModel`, `ScoreBook` — `KurinScoreModel`, `ScoreLedger` — `ScoreTotalsModel`, `ScoreLine` —
`ScorePointsModel`, `ProbeLine` — `ProbeSequenceRules`, `DuesTagLens` — `DuesTagsModel`, `RosterImportShape` —
`RosterImportFieldsDto`.

---

## Шлях запиту

Один для всіх запитів:

```mermaid
sequenceDiagram
  participant C as Контролер (API)
  participant P as Конвеєр (час · валідація · транзакція)
  participant H as Хендлер Command/Query
  participant S as Сервіс і правила модуля
  participant O as Інший модуль (I<M>Module)
  participant R as Репозиторій (через IUnitOfWork)
  C->>P: mediator.Send(запит)
  P->>H: якщо валідний
  H->>S: спільна логіка модуля
  H->>O: питання чи синхронний запис
  H->>R: читання й зміни
  H-->>C: ServiceResult з Dto
```

Докладно, з усім конвеєром HTTP:

```
HTTP
  ↓  RequestTimingMiddleware          час запиту для /health (першим, щоб охопити весь конвеєр)
  ↓  forwarded headers → ClientIpMiddleware   справжня адреса відвідувача
  ↓  TelemetryCountingMiddleware      запити й 5xx для щоденного пінгу (зовні обробника винятків)
  ↓  Serilog request logging, обробник винятків, CORS
  ↓  автентифікація JWT (access у заголовку, refresh у httpOnly-cookie)
  ↓     сесія = рядок у UserRefreshTokens; акаунт може бути в кількох місцях одночасно
  ↓     другий фактор: пароль → короткий mfaToken (5 хв, окрема audience) → код + mfaToken;
  ↓     код без mfaToken відхиляється — другий фактор ніколи не буває єдиним
  ↓  PermissionStaleHeaderMiddleware  X-Access-Stale на токен, виданий до зміни прав
  ↓  гео-блок (SecurityHardeningMiddleware → IGeoIPService), rate limiting, журнал зміни IP (SecurityActivityMiddleware)
  ↓  гейт MFA для проводу читає клейм amr з токена, не акаунт (PrivilegedMfaEnforcementMiddleware)
  ↓  політика авторизації   AuthorizationPolicies.*   — «якого рівня має бути викликач»
  ↓  ResourceAuthorize      ResourceAuthorizeFilter → IIdentityModule — «чи саме цей об'єкт йому доступний»
  ↓  контролер API/Controllers/<Module>/<Resource>Controller: жодних рішень, лише _mediator.Send(...)
  ↓  поведінки MediatR (BusinessLogic/Behaviors), ззовні всередину:
  ↓     RequestTimingBehavior → ValidationBehavior (FluentValidation; невдача — 400 ValidationFailed,
  ↓     хендлер не викликається) → TransactionBehavior (лише для ITransactionalRequest)
  ↓  хендлер Features/<Area>/…Command.cs або …Query.cs: доменне рішення; дані — через `IUnitOfWork`
  ↓     і контракти інших модулів; людина за токеном — ICurrentMember
  ↓  <Area>Mapping: ToDto(…) для відповіді, ApplyTo(…) для зміни сутності
  ↓  IUnitOfWork.SaveChangesAsync → інтерсептори збереження (публічний код, гуртки членства)
  ↓  ServiceResult<T>; без даних — ServiceResult<Unit>; невдача — код з <Module>Errors
  ↓  ToActionResult(this) → HTTP: 200 / 201 з даними, Unit — 204, невдача — { error, message }
```

Дві сходинки авторизації розділені навмисно. Політика відповідає на питання «чи має ця людина
взагалі право на такі дії» (`RequireGroupLeadership`), а `ResourceAuthorize` — «чи цей конкретний
член / гурток / курінь у її сфері» (`Scope`: `Own`, `OwnGroups`, `KurinWide`).

Політика лишається лише там, де вона **вужча** за ресурсну перевірку — тобто справді щось вирішує.
Там, де вона просто повторювала мапу дозволів, її знято: дві копії правил розходяться, і вигравала
суворіша, даючи 403, якого ніщо не пояснює. `PolicyMatchesPermissionMapTests` валиться, якщо читання
запису колись стане суворішим за його зміну.

**`ServiceResult<T>` — єдина форма відповіді.** Помилка завжди `{ error, message }`: `error` —
стабільний код з каталогу модуля (`KurinErrors`, `DuesErrors`…), `message` — англійський текст для
розробника. Перетворення в HTTP живе в одному місці — `ServiceResultExtensions.ToActionResult`
(`API/Extensions`). Результат без даних — `ServiceResult<Unit>`, і він відповідає `204 No Content`
так само, як колись `ServiceResult<object>` з `null`, тож клієнт різниці не бачить. Без
`ToActionResult` відповідають лише ті, хто віддає не JSON: файл календаря (`CalendarFeedController`),
публічна картка (`PublicCardController`) і `E2ETestController`.

---

## Авторизація

```
активний курінь у токені            у якому курені людина зараз діє
        ↓ IKurinModule               діловодства цього акаунта саме в цьому курені
OfficeRole + LeadershipType      діловодство, яке людина тримає
        ↓ SystemRoleRules.ForOffice()
SystemRoleRules                      роль доступу, дзеркало діловодства
        ↓ RolePermissionRules + політика куреня (KurinCapabilityRules, Kurin.AccessPolicy)
Permission                           напр. Group:Manage:KurinWide, MemberContacts:Read:OwnGroups
```

Діловодства — джерело; ролі доступу **виводяться з них на кожен вхід і рефреш**, а не зберігаються
на акаунті. Другого списку «хто керує куренем» немає: усе виводиться з `RolePermissionRules`.

Частина прав — **налаштування куреня**: хто бачить особисті дані, хто дає перестороги й
відзначення якого рівня, хто підписує й знімає підписи проб, хто підтверджує вмілості й читає
журнал. Кожна така можливість — рядок `KurinCapabilityRules` з парою дозволу й значенням за
замовчуванням для кожної аудиторії (Звʼязковий, впорядники, інструктори, курінний, провід куреня,
гуртковий, провід гуртка, юнаки). Курінь зберігає лише відхилення, а `IPermissionService` складає
статичну мапу з політикою на кожен запит, тож збережена політика діє одразу. Звʼязковий закріплений
на повний доступ, щоб курінь не лишився без того, хто поверне права. Особисті дані проходять одну
маску (`MemberFieldMaskModel`) — і на читання, і на запис.

Зміна діловодства чи політики доходить до людини без перезаходу: сервер позначає її токен
застарілим (`IIdentityModule.IsStale` → заголовок `X-Access-Stale`), клієнт робить рефреш, а рефреш
віддає нові права разом із токенами.

Ключове тут — слово «активний». Ролі рахуються для одного куреня за раз (`IPermissionContextService`),
бо та сама людина може бути виховником в одному курені й звичайним членом у другому. Доки ролі
писалися в Identity як глобальні, друге членство протягло б права виховника й туди — тому ролі
діловодств у сховище акаунтів більше не пишуться, і там лишились тільки `Admin` і `Member`.
Перемикання куреня (`POST api/auth/kurin-scope`) — це не фільтр списку, а перевидача токена; воно
відкрите будь-кому, хто має **активне** членство в тому курені, і лише адміністратор може стояти
поза всіма.

Один виняток з «усе в межах куреня»: **свій запис людина читає завжди**. Виведена з останнього
куреня, вона не стоїть ніде, і жоден курінний обсяг до неї не дотягується — але картка, ступені,
відзначення й проби її, а не куреня. Тож читання (`Read`, і тільки воно) власного запису проходить
і без куреня в токені: `ResourcePermissionService` питає `IResourceScopeRepository.GetMemberAccountKeyAsync`,
чий це акаунт, — за членствами, закритими теж. Змінювати свій запис людина знову може, коли її
прийме курінь.

І одне обмеження в протилежний бік: **власне ніхто не підписує**. Впорядник чи Звʼязковий теж
член куреня, а право в межах свого гуртка завжди дотягується до власного запису. Тож
`ResourcePermissionService` відмовляє в `SignProbe`, `UnsignProbe` і `ReviewBadge` (і в їхніх
`ProbeProgress:Update/Delete`, `BadgeProgress:Update`), коли запис — того, хто питає. Ці права
зникають і з `ReachableCapabilitiesAsync`, тож кнопок на своїй картці немає.

Юнацьке **старшого** — того, хто зараз стоїть у курені УСП чи УПС (`IResourceScopeRepository.StandsInSeniorKurinAsync`),
— закритий запис. Проби не змінює ніхто. Вмілості й відзначення УПЮ змінює лише той, хто має право на весь
курінь там, де людина стоїть зараз (Звʼязковий), і ніколи сама людина. Ступені — він і сама людина. Для проб і
вмілостей це робить сам `ResourcePermissionService`; відзначення УПЮ й ступені ділять ендпоінт зі старшими
відзначеннями й рештою профілю, тож їхні хендлери питають `CheckSeniorYouthRecordAsync`. Провід колишнього
куреня сюди не доходить узагалі: перевірка обсягу тримає його в курені, де людина стоїть.

**Архів куреня** (`KurinModule/Features/Archive`: `KurinArchiveController`, `IKurinArchiveRepository`) — колишні ролі, закриті
членства з гуртками, через які вони пройшли, і розформовані гуртки. Розформований гурток не
стирається: `Group.DissolvedAtUtc` і фільтр запитів ховають його всюди, крім архіву, а провід лишається
з датами. Гуртки членства пише інтерсептор збереження (`MembershipGroupPeriodInterceptor`, `MembershipGroupPeriod`), тож
жоден шлях — прийом, перехід, вихід, переведення, імпорт — не забуде запис; історія починається з 1.4.
Хто що бачить і править, вирішують хендлери за `KurinArchive:Read/Update` (Звʼязковий — увесь курінь,
гуртковий і впорядник — свої гуртки), як у журналі; своє ніхто не править. Видаляє лише Звʼязковий і
лише в **небезпечному режимі**: повторний вхід паролем чи кодом (`IIdentityModule.VerifyAsync`, ті самі перевірки
й лічильник `LoginThrottleService`, що й на вході) дає квиток окремої audience `archive-danger` на 10 хвилин,
привʼязаний до акаунта, куреня й security stamp. Квиток живе лише в памʼяті сторінки, а сервер тримає
живі зони в `ArchiveDangerZoneStore`: вихід зі сторінки гасить зону одразу, і там же рахується
10 видалень на вхід. Кожен запит — один запис; кожне видалення пише в журнал знімок видаленого, а
записи розділу «Архів» журнал не прибирає через рік, як решту. Вхід у режим сповіщає інших Звʼязкових
і курінного.

Авторизація навмисно не знає про мембера: усе, що їй потрібно, вона читає через членства й діловодства за
ключем акаунта. Це не побажання, а правило `Authorization_ShouldNotKnowAboutMember` в арх-тестах.

Політики оголошені **один раз** — `AuthorizationPolicies.AddProjectPolicies()` (`API/Security`);
і хост, і тестові хости беруть їх звідти. Матриця `AuthorizationBaselineMatrixTests` тримає очікувану
політику для кожного ендпоінта: новий ендпоінт без запису в матриці валить тест, а
`RolePermissionRulesGoldenTests` — зліпок мапи дозволів.

Де що лежить:

| Що | Де |
|---|---|
| Чисті правила: мапа ролей на дозволи, можливості куреня, аудиторії політики, діловодства, імена claims | `Common/Rules/IdentityModule/`: `RolePermissionRules`, `KurinCapabilityRules`, `PolicyAudienceRules`, `LeadershipOfficeRules`, `SystemRoleRules`, `JwtClaimRules` |
| Політика куреня, дозвіл, маска полів | `Common/Models/IdentityModule/` (`KurinCapabilitiesModel`, `PermissionModel`, `CapabilityDescriptorModel`), `Common/Models/MemberModule/MemberFieldMaskModel` |
| Рушій: хто викликач, які в нього права, чи доступний обʼєкт | `BusinessLogic/Modules/IdentityModule/Services/`: `PermissionContextService`, `PermissionService`, `CurrentPermissionsService`, `PermissionSetService`, `ResourcePermissionService`, `MemberFieldMaskService`, `AccessChangeStore`. `ResourcePermissionService` — єдина точка рішення; «де діє дозвіл» рахує `ResourceScopeService`, «своє не підписують» — `SignOffRules`, закритий запис старшого — `SeniorYouthGuardService` |
| Права всередині модуля (кого з людей і гуртків зачіпає дія) | один клас на модуль у його `Services/`: `KurinPermissionRules`, `AgendaPermissionService`, `DuesPermissionService`, `ScorePermissionService`, `ProbesAndBadgesPermissionService` |
| Політики й ресурсна перевірка на ендпоінті | `API/Security/AuthorizationPolicies`, `API/Filters/ResourceAuthorizeAttribute` і `ResourceAuthorizeFilter` |
| Хто викликач у хендлері | `ICurrentUserContext` (акаунт і курінь з токена, `API/Security/CurrentUserContextService`), `ICurrentMember` (людина за ним) |

---

## Дані та зовнішні системи

| Що | Чим | Де код |
|---|---|---|
| База | SQL Server, EF Core 10, міграції в збірці. Модель — по класу `IEntityTypeConfiguration` на сутність, `AppDbContext` бере їх зі збірки | `Infrastructure/Persistence`, `Infrastructure/Persistence/Configurations/<Module>`, `Infrastructure/Persistence/Migrations` |
| Інтерсептори збереження | правила, які мають спрацювати на кожному збереженні, хоч би хто зберігав: публічний код нового члена (`MemberPublicIdInterceptor`) і гуртки членства для архіву (`MembershipGroupPeriodInterceptor`). Підключає їх `AddAppDbContextInterceptors` — у хості, у фабриці для `dotnet ef` і в тестах | `Infrastructure/Persistence/Interceptors` |
| Доступ до даних | репозиторії поверх `BaseEntityRepository<T>`, по теці на модуль, лише через один `IUnitOfWork` (`KurinJournalEntries` пише журнал, `KurinJournal` читає; модуль бере тільки свої репозиторії — `Modules_ShouldUseOnlyTheirOwnRepositories`). Його реалізує один `UnitOfWork` на запит, тож зміна й запис журналу комітяться одним `SaveChanges`. Транзакцію на весь запит дає `TransactionBehavior` для `ITransactionalRequest` | `Infrastructure/Persistence/Repositories/<Module>`, `Infrastructure/Persistence/UnitOfWork.cs` |
| Сховища | сесії й посилання на календар — `SessionService`, `CalendarFeedService`; каталог у памʼяті — `CatalogService`. Стан у памʼяті процесу тримає модуль, якому він належить: позначки зміни прав (`AccessChangeStore`), живі зони небезпечного режиму архіву (`ArchiveDangerZoneStore`) | `Infrastructure/Persistence/Repositories/<Module>` (`SessionService`, `CalendarFeedService`), `Infrastructure/Integrations/Catalog` (`CatalogService`); `BusinessLogic/Modules/<Module>/Services` |
| Сесії | рядок на кожен вхід (`ISessionService`); вихід обриває одну, зміна пароля, підтверджена зміна пошти й призупинення акаунта адміністратором — усі; призупинений (`OnboardingStatus.Suspended`) не проходить ні вхід, ні другий фактор, ні оновлення токена. Перемикач акаунтів тримає сесії інших акаунтів цього браузера в httpOnly-cookie `savedSessions` (`SavedSessionsCookie`, до 5, по одній на акаунт): `login?addAccount=true` відкладає поточну, `auth/accounts/switch` міняє місцями, вихід обриває всі. Зміна безпеки (`RefreshTokenInvalidationService`) публікує `AccountSessionsEnded`; з неї агенда вимикає посилання на календар (`ICalendarFeedService`, лише хеш токена) і кладе сповіщення в дзвіночок | `Infrastructure/Persistence/Repositories/IdentityModule`, `API/Security` |
| Календар назовні | ICS-файл за секретним посиланням `GET /api/calendar/feed/{token}.ics` — анонімно, бо Google, Apple й Outlook забирають його зі своїх серверів без cookie; ліміт `CalendarFeedLimit` рахує за посиланням, не за IP. Свій серіалізатор RFC 5545 (`IcsRules`), повтори розгорнуті на сервері (`AgendaRecurrenceRules`), тож у файлі ні RRULE, ні VTIMEZONE. Вимкнене посилання 90 днів віддає подію-повідомлення замість мовчання | `AgendaModule/Features/CalendarFeed`, `API/Controllers/AgendaModule/CalendarFeedController` |
| Файли | Azure Blob Storage (локально — Azurite) | `Infrastructure/Integrations/Blobs` |
| Пошта | запрошення, скидання пароля, сповіщення | `Infrastructure/Integrations/Email` |
| PDF | QuestPDF; звіт куреня збирає `KurinReportDataService` з `IKurinReportRepository` (люди, членства й впорядники — значеннями `KurinReportSource…`) і своїх частин: шапка — `KurinReportHeaderReader`, видимі читачеві теги — `KurinReportTagReader`, хто в якому гуртку й хто кадра — `KurinReportRosterRules`, назви проб — `KurinReportProgressRules`; малює `KurinReportPdfService`; життєпис — `LifeStoryPdfService` | `Infrastructure/Integrations/Reports`, `BusinessLogic/Modules/KurinModule/Services` |
| Логи | Serilog: файл, Application Insights, Telegram-сінк для дев-алертів (події безпеки й помилки; читабельний HTML, однотипні за 5 хв — одним зведенням, черга замість відкидання) | `API/Program.cs`, `Infrastructure/Integrations/Logging/TelegramDevAlerts` |
| Зворотний звʼязок | «Повідомити про проблему» → GitHub issue токеном сервера (`Feedback:GitHub`), без токена — в лог; скриншоти в `feedback-screenshots` того ж контейнера | `Infrastructure/Integrations/Feedback`, `API/Controllers/NotificationsModule/FeedbackController` |
| Каталог | вмілості, проби й відзначення з сервісу каталогу (`GET /v1/catalog`, секція `Catalog`); тримаються в памʼяті (`CatalogService`), остання вдала відповідь — на диску, без мережі — копія, вбудована в збірку | `Infrastructure/Integrations/Catalog` |
| Країна запиту | гео-блок перед кожним запитом: `SecurityHardeningMiddleware` питає `IGeoIPService` (`Common/Contracts/Shared`); відповідь проксі (`CF-IPCountry`) береться як є, інакше адреса шукається зовні | `Infrastructure/Integrations/GeoIP`, `API/Middleware/SecurityHardeningMiddleware` |
| Телеметрія | раз на добу анонімний пінг сервісу статусу (`Telemetry:Endpoint`): id інсталяції, версія, коди країв, кількості, запити й 5xx; у відповідь — останній реліз. Увімкнена в `Production` і `SelfHost` (`Telemetry:Enabled`) | `Infrastructure/Integrations/Telemetry`, `API/Middleware/TelemetryCountingMiddleware` |

Фонові служби лежать в одній теці, `Infrastructure/BackgroundServices/`: прибирання аудиту
(`JournalCleanupBackgroundService`), закінчення строку пересторог (`MemberWarningExpiryBackgroundService`),
прибирання осиротілих фото (`OrphanPhotoCleanupBackgroundService`), архів задач — зроблені в архів і
давні архівні геть, за строками кожного куреня (`AgendaArchiveBackgroundService`), оновлення каталогу
щогодини (`CatalogSyncBackgroundService`, `Catalog:RefreshMinutes`), щоденний пінг телеметрії
(`TelemetryBackgroundService`; без `Telemetry:Enabled` не реєструється), черга сповіщень на телефон
(`WebPushBackgroundService`, лише з ключами VAPID), нічне повернення демо-бази до сіду
(`DemoResetBackgroundService`, лише `Demo`).

Окремо від них, у старті хоста, — прогрів після старту: MediatR і запити дашборда «Я» з порожнім
ключем, щоб першу людину після деплою не чекали JIT і компіляція запитів EF (`StartupWarmUpService` в
`API/Hosting`, `Startup:WarmUp`; локально й під тестами вимкнений).

---

## Фронтенд

```
src/app/features/
  authModule/           вхід, онбординг, скидання пароля, guard-и
  adminModule/          адміністрування, користувачі, заявки, краї (профіль і його ревізії)
  dashboardModule/      головна `/`: плитки з `api/me`
  kurinModule/          курінь, гуртки, члени, календар, проби та вмілості
  duesModule/           вкладка: каса гуртка, каса куреня
  scoreModule/          точкування: таблиця, гурток, аркуш присутності, налаштування, книга КВ
  notificationsModule/  інбокс
  systemModule/         налаштування, службові екрани
```

Angular 22, standalone-компоненти, signals (декораторів не лишилось). Доступ до маршрутів —
`capabilityGuard` з `RouteCapability` (`admin | kurinManagement | groupLeadership`), тобто ті самі
поняття, що й на бекенді, а не назви ролей.

Візуальна система описана в [BRANDBOOK.md](BRANDBOOK.md); іменування файлів і класів —
у [CONTRIBUTING.md](CONTRIBUTING.md#фронтенд).

---

## Середовища

Один образ, середовище обирається в рантаймі через `ASPNETCORE_ENVIRONMENT`:

| Середовище | Для чого |
|---|---|
| `Development` | локальна розробка; Swagger увімкнено; сідер заводить демо-курінь і `admin@projectk.com` |
| `E2E` | стек під Playwright; лише тут у застосунку існує `E2ETestController` з фікстурами — в інших середовищах його прибирає з моделі `E2EOnlyControllerFeatureProvider` |
| `SelfHost` | самостійне розгортання; сідер не заводить нікого |
| `Demo` | живий демо-стек: сідер заводить той самий демо-курінь, що й у `Development`, вхід без пароля в одне з трьох місць (`api/demo/login`, контролер існує лише тут), MFA обійдено, база щоночі о 03:00 UTC повертається до сіду (`DemoResetBackgroundService`) |
| `Staging` | перевірка релізу; Swagger увімкнено; демо-даних немає, дані переживають перезапуск |
| `Tailscale` | закритий доступ через tailnet — стенд для людей, не демо: сідер його не чіпає, дані переживають перезапуск |
| `Production` | прод; Swagger вимкнено, `LoadTestLoginKey` порожній; **демо-акаунтів немає** |

Майстер первинної настройки (`api/auth/setup`) відкритий у **кожному** середовищі, доки в базі
немає жодного адміністратора, і зачиняється, щойно він зʼявився. Тому середовища з сідером його
ніколи не бачать, а свіжий `Production` чи `SelfHost` отримує першого адміністратора саме тут — а
не з пароля, записаного в репозиторії, як було до 1.0.

Підняти будь-яке: `./scripts/dev.sh up <env>`. Деталі — у [docker/README.md](docker/README.md).

Демо-курінь і демо-акаунти сідер заводить (і стирає при кожному старті) **лише** в `Development`,
`E2E` і `Demo`. Демо-курінь — це люди з по батькові, адресами й школами, ступені, проби, вмілості,
відзначення, перестороги, календар зі сходинами й таборами, дошка завдань, планування, рік вкладки
(статті, пільга, оплати, борги, передачі куреню й станиці) і точкування (правила, присутність, позиції,
етапи, книжка КВ). Раніше це стосувалося й `Staging` та `Tailscale`, і стенд, який показували людям, губив усе
введене при наступному запуску. Сідер — `DemoDataSeeder` у `Infrastructure/Persistence/Seeding/Demo/`, розкладений на
partial-файли за тим, що вони засівають: `DemoDataSeeder.People.cs`, `.Leadership.cs`, `.Levels.cs`,
`.Progress.cs`, `.Awards.cs`, `.Agenda.cs`, `.Planning.cs`, `.Dues.cs`, `.Score.cs`, `.Senior.cs`,
`.SeniorDues.cs`, `.LifeStory.cs`, `.Journal.cs`, спільне — `.Helpers.cs`.

**Дев-інструменти.** На `Development`, `E2E` і `Tailscale` в застосунку є `DevToolsController`
(`api/dev/impersonate`, `api/dev/impersonate/member`, `api/dev/return`) і перемикач ролей на правому
краю екрана: адміністратор заходить як той, хто тримає обране діловодство у курені на екрані (Звʼязковий,
впорядник, курінний, скарбник), як юнак без діловодства або як та людина, чия картка відкрита, і
повертається за 12-годинним квитком (`IJwtService`, окрема audience). Перемикання з однієї позиченої
ролі в іншу йде через повернення: фронт спершу віддає квиток (`api/dev/return`), потім позичає знову,
бо позичена сесія не адмін і сама позичати не може. На решті тирів `DevOnlyControllerFeatureProvider` знімає контролер з моделі, а фронт не
рендерить перемикач у production-збірці.

**Довірений пристрій для MFA.** Після вдалого другого кроку (`mfa/login-verify`) API кладе
HttpOnly-cookie `mfaTrust` (`MfaTrustCookie`, шлях `/api/auth`) з JWT-квитком окремої audience
`mfa-trust` на `Security:MfaTrustDays` (7). Квиток несе security stamp акаунта; `LoginUserCommandHandler`
пропускає другий крок, лише коли квиток чинний, виданий цьому акаунту і stamp не змінився — зміна
пароля чи скидання MFA ротує stamp і знімає довіру з усіх пристроїв. Вихід cookie не чіпає.

**Активація акаунта.** `POST onboarding/activate` відповідає `LoginUserDto` і ставить refresh-cookie:
людина, яка щойно обрала пароль, потрапляє одразу в застосунок, а не на форму входу.

**Сайт.** `site/` — візитка, довідка і статичне демо на Astro + Starlight, окрема статика на
Cloudflare Pages. Довідка не пишеться на сайті: «Для користувача» — `docs/user/*` (початок, ролі,
функції, покрокові how-to); «Для розробника» — `docs/dev/*` (основи з діаграмами архітектури,
гайди, довідник, історія, DevLog) плюс кореневі `ARCHITECTURE`, `CONTRIBUTING`, `BRANDBOOK`,
`SECURITY`, `docs/self-host/*`, які `site/scripts/sync-docs.mjs` збирає в `site/src/content/docs/`
перед `dev` і `build`, дописуючи frontmatter і переписуючи посилання між ними. Дерево розробника в
бічній панелі згорнуте, пряма адреса — `/dev/`. Діаграми — Mermaid у markdown, рендер у браузері
з кнопкою «На весь екран». Стиль — `site/src/styles/brand.css` з тими ж токенами, що й
`lileyka-theme.css`.

**Адреса відвідувача.** Рейт-ліміт входу, гео-блок і журнал зміни IP читають
`Connection.RemoteIpAddress`. Звідки він береться — `Security:ClientIp`: `Header` називає заголовок,
який пише єдиний проксі попереду (`CF-Connecting-IP` за Cloudflare у `Production`/`Staging`,
`X-Real-IP` від nginx у self-host bundle), і `ClientIpMiddleware` кладе його значення в адресу
зʼєднання одразу після `UseForwardedHeaders`; `TrustedProxies` — адреси або мережі, чий
`X-Forwarded-For` приймається. Без `Header` адреса — те, що лишив `X-Forwarded-For`, а він
приймається від будь-кого, поки список довірених проксі порожній. Запуск відмовляється від
`Jwt:Key`, коротшого за 32 символи або з шаблонним словом із прикладів (`JwtKeyRules`).

**Вхід: ліміт на адресу й на пошту.** `RateLimiting:StrictAuth` рахує запити на адресу (типово 20 за
5 хвилин): курінь, що входить разом з одного шкільного Wi-Fi, — одна адреса, тож ліміт лишає місце для
гуртка. Підбір пароля до одного акаунта зупиняє `LoginThrottleService`: після `LoginThrottle:FailureLimit`
(10) неправильних паролів на одну пошту вхід на неї стоїть до кінця `LoginThrottle:Window` (15 хв) від
першої помилки, з будь-яких адрес, і відповідає 429 `TooManyAttempts`. Пошту без акаунта рахує так
само, щоб пауза не видавала, хто зареєстрований; лічильник у памʼяті процесу, перезапуск його скидає;
вдалий вхід обнуляє.

---

## Опис API

Swagger віддає повний опис поверхні в `Development` і `Staging`: `/swagger`. Кожен ендпоінт має
`<summary>` (навіщо він) і, де це неочевидно, `<remarks>` (хто може викликати, що ще станеться).
Форма помилки описана один раз — `UnifiedErrorResponsesFilter`, а не повторюється на кожній дії.

Перевірити, що документ узагалі збирається, можна без запуску застосунку:

```bash
swagger tofile --output swagger.json Backend/ProjectK.Backend/ProjectK.API/bin/Release/net10.0/ProjectK.API.dll v1
```

---

## Тести

| Проєкт | Що покриває |
|---|---|
| `ProjectK.BusinessLogic.Tests` | хендлери: доменні рішення |
| `ProjectK.Infrastructure.Tests` | репозиторії, сховища |
| `ProjectK.API.Tests` | контролери, серіалізація, **і вся авторизація** — матриця політик, ресурсні перевірки, анонімний доступ |
| `ProjectK.Architecture.Tests` | межі й розкладка: залежності шарів (`LayerRules`), імена запитів і хендлерів, а ще `sealed` на запитах, хендлерах, обробниках подій і валідаторах (`NamingRules`), чужі репозиторії й сутності мембера, події замість прямих викликів (`MemberBoundaryRules`), модулі не називають хендлерів, служб і кодів помилок одне одного, а сутності не мають навігацій у чужий модуль (`ModuleBoundaryRules`), таблиця журналу (`JournalBoundaryRules`), розкладка модулів і зрізів (`LayoutRules`), контролери (`ApiRules`), десять видів `Common` і теки кожного проєкту (`ProjectLayoutRules`, `CommonRules`), закінчення-ролі назв і static-класів (`RoleRules`), шаблон модуля й `internal` усередині (`ModuleShapeRules`), двері модулів і один UoW (`ContractRules`), мапінг без AutoMapper (`MappingRules`), репозиторії лише через UoW (`RepositoryRules`), коди помилок з каталогу модуля — і в хендлерах, і в контролерах (`ErrorRules`) |
| `ProjectK.LoadTests` | навантаження |
| `Frontend/.../e2e` | Playwright проти docker-стека |

Бейслайн і команди перевірки — у [CONTRIBUTING.md](CONTRIBUTING.md#перевірка).
