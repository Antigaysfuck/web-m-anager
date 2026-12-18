<div align="center">

# Warehouse Manager

### Система управления складом на C# и ASP.NET Core

Учёт товаров, складов и остатков, складские операции (приход, расход, перемещение, инвентаризация),
аналитика дефицита и наглядная веб-панель — всё в одном решении на .NET 11.

![.NET](https://img.shields.io/badge/.NET-11.0-512BD4?logo=dotnet&logoColor=white)
![ASP.NET Core](https://img.shields.io/badge/ASP.NET%20Core-11.0-512BD4)
![EF Core](https://img.shields.io/badge/EF%20Core-11.0%20%2B%20SQLite-003B57?logo=sqlite&logoColor=white)
![xUnit](https://img.shields.io/badge/tests-xUnit%2031%20passed-brightgreen)
![License](https://img.shields.io/badge/license-MIT-green)
![PRs Welcome](https://img.shields.io/badge/PRs-welcome-brightgreen)

[![CI](https://github.com/Antigaysfuck/web-m-anager/actions/workflows/ci.yml/badge.svg)](https://github.com/Antigaysfuck/web-m-anager/actions/workflows/ci.yml)

</div>

---

## Содержание

- [О проекте](#о-проекте)
- [Возможности](#возможности)
- [Архитектура](#архитектура)
- [Структура репозитория](#структура-репозитория)
- [Стек технологий](#стек-технологий)
- [Быстрый старт](#быстрый-старт)
- [Демонстрационные данные](#демонстрационные-данные)
- [REST API](#rest-api)
- [Бизнес-правила](#бизнес-правила)
- [Примеры запросов](#примеры-запросов)
- [Тестирование](#тестирование)
- [CI/CD](#cicd)
- [Публикация на GitHub](#публикация-на-github)
- [Лицензия](#лицензия)

---

## О проекте

**Warehouse Manager** — учебно-практический проект, демонстрирующий полноценный бэкенд и интерфейс
для управления складом:

- **REST API** на ASP.NET Core с документированием в Swagger (все описания на русском языке);
- **веб-панель** с тёмной темой: ключевые показатели, остатки, номенклатура, склады, операции и отчёт о дефиците;
- **чистая слоистая архитектура**: домен и бизнес-логика не зависят от базы данных и веб-фреймворка;
- **31 юнит-тест** на xUnit, покрывающий бизнес-правила складских операций;
- **готовность к публикации**: GitHub Actions CI, Dockerfile, `.editorconfig`, `.gitignore`, лицензия MIT.

При первом запуске база данных SQLite создаётся автоматически и наполняется демонстрационными данными
(2 склада, 8 товаров, 25 операций в журнале).

## Возможности

| Блок | Что умеет |
| --- | --- |
| **Товары** | CRUD, поиск по наименованию и артикулу без учёта регистра (включая кириллицу), фильтр по категории, пагинация, список категорий |
| **Склады** | CRUD, учёт вместимости и загрузки склада, запрет уменьшения вместимости ниже текущего остатка |
| **Остатки** | Просмотр остатков по складам, фильтр «ниже минимума», подсветка дефицитных позиций |
| **Операции** | Приход, расход (отгрузка), перемещение между складами, корректировка по итогам инвентаризации |
| **Журнал** | Полная история операций с фильтрами по товару, складу и типу; для перемещения создаются две записи (списание и зачисление) |
| **Отчёты** | Сводка (стоимость запасов, количество единиц, разбивка по категориям и складам), список товаров ниже минимального запаса |
| **Ошибки** | Единый формат [ProblemDetails (RFC 9457)](https://www.rfc-editor.org/rfc/rfc9457) с сообщениями на русском языке |
| **Веб-панель** | Одностраничный интерфейс без сборщиков и зависимостей: `/` |

## Архитектура

```mermaid
flowchart LR
    UI["Веб-панель<br/>wwwroot/index.html"] --> API
    SW["Swagger UI<br/>/swagger"] --> API
    API["<b>WarehouseManager.Api</b><br/>контроллеры · ProblemDetails · Swagger"]
    API --> CORE["<b>WarehouseManager.Core</b><br/>сервисы · DTO · бизнес-правила<br/>сущности · абстракция IWarehouseDbContext"]
    CORE --> INFRA["<b>WarehouseManager.Infrastructure</b><br/>EF Core · SQLite · DbSeeder"]
    TESTS["<b>WarehouseManager.Tests</b><br/>xUnit · EF InMemory"] --> CORE
    TESTS --> INFRA
```

| Слой | Проект | Ответственность |
| --- | --- | --- |
| Ядро | `src/WarehouseManager.Core` | Сущности, DTO с валидацией, сервисы `ProductService`, `WarehouseService`, `InventoryService`, доменные исключения |
| Инфраструктура | `src/WarehouseManager.Infrastructure` | `WarehouseDbContext` (EF Core, SQLite), конфигурация модели, `DbSeeder`, DI-расширение |
| Представление | `src/WarehouseManager.Api` | REST-контроллеры, глобальный обработчик исключений, Swagger, статическая панель управления |
| Тесты | `tests/WarehouseManager.Tests` | Юнит-тесты сервисов на in-memory провайдере EF Core |

Зависимости направлены внутрь: `Api → Core ← Infrastructure`, при этом `Core` ничего не знает
о SQLite, ASP.NET Core и способе хранения данных — взаимодействие идёт через интерфейс `IWarehouseDbContext`.

## Структура репозитория

```text
Warehouse-Manager/
├── .github/
│   └── workflows/
│       └── ci.yml                    # GitHub Actions: сборка и тесты
├── src/
│   ├── WarehouseManager.Api/
│   │   ├── Controllers/              # Products, Warehouses, Stock, Reports
│   │   ├── Middleware/               # GlobalExceptionHandler → ProblemDetails
│   │   ├── Properties/               # launchSettings.json
│   │   ├── wwwroot/index.html        # Веб-панель управления складом
│   │   ├── Program.cs                # Точка входа, DI, Swagger
│   │   └── WarehouseManager.Api.http # Готовые HTTP-запросы для Visual Studio / VS Code
│   ├── WarehouseManager.Core/
│   │   ├── Abstractions/             # IWarehouseDbContext
│   │   ├── Dtos/                     # Запросы и ответы API
│   │   ├── Entities/                 # Product, Warehouse, StockItem, StockMovement
│   │   ├── Exceptions/               # NotFoundException, ConflictException, ValidationException
│   │   └── Services/                 # Бизнес-логика
│   └── WarehouseManager.Infrastructure/
│       ├── Persistence/              # WarehouseDbContext, DbSeeder
│       └── DependencyInjection.cs
├── tests/
│   └── WarehouseManager.Tests/
│       ├── Helpers/TestDb.cs         # Фабрика in-memory базы для тестов
│       └── Services/                 # 31 тест бизнес-логики
├── .dockerignore
├── .editorconfig
├── .gitignore
├── Dockerfile
├── LICENSE
├── README.md
└── WarehouseManager.sln
```

## Стек технологий

- **.NET 11**, современный **C#** (primary-конструкторы, коллекционные выражения, file-scoped namespaces)
- **ASP.NET Core 11** — контроллеры, ProblemDetails, Health Checks
- **Entity Framework Core 11** + **SQLite** — хранение данных, Fluent API, value-конвертеры
- **Swashbuckle.AspNetCore 11** — OpenAPI/Swagger с русскими описаниями из XML-документации
- **xUnit 2.9** — юнит-тестирование
- **Веб-панель** — чистые HTML/CSS/JS без внешних зависимостей
- **Docker** и **GitHub Actions** — доставка и CI

## Быстрый старт

### Вариант 1. Visual Studio

1. Откройте решение `WarehouseManager.sln` в Visual Studio 2026 (для сборки проектов под .NET 11 нужна эта версия).
2. Убедитесь, что запускаемым проектом выбран **WarehouseManager.Api**
   (в окне Solution Explorer он выделен жирным; при необходимости — правый клик → *Set as Startup Project*).
3. Нажмите **F5** (или Ctrl+F5).
4. Откроется веб-панель: <http://localhost:5179>, Swagger — <http://localhost:5179/swagger>.

### Вариант 2. .NET CLI

```bash
dotnet run --project src/WarehouseManager.Api
```

Затем откройте в браузере:

| Адрес | Назначение |
| --- | --- |
| <http://localhost:5179> | Веб-панель управления складом |
| <http://localhost:5179/swagger> | Swagger UI (документация и отладка API) |
| <http://localhost:5179/health> | Проверка состояния сервиса |

### Доступ с телефона (локальная сеть)

Чтобы открыть панель с телефона в той же Wi-Fi сети, запустите приложение с профилем `lan` — он слушает все интерфейсы (`0.0.0.0:5179`):

- **Visual Studio**: в выпадающем списке профилей запуска рядом с кнопкой ▶ выберите `lan` и нажмите ▶.
- **CLI**: `dotnet run --project src/WarehouseManager.Api --launch-profile lan`.

Затем на телефоне откройте `http://<IP-компьютера>:5179` (IP можно узнать командой `ipconfig`). При запросе брандмауэра Windows разрешите доступ.

### Вариант 3. Docker

```bash
docker build -t warehouse-manager .
docker run --rm -p 8080:8080 warehouse-manager
```

Панель и Swagger будут доступны на <http://localhost:8080> и <http://localhost:8080/swagger>.

### Настройка

| Параметр | Где задаётся | По умолчанию |
| --- | --- | --- |
| Строка подключения | `ConnectionStrings:Default` в `appsettings.json` или переменная `ConnectionStrings__Default` | `Data Source=warehouse.db` |
| Адрес и порт | `ASPNETCORE_URLS` | `http://localhost:5179` (из `launchSettings.json`) |

Чтобы сбросить базу к демонстрационному состоянию, удалите файл `warehouse.db` и перезапустите приложение.

## Демонстрационные данные

При первом запуске создаются два склада и восемь товаров:

| Артикул | Товар | Категория | Цена, ₽ | Мин. запас | Остатки |
| --- | --- | --- | ---: | ---: | --- |
| EL-1001 | Ноутбук ProBook 15 | Электроника | 74 990,00 | 5 | Главный — 12, Северный — 3 |
| EL-1002 | Монитор UltraView 27" | Электроника | 24 990,00 | 8 | Главный — 6 |
| EL-1003 | Клавиатура MechType RGB | Электроника | 4 990,00 | 15 | Главный — 40, Северный — 10 |
| OF-2001 | Кресло офисное ErgoComfort | Мебель | 12 900,00 | 4 | Главный — 7 |
| OF-2002 | Стол письменный «Дуб-120» | Мебель | 8 990,00 | 3 | Главный — 2 |
| ST-3001 | Бумага офисная А4, 500 листов | Канцелярия | 349,90 | 50 | Главный — 120, Северный — 30 |
| ST-3002 | Ручка шариковая синяя | Канцелярия | 39,50 | 100 | Главный — 100, Северный — 150 |
| ST-3003 | Кофе в зёрнах Arabica, 1 кг | Продукты | 1 290,00 | 15 | Главный — 8, Северный — 4 |

- **Склады:** «Главный склад» (Москва, вместимость 1000 ед.) и «Северный филиал» (Санкт-Петербург, вместимость 500 ед.).
- **Журнал:** 25 операций за последние три недели (приходы, отгрузки, перемещения).
- **Дефицит:** «Монитор UltraView 27"», «Стол письменный «Дуб-120»» и «Кофе в зёрнах Arabica» — ниже минимального запаса.

## REST API

Базовый адрес: `http://localhost:5179`. Все ответы — JSON в `camelCase`; перечисления сериализуются строками.

### Товары

| Метод | Маршрут | Описание |
| --- | --- | --- |
| `GET` | `/api/products?search=&category=&page=1&pageSize=20` | Список товаров с поиском, фильтром и пагинацией |
| `GET` | `/api/products/{id}` | Товар по идентификатору |
| `GET` | `/api/products/categories` | Список категорий |
| `POST` | `/api/products` | Создать товар |
| `PUT` | `/api/products/{id}` | Изменить товар |
| `DELETE` | `/api/products/{id}` | Удалить товар (если на складах нет остатков) |

### Склады

| Метод | Маршрут | Описание |
| --- | --- | --- |
| `GET` | `/api/warehouses` | Список складов с загрузкой |
| `GET` | `/api/warehouses/{id}` | Склад по идентификатору |
| `POST` | `/api/warehouses` | Создать склад |
| `PUT` | `/api/warehouses/{id}` | Изменить склад |
| `DELETE` | `/api/warehouses/{id}` | Удалить склад (если на нём нет остатков) |

### Остатки и операции

| Метод | Маршрут | Описание |
| --- | --- | --- |
| `GET` | `/api/stock?warehouseId=&search=&lowOnly=false` | Текущие остатки |
| `POST` | `/api/stock/receive` | Приход: `{ productId, warehouseId, quantity, comment }` |
| `POST` | `/api/stock/ship` | Расход: `{ productId, warehouseId, quantity, comment }` |
| `POST` | `/api/stock/transfer` | Перемещение: `{ productId, fromWarehouseId, toWarehouseId, quantity, comment }` |
| `POST` | `/api/stock/adjust` | Инвентаризация: `{ productId, warehouseId, newQuantity, comment }` |
| `GET` | `/api/stock/movements?productId=&warehouseId=&type=&take=50` | Журнал операций (сначала новые) |

Типы операций (`type`): `Incoming` (приход), `Outgoing` (расход), `TransferOut` / `TransferIn` (перемещение),
`Adjustment` (инвентаризация).

### Отчёты

| Метод | Маршрут | Описание |
| --- | --- | --- |
| `GET` | `/api/reports/summary` | Сводка: стоимость запасов, единицы, категории, склады |
| `GET` | `/api/reports/low-stock` | Товары с суммарным остатком ниже минимального запаса |

### Формат ошибок

Ошибки возвращаются в формате ProblemDetails:

```json
{
  "title": "Конфликт операции",
  "status": 409,
  "detail": "Недостаточно товара «Монитор UltraView 27\"» на складе «Главный склад». Доступно: 6 шт., запрошено: 999 шт",
  "instance": "/api/stock/ship",
  "traceId": "0HNQT9M9C0DFL:00000001"
}
```

| Код | Заголовок | Когда возникает |
| --- | --- | --- |
| `400` | Ошибка валидации | Нарушены атрибуты валидации DTO или бизнес-правило (например, перемещение на тот же склад) |
| `404` | Ресурс не найден | Товар, склад или иная сущность не существует |
| `409` | Конфликт операции | Дубль артикула, нехватка остатка, превышение вместимости, удаление сущности с остатками |
| `500` | Внутренняя ошибка сервера | Непредвиденная ошибка (подробности пишутся в лог) |

## Бизнес-правила

- Артикул товара уникален и нормализуется к верхнему регистру (`el-1001` → `EL-1001`).
- Товар нельзя удалить, пока на складах есть его положительные остатки; склад — пока на нём есть остатки.
- Расход и перемещение невозможны, если на складе-источнике недостаточно товара.
- Перемещение выполняется только между разными складами и создаёт две записи в журнале: списание и зачисление.
- Приход, перемещение и увеличение остатка при инвентаризации проверяют свободную вместимость склада
  (если вместимость задана). Превышение — `409 Conflict`.
- Вместимость склада нельзя уменьшить ниже текущего суммарного остатка.
- Инвентаризация устанавливает фактическое количество и фиксирует в журнале разницу (дельту); если остаток не изменился, запись не создаётся.
- Товар считается ниже минимального запаса, если его **суммарный остаток по всем складам** меньше `MinStock`.

## Примеры запросов

```bash
# Сводка по складу
curl http://localhost:5179/api/reports/summary

# Товары ниже минимального запаса
curl http://localhost:5179/api/reports/low-stock

# Приход 5 мониторов на главный склад
curl -X POST http://localhost:5179/api/stock/receive \
  -H "Content-Type: application/json" \
  -d '{"productId":2,"warehouseId":1,"quantity":5,"comment":"Поставка"}'

# Перемещение 3 ноутбуков в северный филиал
curl -X POST http://localhost:5179/api/stock/transfer \
  -H "Content-Type: application/json" \
  -d '{"productId":1,"fromWarehouseId":1,"toWarehouseId":2,"quantity":3,"comment":"Перевод"}'

# Отгрузка 2 ноутбуков (при нехватке вернётся 409 с пояснением)
curl -X POST http://localhost:5179/api/stock/ship \
  -H "Content-Type: application/json" \
  -d '{"productId":1,"warehouseId":1,"quantity":2,"comment":"Заказ № 1060"}'

# Журнал операций по товару
curl "http://localhost:5179/api/stock/movements?productId=1&take=10"
```

В Visual Studio или VS Code удобно использовать файл [`src/WarehouseManager.Api/WarehouseManager.Api.http`](src/WarehouseManager.Api/WarehouseManager.Api.http) — в нём собраны готовые запросы ко всем эндпоинтам.

## Тестирование

```bash
dotnet test
```

31 тест покрывает ключевые сценарии:

- `ProductServiceTests` — создание и нормализация артикула, дубли SKU, поиск по кириллице без учёта регистра, пагинация, категории, удаление товара с остатками;
- `WarehouseServiceTests` — CRUD, показатели загрузки, запрет уменьшения вместимости ниже остатка, удаление непустого склада;
- `InventoryServiceTests` — приход, расход, перемещение, инвентаризация, контроль вместимости и достаточности товара, отчёты о дефиците и сводка.

Тесты используют EF Core InMemory-провайдер и изолированную базу для каждого теста, поэтому не требуют внешних сервисов.

## CI/CD

Workflow [`.github/workflows/ci.yml`](.github/workflows/ci.yml) запускается на каждый push и pull request в `main`:

1. установка .NET SDK 11;
2. `dotnet restore`;
3. `dotnet build --configuration Release`;
4. `dotnet test --configuration Release`.

## Публикация на GitHub

```bash
git init
git add .
git commit -m "feat: система управления складом Warehouse Manager"
git branch -M main
git remote add origin https://github.com/Antigaysfuck/web-m-anager.git
git push -u origin main
```

После первого push:

1. В настройках репозитория (**Settings → Actions → General**) разрешите выполнение workflow, если они отключены.
2. Добавьте описание репозитория: `Система управления складом на C# и ASP.NET Core` и теги `csharp`, `aspnetcore`, `dotnet`, `warehouse`, `inventory`, `ef-core`, `sqlite`.

## Лицензия

Проект распространяется под лицензией [MIT](LICENSE).
