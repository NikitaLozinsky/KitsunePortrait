using System;
using System.Collections.Generic;
using HarmonyLib;
using Kingmaker;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Persistence;

namespace KitsunePortrait
{
    /// <summary>
    /// Привязывает кэш портретов (Main.Settings.CharacterPortraits) к конкретному файлу
    /// сохранения.
    ///
    /// ВАЖНО ПРО ПЕРЕЗАПИСЬ СЛОТОВ В WOTR (SaveManager.SaveRoutine):
    /// При перезаписи существующего сейва (ротация QuickSave/AutoSave или перезапись ручного
    /// слота) SaveRoutine создаёт временный new SaveInfo с пустым FolderName, вызывает
    /// PrepareSave(newSaveInfo) (которая выдаёт временное свободное имя, например Quick_4.zks),
    /// а затем в SerializeAndSaveThread переименовывает готовый файл обратно в
    /// originalSave.FolderName (например Quick_1.zks). Поэтому хук только на PrepareSave
    /// записывал данные под фантомным именем Quick_4.zks, которого никогда не было на диске,
    /// а реальный слот Quick_1.zks оставался без записи.
    ///
    /// Решение: оборачиваем SaveRoutine, сохраняем originalSave.FolderName (если слот уже
    /// существовал на диске) и передаём его в PrepareSavePatch строго на время шага MoveNext(),
    /// чтобы в Settings.xml всегда писалось итоговое имя файла сохранения.
    /// </summary>
    public static class SaveLifecyclePatches
    {
        private static string _activeOverwriteFolderName;
        private static bool _prepareSaveHandled;

        private static IEnumerator<object> WrapWithCallback(IEnumerator<object> original, Action callback)
        {
            while (original.MoveNext())
            {
                yield return original.Current;
            }

            callback();
        }

        private static IEnumerator<object> WrapSaveRoutine(IEnumerator<object> original, string overwriteFolderName)
        {
            bool consumed = false;
            try
            {
                while (true)
                {
                    if (!consumed)
                    {
                        _activeOverwriteFolderName = overwriteFolderName;
                        _prepareSaveHandled = false;
                    }

                    bool hasNext;
                    try
                    {
                        hasNext = original.MoveNext();
                    }
                    finally
                    {
                        if (!consumed && _prepareSaveHandled)
                        {
                            consumed = true;
                        }

                        _activeOverwriteFolderName = null;
                        _prepareSaveHandled = false;
                    }

                    if (!hasNext)
                    {
                        yield break;
                    }

                    yield return original.Current;
                }
            }
            finally
            {
                _activeOverwriteFolderName = null;
                _prepareSaveHandled = false;
            }
        }

        private static string GetSaveKey(SaveInfo saveInfo, string overrideFolderName = null)
        {
            if (!string.IsNullOrEmpty(overrideFolderName))
                return Settings.NormalizeSaveKey(overrideFolderName);

            if (saveInfo == null) return null;

            if (!string.IsNullOrEmpty(saveInfo.FolderName))
                return Settings.NormalizeSaveKey(saveInfo.FolderName);

            return Settings.NormalizeSaveKey(saveInfo.GameId);
        }

        [HarmonyPatch(typeof(SaveManager), nameof(SaveManager.LoadRoutine))]
        public static class LoadRoutinePatch
        {
            [HarmonyPostfix]
            public static void Postfix(SaveInfo saveInfo, ref IEnumerator<object> __result)
            {
                __result = WrapWithCallback(__result, () => OnLoadCompleted(saveInfo));
            }
        }

        [HarmonyPatch(typeof(SaveManager), nameof(SaveManager.SaveRoutine))]
        public static class SaveRoutinePatch
        {
            [HarmonyPostfix]
            public static void Postfix(SaveInfo saveInfo, ref IEnumerator<object> __result)
            {
                if (__result == null) return;

                string overwriteFolderName = (saveInfo != null && saveInfo.IsActuallySaved)
                    ? saveInfo.FolderName
                    : null;

                __result = WrapSaveRoutine(__result, overwriteFolderName);
            }
        }

        [HarmonyPatch(typeof(SaveManager), nameof(SaveManager.PrepareSave))]
        public static class PrepareSavePatch
        {
            [HarmonyPostfix]
            public static void Postfix(SaveInfo save)
            {
                string overwriteFolderName = _activeOverwriteFolderName;
                _prepareSaveHandled = true;
                _activeOverwriteFolderName = null;

                OnSaveCompleted(save, overwriteFolderName);
            }
        }

        private static List<UnitEntityData> CollectAllKitsune()
        {
            var result = new List<UnitEntityData>();
            var player = Game.Instance?.Player;
            if (player == null) return result;

            var seen = new HashSet<string>();

            void AddFrom(IEnumerable<UnitEntityData> units)
            {
                if (units == null) return;
                foreach (var unit in units)
                {
                    if (unit == null || !PortraitManager.IsKitsune(unit)) continue;
                    string id = PortraitManager.ResolveStorageUnit(unit)?.UniqueId;
                    if (string.IsNullOrEmpty(id) || !seen.Add(id)) continue;
                    result.Add(unit);
                }
            }

            AddFrom(player.Party);
            AddFrom(player.RemoteCompanions);
            return result;
        }

        private static void OnLoadCompleted(SaveInfo saveInfo)
        {
            try
            {
                string saveKey = GetSaveKey(saveInfo);
                if (string.IsNullOrEmpty(saveKey)) return;

                string gameId = saveInfo?.GameId ?? Game.Instance?.Player?.GameId ?? string.Empty;

                var kitsuneUnits = CollectAllKitsune();
                var kitsuneIds = new List<string>(kitsuneUnits.Count);
                foreach (var unit in kitsuneUnits)
                {
                    kitsuneIds.Add(PortraitManager.ResolveStorageUnit(unit).UniqueId);
                }

                // Полный сброс кэшей в памяти и буферов ввода UMM, затем загрузка строго
                // для этого сейва (с безопасным фолбэком на GameId / историю персонажа).
                Main.Settings.LoadForSave(saveKey, gameId, kitsuneIds);
                PortraitManager.ClearRuntimeCaches();
                ModUI.ClearInputBuffers();

                foreach (UnitEntityData unit in kitsuneUnits)
                {
                    PortraitManager.UpdatePortrait(unit);
                }

                Main.Logger?.Log($"[KitsunePortrait] Сейв загружен, кэш портретов синхронизирован ('{saveKey}', GameId='{gameId}', записей={Main.Settings.CharacterPortraits.Count}).");
            }
            catch (Exception ex)
            {
                Main.Logger?.Error($"[KitsunePortrait] Ошибка синхронизации кэша портретов после загрузки: {ex}");
            }
        }

        private static void OnSaveCompleted(SaveInfo saveInfo, string overwriteFolderName)
        {
            try
            {
                string saveKey = GetSaveKey(saveInfo, overwriteFolderName);
                if (string.IsNullOrEmpty(saveKey)) return;

                string gameId = saveInfo?.GameId ?? Game.Instance?.Player?.GameId ?? string.Empty;

                Main.Settings.CurrentSaveKey = saveKey;
                Main.Settings.CurrentGameId = gameId;
                Main.Settings.SyncCurrentSaveAndFlush(Main.ModEntry);

                Main.Logger?.Log($"[KitsunePortrait] Портреты сохранены под ключом '{saveKey}' (перезапись={!string.IsNullOrEmpty(overwriteFolderName)}, записей={Main.Settings.CharacterPortraits.Count}).");
            }
            catch (Exception ex)
            {
                Main.Logger?.Error($"[KitsunePortrait] Ошибка синхронизации кэша портретов после сохранения: {ex}");
            }
        }
    }
}
