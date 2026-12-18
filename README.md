# SOLIDWORKS CircuitWorks 2018 — Патч поддержки кириллицы при импорте IDF

Минимальный воспроизводимый IL-патч с открытым исходным кодом для модуля `cwidfudt.dll` (**SOLIDWORKS 2018 CircuitWorks**), устраняющий искажение русских символов (`????` / кракозябры) при импорте IDF-файлов (`.emn` / `.emp`) из **Altium Designer** и других ECAD-систем.

> **Важно с точки зрения ИБ:**
> Репозиторий содержит полный исходный код патча, скрипты локальной сборки и верификации, а также эталонную пару файлов (оригинал и патч для SW 2018 SP5, `v26.5.0.66`) в [`binaries/sw2018_sp5_26.5.0.66/`](binaries/sw2018_sp5_26.5.0.66/) для быстрого сравнения в декомпиляторе (ILSpy / dnSpy). Для максимального доверия служба ИБ может собрать патч самостоятельно из исходников — SHA-256 совпадёт побайтово.
> Подробный разбор безопасности и инструкция независимой проверки для службы ИБ: **[SECURITY_AUDIT.md](SECURITY_AUDIT.md)**.

---

## 1. Суть проблемы и причина в штатном коде

В штатном импортере `cwidfudt.dll` (`cwIDFUDT.clsIDFUDT`, методы `IDFFiletoUDT` для `.emn` и `GetComponents` для `.emp`) открытие файлов реализовано жёстким выбором из трёх вариантов (`IDFEncoding` из `ecadoptAdmin.xml`):

```csharp
// Исходный код cwidfudt.dll (декомпиляция ILSpy)
StreamReader streamReader = clsOptions.Instance.IDFEncoding switch
{
    1 => new StreamReader(filePath, Encoding.GetEncoding(932), detectEncodingFromByteOrderMarks: false, 1),   // Shift_JIS
    2 => new StreamReader(filePath, Encoding.GetEncoding(1252), detectEncodingFromByteOrderMarks: false, 1),  // Windows-1252
    _ => new StreamReader(filePath),                                                                           // UTF-8 + BOM
};
```

В этом списке отсутствуют **Windows-1251 (CP1251)** и **UTF-16 LE/BE без BOM**. При попытке открыть IDF с кириллицей:
- в режиме `0` (`ASCII`) байты `Windows-1251` (`0xC0..0xFF`) являются невалидным UTF-8 и заменяются на `U+FFFD` (`?`);
- в режиме `1` (`Shift_JIS`) отображаются кракозябры;
- в режиме `2` (`Windows-1252`) кириллица декодируется как западноевропейская латиница или `?`.

При этом дальнейший конвейер CircuitWorks (`cwudtdef.dll`, `circuitworks.exe`, `cwdatabase.dll`, `swcadfunc.dll`) работает со стандартными Unicode-строками `.NET` (`System.String`) и кириллицу не портит.

---

## 2. Что именно изменяет патч

Патч модифицирует **только один файл** — `cwidfudt.dll` (управляемая сборка `.NET Framework 4.6`, `x86_64`, без StrongName и без Authenticode-подписи в штатной поставке SOLIDWORKS 2018):

1. Внутрь класса `cwIDFUDT.clsIDFUDT` добавляется один приватный статический метод `OpenIdfStreamReader(string filePath, byte idfEncoding)` из файла [src/IdfEncodingHelper.cs](src/IdfEncodingHelper.cs).
2. Ровно в **двух местах** (`IDFFiletoUDT` для `.emn` и `GetComponents` для `.emp`) конструкция `switch (IDFEncoding)` заменяется на вызов `OpenIdfStreamReader(...)`.
3. Вся остальная логика парсера геометрии, компонентов, отверстий и метаданных остаётся **побайтово неизменной**. Новые внешние зависимости (`AssemblyReferences`) **не добавляются**.

### Логика выбора кодировки в `OpenIdfStreamReader`

| Значение `IDFEncoding` | Поведение |
|---|---|
| `0` (в UI: **ASCII**, по умолчанию) | Автоопределение: `BOM` (UTF-8 / UTF-16 / UTF-32) → `UTF-16 LE/BE без BOM` → `чистый ASCII` → `строгий UTF-8` → `Windows-1251 (CP1251)` |
| `1` (в UI: **Japanese Shift_JIS**) | Штатное поведение без изменений (`CP932`) |
| `2` (в UI: **Western Europe Windows-1252**) | Штатное поведение без изменений (`CP1252`) |
| `3` (опционально в XML) | Принудительно `Windows-1251 (CP1251)` |
| `4` (опционально в XML) | Принудительно `UTF-8` |
| `5` (опционально в XML) | Принудительно `UTF-16 LE` |

> Настройки `ecadoptAdmin.xml` и интерфейс CircuitWorks менять не требуется — достаточно оставить в настройках импорта IDF штатный пункт **ASCII** (`<IDFEncoding>0</IDFEncoding>`).

---

## 3. Структура репозитория

```text
├── README.md                    # Общее описание и инструкция по сборке/установке
├── SECURITY_AUDIT.md            # Отчёт и чек-лист независимой проверки для службы ИБ
├── LICENSE                      # Лицензия MIT
├── binaries/
│   └── sw2018_sp5_26.5.0.66/
│       ├── cwidfudt.dll.orig    # Оригинальная cwidfudt.dll (SW 2018 SP5, v26.5.0.66)
│       ├── cwidfudt.dll.patched # Пропатченная cwidfudt.dll (воспроизводимая сборка)
│       └── SHA256SUMS.txt       # Контрольные суммы SHA-256
├── audit/
│   ├── decompiled_orig/         # Декомпиляция оригинала (ILSpy)
│   ├── decompiled_patched/      # Декомпиляция пропатченной версии (ILSpy)
│   └── decompiled.diff          # Полный unified diff между оригиналом и патчем (1 файл)
├── src/
│   ├── IdfEncodingHelper.cs     # Весь код (~95 строк), добавляемый в cwidfudt.dll
│   └── Patcher/
│       ├── Patcher.csproj       # Консольный IL-патчер (.NET 8, Mono.Cecil 0.11.5)
│       └── Program.cs           # Точечная замена 2 блоков IL + проверка целостности
└── scripts/
    ├── build_and_patch.ps1      # Локальная сборка патча на копии cwidfudt.dll
    ├── verify_patch.ps1         # Проверка зависимостей + 13 автотестов кодировок
    ├── install_patch.ps1        # Резервное копирование оригинала и установка патча
    └── rollback_patch.ps1       # Полный откат к оригинальной cwidfudt.dll
```

---

## 4. Требования для локальной сборки

- Windows x64 с установленным **SOLIDWORKS 2018 CircuitWorks** (`CircuitWorksFull\cwidfudt.dll`)
- Встроенный компилятор `.NET Framework 4.x` (`C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe` — входит в состав Windows)
- **.NET 8 SDK** (только на этапе локальной сборки патча; на рабочем ПК после установки не требуется)

---

## 5. Пошаговая сборка, проверка и установка

Укажите ваш фактический каталог `CircuitWorksFull` (например, `C:\Program Files\SOLIDWORKS Corp\SOLIDWORKS\CircuitWorksFull` или `G:\SW 2018\SOLIDWORKS\CircuitWorksFull`):

### Шаг 1. Собрать патч на копии (оригинальная DLL не затрагивается)
```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\build_and_patch.ps1 `
    -CircuitWorksDir "C:\Program Files\SOLIDWORKS Corp\SOLIDWORKS\CircuitWorksFull"
```
Скрипт скомпилирует `src\IdfEncodingHelper.cs`, применит IL-патч к копии `cwidfudt.dll` в папке `out\` и выведет SHA-256 оригинала и патча.

### Шаг 2. Запустить автоматическую верификацию (метаданные + 13 тестов)
```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\verify_patch.ps1 `
    -CircuitWorksDir "C:\Program Files\SOLIDWORKS Corp\SOLIDWORKS\CircuitWorksFull"
```
Проверяются:
- отсутствие любых новых внешних зависимостей (`AssemblyReferences`) в `out\cwidfudt.dll`;
- корректный разбор `.emn`/`.emp` в 13 режимах (UTF-8 с/без BOM, UTF-16 LE/BE с/без BOM, Windows-1251 авто и явно, чистый ASCII, штатные Windows-1252 и Shift_JIS).

### Шаг 3. Установить патч (после закрытия SOLIDWORKS)
```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\install_patch.ps1 `
    -CircuitWorksDir "C:\Program Files\SOLIDWORKS Corp\SOLIDWORKS\CircuitWorksFull"
```
Скрипт автоматически сохранит оригинал в `_backup_cyrillic_patch\cwidfudt.dll.orig` и скопирует пропатченный файл.

### Шаг 4. Откат (при необходимости, после закрытия SOLIDWORKS)
```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\rollback_patch.ps1 `
    -CircuitWorksDir "C:\Program Files\SOLIDWORKS Corp\SOLIDWORKS\CircuitWorksFull"
```
