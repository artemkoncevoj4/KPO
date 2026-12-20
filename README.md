# ВышМаркет — микросервисная платформа (КПО, ДЗ №4)

Учебный проект по дисциплине «Конструирование программного обеспечения»:
маркетплейс «ВышМаркет» с асинхронным межсервисным взаимодействием.

Система состоит из двух микросервисов:

* **PaymentsService** — счета пользователей, пополнение, просмотр баланса, асинхронное списание денег по заказу.
* **OrdersService** — создание заказов, список заказов, статус заказа, асинхронный запуск оплаты.

> ⚠️ README будет дорабатываться по мере развития проекта.

---

## 📋 Требования

* [Docker](https://docker.com)
* [Docker Compose](https://docker.com) (v2, команда `docker compose`)
* [.NET 10 SDK](https://dotnet.microsoft.com/) — для локальной разработки и миграций
* Свободные порты на хосте:
  * `5432` — PostgreSQL для `PaymentsService`
  * `5433` — PostgreSQL для `OrdersService`
  * `5672` — RabbitMQ AMQP
  * `15672` — RabbitMQ Management UI
  * `5001` — PaymentsService HTTP API (если запущен в Docker)
  * `5002` — OrdersService HTTP API (если запущен в Docker)

---

## 🎯 Постановка задачи (из ТЗ)

Маркетплейс «ВышМаркет» ожидает рост трафика перед Новым годом.
Задача — разработать два ключевых микросервиса:

### PaymentsService

Пользователю доступны:

1. Создание счёта.
2. Пополнение счёта.
3. Просмотр баланса счёта.

### OrdersService

Пользователю доступны:

1. Создание заказа (асинхронно запускает процесс оплаты заказа).
2. Просмотр списка заказов.
3. Просмотр статуса отдельного заказа.

В каждом запросе приходит `user_id` пользователя — передаётся через заголовок
`X-User-Id`.

### Требования к асинхронному взаимодействию

* Создание заказа должно **асинхронно** запускать оплату через брокер сообщений.
* Брокер может доставить сообщение **дважды** — семантика **at-least-once**.
* Деньги за заказ должны списываться **не более одного раза** — семантика
  **effectively exactly once**.
* Параллельные операции по балансу не должны ломать учёт (CAS / ledger).
* Реализация — на основе **Transactional Inbox + Outbox** и идемпотентной
  обработки сообщений.

---

## 🏗 Архитектура

### Общая схема

```
┌────────────┐
│  Клиент    │
└─────┬──────┘
      │
      ▼
┌─────────────────────────┐
│      API Gateway        │
│  (только routing)       │
└─────┬──────────────┬────┘
      │              │
      ▼              ▼
┌───────────┐  ┌─────────────┐
│  Orders   │  │  Payments   │
│  Service  │◄─┤  Service    │
└─────┬─────┘  └──────┬──────┘
      │               │
      │   RabbitMQ    │
      │  ┌─────────┐  │
      └─►│ exchange│◄─┘
         │payments │
         └─────────┘
```

### Микросервисы

| Сервис | Назначение | БД | Порт |
|---|---|---|---|
| `PaymentsService` | Счета пользователей, баланс, списание | `payments_db` (Postgres 18) | 5001 (Docker) / 5000 (local) |
| `OrdersService` | Заказы, статусы | `orders_db` (Postgres 18) | 5002 |
| `ApiGateway` | Routing запросов | — | 5000 |
| `RabbitMQ` | Брокер сообщений | — | 5672 / 15672 |

### Clean Architecture внутри каждого сервиса

Каждый микросервис разделён на 4 слоя:

```
PaymentsService/
├── PaymentsService.Domain/          ← бизнес-сущности и правила
├── PaymentsService.Application/     ← сценарии использования (use cases)
├── PaymentsService.Infrastructure/  ← EF Core, RabbitMQ, репозитории
├── PaymentsService.Api/             ← HTTP-контроллеры, middleware, DI
├── PaymentsService.Domain.Tests/    ← юнит-тесты домена
└── PaymentsService.Application.Tests/ ← тесты сценариев (моки)
```

**Направление зависимостей:** `Api → Application → Domain`, `Api → Infrastructure → Application`.
Domain не зависит ни от чего; Application знает только Domain и свои интерфейсы;
Infrastructure реализует интерфейсы Application.

### Внутри PaymentsService

```
PaymentsService/
├── PaymentsService.Domain/
│   ├── Entities/
│   │   ├── Account.cs                 ← счёт пользователя, баланс
│   │   ├── BalanceTransaction.cs      ← ledger (аудит движений)
│   │   ├── ProcessedPayment.cs        ← факт оплаты заказа (unique by OrderId)
│   │   ├── InboxMessage.cs            ← дедупликация входящих сообщений
│   │   └── OutboxMessage.cs           ← исходящие сообщения
│   ├── Enums/
│   │   ├── BalanceTransactionType.cs
│   │   └── PaymentResult.cs
│   └── Exceptions/
│       └── DomainException.cs
│
├── PaymentsService.Application/
│   ├── Interfaces/
│   │   ├── IAccountRepository.cs
│   │   ├── IBalanceTransactionRepository.cs
│   │   ├── IProcessedPaymentRepository.cs
│   │   ├── IInboxRepository.cs
│   │   ├── IOutboxRepository.cs
│   │   └── IUnitOfWork.cs
│   ├── DTOs/
│   │   ├── CreateAccountRequest.cs
│   │   ├── DepositRequest.cs
│   │   ├── AccountDto.cs
│   │   ├── BalanceDto.cs
│   │   ├── OrderPaymentRequested.cs   ← входящее от Orders
│   │   └── PaymentProcessed.cs        ← исходящее в Orders
│   ├── Services/
│   │   ├── CreateAccountService.cs
│   │   ├── DepositService.cs
│   │   ├── GetBalanceService.cs
│   │   └── ProcessOrderPaymentService.cs  ← ядро асинхронной обработки
│   └── DependencyInjection.cs
│
├── PaymentsService.Infrastructure/
│   ├── Persistence/
│   │   ├── PaymentsDbContext.cs
│   │   ├── UnitOfWork.cs
│   │   ├── Configurations/            ← IEntityTypeConfiguration
│   │   ├── Repositories/              ← реализации репозиториев
│   │   └── Migrations/                ← EF Core migrations
│   ├── Messaging/
│   │   ├── RabbitMqOptions.cs
│   │   ├── RabbitMqPublisher.cs       ← публикация в exchange
│   │   ├── OutboxPublisher.cs         ← фоновый процесс публикации
│   │   └── OrderPaymentConsumer.cs    ← фоновый consumer входящих
│   └── DependencyInjection.cs
│
└── PaymentsService.Api/
    ├── Controllers/AccountsController.cs
    ├── Middleware/ExceptionHandlingMiddleware.cs
    ├── Program.cs
    ├── appsettings.json
    └── Dockerfile
```

---

## 🔄 Сценарий взаимодействия

### Создание заказа и оплата

```
Пользователь → API Gateway → OrdersService: POST /api/orders
                                           │
                              ┌────────────┴─────────────┐
                              │ ОДНА ТРАНЗАКЦИЯ (Orders) │
                              │ • INSERT orders (NEW)    │
                              │ • INSERT outbox          │
                              │   (OrderPaymentRequested)│
                              └────────────┬─────────────┘
                                           │
                            OutboxPublisher (фон, Orders)
                                           │
                                           ▼
                              RabbitMQ: orders.payment.requested
                                           │
                                           ▼
                            OrderPaymentConsumer (фон, Payments)
                                           │
                              ┌────────────┴─────────────┐
                              │ ОДНА ТРАНЗАКЦИЯ (Payments)│
                              │ 1. inbox.Exists? → skip  │
                              │ 2. processed.Exists? → skip│
                              │ 3. CAS: UPDATE accounts  │
                              │    WHERE balance >= amount│
                              │ 4. INSERT processed      │
                              │ 5. INSERT balance_tx     │
                              │ 6. INSERT outbox         │
                              │    (PaymentProcessed)    │
                              │ 7. INSERT inbox          │
                              └────────────┬─────────────┘
                                           │
                            OutboxPublisher (фон, Payments)
                                           │
                                           ▼
                              RabbitMQ: payments.payment.processed
                                           │
                                           ▼
                            PaymentProcessedConsumer (фон, Orders)
                                           │
                              ┌────────────┴─────────────┐
                              │ ОДНА ТРАНЗАКЦИЯ (Orders) │
                              │ • INSERT inbox           │
                              │ • UPDATE orders.status   │
                              │   → FINISHED / CANCELLED │
                              └──────────────────────────┘
```

### Статусы заказа

* `NEW` — заказ создан, оплата ещё не пришла.
* `FINISHED` — оплата прошла успешно.
* `CANCELLED` — оплата не прошла (недостаточно средств, счёт не найден).

---

## 🛡️ Паттерны отказоустойчивости

### 1. Transactional Outbox

**Проблема:** если писать в БД и публиковать в RabbitMQ отдельно, при падении
между ними событие теряется.

**Решение:** в одной транзакции БД пишем и бизнес-изменение, и исходящее
сообщение в таблицу `outbox_messages`. Отдельный фоновый процесс
(`OutboxPublisher`) читает неопубликованные сообщения и шлёт в RabbitMQ.
После успешной публикации помечает `ProcessedAt`.

**Где реализовано:**
* OrdersService: `outbox_messages` + `OutboxPublisher`.
* PaymentsService: `outbox_messages` + `OutboxPublisher`.

### 2. Transactional Inbox

**Проблема:** брокер гарантирует at-least-once — одно сообщение может прийти
дважды. Обработка должна быть идемпотентной.

**Решение:** перед обработкой проверяем `inbox_messages` по `MessageId`.
Если уже есть — пропускаем. Вставка в `inbox_messages` идёт **в одной
транзакции** с бизнес-изменением.

**Где реализовано:**
* PaymentsService: `inbox_messages` + `OrderPaymentConsumer`.
* OrdersService: `inbox_messages` + `PaymentProcessedConsumer`.

### 3. Exactly-once списание (idempotency by OrderId)

**Проблема:** даже при дедупликации по `MessageId` может прийти два *разных*
сообщения с одним `OrderId` (например, заказ пересоздан).

**Решение:** таблица `processed_payments` с **UNIQUE индексом по `OrderId`**.
Вставка дубликата падает на constraint → деньги не списываются повторно.

**Где реализовано:** PaymentsService, `ProcessOrderPaymentService`.

### 4. CAS для баланса (Compare-and-Swap)

**Проблема:** параллельные списания могут «сломать» баланс (lost update).

**Решение:** атомарный SQL-апдейт:

```sql
UPDATE accounts
   SET "Balance"   = "Balance" - @amount,
       "UpdatedAt" = NOW()
 WHERE "Id" = @accountId
   AND "Balance" >= @amount
```

Одна операция в БД: либо списывает и возвращает 1 строку, либо не списывает
и возвращает 0. Параллельные запросы не могут списать больше, чем есть.

**Где реализовано:** PaymentsService, `AccountRepository.TryDebitAsync`.

### 5. Ledger (аудит движений)

Каждое пополнение и списание оставляет запись в `balance_transactions`
с суммой и знаком. Это:
* аудит (видно, откуда взялся баланс);
* альтернатива хранению баланса «в лоб»: `SUM(amount)` по ledger равен балансу;
* инструмент для сверки (периодически сравнивать `accounts.balance` и
  `SUM(balance_transactions.amount)`).

**Где реализовано:** PaymentsService, `BalanceTransaction`.

### 6. Ручной ack (manual ack)

Consumer в PaymentsService использует `autoAck: false` — сообщение удаляется
из очереди только после успешной обработки. Если consumer упадёт, RabbitMQ
доставит сообщение снова (at-least-once). Постоянные ошибки (например,
`DomainException`, schema error) не requeue'ятся бесконечно — сообщение
ack'ается и логируется, чтобы не зацикливаться.

---

## 📡 API PaymentsService

Базовый URL: `http://localhost:5001` (Docker) или `http://localhost:5000` (локально).

### Создать счёт

```http
POST /api/accounts
X-User-Id: <uuid пользователя>
```

**Ответ 201:**
```json
{
  "id": "…",
  "userId": "11111111-1111-1111-1111-111111111111",
  "balance": 0,
  "createdAt": "2026-12-20T…"
}
```

**409 Conflict** — счёт у пользователя уже существует.

### Пополнить счёт

```http
POST /api/accounts/deposit
X-User-Id: <uuid пользователя>
Content-Type: application/json

{ "amount": 100.50 }
```

**Ответ 200:**
```json
{ "accountId": "…", "balance": 100.50 }
```

**400 Bad Request** — сумма не положительна.
**404 Not Found** — счёт не найден.

### Посмотреть баланс

```http
GET /api/accounts/balance
X-User-Id: <uuid пользователя>
```

**Ответ 200:**
```json
{ "accountId": "…", "balance": 100.50 }
```

**404 Not Found** — счёт не найден.

### Healthcheck

```http
GET /health
```

Возвращает `Healthy`, если Postgres доступен.

### Swagger UI

`http://localhost:5001/swagger` (Docker) или `http://localhost:5000/swagger` (локально).

---

## 📨 Контракт сообщений

### `orders.payment.requested` (Orders → Payments)

Routing key: `orders.payment.requested`
Exchange: `payments` (topic, durable)

```json
{
  "messageId": "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa",
  "orderId":   "bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb",
  "userId":    "11111111-1111-1111-1111-111111111111",
  "amount":    30.00,
  "occurredAt": "2026-12-20T12:00:00Z"
}
```

### `payments.payment.processed` (Payments → Orders)

Routing key: `payments.payment.processed`
Exchange: `payments` (topic, durable)

```json
{
  "messageId": "…",
  "orderId":   "bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb",
  "result":    "Success" | "Failed",
  "reason":    "Insufficient funds" | "Account not found" | null,
  "occurredAt": "2026-12-20T12:00:05Z"
}
```

`messageId` генерирует отправитель. Получатель сохраняет его в свой
`inbox_messages` в той же транзакции, что и бизнес-изменение.

---

## 🚀 Запуск

### Инфраструктура (Postgres + RabbitMQ)

```bash
docker compose up -d postgres-payments postgres-orders rabbitmq
docker compose ps
```

Все три контейнера должны быть в статусе `healthy`.

### Полный стек (включая PaymentsService в Docker)

```bash
docker compose up -d --build
```

API PaymentsService будет доступен на `http://localhost:5001/swagger`.

### Только PaymentsService локально (для отладки)

```bash
# Инфраструктура в Docker
docker compose up -d postgres-payments rabbitmq

# Миграция
cd PaymentsService
dotnet ef database update \
  --project PaymentsService.Infrastructure \
  --startup-project PaymentsService.Api

# Запуск API
dotnet run --project PaymentsService.Api
```

API на `http://localhost:5000`, Swagger — `/swagger`.

---

## 🗄️ Базы данных

Два изолированных инстанса PostgreSQL 18 — по одному на микросервис
(принцип database-per-service). Каждый сервис ходит только в свою базу
и не знает о базе соседа.

### PostgreSQL для PaymentsService (`kpo-payments_db`)

* **Host:** `localhost`
* **Port:** `5432`
* **User:** `postgres`
* **Password:** `postgres`
* **Database:** `payments_db`

Строка подключения:
```
Host=localhost;Port=5432;Database=payments_db;Username=postgres;Password=postgres
```

**Таблицы:**

| Таблица | Назначение |
|---|---|
| `accounts` | Счета пользователей (unique `UserId`, `Balance`) |
| `balance_transactions` | Ledger — все движения средств |
| `processed_payments` | Факт обработки оплаты (unique `OrderId`) |
| `inbox_messages` | Дедупликация входящих сообщений (PK `MessageId`) |
| `outbox_messages` | Исходящие сообщения для публикации |

### PostgreSQL для OrdersService (`kpo-orders_db`)

* **Host:** `localhost`
* **Port:** `5433`
* **User:** `postgres`
* **Password:** `postgres`
* **Database:** `orders_db`

Строка подключения:
```
Host=localhost;Port=5433;Database=orders_db;Username=postgres;Password=postgres
```

---

## 🐰 RabbitMQ

* **AMQP Host:** `localhost:5672`
* **Management UI:** [http://localhost:15672](http://localhost:15672)
* **User:** `guest`
* **Password:** `guest`

**Топология:**

* Exchange: `payments` (topic, durable)
* Queue: `orders.payment.requested` (durable, routing key `orders.payment.requested`)
* Queue: `payments.payment.processed` (durable, routing key `payments.payment.processed`)

---

## 🧪 Тестирование

### Юнит-тесты

```bash
# Domain
dotnet test PaymentsService/PaymentsService.Domain.Tests

# Application (с моками NSubstitute)
dotnet test PaymentsService/PaymentsService.Application.Tests
```

### Синхронный API — curl

```bash
# Healthcheck
curl -i http://localhost:5001/health

# Создать счёт
curl -i -X POST http://localhost:5001/api/accounts \
  -H "X-User-Id: 11111111-1111-1111-1111-111111111111"

# Пополнить на 100.50
curl -i -X POST http://localhost:5001/api/accounts/deposit \
  -H "X-User-Id: 11111111-1111-1111-1111-111111111111" \
  -H "Content-Type: application/json" \
  -d '{ "amount": 100.50 }'

# Посмотреть баланс
curl -i http://localhost:5001/api/accounts/balance \
  -H "X-User-Id: 11111111-1111-1111-1111-111111111111"
```

### Асинхронный сценарий — симуляция сообщения от Orders

Пока `OrdersService` не готов, входящее сообщение можно опубликовать вручную:

```bash
curl -u guest:guest -X POST http://localhost:15672/api/exchanges/%2F/payments/publish \
  -H "Content-Type: application/json" \
  -d '{
    "properties": { "content_type": "application/json", "delivery_mode": 2 },
    "routing_key": "orders.payment.requested",
    "payload": "{\"messageId\":\"aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa\",\"orderId\":\"bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb\",\"userId\":\"11111111-1111-1111-1111-111111111111\",\"amount\":30.00,\"occurredAt\":\"2026-12-20T12:00:00Z\"}",
    "payload_encoding": "string"
  }'
```

**Ожидаемое поведение:**

1. `OrderPaymentConsumer` получит сообщение.
2. В одной транзакции: Inbox → дедупликация → CAS-списание → ProcessedPayment → Outbox → Inbox.
3. Баланс уменьшится на 30.
4. Через ~2 сек `OutboxPublisher` опубликует `PaymentProcessed` в `payments.payment.processed`.
5. В `payments.payment.processed` появится сообщение с `result: "Success"`.

**Проверка в БД:**

```bash
docker exec -it kpo-payments_db psql -U postgres -d payments_db -c "
SELECT \"UserId\", \"Balance\" FROM accounts;
SELECT \"OrderId\", \"Result\" FROM processed_payments;
SELECT \"MessageId\" FROM inbox_messages;
SELECT \"Type\", \"ProcessedAt\" FROM outbox_messages;
"
```

### Сценарии для проверки идемпотентности

| Сценарий | Что отправить | Ожидаемое поведение |
|---|---|---|
| Дубликат доставки | то же `messageId` | пропуск, баланс не меняется, лог `Duplicate message … skipping` |
| Повторный заказ | новый `messageId`, тот же `orderId` | пропуск списания, лог `Order … already processed` |
| Недостаточно средств | `amount > balance` | `processed_payments.Result = Failed`, `FailureReason = Insufficient funds`, баланс не меняется |
| Нет счёта | `userId` без счёта | `Result = Failed`, `FailureReason = Account not found` |
| CAS | два сообщения с `amount = balance` | одно `Success`, одно `Failed`, баланс не уходит в минус |

---

## 🛑 Управление и очистка

* **Остановить сервисы** (данные БД сохранятся):
  ```bash
  docker compose down
  ```

* **Остановить сервисы и удалить все данные БД** (полный сброс):
  ```bash
  docker compose down -v
  ```

* **Просмотр логов:**
  ```bash
  docker compose logs -f
  ```

* **Логи конкретного сервиса:**
  ```bash
  docker compose logs -f payments-api
  ```

* **Очистить очередь RabbitMQ:**
  ```bash
  curl -u guest:guest -X DELETE http://localhost:15672/api/queues/%2F/orders.payment.requested/contents
  ```

---

## 💡 Замечания

* При первом старте базы `payments_db` и `orders_db` создаются автоматически
  через переменную `POSTGRES_DB` образа `postgres:18`.
* Для `postgres:18` том монтируется в `/var/lib/postgresql` (а не
  `/var/lib/postgresql/data`, как в 17.x) — это изменение layout образа.
* В Docker-режиме строка подключения и хост RabbitMQ переопределяются через
  переменные окружения (`ConnectionStrings__PaymentsDb`,
  `RabbitMq__Host`). В локальном режиме используются значения из
  `appsettings.json`.
* Raw SQL в `AccountRepository.TryDebitAsync` использует **PascalCase**
  идентификаторы в кавычках (`"Id"`, `"Balance"`, `"UpdatedAt"`) —
  потому что EF Core создал колонки именно так. Если позже перейдёте на
  snake_case через `EFCore.NamingConventions` — не забудьте убрать кавычки
  в SQL и пересоздать миграцию.