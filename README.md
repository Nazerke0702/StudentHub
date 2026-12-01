# StudentHub

**Автор:** Nazerke  
**Тақырып:** ASP.NET Core MVC веб-қосымшасында іздеу, пагинация және қауіпсіз файл жүктеу (6-апта).

## Жобаның мақсаты

StudentHub — университет студенттерінің деректерін рөлге сәйкес басқаруға арналған оқу жобасы. Қолданбада Identity арқылы тіркелу мен кіру, Student CRUD, серверлік іздеу, бес жазбадан тұратын пагинация және аватарды қауіпсіз жүктеу іске асырылған.

## Технологиялар

- .NET 10 және ASP.NET Core MVC;
- Entity Framework Core 10 және SQLite;
- ASP.NET Core Identity (`Admin`, `Student` рөлдері);
- Razor Views, Bootstrap және жеке responsive CSS;
- xUnit және EF Core InMemory.

## Архитектура

- `Models` — домендік `Student` және `ApplicationUser` модельдері;
- `ViewModels` — тізім, форма, кіру және тіркелу модельдері;
- `Data` — `ApplicationDbContext`, миграциялар және idempotent seed;
- `Services` — `IImageUploadService` және қауіпсіз `ImageUploadService`;
- `Controllers` — аккаунт пен студент сценарийлері;
- `Views` — қазақ тіліндегі Razor интерфейсі;
- `StudentHub.Tests` — іздеу, пагинация, авторизация және файл жүктеу тесттері.

## Іздеу және пагинация

`StudentsController.Index` іздеу жолын `Trim()` арқылы тазартып, `FirstName`, `LastName` және `Specialty` өрістеріне бір SQL сұрауы ішінде `EF.Functions.Like` қолданады. Оқу сұрауы `AsNoTracking()` арқылы орындалады. Содан кейін `CountAsync()` жалпы санды анықтайды, ал `OrderBy(Student.Id)`, `Skip()`, `Take()` және `ToListAsync()` тек қажетті бетті жүктейді. `pageNumber` кемінде 1 болады және соңғы беттен асса, дұрыс шекке келтіріледі. Іздеу параметрі барлық бет сілтемелерінде сақталады.

## Қауіпсіз аватар жүктеу

Сурет міндетті емес. Сервер:

- файл өлшемін 2 МБ-пен шектейді;
- тек `.jpg`, `.jpeg`, `.png` кеңейтімдерін және `image/jpeg`, `image/png` MIME түрлерін қабылдайды;
- кеңейтім, MIME және нақты бинарлық форматтың сәйкестігін тексереді;
- PNG құрылымын, chunk CRC мәндерін және сығылған pixel деректерін оқиды;
- JPEG маркерлерін, өлшемін және scan бөлігін тексереді;
- өлшемі 8000×8000 немесе 40 миллион пиксельден үлкен суретті қабылдамайды;
- клиент атауын сақтамай, `Guid` негізіндегі жаңа атау береді;
- жолды тек `wwwroot/uploads/students` ішінде құрады және жою кезінде path traversal-ды тоқтатады;
- дерекқор операциясы сәтсіз болса, жаңа жетім файлды тазартады; аватар жаңарғанда ескі файлды DB сәтті сақталғаннан кейін ғана жояды.

`wwwroot` ішіндегі файлдар ашық URL арқылы қолжетімді. Сондықтан бұл бумада құпия, жеке немесе авторизация талап ететін файлдарды сақтауға болмайды. Аватарлар тек ашық профиль суреттеріне арналған. Directory browsing қосылмаған, белгісіз MIME sniffing `X-Content-Type-Options: nosniff` арқылы шектелген.

## Identity және рөлдік құқықтар

- Аутентификацияланған `Admin` және `Student` студенттер тізімі мен профильдерді қарай алады.
- Тек `Admin` студентті құрады, өңдейді және жояды.
- Logout тек `POST` және anti-forgery token арқылы орындалады.
- Барлық өзгерту формаларында `ValidateAntiForgeryToken` бар.
- Login кезінде `lockoutOnFailure: true`, бес қате әрекеттен кейін 5 минуттық lockout қолданылады.

Development seed аккаунттары:

| Рөл | Пошта | Құпия сөз |
|---|---|---|
| Admin | `admin@studenthub.kz` | `Admin123!` |
| Student | `student@studenthub.kz` | `Student123!` |

Бұл оқу ортасына арналған деректер. Нақты ортада құпия сөздерді конфигурациядан немесе secret store-дан беру керек.

## Іске қосу

```bash
dotnet restore
dotnet build
dotnet ef database update
dotnet run
```

Браузерде консоль көрсеткен мекенжайды ашыңыз (әдепкі HTTP профиль: `http://localhost:5115`). Қолданба іске қосылғанда рөлдер, екі аккаунт және 16 тестілік студент тек жоқ болған жағдайда қосылады.

SQLite байланысы `appsettings.json` ішінде:

```json
"DefaultConnection": "Data Source=studenthub.db"
```

## Миграциялар

`InitialIdentityAndStudents` миграциясы Identity кестелерін, `Students` кестесін, іздеу индексін және nullable `ProfileImagePath` бағанын жасайды.

```bash
dotnet ef migrations list
dotnet ef database update
```

## Тесттер

```bash
dotnet test
```

Толық нәтиже: [docs/testing.md](docs/testing.md). Бақылау сұрақтары: [docs/questions.md](docs/questions.md).

## Нақты скриншоттар

| Сценарий | Скриншот |
|---|---|
| Студенттер, 1-бет | [01-students-page-1.png](docs/screenshots/01-students-page-1.png) |
| Студенттер, 2-бет | [02-students-page-2.png](docs/screenshots/02-students-page-2.png) |
| Іздеу нәтижесі | [03-search-results.png](docs/screenshots/03-search-results.png) |
| Нәтижесіз іздеу | [04-empty-search.png](docs/screenshots/04-empty-search.png) |
| Іздеу параметрі бар пагинация | [05-search-pagination.png](docs/screenshots/05-search-pagination.png) |
| Аватарды алдын ала көру | [06-avatar-upload.png](docs/screenshots/06-avatar-upload.png) |
| Студент профилі | [07-student-profile.png](docs/screenshots/07-student-profile.png) |
| Рұқсатсыз кеңейтім | [08-invalid-extension.png](docs/screenshots/08-invalid-extension.png) |
| 2 МБ шегі | [09-file-size-limit.png](docs/screenshots/09-file-size-limit.png) |
| Жалған сурет мазмұны | [10-invalid-image-content.png](docs/screenshots/10-invalid-image-content.png) |

## Қорытынды

Жоба іздеу мен беттеуді жадта емес, SQL деңгейінде орындайды; файл жүктеуде тек браузердің `accept` атрибутына сенбейді; өзгерту операцияларын рөл, anti-forgery және серверлік валидациямен қорғайды. Нақты техникалық мәселе Windows sandbox ішінде Event Log logger-інің рұқсат қатесі болды. Ол default provider-лерді тазалап, Console logger-ін анық тіркеу арқылы шешілді.
