using System;
using System.Reflection;
using HarmonyLib;
using Kingmaker;
using Kingmaker.PubSubSystem;
using UnityModManagerNet;

namespace KitsunePortrait
{
    public static class Main
    {
        public static UnityModManager.ModEntry ModEntry;
        public static Settings Settings;
        public static UnityModManager.ModEntry.ModLogger Logger;
        public static bool Enabled;

        private static Harmony _harmonyInstance;
        private static KitsuneBuffWatcher _buffWatcher;

        // Временное состояние для экрана создания персонажа (CharGen)
        public static bool IsKitsuneSelectedInCharGen;
        public static string
            SelectedFoxPortrait = string.Empty;
        public static string TemporaryHumanPortrait = string.Empty;

        public static bool Load(UnityModManager.ModEntry modEntry)
        {
            ModEntry = modEntry;
            Logger = modEntry.Logger;

            Settings = UnityModManager.ModSettings.Load<Settings>(modEntry);

            Localization.Load();

            modEntry.OnToggle = OnToggle;
            modEntry.OnGUI = OnGUI;
            modEntry.OnSaveGUI = OnSaveGUI;

            Logger.Log("KitsunePortrait успешно загружен.");
            return true;
        }

        public static bool OnToggle(UnityModManager.ModEntry modEntry, bool value)
        {
            if (Enabled == value) return true;
            Enabled = value;

            try
            {
                if (Enabled)
                {
                    _harmonyInstance ??= new Harmony(modEntry.Info.Id);
                    _harmonyInstance.PatchAll(Assembly.GetExecutingAssembly());

                    // Используем один экземпляр вочера
                    _buffWatcher ??= new KitsuneBuffWatcher();
                    EventBus.Subscribe(_buffWatcher);

                    // Если мод включили уже после того, как BlueprintsCache.Init отработал,
                    // инициализируем спрайты и множества блупринтов иконок сразу здесь.
                    KitsuneBuffIconPatch.EnsureInitialized();

                    // Мод могли включить не в главном меню, а уже посреди активной игры — сейв
                    // уже загружен до того, как применились патчи, и хук SaveManager.LoadRoutine
                    // (см. SaveLifecyclePatches) для него не сработает. Подстраховываемся: если
                    // сейчас есть активная игра, а CurrentSaveKey ещё не выставлен в этой сессии,
                    // загружаем данные по GameId и активным кицунэ.
                    if (string.IsNullOrEmpty(Settings.CurrentSaveKey) && Game.Instance?.Player != null)
                    {
                        var player = Game.Instance.Player;
                        var kitsuneIds = new System.Collections.Generic.List<string>();
                        if (player.Party != null)
                        {
                            foreach (var u in player.Party)
                            {
                                if (PortraitManager.IsKitsune(u)) kitsuneIds.Add(u.UniqueId);
                            }
                        }
                        if (player.RemoteCompanions != null)
                        {
                            foreach (var u in player.RemoteCompanions)
                            {
                                if (PortraitManager.IsKitsune(u)) kitsuneIds.Add(u.UniqueId);
                            }
                        }

                        Settings.LoadForSave(player.GameId, player.GameId, kitsuneIds);
                        ModUI.ClearInputBuffers();
                    }

                    Logger.Log("KitsunePortrait включен: Harmony-патчи и подписки применены.");
                }
                else
                {
                    if (_buffWatcher != null)
                    {
                        EventBus.Unsubscribe(_buffWatcher);
                    }

                    _harmonyInstance?.UnpatchAll(modEntry.Info.Id);

                    // Убираем кастомную панель CharGen UI, чтобы не оставлять "осиротевший"
                    // GameObject в сцене при повторном включении мода без перезапуска игры.
                    KitsuneCharGenUIPatch.Cleanup();

                    // Сбрасываем рантайм-кэш оригинальных лисьих портретов и буферы ввода UMM.
                    PortraitManager.ClearRuntimeCaches();
                    ModUI.ClearInputBuffers();

                    IsKitsuneSelectedInCharGen = false;
                    SelectedFoxPortrait = string.Empty;
                    TemporaryHumanPortrait = string.Empty;
                    CharGenState.IsInPortraitPhase = false;

                    Logger.Log("KitsunePortrait отключен: Harmony-патчи и подписки сняты.");
                }

                return true;
            }
            catch (Exception ex)
            {
                Logger.Error($"Ошибка при переключении мода: {ex}");
                return false;
            }
        }

        public static void OnGUI(UnityModManager.ModEntry modEntry)
        {
            ModUI.OnGUI(modEntry);
        }

        public static void OnSaveGUI(UnityModManager.ModEntry modEntry)
        {
            Settings.Save(modEntry);
        }
    }
}
