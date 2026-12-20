# ВышМаркет — микросервисная платформа (КПО, ДЗ №4)

Учебный проект по дисциплине «Конструирование программного обеспечения»:
маркетплейс «ВышМаркет» с асинхронным межсервисным взаимодействием.

Система состоит из двух микросервисов:

* **PaymentsService** — счета пользователей, пополнение, просмотр баланса, асинхронное списание денег по заказу.
* **OrdersService** — создание заказов, список заказов, статус заказа, асинхронный запуск оплаты.

> ⚠️ API Gateway (YARP, только routing) — в разработке.
> До его готовности клиентские запросы идут напрямую на порты сервисов.

---

## 📋 Требования

* [Docker](https://docker.com) + Docker Compose v2 (`docker compose`)
* [.NET 10 SDK](https://dotnet.microsoft.com/) — для локальной разработки и миграций
* Свободные порты на хосте:
  * `5432` — PostgreSQL для `PaymentsService`
  * `5433` — PostgreSQL для `OrdersService`
  * `5672` — RabbitMQ AMQP
  * `15672` — RabbitMQ Management UI
  * `5001` — PaymentsService HTTP API
  * `5002` — OrdersService HTTP API
  * `5000` — API Gateway (когда будет готов)

---

## 🎯 Постановка задачи (из ТЗ)

### PaymentsService

1. Создание счёта.
2. Пополнение счёта.
3. Просмотр баланса счёта.

### OrdersService

1. Создание заказа (асинхронно запускает процесс оплаты заказа).
2. Просмотр списка заказов.
3. Просмотр статуса отдельного заказа.

В каждом запросе приходит `user_id` пользователя — через заголовок `X-User-Id`.

### Требования к асинхронному взаимодействию

* Создание заказа **асинхронно** запускает оплату через брокер сообщений.
* Брокер может доставить сообщение **дважды** — семантика **at-least-once**.
* Деньги за заказ списываются **не более одного раза** — семантика
  **effectively exactly once**.
* Параллельные операции по балансу не ломают учёт (CAS / ledger).
* Реализация — **Transactional Inbox + Outbox** и идемпотентная обработка.

---

## 🏗 Архитектура

### Схема

```
Клиент ──► [API Gateway] ──► OrdersService ──┐
                         └──► PaymentsService ─┤
                                               │
                                        [RabbitMQ]
                                       exchange: payments (topic)
```

### Сервисы

| Сервис | Назначение | БД | Порт |
|---|---|---|---|
| `PaymentsService` | Счета, баланс, списание | `payments_db` (Postgres 18) | 5001 |
| `OrdersService` | Заказы, статусы | `orders_db` (Postgres 18) | 5002 |
| `RabbitMQ` | Брокер сообщений | — | 5672 / 15672 |
| `ApiGateway` | Routing (YARP) | — | 5000 (в разработке) |

### Clean Architecture внутри каждого сервиса

```
PaymentsService/
├── PaymentsService.Domain/           ← бизнес-сущности и правила
├── PaymentsService.Application/      ← сценарии (use cases)
├── PaymentsService.Infrastructure/   ← EF Core, RabbitMQ, репозитории
├── PaymentsService.Api/              ← HTTP-контроллеры, middleware, DI
└── PaymentsService.Domain.Tests/     ← юнит-тесты домена
    PaymentsService.Application.Tests/ ← тесты сценариев (NSubstitute)
```

Аналогично устроен `OrdersService`.

**Направление зависимостей:** `Api → Application → Domain`, `Api → Infrastructure → Application`.
Domain не зависит ни от чего.

### Структура PaymentsService

```
PaymentsService.Domain/Entities/
├── Account.cs                 ← счёт пользователя, баланс
├── BalanceTransaction.cs      ← ledger (аудит движений)
├── ProcessedPayment.cs        ← факт оплаты заказа (unique by OrderId)
├── InboxMessage.cs            ← дедупликация входящих сообщений
└── OutboxMessage.cs           ← исходящие сообщения

PaymentsService.Application/
├── Interfaces/                ← IAccountRepository, IProcessedPaymentRepository, IInboxRepository, IOutboxRepository, IUnitOfWork, ...
├── DTOs/                      ← CreateAccountRequest, DepositRequest, AccountDto, BalanceDto, OrderPaymentRequested, PaymentProcessed
└── Services/                  ← CreateAccountService, DepositService, GetBalanceService, ProcessOrderPaymentService

PaymentsService.Infrastructure/
├── Persistence/               ← PaymentsDbContext, UnitOfWork, Configurations, Repositories, Migrations
└── Messaging/                 ← RabbitMqOptions, RabbitMqPublisher, OutboxPublisher, OrderPaymentConsumer
```

### Структура OrdersService

```
OrdersService.Domain/Entities/Order.cs          ← заказ
OrdersService.Domain/ValueObjects/OrderStatus.cs ← NEW / FINISHED / CANCELLED

OrdersService.Application/UseCases/
├── CreateOrderUseCase.cs             ← создать заказ + outbox(PaymentRequest)
├── GetOrderUseCase.cs                ← получить заказ
├── GetListOrdersUseCase.cs           ← список заказов
└── ProcessPaymentResultUseCase.cs    ← применить результат оплаты

OrdersService.Infrastructure/
├── Persistence/                      ← OrdersDbContext, OrderRepository, OutboxRepository, OutboxMessageEntity
└── MessageBroker/                    ← RabbitMqOptions, RabbitMqPublisher, OutboxPublisher, PaymentResultConsumer
```

---

## 🔄 Сценарий взаимодействия

```
Пользователь ─► API Gateway ─► OrdersService: POST /orders
                                     │
                        ┌────────────┴──────────────┐
                        │ ОДНА ТРАНЗАКЦИЯ (Orders)  │
                        │ • INSERT orders (NEW)     │
                        │ • INSERT outbox           │
                        │   (orders.payment.requested)
                        └────────────┬──────────────┘
                                     │
                       OutboxPublisher (фон, Orders)
                                     │
                                     ▼
                      RabbitMQ: orders.payment.requested
                                     │
                                     ▼
                    OrderPaymentConsumer (фон, Payments)
                                     │
                        ┌────────────┴──────────────┐
                        │ ОДНА ТРАНЗАКЦИЯ (Payments)│
                        │ 1. inbox.Exists(messageId)│
                        │    → skip (дубликат дост.)│
                        │ 2. processed.Exists(orderId)
                        │    → skip (повторный заказ)
                        │ 3. CAS: UPDATE accounts   │
                        │    WHERE balance >= amount│
                        │ 4. INSERT processed_payments
                        │ 5. INSERT balance_transactions
                        │ 6. INSERT outbox          │
                        │    (payments.payment.processed)
                        │ 7. INSERT inbox           │
                        └────────────┬──────────────┘
                                     │
                       OutboxPublisher (фон, Payments)
                                     │
                                     ▼
                      RabbitMQ: payments.payment.processed
                                     │
                                     ▼
                    PaymentResultConsumer (фон, Orders)
                                     │
                        ┌────────────┴──────────────┐
                        │ ОДНА ТРАНЗАКЦИЯ (Orders)  │
                        │ • UPDATE orders.status    │
                        │   → FINISHED / CANCELLED  │
                        └──────────────────────────┘
```

### Статусы заказа

* `NEW` — заказ создан, оплата ещё не пришла.
* `FINISHED` — оплата прошла успешно.
* `CANCELLED` — оплата не прошла (недостаточно средств, счёт не найден).

### Результаты оплаты

* `Success` — деньги списаны, баланс уменьшился.
* `Failed` — `Insufficient funds` или `Account not found`, баланс не изменился.

---

## 🛡️ Паттерны отказоустойчивости

### 1. Transactional Outbox (Orders + Payments)

**Проблема:** при падении между записью в БД и публикацией в RabbitMQ
событие теряется.

**Решение:** в одной транзакции с бизнес-изменением пишем в `outbox`.
Отдельный `OutboxPublisher` (BackgroundService, раз в 2 сек) читает
неопубликованные сообщения и шлёт в RabbitMQ. После успешной публикации
помечает `PublishedAt` / `ProcessedAt`.

### 2. Transactional Inbox (Payments)

**Проблема:** брокер гарантирует at-least-once — сообщение может прийти
дважды.

**Решение:** `inbox_messages` с PK по `MessageId`. Перед обработкой —
проверка, есть ли запись. Вставка идёт **в одной транзакции** с бизнес-изменением.

> 💡 По схеме из ТЗ в **OrdersService** Transactional Inbox **не обязателен**:
> обновление статуса заказа идемпотентно (`Order.Transition` при повторном
> событии с тем же финальным статусом просто выходит). В
> `OrdersService.Infrastructure` Inbox не реализован — это осознанное решение
> по ТЗ.

### 3. Exactly-once по `OrderId` (Payments)

**Проблема:** даже с дедупликацией по `MessageId` может прийти два
*разных* сообщения с одним `OrderId`.

**Решение:** таблица `processed_payments` с **UNIQUE индексом по `OrderId`**.
Повторная вставка падает на constraint → деньги не списываются повторно.

### 4. CAS для баланса (Payments)

**Проблема:** параллельные списания могут «сломать» баланс (lost update).

**Решение:** атомарный SQL-апдейт:

```sql
UPDATE accounts
   SET "Balance"   = "Balance" - @amount,
       "UpdatedAt" = NOW()
 WHERE "Id" = @accountId
   AND "Balance" >= @amount
```

Одна операция в БД: либо списывает (1 строка), либо нет (0 строк).
Параллельные запросы не могут списать больше, чем есть.

### 5. Ledger (Payments)

Каждое пополнение и списание оставляет запись в `balance_transactions`
с суммой и знаком. Аудит + альтернатива хранению баланса «в лоб».

### 6. Manual Ack (оба consumer'а)

Consumer'ы используют `autoAck: false`. Сообщение удаляется из очереди
только после успешной обработки. Постоянные ошибки (`DomainException`,
schema error) не requeue'ятся бесконечно — сообщение ack'ается и
логируется.

---

## 📡 API PaymentsService

Базовый URL: `http://localhost:5001`.

### Создать счёт

```http
POST /api/accounts
X-User-Id: <uuid пользователя>
```

**201 Created:**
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

**200 OK:**
```json
{ "accountId": "…", "balance": 100.50 }
```

**400** — сумма не положительна.
**404** — счёт не найден.

### Посмотреть баланс

```http
GET /api/accounts/balance
X-User-Id: <uuid пользователя>
```

**200 OK:** `{ "accountId": "…", "balance": 100.50 }`
**404** — счёт не найден.

### Healthcheck

`GET /health` → `200` с JSON проверки Postgres.

### Swagger

`http://localhost:5001/swagger`

---

## 📡 API OrdersService

Базовый URL: `http://localhost:5002`.

### Создать заказ

```http
POST /orders
X-User-Id: <uuid пользователя>
Content-Type: application/json

{ "amount": 30, "description": "Новогодний подарок" }
```

**201 Created:**
```json
{
  "id": "…",
  "userId": "…",
  "amount": 30,
  "description": "Новогодний подарок",
  "status": "NEW",
  "createdAt": "2026-12-20T…",
  "updatedAt": "2026-12-20T…"
}
```

### Список заказов

```http
GET /orders?limit=20&offset=0
X-User-Id: <uuid пользователя>
```

**200 OK** — массив `OrderResponse`. Фильтр по пользователю (из `X-User-Id`).

### Статус заказа

```http
GET /orders/{id}
X-User-Id: <uuid пользователя>
```

**200 OK** — `OrderResponse` с актуальным `status`.
**404** — заказ не найден.

### Healthcheck

`GET /health` → `{"status":"ok"}`.

### Swagger

`http://localhost:5002/swagger`

---

## 📨 Контракт сообщений

### `orders.payment.requested` (Orders → Payments)

* Exchange: `payments` (topic, durable)
* Routing key: `orders.payment.requested`
* Queue: `orders.payment.requested` (durable)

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

* Exchange: `payments` (topic, durable)
* Routing key: `payments.payment.processed`
* Queue: `payments.payment.processed` (durable)

```json
{
  "messageId": "…",
  "orderId":   "bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb",
  "result":    "Success" | "Failed",
  "reason":    "Insufficient funds" | "Account not found" | null,
  "occurredAt": "2026-12-20T12:00:05Z"
}
```

Поля — **camelCase** (JsonNamingPolicy.CamelCase в обоих сервисах).
`messageId` генерирует отправитель.

---

## 🚀 Запуск

### Инфраструктура + оба API в Docker

```bash
docker compose up -d --build
docker compose ps
```

Ожидаем 5 контейнеров в статусе `healthy`/`running`:
`kpo-payments_db`, `kpo-orders_db`, `kpo-rabbitmq`, `kpo-payments_api`, `kpo-orders_api`.

Миграции применяются автоматически при старте API
(`db.Database.MigrateAsync()` в `Program.cs`).

### Локальный запуск API (для отладки)

```bash
# Инфраструктура
docker compose up -d postgres-payments postgres-orders rabbitmq

# Payments
cd PaymentsService
dotnet run --project PaymentsService.Api

# Orders
cd OrdersService
dotnet run --project OrdersService.Api
```

### Полный сброс БД

```bash
docker compose down -v
docker compose up -d --build
```

> ⚠️ `-v` удаляет тома обоих Postgres — все данные пропадут.

---

## 🗄️ Базы данных

Два изолированных инстанса PostgreSQL 18 (database-per-service).

### `payments_db` — порт 5432

⚠️ **PascalCase в кавычках** — EF создал колонки без naming convention:

```bash
docker exec -it kpo-payments_db psql -U postgres -d payments_db -c "
SELECT \"UserId\", \"Balance\" FROM accounts;
SELECT \"OrderId\", \"Result\", \"FailureReason\" FROM processed_payments;
SELECT \"MessageId\", \"Type\" FROM inbox_messages;
SELECT \"Type\", \"ProcessedAt\" FROM outbox_messages;
"
```

| Таблица | Назначение |
|---|---|
| `accounts` | Счета пользователей (unique `UserId`, `Balance`) |
| `balance_transactions` | Ledger — все движения средств |
| `processed_payments` | Факт обработки оплаты (unique `OrderId`) |
| `inbox_messages` | Дедупликация входящих (PK `MessageId`) |
| `outbox_messages` | Исходящие сообщения для публикации |

Строка подключения:
`Host=localhost;Port=5432;Database=payments_db;Username=postgres;Password=postgres`

### `orders_db` — порт 5433

⚠️ **snake_case** — используется `EFCore.NamingConventions`:

```bash
docker exec -it kpo-orders_db psql -U postgres -d orders_db -c "
SELECT id, status, amount FROM orders;
SELECT message_id, type, published_at FROM outbox;
"
```

| Таблица | Назначение |
|---|---|
| `orders` | Заказы (`id`, `user_id`, `amount`, `description`, `status`, `created_at`, `updated_at`) |
| `outbox` | Исходящие сообщения для публикации |

Строка подключения:
`Host=localhost;Port=5433;Database=orders_db;Username=postgres;Password=postgres`

---

## 🐰 RabbitMQ

* **AMQP Host:** `localhost:5672`
* **Management UI:** [http://localhost:15672](http://localhost:15672) (`guest` / `guest`)
* **Exchange:** `payments` (topic, durable)
* **Очереди:** `orders.payment.requested`, `payments.payment.processed` (обе durable)

Проверить состояние очередей:

```bash
curl -s -u guest:guest http://localhost:15672/api/queues/%2F | python3 -c "
import sys, json
for q in json.load(sys.stdin):
    print(f\"{q['name']:35} ready={q['messages_ready']:3} unack={q['messages_unacknowledged']:3} consumers={q['consumers']}\")
"
```

Ожидаем `consumers=1` на обеих очередях, `ready=0` в норме.

---

## 🧪 Тестирование

### E2E-скрипт

```bash
chmod +x test-e2e.sh
./test-e2e.sh
```

Скрипт проверяет:
1. Health обоих сервисов.
2. Consumer'ы подключены к RabbitMQ.
3. Create/Deposit/Balance Payments (включая 409, 400, 404).
4. E2E успех: заказ на 30 → `FINISHED`, баланс −30.
5. E2E недостаточно средств: заказ на 100000 → `CANCELLED`, баланс не изменился.
6. E2E нет счёта: заказ → `CANCELLED`.
7. Идемпотентность: дубликат сообщения с тем же `orderId` (новый `messageId`) → баланс не меняется.
8. CAS: два параллельных заказа по 100 при балансе 100 → баланс 0, один `Success` и один `Failed`.

Ожидаемый вывод: `=== RESULT: PASS=15 FAIL=0 ===`.

### Юнит-тесты

```bash
dotnet test PaymentsService/PaymentsService.Domain.Tests
dotnet test PaymentsService/PaymentsService.Application.Tests
```

### Ручной сценарий через curl

```bash
USER_ID=$(uuidgen)

# Payments
curl -s -X POST http://localhost:5001/api/accounts -H "X-User-Id: $USER_ID"
curl -s -X POST http://localhost:5001/api/accounts/deposit \
  -H "X-User-Id: $USER_ID" -H "Content-Type: application/json" -d '{ "amount": 100 }'

# Orders
ORDER=$(curl -s -X POST http://localhost:5002/orders \
  -H "X-User-Id: $USER_ID" -H "Content-Type: application/json" \
  -d '{ "amount": 30, "description": "test" }')
ORDER_ID=$(echo "$ORDER" | python3 -c "import sys,json; print(json.load(sys.stdin)['id'])")

sleep 5
curl -s http://localhost:5002/orders/$ORDER_ID -H "X-User-Id: $USER_ID"
# status: FINISHED
```

---

## 🛑 Управление

```bash
docker compose down          # остановить (данные сохранятся)
docker compose down -v       # остановить и удалить тома (полный сброс)
docker compose logs -f       # все логи
docker compose logs -f payments-api
docker compose logs -f orders-api
```

Очистить очереди RabbitMQ:

```bash
curl -u guest:guest -X DELETE http://localhost:15672/api/queues/%2F/orders.payment.requested/contents
curl -u guest:guest -X DELETE http://localhost:15672/api/queues/%2F/payments.payment.processed/contents
```

---

## 💡 Замечания

* При первом старте базы создаются через `POSTGRES_DB` образа `postgres:18`.
* Для `postgres:18` том монтируется в `/var/lib/postgresql` (не `/data`, как в 17.x).
* В Docker `ConnectionStrings__PaymentsDb` / `ConnectionStrings__Orders` и `RabbitMq__Host=rabbitmq` переопределяются через env.
* `payments_db` использует PascalCase-колонки (в кавычках), `orders_db` — snake_case. Это не ошибка: базы независимы, EF настроен по-разному в каждом сервисе. В `psql`-командах для `payments_db` — кавычки, для `orders_db` — без.
* `ApiGateway` (YARP) — в разработке. Клиентские запросы пока идут напрямую на `5001`/`5002`.