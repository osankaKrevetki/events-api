# Events API

REST API для управления мероприятиями на ASP.NET Core Web API (.NET 8).
Данные хранятся в PostgreSQL через Entity Framework Core;
схема базы данных управляется миграциями EF Core.

## Требования

- [.NET SDK 8.0](https://dotnet.microsoft.com/download/dotnet/8.0) или новее
- [Docker](https://www.docker.com/) — для PostgreSQL (запуск и интеграционные тесты)

## Запуск

```bash
git clone <ссылка-на-репозиторий>
cd <папка-репозитория>
docker compose up -d       # PostgreSQL из docker-compose.yml
dotnet build
dotnet run --project src/EventsApi
```

Параметры подключения к базе задаются в конфигурации приложения
и совпадают с переменными из `docker-compose.yml`.

После запуска API доступно по адресу `http://localhost:5140`,
Swagger UI — по адресу http://localhost:5140/swagger
(Swagger включён только в окружении Development).

Для запуска по HTTPS: `dotnet run --project src/EventsApi --launch-profile https`
(Swagger: https://localhost:7263/swagger).

## Схема БД и миграции

Схема (таблицы `events` и `bookings`, внешний ключ `bookings.event_id → events.id`
с `ON DELETE CASCADE`) создаётся миграциями EF Core — они применяются автоматически
при старте приложения через `db.Database.Migrate()`.

Команды для работы с миграциями:

```bash
# создать новую миграцию после изменения модели/конфигураций
dotnet ef migrations add <Название> --project src/EventsApi.Infrastructure --startup-project src/EventsApi

# список применённых миграций
dotnet ef migrations list --project src/EventsApi.Infrastructure --startup-project src/EventsApi

# откат последней ещё не применённой миграции
dotnet ef migrations remove --project src/EventsApi.Infrastructure --startup-project src/EventsApi
```

Миграции не совместимы с `EnsureCreated()`: база, созданная через `EnsureCreated`,
не содержит таблицы истории `__EFMigrationsHistory` — при переходе на миграции
базу нужно пересоздать (`docker compose down -v`).

## Тесты

**Юнит-тесты** (`tests/EventsApi.Tests`) написаны на xUnit + FluentAssertions и работают
с EF Core InMemory-провайдером (`Microsoft.EntityFrameworkCore.InMemory`) — реальная база
не нужна. Каждый тест получает уникальную InMemory-базу, конкурентные запросы — собственный
scope со своим DbContext. Покрывают:

- бизнес-логику `EventService` (CRUD-операции, фильтрация, пагинация, неуспешные сценарии);
- глобальный обработчик исключений `ExceptionHandlingMiddleware` (статус-коды, content-type, состав тела Problem Details);
- `BookingService` (создание и получение броней, смена статуса, бронирование несуществующего мероприятия, исчерпание мест);
- конкурентное создание броней (20 запросов на 5 мест — ровно 5 успешных);
- модель `Booking` (переходы Pending → Confirmed / Rejected) и места события;
- фоновый сервис `BookingBackgroundService` (подтверждение, пропавшая бронь, параллельная обработка, остановка).

**Интеграционные тесты** (`tests/EventsApi.IntegrationTests`) поднимают настоящий
PostgreSQL через Testcontainers (нужен запущенный Docker) и проверяют слой доступа к данным:

- применение миграций: таблицы `events`/`bookings`, типы и ограничения колонок
  (`title` NOT NULL varchar(200), `status` varchar(16)), внешний ключ
  `bookings.event_id → events.id` с `ON DELETE CASCADE`;
- все методы `EventRepository` и `BookingRepository`: чтение, добавление, изменение,
  удаление, фильтры по названию и датам (включая граничные), пагинация, каскадное удаление.

Каждый тест получает собственную чистую базу со схемой из миграций — тесты
изолированы и не зависят от порядка запуска.

```bash
dotnet test
```

## Структура проекта

Решение разделено на четыре проекта по Clean Architecture: зависимости направлены
только внутрь, от Presentation к Domain. Application не ссылается на Infrastructure
и не знает, чем реализованы его порты, — связывает их composition root в Program.cs.

```
src/
├── EventsApi.Domain/             # Доменный слой: сущности Event, Booking, BookingStatus,
│                                  # правила EventValidation и доменные исключения
│                                  # (NotFoundException, ValidationException, NoAvailableSeatsException).
│                                  # Ни одной ссылки на фреймворки — чистый C#
├── EventsApi.Application/        # Прикладной слой: use case'ы приложения
│   ├── Ports/                    # Контракты доступа к данным: IEventRepository,
│   │                              # IBookingRepository, IUnitOfWork, EventPageQuery,
│   │                              # EventPage — своя страница результатов порта
│   ├── Services/                 # IEventService/EventService, IBookingService/BookingService —
│   │                              # бизнес-логика поверх портов
│   ├── Dtos/                     # EventRequest (+ валидация), EventResponse, EventQuery,
│   │                              # BookingResponse, PaginatedResult, маппинг
│   ├── Background/               # BookingBackgroundService — фоновая обработка Pending-броней
│   └── DependencyInjection.cs    # AddApplicationServices — сервисы, TimeProvider, воркер
├── EventsApi.Infrastructure/     # Инфраструктурный слой: доступ к данным
│   ├── Persistence/              # AppDbContext (реализует IUnitOfWork) и Fluent-конфигурации
│   │   ├── Configurations/       # таблиц events и bookings (snake_case, FK с каскадом)
│   │   └── Repositories/         # EventRepository и BookingRepository — реализации портов
│   ├── Migrations/               # Миграции EF Core (InitialCreate)
│   └── DependencyInjection.cs    # AddInfrastructure(connectionString) — Npgsql и репозитории
└── EventsApi/                    # Presentation: ASP.NET Core Web API, composition root
    ├── Controllers/              # EventsController и BookingsController — тонкие эндпоинты,
    │                              # только вызовы use case'ов
    ├── Middleware/               # ExceptionHandlingMiddleware — глобальная обработка ошибок
    ├── Results/                  # ProblemDetailsResult — Problem Details из фильтров MVC
    └── Program.cs                # AddApplicationServices + AddInfrastructure, Migrate()
                                   # при старте, Swagger, Problem Details
tests/EventsApi.Tests/             # Юнит-тесты (xUnit, EF Core InMemory)
tests/EventsApi.IntegrationTests/  # Интеграционные тесты (Testcontainers + PostgreSQL)
```

Направление ссылок между проектами:

- `EventsApi.Domain` — ни на что не ссылается;
- `EventsApi.Application` → Domain (use case'ы оперируют доменными сущностями);
- `EventsApi.Infrastructure` → Application (реализует порты из `Ports`);
- `EventsApi` (Presentation) → Application и Infrastructure — единственное место,
  где слои соединяются: DI-расширения вызываются в `Program.cs`.

Данные хранятся в PostgreSQL через EF Core. Доступ к данным инкапсулирован
в репозиториях (`EventRepository`, `BookingRepository`, **scoped**) за интерфейсами
из `EventsApi.Application.Ports`; use case'ы содержат только бизнес-логику
и фиксируют изменения через `IUnitOfWork` (реализуется `AppDbContext`). Фоновый сервис
получает scoped-зависимости через `IServiceScopeFactory`, создавая отдельный scope
на каждую обрабатываемую бронь. Тестовые проекты ссылаются на конкретные слои:
юнит-тесты — на Application, Infrastructure и Presentation (для тестов middleware),
интеграционные — на Application и Infrastructure.

## API

| Метод    | Путь                 | Описание                                        | Успех            | Ошибки        |
|----------|----------------------|-------------------------------------------------|------------------|---------------|
| `GET`    | `/events`            | Список мероприятий с фильтрацией и пагинацией   | `200 OK`         | `400`         |
| `GET`    | `/events/{id}`       | Мероприятие по id                               | `200 OK`         | `404`         |
| `POST`   | `/events`            | Создать мероприятие                             | `201 Created`    | `400`         |
| `POST`   | `/events/{id}/book`  | Создать бронь на мероприятие                    | `202 Accepted`   | `404`, `409`  |
| `PUT`    | `/events/{id}`       | Полностью обновить мероприятие                  | `200 OK`         | `400`, `404`  |
| `DELETE` | `/events/{id}`       | Удалить мероприятие                             | `204 No Content` | `404`         |
| `GET`    | `/bookings/{id}`     | Бронь по id с текущим статусом                  | `200 OK`         | `404`         |

`id` — GUID, генерируется сервером при создании. `POST` возвращает созданное мероприятие
и заголовок `Location` со ссылкой на него.

### GET /events — фильтрация и пагинация

| Параметр   | Тип      | По умолчанию | Описание                                                    |
|------------|----------|--------------|-------------------------------------------------------------|
| `title`    | string   | —            | Поиск по названию (регистронезависимый, частичное совпадение) |
| `from`     | DateTime | —            | События, которые начинаются не раньше указанной даты        |
| `to`       | DateTime | —            | События, которые заканчиваются не позже указанной даты      |
| `page`     | int      | `1`          | Номер страницы, от 1 до 100000                               |
| `pageSize` | int      | `10`         | Количество элементов на странице, от 1 до 100               |

Фильтры применяются только если переданы и объединяются по логическому И.
Фильтрация и пагинация реализованы на LINQ (`Where`, `OrderBy`, `Skip`, `Take`).

Пример запроса:

```
GET /events?title=dotnet&from=2026-02-01T00:00:00&to=2026-02-28T23:59:59&page=1&pageSize=10
```

Ответ — объект `PaginatedResult`:

```json
{
  "items": [
    {
      "id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
      "title": "dotnet party",
      "description": null,
      "startAt": "2026-03-05T12:00:00",
      "endAt": "2026-03-06T15:00:00",
      "totalSeats": 100,
      "availableSeats": 97
    }
  ],
  "totalCount": 1,
  "page": 1,
  "pageSize": 10,
  "totalPages": 1
}
```

`items` — мероприятия текущей страницы (их количество — число элементов на странице),
`totalCount` — общее количество мероприятий, удовлетворяющих фильтрам.

### Тело запроса (POST, PUT)

```json
{
  "title": "Конференция .NET",
  "description": "Доклады о новинках ASP.NET Core",
  "startAt": "2026-11-01T10:00:00",
  "endAt": "2026-11-01T18:00:00",
  "totalSeats": 100
}
```

| Поле          | Тип      | Обязательное | Правила                         |
|---------------|----------|--------------|---------------------------------|
| `title`       | string   | да           | не пустое, не длиннее 200 символов |
| `description` | string   | нет          | не длиннее 2000 символов        |
| `startAt`     | DateTime | да           |                                 |
| `endAt`       | DateTime | да           | позже `startAt`                 |
| `totalSeats`  | int      | да           | больше нуля                     |

### Ответ

```json
{
  "id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "title": "Конференция .NET",
  "description": "Доклады о новинках ASP.NET Core",
  "startAt": "2026-11-01T10:00:00",
  "endAt": "2026-11-01T18:00:00",
  "totalSeats": 100,
  "availableSeats": 100
}
```

`totalSeats` — ёмкость мероприятия, `availableSeats` — оставшиеся свободные места
(при создании равно `totalSeats` и уменьшается с каждой бронью). При `PUT` занятые
места сохраняются: `availableSeats` пересчитывается от новой ёмкости минус число броней.

## Бронирования

### Модель

| Поле         | Тип           | Описание                                              |
|--------------|---------------|-------------------------------------------------------|
| `id`         | Guid          | Уникальный идентификатор брони                        |
| `eventId`    | Guid          | Мероприятие, к которому относится бронь               |
| `status`     | BookingStatus | `Pending`, `Confirmed` или `Rejected`                 |
| `createdAt`  | DateTime      | Дата и время создания брони                           |
| `processedAt`| DateTime?     | Дата и время обработки; `null`, пока статус `Pending` |

Бронь создаётся в статусе `Pending` и не может быть создана для несуществующего
или удалённого мероприятия (404). При создании брони атомарно резервируется одно
место; если свободных мест нет — `409 Conflict` (`NoAvailableSeatsException`).
При отклонении брони место возвращается в пул. При удалении мероприятия его брони
удаляются вместе с ним (каскад по внешнему ключу).

### Паттерн «быстрый ответ + отложенная обработка»

`POST /events/{id}/book` мгновенно создаёт бронь и возвращает `202 Accepted`
с телом брони и заголовком `Location`, ссылающимся на её ресурс; при исчерпании
мест возвращается `409 Conflict`:

```
HTTP/1.1 202 Accepted
Location: /bookings/9537f2d0-ffd2-4c42-aff6-5af0ac325a71

{
  "id": "9537f2d0-ffd2-4c42-aff6-5af0ac325a71",
  "eventId": "4e9fa57c-3cc8-4c45-9a9c-416e0402ba99",
  "status": "Pending",
  "createdAt": "2026-12-03T08:52:06.0734257Z",
  "processedAt": null
}
```

Дальнейшую обработку выполняет `BookingBackgroundService` (на базе `BackgroundService`,
зарегистрирован через `AddHostedService`). Фоновый сервис — синглтон, а DbContext — scoped,
поэтому воркер получает зависимости через `IServiceScopeFactory`: один scope на выборку
идентификаторов Pending-броней и отдельный scope на каждую бронь — каждая задача
работает со своим экземпляром контекста.

1. не реже двух раз в секунду опрашивает хранилище на наличие броней в статусе `Pending`;
2. запускает обработку всех отобранных броней параллельно (`Task.WhenAll`);
3. для каждой выполняет искусственную задержку 2 секунды — имитацию обращения
   к внешней системе бронирования;
4. переводит бронь в статус `Confirmed` и заполняет `processedAt`;
   если бронь исчезла (событие удалено по каскаду) или произошла непредвиденная
   ошибка — ошибка логируется, бронь отклоняется с возвратом места в пул, если
   событие ещё существует; воркер продолжает обрабатывать остальные брони;
5. результат виден по `GET /bookings/{id}`.

Смена статуса возможна только из `Pending`: повторная обработка уже обработанной брони
(подобранной фоновым сервисом повторно) игнорируется, а прямые вызовы `Confirm`/`Reject`
в модели бросают `InvalidOperationException`. Время создания и обработки берётся
из `TimeProvider` — в тестах подставляется фиксированное.

### Потокобезопасность

| Примитив             | Где                                       | Что защищает                                                                       |
|----------------------|-------------------------------------------|------------------------------------------------------------------------------------|
| static `SemaphoreSlim(1,1)` | `BookingService.CreateBookingAsync` / `RejectBookingAsync` | критическую секцию «резервирование места + создание брони» (и симметричное освобождение) — **основная защита от овербукинга**. Static: сервис scoped, а синхронизировать нужно все его экземпляры |
| токен конкурентности `xmin` | `events` в PostgreSQL (EventConfiguration) | потерю места при гонке PUT против брони: системная колонка xmin меняется при каждом UPDATE строки, и вторая фиксация получает `DbUpdateConcurrencyException` → 409 вместо тихой перезаписи |
| `IServiceScopeFactory` | `BookingBackgroundService`              | изоляция scoped-зависимостей в синглтоне: каждая задача обработки получает свой DbContext и параллельные задачи не делят состояние |

`SemaphoreSlim` вместо `lock` — внутри критической секции есть `await`
(EF-запросы и `SaveChangesAsync`), а `lock` нельзя использовать с `await`.
Атомарность секции подкреплена тем, что один `SaveChangesAsync` сохраняет
и новую бронь, и уменьшенное `AvailableSeats` события. Резервирование места
выполняется методом доменной модели `Event.TryReserveSeats`, а `BookingService`
оркестрирует пару «резерв + создание брони» под `BookingLock`. Чтение
в `GetBookingByIdAsync` не блокируется критической секцией.

### Сценарий с овербукингом

```bash
# 1. Событие на 3 места
curl -X POST http://localhost:5140/events -H "Content-Type: application/json" \
  -d '{"title":"Конференция .NET","startAt":"2027-01-10T10:00:00","endAt":"2027-01-12T18:00:00","totalSeats":3}'

# 2. Три брони — все 202 Accepted, availableSeats у события уменьшается до 0
curl -i -X POST http://localhost:5140/events/<eventId>/book
curl -i -X POST http://localhost:5140/events/<eventId>/book
curl -i -X POST http://localhost:5140/events/<eventId>/book

# 3. Четвёртая бронь — 409 Conflict, овербукинг предотвращён
curl -i -X POST http://localhost:5140/events/<eventId>/book
# HTTP/1.1 409 Conflict
# {"title":"Нет свободных мест","status":409,"detail":"No available seats for this event", ...}

# 4. Через несколько секунд брони подтверждаются фоновым сервисом
curl http://localhost:5140/bookings/<bookingId>
# → {"status":"Confirmed", ...}
```

Даже при одновременной отправке двадцати запросов на событие с пятью местами
ровно пять получат 202, остальные — 409: это проверяется юнит-тестом
конкурентности (`BookingServiceConcurrencyTests`).

### Сценарий использования

```bash
# 1. Создать мероприятие
curl -X POST http://localhost:5140/events -H "Content-Type: application/json" \
  -d '{"title":"Конференция .NET","startAt":"2027-01-10T10:00:00","endAt":"2027-01-12T18:00:00","totalSeats":100}'
# → 201 Created, в ответе id мероприятия

# 2. Забронировать место — быстрый ответ
curl -i -X POST http://localhost:5140/events/<eventId>/book
# → 202 Accepted, Location: /bookings/<bookingId>, status: Pending

# 3. Проверить статус сразу
curl http://localhost:5140/bookings/<bookingId>
# → {"status":"Pending", ...}

# 4. Подождать несколько секунд и повторить
curl http://localhost:5140/bookings/<bookingId>
# → {"status":"Confirmed", "processedAt":"2026-12-03T08:52:08.2202439Z", ...}
```

## Ошибки

Все ошибки возвращаются в едином формате [Problem Details (RFC 7807)](https://datatracker.ietf.org/doc/html/rfc7807)
с типом содержимого `application/problem+json` и общими полями: `title`, `status`, `detail`
(кроме 500), `instance` и `traceId`. Источники ошибок разные, форма одна:

- валидация тела запроса и query-параметров → `400 Bad Request`;
- несуществующий маршрут или метод → `404 Not Found` / `405 Method Not Allowed`;
- несуществующее мероприятие → `404 Not Found` (из `ExceptionHandlingMiddleware`);
- исчерпание мест или конкурентное обновление одного мероприятия → `409 Conflict`;
- непредвиденные ошибки → `500 Internal Server Error`.

Необработанные исключения перехватывает глобальный `ExceptionHandlingMiddleware`:
`ValidationException` и `BadHttpRequestException` → 400, `NotFoundException` → 404,
`NoAvailableSeatsException` и `DbUpdateConcurrencyException` → 409, остальное → 500.
Ошибки логируются через `ILogger`; текст непредвиденного исключения
наружу не отдаётся — он остаётся только в логе, а в ответе есть `traceId` для сопоставления.

Ошибка валидации (`400 Bad Request`):

```json
{
  "title": "Ошибка валидации",
  "status": 400,
  "errors": {
    "EndAt": ["Дата окончания (EndAt) должна быть позже даты начала (StartAt)."]
  },
  "instance": "/events",
  "traceId": "0HNQBII134TUM:00000001"
}
```

Тексты ошибок биндинга query-параметров (например, `?page=abc`) остаются
англоязычными сообщениями фреймворка — `The value 'abc' is not valid.`.

Мероприятие не найдено (`404 Not Found`, из middleware):

```json
{
  "title": "Ресурс не найден",
  "status": 404,
  "detail": "Мероприятие с id '3fa85f64-5717-4562-b3fc-2c963f66afa6' не найдено.",
  "instance": "/events/3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "traceId": "0HNQBII134TUL:00000001"
}
```

Непредвиденная ошибка (`500 Internal Server Error`, из middleware):

```json
{
  "title": "Внутренняя ошибка сервера",
  "status": 500,
  "instance": "/events",
  "traceId": "0HNQBII134TUS:00000001"
}
```
