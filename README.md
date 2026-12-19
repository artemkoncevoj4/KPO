# Инфраструктура проекта (KPO)

Локальное окружение для разработки и тестирования, включающее **PostgreSQL 18** и **RabbitMQ**.
 > README требуется потом доделать
## 📋 Требования

* [Docker](https://docker.com)
* [Docker Compose](https://docker.com)
* Свободные порты:
  * `5432` — PostgreSQL для `PaymentsService`
  * `5433` — PostgreSQL для `OrdersService`
  * `5672` — RabbitMQ AMQP
  * `15672` — RabbitMQ Management UI
* Скрипт инициализации баз данных по пути `./scripts/init-databases.sh`

## 🚀 Быстрый запуск

```bash
   docker compose up -d
```

Проверить статус и состояние сервисов:
```bash
    docker compose ps
```

## 🛠 Параметры подключения

### PostgreSQL 18
Два изолированных инстанса — по одному на микросервис (принцип
database-per-service). Каждый сервис ходит только в свою базу и не знает
о базе соседа.

#### PostgreSQL для PaymentsService (`kpo-payments_db`)
* **Host:** `localhost`
* **Port:** `5432`
* **User:** `postgres`
* **Password:** `postgres`
* **Databases:** `payments_db`

#### PostgreSQL для OrdersService (`kpo-orders_db`)
* **Host:** `localhost`
* **Port:** `5433`
* **User:** `postgres`
* **Password:** `postgres`
* **Databases:** `orders_db`

### RabbitMQ (`kpo-rabbitmq`)
* **AMQP Host:** `localhost:5672`
* **Management UI:** [http://localhost:15672](http://localhost:15672)
* **User:** `guest`
* **Password:** `guest`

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
