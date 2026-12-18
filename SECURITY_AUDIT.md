# Отчёт по информационной безопасности (InfoSec Audit)

Этот документ подготовлен для специалистов службы информационной безопасности (ИБ) с целью быстрой, исчерпывающей и воспроизводимой проверки модификации `cwidfudt.dll` для **SOLIDWORKS 2018 CircuitWorks**.

---

## 1. Краткое резюме для службы ИБ

- **Цель изменения:** добавить поддержку кириллических кодировок (`Windows-1251`, `UTF-8`, `UTF-16 LE/BE`) в штатный парсер текстовых IDF-файлов (`.emn` / `.emp`) модуля SOLIDWORKS CircuitWorks 2018.
- **Объём изменения:** изменяется **1 файл** (`cwidfudt.dll`, ~34 КБ), в который добавляется **1 приватный статический метод** (~95 строк чистого C#) и заменяются **2 вызова** `new StreamReader(...)`.
- **Воспроизводимая сборка и прямое сравнение:** репозиторий содержит полный исходный код, а также эталонную пару `cwidfudt.dll.orig` и `cwidfudt.dll.patched` (SW 2018 SP5, `v26.5.0.66`) в [`binaries/sw2018_sp5_26.5.0.66/`](binaries/sw2018_sp5_26.5.0.66/) с контрольными суммами [`SHA256SUMS.txt`](binaries/sw2018_sp5_26.5.0.66/SHA256SUMS.txt). Служба ИБ может сразу сравнить их в декомпиляторе (ILSpy / dnSpy) и при желании пересобрать патч самостоятельно — получится побайтово идентичный файл.
- **Цифровая подпись:** оригинальная `cwidfudt.dll` (версия `26.5.0.66`) в штатной поставке SOLIDWORKS 2018 **не имеет** Authenticode-подписи (`Status: NotSigned`) и **не имеет** строгого имени (StrongName).

---

## 2. Анализ поверхности атаки и используемых API

Единственный код, попадающий внутрь `cwidfudt.dll`, находится в файле [`src/IdfEncodingHelper.cs`](src/IdfEncodingHelper.cs).

### Используемые пространства имён и классы .NET (исключительно `mscorlib`):
- `System.IO.File.ReadAllBytes(string)` — **только чтение** уже переданного CircuitWorks пути к `.emn`/`.emp` файлу для определения кодировки (BOM / UTF-16 / UTF-8 / CP1251).
- `System.IO.StreamReader` — открытие того же файла с выбранной кодировкой.
- `System.Text.Encoding`, `System.Text.UTF8Encoding`, `System.Text.UTF32Encoding`, `System.Text.DecoderFallbackException` — выбор и проверка текстовых кодировок.

### Что ГАРАНТИРОВАННО отсутствует в добавленном коде:
| Категория риска | Статус | Подтверждение |
|---|---|---|
| Сетевые подключения (`System.Net`, сокеты, HTTP, DNS) | **Отсутствует** | Не импортируется, нет ссылок в метаданных |
| Запуск процессов (`System.Diagnostics.Process`, `cmd`, PowerShell) | **Отсутствует** | Не используется |
| Неуправляемый код / WinAPI (`DllImport`, `P/Invoke`, `unsafe`, `Marshal`) | **Отсутствует** | Сборка остаётся `IL-Only` |
| Запись на диск / удаление файлов / работа с реестром | **Отсутствует** | Выполняется только чтение входного файла |
| Динамическая загрузка кода (`Assembly.Load`, `Reflection.Emit`, `Activator`) | **Отсутствует** | Не используется |
| Новые внешние DLL-зависимости (`AssemblyReferences`) | **Отсутствует** | Патчер (`Program.cs`) прерывает сборку с ошибкой при появлении любой новой `AssemblyRef` |
| Сбор данных / телеметрия / обфускация | **Отсутствует** | Открытый читаемый C#, декомпилируется 1-в-1 |

### Зависимости на этапе сборки (не попадают на рабочий ПК):
- `C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe` — штатный компилятор Microsoft .NET Framework в составе Windows.
- `Mono.Cecil 0.11.5` (MIT License, официальный пакет NuGet) — используется **только** утилитой сборки `src/Patcher` для вставки IL-инструкций. **В целевую `cwidfudt.dll` библиотека `Mono.Cecil` не попадает.**

---

## 3. Точный diff изменений в `cwidfudt.dll` (декомпиляция ILSpy)

### Место 1: `cwIDFUDT.clsIDFUDT.IDFFiletoUDT` (чтение `.emn`)

```diff
- StreamReader streamReader = clsOptions.Instance.IDFEncoding switch
- {
-     1 => new StreamReader(BrdNameIn, Encoding.GetEncoding(932), detectEncodingFromByteOrderMarks: false, 1),
-     2 => new StreamReader(BrdNameIn, Encoding.GetEncoding(1252), detectEncodingFromByteOrderMarks: false, 1),
-     _ => new StreamReader(BrdNameIn),
- };
+ StreamReader streamReader = OpenIdfStreamReader(BrdNameIn, clsOptions.Instance.IDFEncoding);
```

### Место 2: `cwIDFUDT.clsIDFUDT.GetComponents` (чтение `.emp`)

```diff
- StreamReader streamReader = clsOptions.Instance.IDFEncoding switch
- {
-     1 => new StreamReader(LibraryFilePath, Encoding.GetEncoding(932), detectEncodingFromByteOrderMarks: false, 1),
-     2 => new StreamReader(LibraryFilePath, Encoding.GetEncoding(1252), detectEncodingFromByteOrderMarks: false, 1),
-     _ => new StreamReader(LibraryFilePath),
- };
+ StreamReader streamReader = OpenIdfStreamReader(LibraryFilePath, clsOptions.Instance.IDFEncoding);
```

### Место 3: добавленный метод `cwIDFUDT.clsIDFUDT.OpenIdfStreamReader`
Полный исходный код: [`src/IdfEncodingHelper.cs`](src/IdfEncodingHelper.cs) (1 приватный статический метод, ~95 строк).

Никакие другие классы, методы, ресурсы, атрибуты или таблицы метаданных в `cwidfudt.dll` не изменяются.

---

## 4. Чек-лист независимой проверки для специалиста ИБ

Специалист ИБ может выполнить полную независимую проверку за 5–10 минут:

1. **Прочитать весь исходный код репозитория** (всего 2 файла C#):
   - [`src/IdfEncodingHelper.cs`](src/IdfEncodingHelper.cs) (~95 строк)
   - [`src/Patcher/Program.cs`](src/Patcher/Program.cs) (~215 строк)
2. **Собрать патч самостоятельно** на доверенной машине из оригинальной `cwidfudt.dll`:
   ```powershell
   powershell -ExecutionPolicy Bypass -File .\scripts\build_and_patch.ps1 -CircuitWorksDir "<путь_к_CircuitWorksFull>"
   ```
3. **Запустить автопроверку зависимостей и кодировок:**
   ```powershell
   powershell -ExecutionPolicy Bypass -File .\scripts\verify_patch.ps1 -CircuitWorksDir "<путь_к_CircuitWorksFull>"
   ```
4. **Выполнить независимую декомпиляцию и diff** (через `ILSpy` / `ilspycmd` / `dnSpy`), либо сразу посмотреть готовые артефакты в репозитории:
   - декомпилированный оригинал: [`audit/decompiled_orig/`](audit/decompiled_orig/)
   - декомпилированный патч: [`audit/decompiled_patched/`](audit/decompiled_patched/)
   - полный unified diff между ними: [`audit/decompiled.diff`](audit/decompiled.diff) (`1 file changed: clsIDFUDT.cs`)
   - Убедиться, что различия присутствуют **только** в файле `clsIDFUDT.cs` в трёх указанных выше местах (2 вызова + 1 приватный метод `OpenIdfStreamReader`).
5. **Зафиксировать SHA-256** полученной `out\cwidfudt.dll` и разрешить установку файла именно с этим хешем (или установить непосредственно с машины ИБ).

### Эталонные контрольные суммы (для SOLIDWORKS 2018 SP5, `cwidfudt.dll` v26.5.0.66)

- Оригинальный `cwidfudt.dll` (SW 2018, v26.5.0.66, 33 792 байт):
  `SHA-256: C8F07431FA3067868BCA57D2F936C6678A16E2615CA068CAADF8EAD5AF950324`
- Пропатченный `cwidfudt.dll` (воспроизводимая сборка из данного репозитория):
  `SHA-256: FE340A15BF1F9B7EBFA524F37C72684A8C650D255A62AE1B6DC947117EE6DDC8`

> При использовании той же оригинальной `cwidfudt.dll` и штатного `csc.exe` (.NET Framework 4.x) сборка детерминирована. Если на рабочем ПК установлена другая минорная сборка SOLIDWORKS 2018 (другой SP), SHA-256 будет отличаться — в этом случае ориентиром служит декомпилированный diff в ILSpy.

---

## 5. План отката

В случае любых вопросов или при обновлении SOLIDWORKS исходный файл восстанавливается одной командой без переустановки ПО:
```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\rollback_patch.ps1 -CircuitWorksDir "<путь_к_CircuitWorksFull>"
```
