# ВышМаркет — Домашнее задание №4

**Студент:** Гусев Иван  
**Группа:** 252  

## Описание проекта

ВышМаркет — микросервисная система оформления и асинхронной оплаты заказов интернет-магазина.

Система позволяет пользователям создавать счета, пополнять баланс,
оформлять заказы и отслеживать статус их оплаты.

Основное внимание уделено асинхронному межсервисному взаимодействию,
обеспечению гарантированной доставки сообщений, предотвращению
повторного списания денежных средств и корректной обработке
параллельных операций над балансом пользователя.

## Технологический стек

- C# / .NET 10
- ASP.NET Core Web API
- Entity Framework Core
- PostgreSQL
- RabbitMQ
- YARP (Yet Another Reverse Proxy)
- REST API / HTTP / JSON
- Swagger / OpenAPI
- Docker / Docker Compose

## Архитектура

Система состоит из двух бизнес-микросервисов, API Gateway,
двух независимых баз данных PostgreSQL и брокера сообщений RabbitMQ.

### Orders Service

- Принимает запросы на создание заказов.
- Сохраняет заказы с уникальными идентификаторами.
- Формирует сообщения на оплату заказов.
- Асинхронно отправляет сообщения в RabbitMQ.
- Получает результаты оплаты и обновляет статусы заказов.
- Предоставляет список заказов пользователя и статус отдельного заказа.

Сервис не имеет прямого доступа к счетам пользователей
и самостоятельно не выполняет списание денежных средств.

### Payments Service

- Создаёт счета пользователей.
- Выполняет пополнение счетов.
- Предоставляет информацию о текущем балансе.
- Получает запросы на оплату из RabbitMQ.
- Проверяет наличие счёта и достаточность денежных средств.
- Выполняет атомарное списание средств.
- Предотвращает повторную оплату одного заказа.
- Формирует и отправляет результаты оплаты.

Для каждого пользователя может существовать только один счёт.

### API Gateway

- Является единой точкой входа для клиентов.
- Маршрутизирует HTTP-запросы к бизнес-сервисам.
- Передаёт заголовки и тело запроса соответствующему сервису.

Маршрутизация реализована с использованием YARP.

Gateway не хранит данные и не содержит бизнес-логики
обработки заказов и платежей.

### RabbitMQ

- Обеспечивает асинхронное взаимодействие микросервисов.
- Принимает сообщения на оплату заказов.
- Передаёт результаты обработки платежей.
- Поддерживает подтверждение публикации и получения сообщений.
- Обеспечивает возможность повторной доставки сообщений.

Для взаимодействия используются две очереди:

| Очередь | Отправитель | Получатель |
|---|---|---|
| payment_requests | Orders Service | Payments Service |
| payment_results | Payments Service | Orders Service |

### Схема архитектуры

```mermaid
flowchart TD
    Client[Client]
    Gateway[API Gateway]
    Orders[Orders Service]
    Payments[Payments Service]
    Rabbit[RabbitMQ]
    OrdersDB[(Orders PostgreSQL)]
    PaymentsDB[(Payments PostgreSQL)]

    Client -->|HTTP| Gateway
    Gateway -->|HTTP| Orders
    Gateway -->|HTTP| Payments
    Orders --> OrdersDB
    Payments --> PaymentsDB
    Orders -->|payment_requests| Rabbit
    Rabbit -->|payment_requests| Payments
    Payments -->|payment_results| Rabbit
    Rabbit -->|payment_results| Orders
```

Каждый сервис работает в отдельном Docker-контейнере.

Orders Service и Payments Service используют независимые базы
данных PostgreSQL и собственные Docker volumes.

Общая база данных отсутствует. Взаимодействие между бизнес-сервисами
осуществляется через брокер сообщений RabbitMQ.

В проекте применяются API Gateway Pattern, Transactional Outbox,
Transactional Inbox, Idempotent Consumer, Dependency Injection,
DTO и Separation of Concerns.

## Структура проекта

```text
VyshMarket/
├── ApiGateway/
│   ├── ApiGateway.csproj
│   ├── Program.cs
│   ├── appsettings.json
│   └── Dockerfile
├── OrdersService/
│   ├── Controllers/
│   │   └── OrdersController.cs
│   ├── Data/
│   │   └── OrdersDbContext.cs
│   ├── DTOs/
│   │   └── CreateOrderRequest.cs
│   ├── Messaging/
│   │   ├── OutboxPublisher.cs
│   │   └── PaymentResultConsumer.cs
│   ├── Models/
│   │   ├── Order.cs
│   │   ├── OrderStatus.cs
│   │   └── OutboxMessage.cs
│   ├── Services/
│   │   ├── IOrderService.cs
│   │   └── OrderService.cs
│   ├── OrdersService.csproj
│   ├── Program.cs
│   ├── appsettings.json
│   └── Dockerfile
├── PaymentsService/
│   ├── Controllers/
│   │   └── AccountsController.cs
│   ├── Data/
│   │   └── PaymentsDbContext.cs
│   ├── DTOs/
│   │   └── DepositRequest.cs
│   ├── Messaging/
│   │   ├── InboxProcessor.cs
│   │   ├── OutboxPublisher.cs
│   │   └── PaymentRequestConsumer.cs
│   ├── Models/
│   │   ├── Account.cs
│   │   ├── InboxMessage.cs
│   │   └── OutboxMessage.cs
│   ├── Services/
│   │   ├── AccountService.cs
│   │   ├── IAccountService.cs
│   │   └── PaymentService.cs
│   ├── PaymentsService.csproj
│   ├── Program.cs
│   ├── appsettings.json
│   └── Dockerfile
├── Shared/
│   ├── Events/
│   │   ├── PaymentRequestEvent.cs
│   │   └── PaymentResultEvent.cs
│   ├── Messaging/
│   │   └── RabbitMqConnection.cs
│   └── Shared.csproj
├── .dockerignore
├── .editorconfig
├── .gitignore
├── docker-compose.yml
├── VyshMarket.sln
└── README.md
```

Shared содержит общие контракты сообщений PaymentRequestEvent
и PaymentResultEvent, а также класс RabbitMqConnection,
отвечающий за подключение к брокеру и создание очередей.

## User Flow и межсервисное взаимодействие

Взаимодействие клиента с API Gateway осуществляется по HTTP.
Для передачи данных используется формат JSON.

Идентификатор пользователя передаётся в заголовке X-User-Id
в формате UUID.

Взаимодействие между Orders Service и Payments Service
осуществляется асинхронно через RabbitMQ.

### Создание и пополнение счёта

1. Пользователь отправляет запрос POST /api/accounts в Gateway.
2. Gateway перенаправляет запрос в Payments Service.
3. Payments Service создаёт счёт с нулевым балансом.
4. Пользователь отправляет запрос POST /api/accounts/deposit.
5. Payments Service выполняет атомарное увеличение баланса.
6. Пользователь запрашивает текущий баланс через
   GET /api/accounts/balance.

```mermaid
sequenceDiagram
    participant Client
    participant Gateway
    participant Payments
    participant PaymentsDB

    Client->>Gateway: POST /api/accounts
    Gateway->>Payments: Create account
    Payments->>PaymentsDB: INSERT Account
    PaymentsDB-->>Payments: Account
    Payments-->>Gateway: Account
    Gateway-->>Client: HTTP 201

    Client->>Gateway: POST /api/accounts/deposit
    Gateway->>Payments: Deposit
    Payments->>PaymentsDB: UPDATE Balance
    PaymentsDB-->>Payments: Success
    Payments-->>Gateway: Success
    Gateway-->>Client: HTTP 200

    Client->>Gateway: GET /api/accounts/balance
    Gateway->>Payments: Get balance
    Payments->>PaymentsDB: SELECT Balance
    PaymentsDB-->>Payments: Balance
    Payments-->>Gateway: Balance
    Gateway-->>Client: HTTP 200 + Balance
```

Создание счёта, пополнение и получение баланса выполняются
синхронно на уровне пользовательского сценария.

### Создание и оплата заказа

1. Пользователь отправляет запрос POST /api/orders в Gateway.
2. Gateway перенаправляет запрос в Orders Service.
3. Orders Service создаёт заказ со статусом NEW.
4. Заказ и сообщение на оплату сохраняются в рамках одной
   транзакции базы данных.
5. Пользователь получает HTTP 202 Accepted и идентификатор заказа.
6. OutboxPublisher отправляет сообщение в очередь payment_requests.
7. Payments Service получает сообщение и сохраняет его в Inbox.
8. InboxProcessor запускает обработку платежа.
9. PaymentService проверяет наличие счёта и достаточность баланса.
10. При наличии достаточного количества средств выполняется списание.
11. Результат оплаты сохраняется в Outbox в рамках той же транзакции.
12. OutboxPublisher отправляет результат в очередь payment_results.
13. Orders Service получает результат и обновляет статус заказа.
14. Пользователь получает актуальный статус через
    GET /api/orders/{orderId}.

```mermaid
sequenceDiagram
    participant Client
    participant Gateway
    participant Orders
    participant RabbitMQ
    participant Payments

    Client->>Gateway: POST /api/orders
    Gateway->>Orders: Create order
    Orders->>Orders: Save Order and Outbox
    Orders-->>Gateway: Order NEW
    Gateway-->>Client: HTTP 202 Accepted

    Orders->>RabbitMQ: PaymentRequestEvent
    RabbitMQ->>Payments: PaymentRequestEvent
    Payments->>Payments: Save Inbox
    Payments-->>RabbitMQ: ACK
    Payments->>Payments: Check account and balance

    alt Sufficient balance
        Payments->>Payments: Debit account and save Outbox
    else Insufficient balance or missing account
        Payments->>Payments: Save failed payment result
    end

    Payments->>RabbitMQ: PaymentResultEvent
    RabbitMQ->>Orders: PaymentResultEvent
    Orders->>Orders: Update order status
    Orders-->>RabbitMQ: ACK

    Client->>Gateway: GET /api/orders/{orderId}
    Gateway->>Orders: Get order status
    Orders-->>Gateway: FINISHED or CANCELLED
    Gateway-->>Client: HTTP 200 + Status
```

Создание заказа является асинхронным бизнес-сценарием.

Клиент получает ответ после сохранения заказа и сообщения
на оплату, не ожидая завершения обработки платежа.

### Статусы заказа

| Статус | Описание |
|---|---|
| NEW | Заказ создан и ожидает обработки платежа |
| FINISHED | Оплата успешно выполнена |
| CANCELLED | Оплата не выполнена |

```mermaid
stateDiagram-v2
    [*] --> NEW
    NEW --> FINISHED: Payment successful
    NEW --> CANCELLED: Insufficient balance
    NEW --> CANCELLED: Account not found
    FINISHED --> [*]
    CANCELLED --> [*]
```

После перехода заказа в конечный статус повторное получение
результата оплаты не изменяет его состояние.

## Обеспечение отказоустойчивости

### Transactional Outbox

Паттерн Transactional Outbox применяется в Orders Service
и Payments Service.

При создании заказа необходимо выполнить две операции:
сохранить заказ в базе данных и отправить сообщение на оплату.

Если выполнить эти операции независимо, между сохранением заказа
и отправкой сообщения может произойти сбой, в результате которого
заказ останется без оплаты.

Для решения данной проблемы заказ и сообщение OutboxMessage
сохраняются в одной транзакции PostgreSQL с использованием
Entity Framework Core.

```mermaid
flowchart TD
    A[Create Order] --> B[Database Transaction]
    B --> C[Save Order]
    B --> D[Save OutboxMessage]
    C --> E[Commit]
    D --> E
    E --> F[OutboxPublisher]
    F --> G[RabbitMQ]
    G --> H{Publish confirmed?}
    H -->|Yes| I[Set ProcessedAt]
    H -->|No| F
```

### Transactional Inbox

Паттерн Transactional Inbox применяется в Payments Service.

После получения сообщения из очереди payment_requests
обработчик PaymentRequestConsumer сохраняет его
в таблице InboxMessages.

Подтверждение получения сообщения BasicAck отправляется
только после успешного выполнения операции сохранения.

Обработка сохранённых сообщений выполняется отдельным
фоновым сервисом InboxProcessor.

```mermaid
flowchart TD
    A[RabbitMQ] --> B[PaymentRequestConsumer]
    B --> C{Message already exists?}
    C -->|Yes| D[Acknowledge duplicate]
    C -->|No| E[Save InboxMessage]
    E --> F[BasicAck]
    E --> G[InboxProcessor]
    G --> H[PaymentService]
    H --> I[Database Transaction]
    I --> J[Process payment]
    J --> K[Save OutboxMessage]
    K --> L[Set Inbox ProcessedAt]
    L --> M[Commit]
```

Если сервис завершит работу после сохранения входящего сообщения,
но до выполнения оплаты, сообщение останется в Inbox.

После восстановления сервиса необработанные сообщения
будут повторно получены фоновым обработчиком.

### Гарантия доставки At-least-once

RabbitMQ используется с семантикой доставки at-least-once.

Для обеспечения надёжности доставки реализованы:

- Durable-очереди.
- Persistent-сообщения.
- Publisher Confirms.
- Ручное подтверждение получения сообщений BasicAck.
- Повторная постановка сообщений в очередь через BasicNack.
- Повторное подключение при потере соединения с RabbitMQ.
- Хранение необработанных сообщений в PostgreSQL.

Если сбой произойдёт после публикации сообщения,
но до сохранения отметки об успешной отправке,
сообщение может быть опубликовано повторно.

Поэтому обработчики сообщений реализованы идемпотентно.

### Пополнение счёта

SQL-эквивалент операции пополнения:

```sql
UPDATE "Accounts"
SET "Balance" = "Balance" + @amount
WHERE "UserId" = @userId;
```

Увеличение баланса выполняется непосредственно в базе данных
без предварительного чтения текущего значения в приложении.

Это позволяет избежать потери изменений при одновременном
выполнении нескольких запросов на пополнение.

### Списание денежных средств

SQL-эквивалент операции списания:

```sql
UPDATE "Accounts"
SET "Balance" = "Balance" - @amount
WHERE "UserId" = @userId
AND "Balance" >= @amount;
```

Проверка достаточности баланса и списание выполняются
в рамках одной атомарной операции.

Результат определяется количеством изменённых строк:

- 1 — оплата успешно выполнена.
- 0 — счёт отсутствует или недостаточно денежных средств.

Дополнительно на уровне базы данных установлено
ограничение CHECK, запрещающее отрицательный баланс.

Для хранения денежных значений используется тип decimal
с точностью numeric(18, 2) в PostgreSQL.

## Хранение данных

Каждый бизнес-сервис использует собственную базу данных PostgreSQL.

### Orders Service

База данных orders_db содержит следующие таблицы:

| Таблица | Назначение |
|---|---|
| Orders | Информация о заказах пользователей |
| OutboxMessages | Исходящие запросы на оплату |

Модель Order содержит следующие поля:

- Id — уникальный идентификатор заказа.
- UserId — идентификатор пользователя.
- Amount — стоимость заказа.
- Description — описание заказа.
- Status — текущий статус.
- CreatedAt — время создания заказа.

### Payments Service

База данных payments_db содержит следующие таблицы:

| Таблица | Назначение |
|---|---|
| Accounts | Счета и балансы пользователей |
| InboxMessages | Полученные запросы на оплату |
| OutboxMessages | Исходящие результаты оплаты |

Модель Account содержит следующие поля:

- Id — уникальный идентификатор счёта.
- UserId — уникальный идентификатор пользователя.
- Balance — текущий баланс.

### Docker volumes

Для постоянного хранения используются независимые Docker volumes:

- orders-data — данные Orders Service.
- payments-data — данные Payments Service.
- rabbitmq-data — данные брокера сообщений RabbitMQ.

Данные сохраняются при остановке и пересоздании контейнеров,
если соответствующие volumes не удаляются.

При первом запуске структура баз данных создаётся автоматически
с использованием Database.EnsureCreatedAsync().

## Обработка ошибок

### Недостаточно денежных средств

Если баланс пользователя меньше стоимости заказа,
списание не выполняется.

Payments Service формирует отрицательный результат оплаты,
после чего Orders Service переводит заказ в статус CANCELLED.

Баланс пользователя остаётся неизменным.

### Отсутствие счёта

Если пользователь создаёт заказ без предварительного
создания счёта, заказ сохраняется со статусом NEW.

После обработки запроса на оплату заказ получает
статус CANCELLED.

### Повторное создание счёта

При попытке создания второго счёта для одного пользователя
возвращается HTTP 409 Conflict.

Уникальность счёта дополнительно обеспечивается
уникальным индексом по полю UserId.

### Недоступность RabbitMQ

При временной недоступности RabbitMQ запросы на оплату
сохраняются в таблице OutboxMessages.

Заказы остаются в статусе NEW до восстановления соединения
и завершения обработки платежей.

После восстановления доступности брокера фоновые сервисы
повторно выполняют публикацию необработанных сообщений.

### Недоступность Payments Service

При недоступности Payments Service опубликованные запросы
на оплату сохраняются в очереди RabbitMQ.

После восстановления сервиса обработка сообщений возобновляется.

Сообщения, которые уже были сохранены в Inbox,
обрабатываются независимо от повторной доставки брокером.

### Недоступность Orders Service

Если Orders Service недоступен во время выполнения оплаты,
Payments Service сохраняет результат в Outbox и публикует
его в RabbitMQ при доступности брокера.

После восстановления Orders Service получает результат
и обновляет статус соответствующего заказа.

### HTTP-статусы

| Код | Описание |
|---|---|
| 200 | Запрос успешно обработан |
| 201 | Счёт успешно создан |
| 202 | Заказ принят в обработку |
| 400 | Некорректные входные данные |
| 404 | Счёт или заказ не найден |
| 409 | Счёт пользователя уже существует |

Неуспешная оплата не является ошибкой HTTP-запроса
на создание заказа.

При успешном создании заказа возвращается HTTP 202,
а результат оплаты определяется последующим изменением
статуса заказа.

## Публичное API

Все пользовательские запросы могут выполняться через API Gateway.

Базовый адрес: http://localhost:8080

### Payments Service

| Метод | Маршрут | Назначение |
|---|---|---|
| POST | /api/accounts | Создание счёта |
| POST | /api/accounts/deposit | Пополнение счёта |
| GET | /api/accounts/balance | Получение баланса |

### Orders Service

| Метод | Маршрут | Назначение |
|---|---|---|
| POST | /api/orders | Создание заказа |
| GET | /api/orders | Получение списка заказов |
| GET | /api/orders/{orderId} | Получение статуса заказа |

Для всех запросов необходимо передавать HTTP-заголовок X-User-Id.

Пример:

```text
X-User-Id: 11111111-1111-1111-1111-111111111111
```

В рамках задания идентификатор пользователя передаётся вручную.
Механизм аутентификации не реализован.

### Пример запроса на пополнение счёта

```json
{
  "amount": 1000
}
```

### Пример запроса на создание заказа

```json
{
  "amount": 300,
  "description": "Кружка"
}
```

### Пример ответа при создании заказа

```json
{
  "id": "a0ac3975-93fe-4e8d-92d7-dc2b95d5df14",
  "userId": "11111111-1111-1111-1111-111111111111",
  "amount": 300,
  "description": "Кружка",
  "status": "NEW",
  "createdAt": "2026-12-20T16:57:24.4794784Z"
}
```

### Пример результата успешной оплаты

```json
{
  "id": "a0ac3975-93fe-4e8d-92d7-dc2b95d5df14",
  "status": "FINISHED"
}
```

### Пример результата неуспешной оплаты

```json
{
  "id": "cf4259dd-d512-4dcb-a58c-16512dd37ea5",
  "status": "CANCELLED"
}
```

### Ограничения входных данных

- Минимальная сумма операции — 0.01.
- Максимальная сумма одной операции — 1 000 000 000.
- Допускается не более двух значащих знаков после запятой.
- Максимальная длина описания заказа — 500 символов.
- Идентификатор пользователя должен иметь корректный формат UUID.

### Swagger

Документация и возможность выполнения запросов доступны
через Swagger UI каждого бизнес-сервиса.

Orders Service:

- Swagger UI: http://localhost:8081/swagger
- OpenAPI: http://localhost:8081/swagger/v1/swagger.json

Payments Service:

- Swagger UI: http://localhost:8082/swagger
- OpenAPI: http://localhost:8082/swagger/v1/swagger.json

## Запуск проекта

### Требования

- Docker Desktop или Docker Engine.
- Docker Compose.
- .NET 10 SDK для локальной компиляции проекта.

Для запуска через Docker Compose локальная установка
.NET SDK, PostgreSQL и RabbitMQ не требуется.

### Запуск через Docker Compose

Из корневого каталога репозитория:

```bash
cd VyshMarket
docker compose up --build -d
```

Проверка состояния контейнеров:

```bash
docker compose ps
```

После запуска должны работать шесть контейнеров:

| Контейнер | Назначение |
|---|---|
| api-gateway | Маршрутизация запросов |
| orders-service | Обработка заказов |
| payments-service | Обработка платежей |
| orders-db | База данных заказов |
| payments-db | База данных платежей |
| rabbitmq | Брокер сообщений |

Для PostgreSQL и RabbitMQ настроены healthcheck,
используемые при запуске зависимых микросервисов.

### Доступные адреса

| Компонент | Адрес |
|---|---|
| API Gateway | http://localhost:8080 |
| Orders Swagger | http://localhost:8081/swagger |
| Payments Swagger | http://localhost:8082/swagger |
| RabbitMQ Management | http://localhost:15672 |

Учётные данные RabbitMQ Management для локального запуска:

```text
Username: market
Password: market123
```

Порты бизнес-сервисов опубликованы на localhost
для доступа к Swagger и ручного тестирования.

Базы данных доступны внутри сети Docker.

### Просмотр логов

```bash
docker compose logs -f
```

Просмотр логов отдельных сервисов:

```bash
docker compose logs -f orders-service
```

```bash
docker compose logs -f payments-service
```

### Остановка приложения

Остановка приложения с сохранением данных:

```bash
docker compose down
```

### Локальная компиляция

Из директории VyshMarket:

```bash
dotnet restore
dotnet build
```

## Тестирование

Тестирование выполнялось вручную через Swagger UI,
API Gateway, RabbitMQ Management и curl.

### Проверка основного пользовательского сценария

1. Создать счёт через POST /api/accounts.
2. Пополнить счёт на 1000 через POST /api/accounts/deposit.
3. Проверить баланс через GET /api/accounts/balance.
4. Создать заказ стоимостью 300 через POST /api/orders.
5. Убедиться, что первоначальный статус заказа NEW.
6. Дождаться завершения асинхронной обработки.
7. Проверить изменение статуса на FINISHED.
8. Убедиться, что остаток на счёте составляет 700.

### Проверка недостаточного баланса

1. Создать счёт нового пользователя.
2. Пополнить счёт на 1000.
3. Создать заказ стоимостью 2000.
4. Дождаться завершения обработки платежа.
5. Убедиться, что заказ получил статус CANCELLED.
6. Проверить, что баланс остался равным 1000.

### Проверка API Gateway

Получение баланса пользователя:

```bash
curl -i http://localhost:8080/api/accounts/balance \
-H "X-User-Id: 22222222-2222-2222-2222-222222222222"
```

Получение списка заказов:

```bash
curl -i http://localhost:8080/api/orders \
-H "X-User-Id: 22222222-2222-2222-2222-222222222222"
```

Оба запроса должны вернуть HTTP 200 при наличии счёта
у указанного пользователя.

### Проверка параллельных пополнений

Начальный баланс пользователя составляет 1000.

Для одновременной отправки десяти запросов
на пополнение по 100 выполняется команда:

```bash
for i in {1..10}; do
    curl -s -X POST http://localhost:8080/api/accounts/deposit \
    -H "X-User-Id: 22222222-2222-2222-2222-222222222222" \
    -H "Content-Type: application/json" \
    -d '{"amount":100}' &
done
wait
```

После выполнения запросов необходимо проверить баланс:

```bash
curl -s http://localhost:8080/api/accounts/balance \
-H "X-User-Id: 22222222-2222-2222-2222-222222222222"
```

Полученный результат:

```json
{
  "userId": "22222222-2222-2222-2222-222222222222",
  "balance": 2000.00
}
```

Все десять пополнений были учтены.

### Проверка одновременного создания заказов

При балансе 2000 одновременно создаются два заказа
стоимостью 1500 каждый.

```bash
for i in {1..2}; do
    curl -s -X POST http://localhost:8080/api/orders \
    -H "X-User-Id: 22222222-2222-2222-2222-222222222222" \
    -H "Content-Type: application/json" \
    -d '{"amount":1500,"description":"Test order"}' &
done
wait
```

После завершения асинхронной обработки получены
следующие результаты:

| Заказ | Стоимость | Статус |
|---|---:|---|
| Первый заказ | 1500 | FINISHED |
| Второй заказ | 1500 | CANCELLED |

Итоговый баланс составил 500.

Оба заказа были созданы успешно, однако денежных средств
оказалось достаточно для оплаты только одного заказа.

### Проверка повторной доставки сообщения

Для проверки идемпотентности используется RabbitMQ Management.

1. Создать и успешно оплатить заказ.
2. Сохранить идентификатор заказа и текущий баланс пользователя.
3. Открыть RabbitMQ Management.
4. Перейти в раздел Queues and Streams.
5. Выбрать очередь payment_requests.
6. В разделе Publish message отправить сообщение
   с идентификатором уже оплаченного заказа.
7. Дождаться обработки сообщения и повторно проверить баланс.

Пример сообщения, использованного при проверке:

```json
{
  "MessageId": "33333333-3333-3333-3333-333333333333",
  "OrderId": "a0ac3975-93fe-4e8d-92d7-dc2b95d5df14",
  "UserId": "11111111-1111-1111-1111-111111111111",
  "Amount": 300
}
```


### Проверка недоступности RabbitMQ

Для проверки механизма Transactional Outbox
можно временно остановить брокер сообщений:

```bash
docker compose stop rabbitmq
```

Создать заказ через POST /api/orders и убедиться,
что он сохраняется со статусом NEW.

Восстановить работу брокера:

```bash
docker compose start rabbitmq
```

После восстановления соединения сообщение должно быть
отправлено из Outbox, а заказ обработан без повторного
HTTP-запроса со стороны пользователя.

### Проверка недоступности Payments Service

Остановить сервис платежей:

```bash
docker compose stop payments-service
```

Создать заказ через POST /api/orders.

Заказ должен сохраниться со статусом NEW.
Сообщение на оплату должно оставаться в очереди RabbitMQ
после успешной публикации.

Восстановить работу сервиса:

```bash
docker compose start payments-service
```

После восстановления Payments Service должен получить
сообщение, обработать платёж и отправить результат
в Orders Service.

## Использование искусственного интеллекта

Искусственный интеллект использовался для проектирования
микросервисной архитектуры, работы с RabbitMQ, PostgreSQL , объяснения паттернов Transactional Inbox и Transactional Outbox, помощи с Docker Compose, асистирование по языку C# , тестирования и написания README.

Самостоятельно выполненная работа: единая точка входа Api Gateway, работа с базами данных , программная реализация патернов.