using System;
using System.IO;
using System.Text;

namespace cwIDFUDT
{
    /// <summary>
    /// Единственный метод, внедряемый в cwIDFUDT.clsIDFUDT (внутри cwidfudt.dll).
    /// Использует исключительно стандартные классы mscorlib (System.IO, System.Text).
    /// Не выполняет сетевых обращений, запуска процессов, работы с реестром или записи на диск.
    /// </summary>
    public static class IdfEncodingHelper
    {
        public static StreamReader OpenIdfStreamReader(string filePath, byte idfEncoding)
        {
            switch (idfEncoding)
            {
                case 1:
                    // Штатный режим: Japanese (Shift_JIS, CP932) — поведение без изменений
                    return new StreamReader(filePath, Encoding.GetEncoding(932), false, 1);
                case 2:
                    // Штатный режим: Western Europe (Windows-1252, CP1252) — поведение без изменений
                    return new StreamReader(filePath, Encoding.GetEncoding(1252), false, 1);
                case 3:
                    // Явный режим: Cyrillic (Windows-1251, CP1251)
                    return new StreamReader(filePath, Encoding.GetEncoding(1251), false);
                case 4:
                    // Явный режим: UTF-8 (с поддержкой BOM)
                    return new StreamReader(filePath, new UTF8Encoding(false), true);
                case 5:
                    // Явный режим: UTF-16 LE (с поддержкой BOM)
                    return new StreamReader(filePath, Encoding.Unicode, true);
                default:
                    // Режим по умолчанию (IDFEncoding = 0, в интерфейсе называется "ASCII"):
                    // Автоматически и без потерь определяет кодировку входного IDF-файла (.emn/.emp).
                    try
                    {
                        byte[] bytes = File.ReadAllBytes(filePath);
                        int len = bytes.Length;

                        // 1. Проверка Byte Order Mark (BOM)
                        if (len >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF)
                        {
                            return new StreamReader(filePath, Encoding.UTF8, true);
                        }
                        if (len >= 4 && bytes[0] == 0xFF && bytes[1] == 0xFE && bytes[2] == 0x00 && bytes[3] == 0x00)
                        {
                            return new StreamReader(filePath, Encoding.UTF32, true);
                        }
                        if (len >= 4 && bytes[0] == 0x00 && bytes[1] == 0x00 && bytes[2] == 0xFE && bytes[3] == 0xFF)
                        {
                            return new StreamReader(filePath, new UTF32Encoding(true, true), true);
                        }
                        if (len >= 2 && bytes[0] == 0xFF && bytes[1] == 0xFE)
                        {
                            return new StreamReader(filePath, Encoding.Unicode, true);
                        }
                        if (len >= 2 && bytes[0] == 0xFE && bytes[1] == 0xFF)
                        {
                            return new StreamReader(filePath, Encoding.BigEndianUnicode, true);
                        }

                        // 2. Проверка UTF-16 LE / BE без BOM (IDF всегда начинается с ASCII-заголовка .HEADER)
                        if (len >= 4 && (len % 2) == 0)
                        {
                            int sampleLen = len < 4096 ? len : 4096;
                            int nulEven = 0;
                            int nulOdd = 0;
                            for (int i = 0; i < sampleLen; i += 2)
                            {
                                if (bytes[i] == 0) nulEven++;
                                if (bytes[i + 1] == 0) nulOdd++;
                            }
                            if (nulOdd > 0 && nulEven == 0)
                            {
                                return new StreamReader(filePath, Encoding.Unicode, false);
                            }
                            if (nulEven > 0 && nulOdd == 0)
                            {
                                return new StreamReader(filePath, Encoding.BigEndianUnicode, false);
                            }
                        }

                        // 3. Чистый ASCII (байты 0x00..0x7F) — полностью эквивалентно штатному поведению
                        bool hasHighByte = false;
                        for (int i = 0; i < len; i++)
                        {
                            if (bytes[i] >= 0x80)
                            {
                                hasHighByte = true;
                                break;
                            }
                        }
                        if (!hasHighByte)
                        {
                            return new StreamReader(filePath, Encoding.UTF8, false);
                        }

                        // 4. Строгая проверка на валидный UTF-8 без BOM
                        try
                        {
                            UTF8Encoding strictUtf8 = new UTF8Encoding(false, true);
                            strictUtf8.GetString(bytes);
                            return new StreamReader(filePath, new UTF8Encoding(false), false);
                        }
                        catch (DecoderFallbackException)
                        {
                            // 5. Фоллбэк: Windows-1251 (кириллица CP1251 не является валидным UTF-8)
                            return new StreamReader(filePath, Encoding.GetEncoding(1251), false);
                        }
                    }
                    catch
                    {
                        // Защитный фоллбэк: штатное поведение оригинальной библиотеки
                        return new StreamReader(filePath);
                    }
            }
        }
    }
}
