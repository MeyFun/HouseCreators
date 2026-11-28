using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;

namespace HouseCreators
{
    // Баланс из таблицы ЛР4: файл StreamingAssets/balance.csv (лист «В игру» таблицы ЛР4_Баланс.xlsx).
    // Строки «ключ,значение». Понимает и выгрузку русского Excel: «ключ;значение» с запятой в дробях.
    // Нет файла или ключа — остаётся значение по умолчанию из кода.
    public static class BalanceConfig
    {
        static Dictionary<string, float> values;

        public static string FilePath => Path.Combine(Application.streamingAssetsPath, "balance.csv");
        public static int Count => values?.Count ?? 0;

        public static void Reload()
        {
            values = new Dictionary<string, float>();
            if (!File.Exists(FilePath)) return;
            foreach (var raw in File.ReadAllLines(FilePath))
            {
                var line = raw.Trim().TrimStart('﻿');
                if (line.Length == 0) continue;
                bool semicolon = line.Contains(";");
                var parts = line.Split(semicolon ? ';' : ',');
                if (parts.Length < 2) continue;
                string number = semicolon ? parts[1].Replace(',', '.') : parts[1];
                if (float.TryParse(number.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out float v))
                    values[parts[0].Trim()] = v;   // заголовок «key,value» сюда не попадёт: «value» — не число
            }
        }

        public static float Get(string key, float fallback)
        {
            if (values == null) Reload();
            return values.TryGetValue(key, out float v) ? v : fallback;
        }
    }
}
