# ВышBuild — Домашнее задание №3

**Студент:** Гусев Иван  
**Группа:** 252  

## Описание проекта

ВышBuild — микросервисная система приёма и эвристической проверки домашних работ студентов.

Система принимает исходные файлы, сохраняет их вместе с метаданными сдачи, синхронно запускает анализ и формирует отчёт. Преподаватель может получать результаты отдельных проверок и сводную аналитику по заданию.

## Технологический стек

- C# / .NET 10
- ASP.NET Core Minimal API
- REST API / HTTP / JSON
- Swagger / OpenAPI
- Docker / Docker Compose
- xUnit

## Архитектура

Система состоит из двух бизнес-микросервисов и API Gateway.

### File Storing Service (Store)

- Принимает и сохраняет исходные файлы.
- Регистрирует сдачи с уникальными идентификаторами.
- Хранит метаданные: студент, задание, имя файла и время сдачи.
- Предоставляет сохранённые файлы и метаданные по идентификатору.

Сервис не выполняет анализ исходного кода.

### File Analysis Service (Build)

- Получает исходные файлы и метаданные из Store по HTTP.
- Выполняет эвристическую проверку на собираемость.
- Формирует и сохраняет отчёты.
- Предоставляет результаты анализа и сводную статистику по заданиям.

Сервис не имеет прямого доступа к хранилищу Store.

### API Gateway

- Является единой точкой входа для клиентов.
- Выполняет валидацию входных данных.
- Маршрутизирует запросы к бизнес-сервисам.
- Оркестрирует сценарий сохранения и анализа работы.
- Обрабатывает ошибки межсервисного взаимодействия.
- Предоставляет документацию API через Swagger.

Gateway не хранит данные и не выполняет анализ самостоятельно.

### Схема архитектуры

```mermaid
flowchart TD
    Client[Client / Swagger]
    Gateway[API Gateway]
    Store[File Storing Service]
    Build[File Analysis Service]
    StoreData[(Store Data)]
    BuildData[(Build Data)]

    Client -->|HTTP| Gateway
    Gateway -->|HTTP| Store
    Gateway -->|HTTP| Build
    Build -->|HTTP| Store
    Store --> StoreData
    Build --> BuildData
```

Каждый сервис работает в отдельном Docker-контейнере.
Store и Build используют независимые файловые хранилища и
собственные Docker volumes. Общая база данных отсутствует.

В проекте применяются API Gateway Pattern, Orchestration,
Request-Response, Dependency Injection, DTO и Separation of Concerns.

## Структура проекта

```text
VyshBuild/
├── Contracts/
│   ├── Contracts.csproj
│   └── Models.cs
├── Store/
│   ├── Store.csproj
│   ├── Program.cs
│   ├── SubmissionStorage.cs
│   └── Dockerfile
├── Build/
│   ├── Build.csproj
│   ├── Program.cs
│   ├── BuildAnalyzer.cs
│   ├── ReportStorage.cs
│   └── Dockerfile
├── Gateway/
│   ├── Gateway.csproj
│   ├── Program.cs
│   └── Dockerfile
├── Tests/
│   ├── Tests.csproj
│   ├── AnalyzerTests.cs
│   └── StorageTests.cs
├── samples/
│   ├── Program.cs
│   └── Invalid.cs
├── .dockerignore
├── .gitignore
├── docker-compose.yml
└── README.md
```

Contracts содержит общие модели передачи данных:
Submission, Check, BuildReport и AssignmentSummary.

## User Flow и межсервисное взаимодействие

Взаимодействие между сервисами осуществляется по HTTP
с использованием HttpClient и IHttpClientFactory.

Для передачи метаданных и отчётов используется JSON,
для загрузки файлов — multipart/form-data,
для получения артефактов — application/octet-stream.

### Сдача домашней работы

1. Студент отправляет файл, имя студента и идентификатор
   задания в Gateway через POST /submissions.
2. Gateway проверяет входные данные и отправляет файл
   в Store через POST /submissions.
3. Store сохраняет файл и метаданные, после чего
   возвращает информацию о сдаче с уникальным идентификатором.
4. Gateway вызывает Build через POST /reports/{id}.
5. Build запрашивает метаданные через GET /submissions/{id}
   и исходный файл через GET /artifacts/{id} у Store.
6. Build выполняет эвристическую проверку и сохраняет отчёт.
7. Gateway возвращает итоговый отчёт клиенту.

```mermaid
sequenceDiagram
    participant Client
    participant Gateway
    participant Store
    participant Build

    Client->>Gateway: POST /submissions
    Gateway->>Store: POST /submissions
    Store->>Store: Save artifact and metadata
    Store-->>Gateway: Submission
    Gateway->>Build: POST /reports/{id}
    Build->>Store: GET /submissions/{id}
    Store-->>Build: Metadata
    Build->>Store: GET /artifacts/{id}
    Store-->>Build: Artifact
    Build->>Build: Analyze and save report
    Build-->>Gateway: BuildReport
    Gateway-->>Client: HTTP 200 + BuildReport
```

Взаимодействие является синхронным на уровне бизнес-сценария:
клиент ожидает завершения сохранения и анализа в рамках
одного HTTP-запроса.

Использование async/await позволяет не блокировать потоки
во время ожидания операций ввода-вывода.

### Получение аналитики преподавателем

1. Преподаватель отправляет запрос
   GET /assignments/{assignment}/reports в Gateway.
2. Gateway перенаправляет запрос в Build.
3. Build фильтрует сохранённые отчёты по заданию.
4. Build подсчитывает количество успешных и неуспешных проверок.
5. Gateway возвращает сводную статистику и список отчётов.

```mermaid
sequenceDiagram
    participant Client
    participant Gateway
    participant Build

    Client->>Gateway: GET /assignments/{assignment}/reports
    Gateway->>Build: GET /assignments/{assignment}/reports
    Build->>Build: Filter reports and calculate statistics
    Build-->>Gateway: AssignmentSummary
    Gateway-->>Client: HTTP 200 + AssignmentSummary
```

## Алгоритм проверки на собираемость

Система выполняет эвристический анализ без фактической
компиляции и исполнения загружаемого кода.

Поддерживаются отдельные файлы C# (.cs) и ZIP-архивы (.zip).

### Проверка C#-файлов

| Проверка | Описание |
|---|---|
| NonEmpty | Размер файла больше нуля |
| Format | Поддерживаемое расширение файла |
| Sources | Наличие непустого кода после упрощённого удаления комментариев |
| EntryPoint | Наличие признаков точки входа |

Для поиска признаков точки входа используются регулярные
выражения, обнаруживающие Main, Console.Write,
Console.WriteLine и WebApplication.CreateBuilder.

### Проверка ZIP-архивов

Дополнительно проверяются:

- Возможность чтения архива.
- Наличие файла проекта .csproj с корректным XML.
- Наличие исходных файлов C#.
- Наличие признаков точки входа.
- Соблюдение ограничений размера и количества записей.

При поиске исходников исключаются каталоги bin и obj.
Архивы анализируются без извлечения файлов на диск.

Максимальный размер загружаемого файла составляет 10 МиБ.
Для ZIP-архивов установлены дополнительные ограничения:

- Не более 2000 записей.
- Заявленный распакованный размер одной записи — до 20 МиБ.
- Общий заявленный распакованный размер — до 40 МиБ.

Если все проверки успешно пройдены, отчёт получает статус
Success и isSuccessful = true. В противном случае —
Failed и isSuccessful = false.

Эвристический подход выбран из-за простоты реализации,
отсутствия необходимости устанавливать зависимости
загружаемых проектов и исполнения потенциально
небезопасного пользовательского кода.

Результат эвристической проверки не гарантирует
фактическую компиляцию проекта.

## Хранение данных

Store сохраняет каждую сдачу в отдельном каталоге,
содержащем исходный файл artifact и метаданные submission.json.

Build сохраняет отчёты в отдельных JSON-файлах,
именуемых по идентификатору сдачи.

Для постоянного хранения используются независимые Docker volumes:

- store-data — исходные файлы и метаданные.
- build-data — отчёты анализа.

Данные сохраняются при остановке и пересоздании контейнеров,
если соответствующие volumes не удаляются.

## Обработка ошибок

### Недоступность Store

Если Gateway не может установить соединение со Store,
клиент получает HTTP 503 Service Unavailable.

Пример ответа:

```json
{
  "title": "Service Unavailable",
  "status": 503,
  "detail": "File Storing Service unavailable"
}
```

### Недоступность Build

Если файл был сохранён, но Build недоступен,
Gateway возвращает HTTP 503 и идентификатор сдачи.

```json
{
  "error": "Build Service unavailable; retry analysis using submissionId",
  "submissionId": "6117218a-ad92-4a5c-86fd-c28030b5dc31"
}
```

После восстановления Build клиент может повторно запустить
анализ через POST /submissions/{id}/analyze.

Повторная загрузка файла не требуется.

### HTTP-статусы

| Код | Описание |
|---|---|
| 200 | Запрос успешно обработан |
| 400 | Некорректные входные данные |
| 404 | Сдача или отчёт не найдены |
| 413 | Превышено ограничение размера HTTP-запроса |
| 502 | Неожиданная ошибка зависимого сервиса |
| 503 | Зависимый сервис недоступен |
| 504 | Превышено время ожидания ответа |

Тайм-аут HTTP-клиента для Store составляет 10 секунд,
для Build при обращении из Gateway — 30 секунд.

Отрицательный результат анализа не является ошибкой HTTP:
при успешно выполненной проверке возвращается HTTP 200,
даже если отчёт имеет статус Failed.

## Публичное API

| Метод | Маршрут | Назначение |
|---|---|---|
| GET | /health | Проверка доступности Gateway |
| POST | /submissions | Загрузка и анализ работы |
| POST | /submissions/{id}/analyze | Повторный анализ |
| GET | /reports/{id} | Получение отчёта |
| GET | /assignments/{assignment}/reports | Аналитика по заданию |

Для загрузки работы передаются параметры:

- student — имя студента.
- assignment — идентификатор задания.
- file — исходный файл.

Документация всех публичных методов, параметров,
моделей успешных ответов и HTTP-статусов доступна через Swagger.

Swagger UI: http://localhost:8080/swagger

OpenAPI: http://localhost:8080/swagger/v1/swagger.json

## Запуск проекта

### Требования

- Docker Desktop или Docker Engine.
- Docker Compose.
- .NET 10 SDK для локальной компиляции и запуска тестов.

### Запуск через Docker Compose

Из корневого каталога репозитория:

```bash
cd VyshBuild
docker compose up --build -d
```

Проверка состояния контейнеров:

```bash
docker compose ps
```

После запуска Swagger доступен по адресу:

http://localhost:8080/swagger

Внешний порт 8080 опубликован только у Gateway.
Store и Build доступны внутри сети Docker.

Просмотр логов:

```bash
docker compose logs -f
```

Остановка приложения с сохранением данных:

```bash
docker compose down
```

## Тестирование

### Автоматические тесты

```bash
dotnet test Tests/Tests.csproj
```

Реализовано 10 тестовых случаев xUnit, проверяющих:

- Корректные C#-файлы.
- Пустые файлы и файлы без исходного кода.
- Неподдерживаемые форматы.
- Повреждённые ZIP-архивы.
- Архивы с корректной и некорректной структурой проекта.
- Сохранение отчётов и фильтрацию аналитики.

Все автоматические тесты успешно пройдены.

### Ручное тестирование

Через Swagger необходимо загрузить файлы
samples/Program.cs и samples/Invalid.cs,
указав имя студента и идентификатор задания.

Для проверки недоступности Store:

```bash
docker compose stop store
```

Выполнить POST /submissions и убедиться,
что возвращается HTTP 503.

```bash
docker compose start store
```

Для проверки недоступности Build:

```bash
docker compose stop build
```

Выполнить POST /submissions и сохранить идентификатор
сдачи из ответа HTTP 503.

```bash
docker compose start build
```

Выполнить POST /submissions/{id}/analyze
с полученным идентификатором.

### Результаты тестирования

| Сценарий | Результат |
|---|---|
| Компиляция проекта | Успешно |
| Автоматические тесты | 10/10 |
| Запуск Docker Compose | Успешно |
| Проверка Gateway | HTTP 200 |
| Загрузка Program.cs | Success |
| Загрузка Invalid.cs | Failed |
| Получение отчёта | HTTP 200 |
| Получение аналитики | HTTP 200 |
| Недоступность Store | HTTP 503 |
| Недоступность Build | HTTP 503 |
| Получение отсутствующего отчёта | HTTP 404 |
| Анализ после восстановления Build | HTTP 200, Success |


## Использование искусственного интеллекта

Исскуственный интелект использовался для : помощь в работе  с OpenApi, разбора .NET 10 , написания тестов и ReadMe, проеткирования архитектуры, помощь в синтаксисе C#.
Самостоятельно проделанная работы: конструирование микросервисов, настройка Docker . 