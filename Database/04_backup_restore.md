# Резервное копирование и восстановление базы данных

Документ описывает три сценария из задания: выгрузку базы в резервную копию
(`.bak`), восстановление из неё и экспорт/импорт **SQL-дампа** (текстовый скрипт
со схемой и данными). Всё относится к Microsoft SQL Server (LocalDB / Developer
Edition).

> Все команды ниже выполняются **в SSMS** (вкладка запроса, F5).
> `BACKUP`/`RESTORE` — это обычные T-SQL-команды, `sqlcmd` для них не нужен.
> Если `sqlcmd` установлен, те же команды можно выполнить и из командной строки.

---

## 1. Резервная копия через `BACKUP DATABASE`

### Подготовка папки

```powershell
New-Item -ItemType Directory -Force C:\backups | Out-Null
```

Папка должна существовать: SQL Server не создаёт каталоги сам. Учётная запись
службы SQL Server должна иметь право записи в неё (для LocalDB это ваш
пользователь, поэтому `C:\backups` подходит).

### Создать резервную копию

```sql
BACKUP DATABASE ShopAnalytics
TO DISK = N'C:\backups\ShopAnalytics.bak'
WITH FORMAT, INIT, NAME = N'ShopAnalytics-Full';
```

- `FORMAT, INIT` — перезаписывает существующий файл бэкапа;
- `NAME` — имя набора резервной копии (видно при восстановлении).

Успех: в `Messages` — `BACKUP DATABASE successfully processed ...`.
Файл `C:\backups\ShopAnalytics.bak` должен появиться (несколько мегабайт,
в проверке был 3 891 712 байт).

### Посмотреть содержимое бэкапа (безопасно, ничего не меняет)

```sql
RESTORE FILELISTONLY FROM DISK = N'C:\backups\ShopAnalytics.bak';
```

В результате — две строки: логическое имя данных (`ShopAnalytics`) и журнала
(`ShopAnalytics_log`). Эти имена нужны для `MOVE` при восстановлении.

### Восстановить из бэкапа

**Правильный способ — в отдельную копию БД**, чтобы не затронуть рабочую базу:

```sql
RESTORE DATABASE ShopAnalytics_copy
FROM DISK = N'C:\backups\ShopAnalytics.bak'
WITH
    MOVE N'ShopAnalytics'     TO N'C:\backups\ShopAnalytics_copy.mdf',
    MOVE N'ShopAnalytics_log' TO N'C:\backups\ShopAnalytics_copy_log.ldf',
    RECOVERY;
```

`MOVE` обязателен, когда физические файлы бэкапа нельзя положить поверх
существующих (иначе ошибка «The file ... is already in use» / конфликт имён).

Проверка результата и уборка:

```sql
USE ShopAnalytics_copy;
SELECT COUNT(*) AS Products FROM dbo.Products;   -- 20

USE master;
DROP DATABASE ShopAnalytics_copy;
```

Восстановление **поверх рабочей базы** (`WITH REPLACE`) допустимо только когда
в ней нет активных подключений (закройте окна SSMS и приложение):

```sql
ALTER DATABASE ShopAnalytics SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
RESTORE DATABASE ShopAnalytics
FROM DISK = N'C:\backups\ShopAnalytics.bak'
WITH REPLACE, RECOVERY;
ALTER DATABASE ShopAnalytics SET MULTI_USER;
```

---

## 2. Экспорт и импорт SQL-дампа

SQL-дамп — это текстовый `.sql` файл со схемой и данными. Он удобен тем, что
его можно положить в git и применить на любой машине.

### Вариант A. В SSMS (графический интерфейс)

**Экспорт:**

1. В Object Explorer щёлкнуть правой кнопкой по БД `ShopAnalytics`.
2. **Tasks → Generate Scripts…**
3. Выбрать **Select specific database objects** → отметить все шесть таблиц
   (или **Script entire database and all database objects**).
4. Далее → **Advanced** → найти параметр
   **Types of data to script** и поставить **Schema and data**.
5. Указать **File name** → `C:\backups\ShopAnalytics_dump.sql` → Next → Finish.

**Импорт:**

1. Создать пустую БД (или использовать существующую).
2. `File → Open → File…` → выбрать `ShopAnalytics_dump.sql` → **F5**.

### Вариант B. Готовый дамп в репозитории

В этом каталоге уже лежит дамп схемы и данных, разбитый на два файла:

- `01_schema.sql` — схема (таблицы, ключи, индексы);
- `02_seed.sql` — данные.

Применить их — и есть импорт дампа:

```bat
dotnet run --project Database\DbCheck
```

или в SSMS: открыть `01_schema.sql` → F5, затем `02_seed.sql` → F5.

### Вариант C. sqlcmd / bcp (если установлены)

```bat
:: импорт дампа целиком
sqlcmd -S (localdb)\MSSQLLocalDB -E -i C:\backups\ShopAnalytics_dump.sql
```

`bcp` (утилита массового копирования) в стандартной поставке вместе с LocalDB
**не устанавливается**. Если её нет, используйте варианты A и B — они полностью
покрывают требование задания.

---

## 3. Что показать на скриншотах

| Пункт задания | Что снять |
|---|---|
| Бэкап | `Messages` после `BACKUP DATABASE` (successfully processed) и файл `.bak` в `C:\backups` |
| Восстановление | `RESTORE FILELISTONLY` (две строки) и `Messages` после `RESTORE DATABASE ... WITH MOVE` |
| SQL-дамп | окно `Generate Scripts` с параметром `Schema and data` и готовый `.sql` файл |

---

## 4. Примечания

- LocalDB подключается по имени `(localdb)\MSSQLLocalDB`, проверка доступности:
  `sqllocaldb info`.
- Бэкап через `BACKUP DATABASE` не поддерживается в **Azure SQL Database**
  (там используется механизм автоматических бэкапов); для локального SQL Server
  и LocalDB он работает.
- Режим восстановления LocalDB — `SIMPLE`. Для полного бэкапа этого достаточно;
  журнальные бэкапы (`BACKUP LOG`) в `SIMPLE` недоступны и заданием не требуются.
