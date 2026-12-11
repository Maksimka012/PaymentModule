-- phpMyAdmin SQL Dump
-- version 5.2.3
-- https://www.phpmyadmin.net/
--
-- Хост: MySQL-8.0:3306
-- Время создания: Дек 12 2026 г., 00:42
-- Версия сервера: 8.0.43
-- Версия PHP: 8.2.29

SET SQL_MODE = "NO_AUTO_VALUE_ON_ZERO";
START TRANSACTION;
SET time_zone = "+00:00";


/*!40101 SET @OLD_CHARACTER_SET_CLIENT=@@CHARACTER_SET_CLIENT */;
/*!40101 SET @OLD_CHARACTER_SET_RESULTS=@@CHARACTER_SET_RESULTS */;
/*!40101 SET @OLD_COLLATION_CONNECTION=@@COLLATION_CONNECTION */;
/*!40101 SET NAMES utf8mb4 */;

--
-- База данных: `dormitory_payments_db`
--

-- --------------------------------------------------------

--
-- Структура таблицы `charges`
--

CREATE TABLE `charges` (
  `id` bigint UNSIGNED NOT NULL,
  `resident_id` int UNSIGNED NOT NULL,
  `tariff_id` int UNSIGNED NOT NULL,
  `period_start` date NOT NULL COMMENT 'Начало периода (1-е число месяца или дата заезда)',
  `period_end` date NOT NULL COMMENT 'Конец периода (конец месяца или дата выезда)',
  `days_count` smallint UNSIGNED DEFAULT NULL COMMENT 'Кол-во суток (для заочников)',
  `rent_amount` decimal(10,2) NOT NULL DEFAULT '0.00',
  `utilities_amount` decimal(10,2) NOT NULL DEFAULT '0.00',
  `due_date` date NOT NULL COMMENT 'Срок оплаты',
  `created_by_user_id` varchar(64) CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci DEFAULT NULL COMMENT 'id_user сотрудника, сформировавшего начисление',
  `created_at` timestamp NULL DEFAULT CURRENT_TIMESTAMP
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- --------------------------------------------------------

--
-- Структура таблицы `payments`
--

CREATE TABLE `payments` (
  `id` bigint UNSIGNED NOT NULL,
  `resident_id` int UNSIGNED NOT NULL,
  `charge_id` bigint UNSIGNED DEFAULT NULL COMMENT 'Необязательная привязка к конкретному начислению',
  `amount` decimal(10,2) NOT NULL,
  `service_recipient` varchar(255) CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci DEFAULT NULL COMMENT 'Графа Получатель услуги (ФИО студента)',
  `payment_purpose` varchar(300) CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci DEFAULT NULL COMMENT 'Назначение: Плата за общежитие за ФИО, группа...',
  `receipt_number` varchar(100) CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci DEFAULT NULL,
  `receipt_url` varchar(500) CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci DEFAULT NULL COMMENT 'Ссылка на фото/PDF чека',
  `is_verified` tinyint(1) NOT NULL DEFAULT '0' COMMENT '1 — чек проверен бухгалтерией',
  `verified_by_user_id` varchar(64) CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci DEFAULT NULL COMMENT 'id_user сотрудника, проверившего чек',
  `created_at` timestamp NULL DEFAULT CURRENT_TIMESTAMP COMMENT 'Дата и время регистрации оплаты'
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- --------------------------------------------------------

--
-- Структура таблицы `residents`
--

CREATE TABLE `residents` (
  `id` int UNSIGNED NOT NULL,
  `tariff_id` int UNSIGNED NOT NULL COMMENT 'Текущая категория/тариф жильца',
  `benefit_doc` varchar(255) CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci DEFAULT NULL COMMENT 'Документ-основание льготы или приказ на старосту',
  `synced_at` datetime DEFAULT NULL COMMENT 'Дата последней синхронизации с внешним API',
  `created_at` timestamp NULL DEFAULT CURRENT_TIMESTAMP
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- --------------------------------------------------------

--
-- Структура таблицы `roles`
--

CREATE TABLE `roles` (
  `id` int UNSIGNED NOT NULL,
  `code` varchar(30) CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci NOT NULL COMMENT 'Системный код роли',
  `name` varchar(100) CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci NOT NULL COMMENT 'Название роли',
  `description` varchar(255) CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci DEFAULT NULL
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

--
-- Дамп данных таблицы `roles`
--

INSERT INTO `roles` (`id`, `code`, `name`, `description`) VALUES
(1, 'admin', 'Администратор', 'Полный доступ, управление пользователями и синхронизация с Общей БД'),
(3, 'accountant', 'Бухгалтер', 'Ведение жильцов, выставление начислений, подтверждение оплат и финансовые отчеты'),
(5, 'student', 'Студент', 'Личный кабинет: просмотр своих начислений, долга и загрузка чеков');

-- --------------------------------------------------------

--
-- Структура таблицы `tariffs`
--

CREATE TABLE `tariffs` (
  `id` int UNSIGNED NOT NULL,
  `resident_type` enum('full_time','part_time','external') CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci NOT NULL COMMENT 'Очник / Заочник / Не студент',
  `category_name` varchar(255) CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci NOT NULL,
  `billing_unit` enum('month','day') CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci NOT NULL DEFAULT 'month',
  `rent_amount` decimal(10,2) NOT NULL DEFAULT '0.00' COMMENT 'Плата за наём / базовый тариф, руб.',
  `utilities_amount` decimal(10,2) NOT NULL DEFAULT '0.00' COMMENT 'Плата за коммун. услуги, руб.',
  `valid_from` date NOT NULL,
  `valid_to` date DEFAULT NULL,
  `note` varchar(255) CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci DEFAULT NULL
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

--
-- Дамп данных таблицы `tariffs`
--

INSERT INTO `tariffs` (`id`, `resident_type`, `category_name`, `billing_unit`, `rent_amount`, `utilities_amount`, `valid_from`, `valid_to`, `note`) VALUES
(1, 'full_time', 'Без категории', 'month', 13.45, 1634.67, '2026-09-01', NULL, NULL),
(2, 'full_time', 'Маломобильные лица (комнаты №102, №121)', 'month', 13.45, 2328.66, '2026-09-01', NULL, 'Только комнаты 102 и 121'),
(3, 'full_time', 'Дети-сироты; дети, оставшиеся без попечения родителей; лица из их числа', 'month', 0.00, 0.00, '2026-09-01', NULL, 'Проживают бесплатно'),
(4, 'full_time', 'Лица, потерявшие в период обучения обоих родителей или единственного родителя', 'month', 0.00, 0.00, '2026-09-01', NULL, 'Проживают бесплатно'),
(5, 'full_time', 'Старосты этажей в общежитии авиатехникума', 'month', 0.00, 0.00, '2026-09-01', NULL, 'Проживают бесплатно'),
(6, 'full_time', 'Участники или дети лиц, принимающих/принимавших участие в СВО', 'month', 0.00, 1144.27, '2026-09-01', NULL, NULL),
(7, 'full_time', 'Лица, подвергшиеся воздействию радиации на ЧАЭС и иных радиационных катастроф', 'month', 0.00, 817.34, '2026-09-01', NULL, NULL),
(8, 'full_time', 'Дети-инвалиды; инвалиды 1 и 2 групп; инвалиды с детства', 'month', 0.00, 817.34, '2026-09-01', NULL, NULL),
(9, 'full_time', 'Инвалиды вследствие военной травмы/заболевания; ветераны боевых действий', 'month', 0.00, 817.34, '2026-09-01', NULL, NULL),
(10, 'full_time', 'Лица, проходившие не менее 3-х лет военную службу по контракту', 'month', 0.00, 817.34, '2026-09-01', NULL, NULL),
(11, 'full_time', 'Получающие государственную социальную помощь', 'month', 0.00, 1144.27, '2026-09-01', NULL, NULL),
(12, 'part_time', 'Студенты заочного обучения', 'day', 300.79, 0.00, '2026-05-01', NULL, 'Расчет за фактическое количество суток'),
(13, 'external', 'Не являющиеся студентами (с 01.07.2026)', 'month', 4550.47, 0.00, '2026-07-01', NULL, NULL);

-- --------------------------------------------------------

--
-- Структура таблицы `users`
--

CREATE TABLE `users` (
  `id_user` varchar(64) CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci NOT NULL COMMENT 'ID пользователя из внешней БД/API (напр. stud_12, empl_4)',
  `role_id` int UNSIGNED NOT NULL,
  `resident_id` int UNSIGNED DEFAULT NULL COMMENT 'Заполнено только для роли student (связь с карточкой жильца)',
  `is_active` tinyint(1) NOT NULL DEFAULT '1',
  `created_at` timestamp NULL DEFAULT CURRENT_TIMESTAMP
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- --------------------------------------------------------

--
-- Дублирующая структура для представления `v_resident_balances`
-- (См. Ниже фактическое представление)
--
CREATE TABLE `v_resident_balances` (
`resident_id` int unsigned
,`id_user` varchar(64)
,`tariff_id` int unsigned
,`category_name` varchar(255)
,`total_charged` decimal(33,2)
,`total_paid_verified` decimal(32,2)
,`balance` decimal(34,2)
);

--
-- Индексы сохранённых таблиц
--

--
-- Индексы таблицы `charges`
--
ALTER TABLE `charges`
  ADD PRIMARY KEY (`id`),
  ADD KEY `idx_charges_resident` (`resident_id`),
  ADD KEY `idx_charges_tariff` (`tariff_id`),
  ADD KEY `idx_charges_created_by` (`created_by_user_id`);

--
-- Индексы таблицы `payments`
--
ALTER TABLE `payments`
  ADD PRIMARY KEY (`id`),
  ADD KEY `idx_payments_resident` (`resident_id`),
  ADD KEY `idx_payments_charge` (`charge_id`),
  ADD KEY `idx_payments_verified_by` (`verified_by_user_id`);

--
-- Индексы таблицы `residents`
--
ALTER TABLE `residents`
  ADD PRIMARY KEY (`id`),
  ADD KEY `idx_residents_tariff` (`tariff_id`);

--
-- Индексы таблицы `roles`
--
ALTER TABLE `roles`
  ADD PRIMARY KEY (`id`),
  ADD UNIQUE KEY `uq_roles_code` (`code`);

--
-- Индексы таблицы `tariffs`
--
ALTER TABLE `tariffs`
  ADD PRIMARY KEY (`id`);

--
-- Индексы таблицы `users`
--
ALTER TABLE `users`
  ADD PRIMARY KEY (`id_user`),
  ADD UNIQUE KEY `uq_users_resident` (`resident_id`),
  ADD KEY `idx_users_role` (`role_id`);

--
-- AUTO_INCREMENT для сохранённых таблиц
--

--
-- AUTO_INCREMENT для таблицы `charges`
--
ALTER TABLE `charges`
  MODIFY `id` bigint UNSIGNED NOT NULL AUTO_INCREMENT;

--
-- AUTO_INCREMENT для таблицы `payments`
--
ALTER TABLE `payments`
  MODIFY `id` bigint UNSIGNED NOT NULL AUTO_INCREMENT;

--
-- AUTO_INCREMENT для таблицы `residents`
--
ALTER TABLE `residents`
  MODIFY `id` int UNSIGNED NOT NULL AUTO_INCREMENT;

--
-- AUTO_INCREMENT для таблицы `roles`
--
ALTER TABLE `roles`
  MODIFY `id` int UNSIGNED NOT NULL AUTO_INCREMENT, AUTO_INCREMENT=6;

--
-- AUTO_INCREMENT для таблицы `tariffs`
--
ALTER TABLE `tariffs`
  MODIFY `id` int UNSIGNED NOT NULL AUTO_INCREMENT, AUTO_INCREMENT=14;

-- --------------------------------------------------------

--
-- Структура для представления `v_resident_balances`
--
DROP TABLE IF EXISTS `v_resident_balances`;

CREATE ALGORITHM=UNDEFINED DEFINER=`root`@`%` SQL SECURITY DEFINER VIEW `v_resident_balances`  AS SELECT `r`.`id` AS `resident_id`, `u`.`id_user` AS `id_user`, `r`.`tariff_id` AS `tariff_id`, `t`.`category_name` AS `category_name`, coalesce(`ch`.`total_charged`,0.00) AS `total_charged`, coalesce(`pm`.`total_paid_verified`,0.00) AS `total_paid_verified`, (coalesce(`ch`.`total_charged`,0.00) - coalesce(`pm`.`total_paid_verified`,0.00)) AS `balance` FROM ((((`residents` `r` left join `users` `u` on((`u`.`resident_id` = `r`.`id`))) join `tariffs` `t` on((`t`.`id` = `r`.`tariff_id`))) left join (select `charges`.`resident_id` AS `resident_id`,sum((`charges`.`rent_amount` + `charges`.`utilities_amount`)) AS `total_charged` from `charges` group by `charges`.`resident_id`) `ch` on((`ch`.`resident_id` = `r`.`id`))) left join (select `payments`.`resident_id` AS `resident_id`,sum(`payments`.`amount`) AS `total_paid_verified` from `payments` where (`payments`.`is_verified` = 1) group by `payments`.`resident_id`) `pm` on((`pm`.`resident_id` = `r`.`id`))) ;

--
-- Ограничения внешнего ключа сохраненных таблиц
--

--
-- Ограничения внешнего ключа таблицы `charges`
--
ALTER TABLE `charges`
  ADD CONSTRAINT `fk_charges_created_by` FOREIGN KEY (`created_by_user_id`) REFERENCES `users` (`id_user`) ON DELETE SET NULL ON UPDATE CASCADE,
  ADD CONSTRAINT `fk_charges_resident` FOREIGN KEY (`resident_id`) REFERENCES `residents` (`id`) ON DELETE RESTRICT ON UPDATE CASCADE,
  ADD CONSTRAINT `fk_charges_tariff` FOREIGN KEY (`tariff_id`) REFERENCES `tariffs` (`id`) ON DELETE RESTRICT ON UPDATE CASCADE;

--
-- Ограничения внешнего ключа таблицы `payments`
--
ALTER TABLE `payments`
  ADD CONSTRAINT `fk_payments_charge` FOREIGN KEY (`charge_id`) REFERENCES `charges` (`id`) ON DELETE SET NULL ON UPDATE CASCADE,
  ADD CONSTRAINT `fk_payments_resident` FOREIGN KEY (`resident_id`) REFERENCES `residents` (`id`) ON DELETE RESTRICT ON UPDATE CASCADE,
  ADD CONSTRAINT `fk_payments_verified_by` FOREIGN KEY (`verified_by_user_id`) REFERENCES `users` (`id_user`) ON DELETE SET NULL ON UPDATE CASCADE;

--
-- Ограничения внешнего ключа таблицы `residents`
--
ALTER TABLE `residents`
  ADD CONSTRAINT `fk_residents_tariff` FOREIGN KEY (`tariff_id`) REFERENCES `tariffs` (`id`) ON DELETE RESTRICT ON UPDATE CASCADE;

--
-- Ограничения внешнего ключа таблицы `users`
--
ALTER TABLE `users`
  ADD CONSTRAINT `fk_users_resident` FOREIGN KEY (`resident_id`) REFERENCES `residents` (`id`) ON DELETE SET NULL ON UPDATE CASCADE,
  ADD CONSTRAINT `fk_users_role` FOREIGN KEY (`role_id`) REFERENCES `roles` (`id`) ON DELETE RESTRICT ON UPDATE CASCADE;
COMMIT;

/*!40101 SET CHARACTER_SET_CLIENT=@OLD_CHARACTER_SET_CLIENT */;
/*!40101 SET CHARACTER_SET_RESULTS=@OLD_CHARACTER_SET_RESULTS */;
/*!40101 SET COLLATION_CONNECTION=@OLD_COLLATION_CONNECTION */;
