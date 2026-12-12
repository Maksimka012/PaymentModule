# Документация REST API — Модуль учета оплаты общежития

- **Базовый URL:** `https://localhost:<port>`
- **Swagger UI (интерактивная документация):** `/swagger`
- **Спецификация OpenAPI JSON:** `/swagger/v1/swagger.json`
- **Формат обмена:** `application/json`, кодировка `UTF-8`

## 1. Сводная таблица конечных точек

| Раздел | Метод | Конечная точка | Назначение | Коды ответа |
| :--- | :--- | :--- | :--- | :--- |
| Health | `GET` | `/api/health/db` | Проверка соединения с MySQL (`roles`, `tariffs`, `residents`) | `200` |
| Roles | `GET` | `/api/roles` | Список 3 ролей доступа (`admin`, `accountant`, `student`) | `200` |
| Roles | `GET` | `/api/roles/{id}` | Получить роль по ID (`1`, `3`, `5`) | `200`, `404` |
| Tariffs | `GET` | `/api/tariffs` | Все тарифы (+ вычисляемые `totalAmount` и `isFree`) | `200` |
| Tariffs | `GET` | `/api/tariffs/{id}` | Получить тариф по ID | `200`, `404` |
| Tariffs | `POST` | `/api/tariffs` | Создать новый тариф (Администратор) | `201`, `400` |
| Tariffs | `PUT` | `/api/tariffs/{id}` | Обновить тариф | `204`, `404` |
| Tariffs | `DELETE` | `/api/tariffs/{id}` | Удалить тариф (если не используется) | `204`, `404`, `409` |
| Users | `GET` | `/api/users` | Все пользователи модуля (привязанные по внешнему `id_user`) | `200` |
| Users | `GET` | `/api/users/{idUser}` | Найти пользователя по внешнему ID (`stud_12`, `empl_4`) | `200`, `404` |
| Users | `POST` | `/api/users` | Привязать пользователя из внешнего API к роли и жильцу | `201`, `409` |
| Users | `PUT` | `/api/users/{idUser}` | Изменить роль, активность или `residentId` | `204`, `404` |
| Users | `DELETE` | `/api/users/{idUser}` | Удалить пользователя из модуля | `204`, `404` |
| Residents | `GET` | `/api/residents` | Все финансовые карточки жильцов с текущим тарифом | `200` |
| Residents | `GET` | `/api/residents/{id}` | Карточка жильца по ID | `200`, `404` |
| Residents | `GET` | `/api/residents/{id}/balance` | Баланс жильца из `v_resident_balances` | `200`, `404` |
| Residents | `GET` | `/api/residents/debtors` | Список всех должников (`balance > 0`) | `200` |
| Residents | `POST` | `/api/residents` | Создать карточку жильца | `201` |
| Residents | `PUT` | `/api/residents/{id}` | Изменить тариф или льготный документ жильца | `204`, `404` |
| Residents | `DELETE` | `/api/residents/{id}` | Удалить карточку жильца (если нет начислений/платежей) | `204`, `404`, `409` |
| Charges | `GET` | `/api/charges` | Все начисления (+ вычисляемый `totalAmount`) | `200` |
| Charges | `GET` | `/api/charges/resident/{residentId}` | История начислений жильца | `200` |
| Charges | `POST` | `/api/charges` | Выставить счет (поддерживает 2+ счетов в месяц с пропорциональным расчетом по дням) | `201`, `400`, `404`, `409` |
| Charges | `DELETE` | `/api/charges/{id}` | Удалить ошибочное начисление | `204`, `404` |
| Payments | `GET` | `/api/payments` | Все платежи и чеки | `200` |
| Payments | `GET` | `/api/payments/resident/{residentId}` | Платежи конкретного жильца | `200` |
| Payments | `GET` | `/api/payments/unverified` | Очередь непроверенных чеков для бухгалтера | `200` |
| Payments | `POST` | `/api/payments` | Загрузить чек об оплате (`isVerified = false`) | `201`, `400` |
| Payments | `PATCH` | `/api/payments/{id}/verify` | Подтвердить/отклонить чек (Бухгалтер) | `200`, `404` |
| Payments | `DELETE` | `/api/payments/{id}` | Удалить платеж | `204`, `404` |

## 2. Пример сценария: 2 счета за один месяц (полмесяца по льготе + полмесяца без)

### Запрос 1 — с 1 по 15 ноября по льготе СВО (`tariffId = 6`)
```json
POST /api/charges
{
  "residentId": 1,
  "tariffId": 6,
  "periodStart": "2026-11-01",
  "periodEnd": "2026-11-15",
  "dueDate": "2026-11-25",
  "createdByUserId": "empl_4"
}
```
Ответ `201 Created`: `daysCount = 15`, `rentAmount = 0.00`, `utilitiesAmount = 572.14`, `totalAmount = 572.14`.

### Запрос 2 — с 16 по 30 ноября без льготы (`tariffId = 1`)
```json
POST /api/charges
{
  "residentId": 1,
  "tariffId": 1,
  "periodStart": "2026-11-16",
  "periodEnd": "2026-11-30",
  "dueDate": "2026-11-25",
  "createdByUserId": "empl_4"
}
```
Ответ `201 Created`: `daysCount = 15`, `rentAmount = 6.73`, `utilitiesAmount = 817.34`, `totalAmount = 824.07`.

При попытке выставить счет на пересекающиеся даты (например, `2026-11-10..2026-11-20`) API вернет `409 Conflict`.
