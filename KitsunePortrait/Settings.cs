using System;
using System.Collections.Generic;
using System.Xml.Serialization;
using UnityModManagerNet;

namespace KitsunePortrait
{
    [Serializable]
    public class PortraitPair
    {
        public string FoxPortrait;
        public string HumanPortrait;
    }

    [Serializable]
    public class CharacterPortraitEntry
    {
        public string CharacterId;
        public string FoxPortrait;
        public string HumanPortrait;

        // Нормализованный ключ конкретного файла сохранения (имя файла .zks в нижнем регистре,
        // например "quick_1.zks" или "manual_12_camp.zks"). Старые записи 0.1.7 могут содержать
        // полный путь — при сравнении он также нормализуется через NormalizeSaveKey.
        // Пусто/null — "легаси"-запись от версий до привязки к сейву.
        public string SaveKey;

        // Идентификатор прохождения (SaveInfo.GameId / Player.GameId). Используется как
        // резервный уровень поиска, если точной записи под конкретный файл сейва нет
        // (например, переименованный файл, копия в другом профиле или слот после сбоя 0.1.7).
        public string GameId;
    }

    public class Settings : UnityModManager.ModSettings
    {
        public float OverlayX = 10f;
        public float OverlayY = 10f;

        public int PortraitBrowserPageSize = 20;

        public List<CharacterPortraitEntry> PortraitEntries = new List<CharacterPortraitEntry>();

        [XmlIgnore]
        public Dictionary<string, PortraitPair> CharacterPortraits = new Dictionary<string, PortraitPair>();

        // Нормализованный ключ сейва, данные которого сейчас лежат в CharacterPortraits.
        [XmlIgnore]
        public string CurrentSaveKey;

        // Идентификатор текущего прохождения (SaveInfo.GameId / Player.GameId).
        [XmlIgnore]
        public string CurrentGameId;

        /// <summary>
        /// Приводит SaveKey к единому каноническому виду: для путей к файлам сохранений
        /// оставляет только имя файла в нижнем регистре ("quick_1.zks"), чтобы не зависеть
        /// от смешанных слешей ('/' vs '\'), регистра диска и пути профиля Windows.
        /// </summary>
        public static string NormalizeSaveKey(string rawSaveKey)
        {
            if (string.IsNullOrEmpty(rawSaveKey)) return string.Empty;

            string normalized = rawSaveKey.Trim().Replace('\\', '/').TrimEnd('/');
            int lastSlash = normalized.LastIndexOf('/');
            string fileName = lastSlash >= 0 ? normalized.Substring(lastSlash + 1) : normalized;
            return fileName.ToLowerInvariant();
        }

        private static bool HasAnyPortrait(CharacterPortraitEntry entry)
        {
            return entry != null &&
                   (!string.IsNullOrEmpty(entry.FoxPortrait) || !string.IsNullOrEmpty(entry.HumanPortrait));
        }

        private static bool IsGameIdCompatible(string entryGameId, string targetGameId)
        {
            if (string.IsNullOrEmpty(entryGameId) || string.IsNullOrEmpty(targetGameId))
                return true;

            return string.Equals(entryGameId, targetGameId, StringComparison.OrdinalIgnoreCase);
        }

        // Обычный "плоский" flush — сохраняет PortraitEntries НА ДИСК КАК ЕСТЬ, не трогая и не
        // пересобирая их из CharacterPortraits. Используется для глобальных настроек
        // (PortraitBrowserPageSize и т.п.), не привязанных к конкретному сейву.
        public override void Save(UnityModManager.ModEntry modEntry)
        {
            Save(this, modEntry);
        }

        /// <summary>
        /// Переносит ТЕКУЩЕЕ состояние CharacterPortraits в постоянную запись под
        /// CurrentSaveKey (уже финальное имя файла, с учётом перезаписи слотов) и сохраняет
        /// на диск. Вызывается СТРОГО в момент настоящего сохранения игры.
        /// </summary>
        public void SyncCurrentSaveAndFlush(UnityModManager.ModEntry modEntry)
        {
            string normalizedKey = NormalizeSaveKey(CurrentSaveKey);
            CurrentSaveKey = normalizedKey;

            // Перезаписываем только записи текущего сейва (включая старые ненормализованные
            // полные пути к тому же файлу), не трогая записи других сохранений/прохождений.
            PortraitEntries.RemoveAll(e =>
                NormalizeSaveKey(e.SaveKey) == normalizedKey &&
                IsGameIdCompatible(e.GameId, CurrentGameId));

            foreach (var kvp in CharacterPortraits)
            {
                if (kvp.Value != null)
                {
                    PortraitEntries.Add(new CharacterPortraitEntry
                    {
                        CharacterId = kvp.Key,
                        FoxPortrait = kvp.Value.FoxPortrait,
                        HumanPortrait = kvp.Value.HumanPortrait,
                        SaveKey = normalizedKey,
                        GameId = CurrentGameId
                    });
                }
            }

            Save(this, modEntry);
        }

        /// <summary>
        /// Полностью сбрасывает и перечитывает CharacterPortraits под конкретный сейв:
        /// 1) Приоритет 1 — точное совпадение нормализованного SaveKey (сохраняет полную
        ///    изоляцию откатов и респека между слотами).
        /// 2) Приоритет 2 (если точного слота нет) — последние сохранённые записи того же
        ///    прохождения (GameId).
        /// 3) Приоритет 3 (если слота нет и нет записей по GameId, например для слотов,
        ///    пострадавших от фантомного ключа при перезаписи в 0.1.7, либо копии сейва в
        ///    другом профиле) — восстановление последних сохранённых пар строго для
        ///    activeCharacterIds из загруженного сейва.
        /// </summary>
        public void LoadForSave(string saveKey, string gameId = null, IEnumerable<string> activeCharacterIds = null)
        {
            string normalizedKey = NormalizeSaveKey(saveKey);
            CurrentSaveKey = normalizedKey;
            CurrentGameId = gameId ?? string.Empty;
            CharacterPortraits.Clear();

            if (PortraitEntries == null) return;

            // Одноразовая миграция легаси-записей (без SaveKey, от версий до 0.1.7).
            bool migrated = false;
            foreach (var entry in PortraitEntries)
            {
                if (string.IsNullOrEmpty(entry.SaveKey))
                {
                    entry.SaveKey = normalizedKey;
                    if (string.IsNullOrEmpty(entry.GameId) && !string.IsNullOrEmpty(CurrentGameId))
                    {
                        entry.GameId = CurrentGameId;
                    }
                    migrated = true;
                }
            }

            // Приоритет 1: точное совпадение SaveKey (нормализованное имя файла + совместимый GameId).
            foreach (var entry in PortraitEntries)
            {
                if (string.IsNullOrEmpty(entry.CharacterId)) continue;

                if (NormalizeSaveKey(entry.SaveKey) == normalizedKey && IsGameIdCompatible(entry.GameId, CurrentGameId))
                {
                    CharacterPortraits[entry.CharacterId] = new PortraitPair
                    {
                        FoxPortrait = entry.FoxPortrait,
                        HumanPortrait = entry.HumanPortrait
                    };
                }
            }

            bool matchedExactSave = CharacterPortraits.Count > 0;

            // Приоритет 2: если для этого файла сохранения нет точной записи, пробуем
            // подхватить последние сохранённые записи того же прохождения (GameId).
            if (!matchedExactSave && !string.IsNullOrEmpty(CurrentGameId))
            {
                for (int i = PortraitEntries.Count - 1; i >= 0; i--)
                {
                    var entry = PortraitEntries[i];
                    if (string.IsNullOrEmpty(entry.CharacterId) || !HasAnyPortrait(entry)) continue;
                    if (!string.Equals(entry.GameId, CurrentGameId, StringComparison.OrdinalIgnoreCase)) continue;
                    if (CharacterPortraits.ContainsKey(entry.CharacterId)) continue;

                    CharacterPortraits[entry.CharacterId] = new PortraitPair
                    {
                        FoxPortrait = entry.FoxPortrait,
                        HumanPortrait = entry.HumanPortrait
                    };
                }
            }

            // Приоритет 3: восстановление по уникальному CharacterId (GUID персонажа) для
            // активных кицунэ загруженного сейва, если точный слот не найден (например,
            // перезаписанный слот из 0.1.7, чьи портреты ушли в фантомный ключ, или копия
            // сейва под другим именем). Не подтягиваем чужих персонажей из других прохождений.
            if (!matchedExactSave && activeCharacterIds != null)
            {
                var missingIds = new HashSet<string>();
                foreach (string id in activeCharacterIds)
                {
                    if (!string.IsNullOrEmpty(id) && !CharacterPortraits.ContainsKey(id))
                    {
                        missingIds.Add(id);
                    }
                }

                if (missingIds.Count > 0)
                {
                    for (int i = PortraitEntries.Count - 1; i >= 0 && missingIds.Count > 0; i--)
                    {
                        var entry = PortraitEntries[i];
                        if (string.IsNullOrEmpty(entry.CharacterId) || !HasAnyPortrait(entry)) continue;
                        if (!missingIds.Contains(entry.CharacterId)) continue;

                        CharacterPortraits[entry.CharacterId] = new PortraitPair
                        {
                            FoxPortrait = entry.FoxPortrait,
                            HumanPortrait = entry.HumanPortrait
                        };
                        missingIds.Remove(entry.CharacterId);
                    }
                }
            }

            if (migrated)
            {
                Save(Main.ModEntry);
            }
        }
    }
}