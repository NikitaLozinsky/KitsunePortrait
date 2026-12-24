<a name="top"></a>
<h1 align="center">Kitsune Portrait Switcher</h1>

<p align="center">
  <img src="screens/rama.png" alt="Kitsune Portrait Switcher — Dual portrait frame in Character Creation" width="560">
</p>

<p align="center">
  <b>Independent fox &amp; human portraits for Kitsune characters</b><br>
  <b>Независимые портреты для лисьей и человеческой форм Кицунэ</b><br>
  <i>Pathfinder: Wrath of the Righteous · Unity Mod Manager</i>
</p>

<p align="center">
  <a href="https://github.com/NikitaLozinsky/KitsunePortrait/actions/workflows/offline.yml"><img src="https://github.com/NikitaLozinsky/KitsunePortrait/actions/workflows/offline.yml/badge.svg?branch=main" alt="Offline checks"></a>
  <a href="LICENSE"><img src="https://img.shields.io/badge/License-MIT-3F826B?style=flat-square" alt="MIT"></a>
  <a href="https://github.com/NikitaLozinsky/KitsunePortrait/releases/tag/v0.1.8"><img src="https://img.shields.io/badge/Release-v0.1.8-C69A54?style=flat-square" alt="Release v0.1.8"></a>
  <a href="https://www.nexusmods.com/pathfinderwrathoftherighteous/mods/1151?tab=files"><img src="https://img.shields.io/badge/Nexus%20Mods-1151-DA8E35?style=flat-square&logo=nexusmods&logoColor=white" alt="Nexus Mods"></a>
  <a href="https://github.com/NikitaLozinsky/KitsunePortrait/stargazers"><img src="https://img.shields.io/github/stars/NikitaLozinsky/KitsunePortrait?style=flat-square&color=C69A54" alt="GitHub stars"></a>
  <a href="https://github.com/NikitaLozinsky/KitsunePortrait/issues"><img src="https://img.shields.io/github/issues/NikitaLozinsky/KitsunePortrait?style=flat-square&color=C69A54" alt="GitHub issues"></a>
</p>

<p align="center">
  <img src="https://img.shields.io/badge/Windows-0078D4?style=flat-square&logo=windows&logoColor=white" alt="Windows">
  <img src="https://img.shields.io/badge/C%23%20%2F%20.NET%204.8-512BD4?style=flat-square&logo=dotnet&logoColor=white" alt="C# and .NET 4.8">
  <img src="https://img.shields.io/badge/Unity-222222?style=flat-square&logo=unity&logoColor=white" alt="Unity">
  <img src="https://img.shields.io/badge/UMM%20%2F%20Harmony-704827?style=flat-square" alt="Unity Mod Manager and Harmony">
  <img src="https://img.shields.io/badge/Locales-EN%20%C2%B7%20RU%20%C2%B7%20ZH-3F826B?style=flat-square" alt="Localization EN RU ZH">
</p>

<p align="center">
  <a href="#english"><b>English</b></a> ·
  <a href="#русский"><b>Русский</b></a> ·
  <a href="#architecture">Architecture</a> ·
  <a href="#архитектура">Архитектура</a> ·
  <a href="#installation">Installation</a> ·
  <a href="#установка">Установка</a> ·
  <a href="https://github.com/NikitaLozinsky/KitsunePortrait/releases">Releases</a>
</p>

---

## English

**Kitsune Portrait Switcher** is a Unity Mod Manager modification for **Pathfinder: Wrath of the Righteous** that removes the vanilla limitation where kitsune characters share a single portrait across both shapes. Assign **two independent portraits** to any kitsune — one for fox form and one for human form — and the mod switches both the portrait and the Change Shape icons automatically in-game.

### Features

| Area | Available functionality |
| --- | --- |
| Independent portraits | Assign, store and switch separate portraits for fox and human forms on the protagonist, mercenaries and Nenio. |
| Vanilla & custom art | Supports both built-in game portraits (`BlueprintPortrait` GUIDs) and custom user folders from `Portraits/`. |
| Native UI integration | Dual-frame portrait selector integrated into Character Creation, Respec, Summary and Mythic Rank 9 screens. |
| Dynamic form icons | Replaces the Change Shape ability and polymorph buff icons to reflect the active form (fox vs human), including Nenio's blueprints. |
| Save-bound persistence | Portrait pairs are stored per save slot (handling quicksave/autosave rotation and manual overwrites) with safe playthrough fallback so unsaved respecs roll back cleanly on reload. |
| In-game UMM manager | Edit active and reserve kitsune portraits anytime via Unity Mod Manager (`Ctrl + F10`) with a paginated custom portrait gallery and live previews. |
| Localization | Automatic game-language detection with built-in **English**, **Russian** and **Simplified Chinese** translations. |

### Interface & form icons

| Fox form icon | Human form icon |
| :---: | :---: |
| <img src="screens/icon (fox).png" width="320" alt="Fox Form Icon"> | <img src="screens/icon (human).png" width="320" alt="Human Form Icon"> |

<details>
<summary>Dual-frame selector in Character Creation &amp; Respec</summary>

Selecting the Kitsune race adds a dual-frame switcher right under the character portrait preview. Click **Fox** or **Human** to bind each form independently without losing your selection across tabs or mythic level-ups.

![Dual portrait frame in Character Creation](screens/rama.png)

</details>

### Architecture

Portrait bindings stay isolated in memory during character editing and flush to `Settings.xml` only when the game writes a save file, using the final save filename (including overwritten quicksave/autosave/manual slots) plus playthrough `GameId` fallback.

```mermaid
flowchart LR
    UI["CharGen / Respec / UMM UI"] --> RAM["In-memory bindings (CharacterPortraits)"]
    SAVE["SaveRoutine + PrepareSave"] --> DISK["Settings.xml (SaveKey + GameId)"]
    RAM --> SAVE
    LOAD["LoadRoutine + OnAreaDidLoad"] --> RESOLVE["Exact SaveKey -> GameId -> CharacterId"]
    DISK --> RESOLVE
    RESOLVE --> RAM
    BUFF["KitsuneBuffWatcher + BuffIconPatch"] --> PM["PortraitManager"]
    RAM --> PM
    PM --> GAME["Live portrait & Change Shape icons"]
    classDef ui fill:#23434c,stroke:#73b1c4,color:#fff
    classDef store fill:#275343,stroke:#84bf9e,color:#fff
    classDef runtime fill:#704827,stroke:#deb175,color:#fff
    class UI,GAME ui
    class RAM,SAVE,DISK,LOAD,RESOLVE store
    class BUFF,PM runtime
```

### Installation

1. Make sure **Unity Mod Manager** (`0.24.0+`) is installed for *Pathfinder: Wrath of the Righteous*.
2. Download the latest archive (`KitsunePortrait_v0.1.8.zip`) from [Nexus Mods](https://www.nexusmods.com/pathfinderwrathoftherighteous/mods/1151?tab=files) or [GitHub Releases](https://github.com/NikitaLozinsky/KitsunePortrait/releases).
3. Drag and drop the `.zip` archive into Unity Mod Manager's **Mods** tab (or extract it into `<GameDir>/Mods/KitsunePortrait`).
4. Launch the game and verify **Kitsune Portrait Switcher** is enabled in UMM (`Ctrl + F10`).

### Usage

- **During Character Creation / Respec:** pick the **Kitsune** race, accept the prompt to jump to the Portrait tab (or switch manually), and use the **Fox / Human** dual frame to assign a portrait to each form.
- **In an existing playthrough:** press `Ctrl + F10`, open **Kitsune Portrait Switcher**, pick custom folders via **Browse** (or enter a vanilla `BlueprintPortrait` GUID), click **Apply changes**, and save your game to persist the binding to that save slot.

### Verification & changelog

Verified on **WotR 2.7.0x** using static API checks (`168` managed member references) and automated isolated game runs via [PathfinderToolkit](https://github.com/NikitaLozinsky/PathfinderToolkit) (fox → human portrait & custom icon switch → fox restore → save & cold reload with zero new log exceptions).

- **v0.1.8:** Fixed save-slot overwrite bug where rotating quicksaves/autosaves or overwriting manual saves wrote portrait bindings under a temporary pre-rename filename (causing human form to revert to the blank custom portrait template on reload). Added normalized `SaveKey` + `GameId`/character fallback recovery, protected against overwriting portraits with non-existent fallback folders, added Nenio human-form buff tracking, reserve companion support in UMM, live toggle icon initialization, and UMM input buffer reset on load.
- **v0.1.7:** Save-scoped portrait storage (`SaveLifecyclePatches`), respec `PreviewOf` unit resolution, Nenio Change Shape icon support, and recreated CharGen panel safety (`Panel.IsAlive`).

### Build from source

Requires Windows, .NET SDK with `.NET Framework 4.8` targeting pack, and `WOTR_PATH` pointing to your game installation:

```powershell
$env:WOTR_PATH = 'C:\Program Files (x86)\Steam\steamapps\common\Pathfinder Second Adventure'
dotnet build KitsunePortrait/KitsunePortrait.csproj -c Release
```

The `DeployMod` MSBuild target automatically copies the compiled DLL, `Info.json`, `Assets/` and `Locales/` into `$(WOTR_PATH)\Mods\KitsunePortrait`.

[Back to top](#top) · [Русский](#русский)

---

## Русский

**Kitsune Portrait Switcher** — модификация для **Pathfinder: Wrath of the Righteous** (Unity Mod Manager), устраняющая ограничение ванильной игры, в которой кицунэ используют один и тот же портрет для обеих форм. Мод позволяет назначить **два независимых портрета** — отдельно для формы лисы и формы человека — и автоматически переключает портрет и иконки способности «Смена формы» прямо в игре.

### Возможности

| Область | Что доступно |
| --- | --- |
| Раздельные портреты | Независимый выбор, хранение и переключение портретов для лисьей и человеческой форм у главного героя, наёмников и Ненио. |
| Ванильные и кастомные портреты | Полная поддержка встроенных портретов игры (GUID `BlueprintPortrait`) и пользовательских папок из `Portraits/`. |
| Интеграция в UI игры | Двойная рамка выбора формы встроена в создание персонажа, респек, итоговую сводку и экран 9-го мифического уровня. |
| Динамические иконки формы | Подмена иконок способности «Смена формы» и баффа полиморфа под текущую форму (лиса / человек), включая отдельные блупринты Ненио. |
| Привязка к сохранениям | Пары портретов сохраняются с привязкой к слоту (корректно обрабатывая ротацию квиксейвов/автосейвов и перезапись ручных сохранений) и резервным фолбэком по `GameId`, благодаря чему несохранённый респек чисто откатывается при загрузке. |
| Менеджер в UMM | Редактирование портретов активных и резервных кицунэ в любой момент через Unity Mod Manager (`Ctrl + F10`) с постраничной галереей кастомных портретов и превью. |
| Локализация | Автоматическое определение языка игры: встроены **русский**, **английский** и **китайский (упрощённый)** переводы. |

### Интерфейс и иконки формы

| Иконка формы Лисы | Иконка формы Человека |
| :---: | :---: |
| <img src="screens/icon (fox).png" width="320" alt="Иконка формы Лисы"> | <img src="screens/icon (human).png" width="320" alt="Иконка формы Человека"> |

<details>
<summary>Двойная рамка в меню создания персонажа и респека</summary>

После выбора расы Кицунэ под окном предпросмотра появляется двойная рамка **Лиса / Человек**. Переключайтесь между слотами, чтобы независимо назначить портреты для обеих форм без потери выбора при переходе между вкладками и повышении мифических уровней.

![Интерфейс мода в меню создания персонажа](screens/rama.png)

</details>

### Архитектура

Изменения портретов во время редактирования персонажа хранятся в памяти и сбрасываются в `Settings.xml` только при реальном сохранении игры — под итоговым именем файла (с учётом перезаписи слотов) и идентификатором прохождения `GameId`.

```mermaid
flowchart LR
    UI["CharGen / Респек / UMM UI"] --> RAM["Кэш в памяти (CharacterPortraits)"]
    SAVE["SaveRoutine + PrepareSave"] --> DISK["Settings.xml (SaveKey + GameId)"]
    RAM --> SAVE
    LOAD["LoadRoutine + OnAreaDidLoad"] --> RESOLVE["Точный SaveKey -> GameId -> CharacterId"]
    DISK --> RESOLVE
    RESOLVE --> RAM
    BUFF["KitsuneBuffWatcher + BuffIconPatch"] --> PM["PortraitManager"]
    RAM --> PM
    PM --> GAME["Портрет в HUD и иконки смены формы"]
    classDef ui fill:#23434c,stroke:#73b1c4,color:#fff
    classDef store fill:#275343,stroke:#84bf9e,color:#fff
    classDef runtime fill:#704827,stroke:#deb175,color:#fff
    class UI,GAME ui
    class RAM,SAVE,DISK,LOAD,RESOLVE store
    class BUFF,PM runtime
```

### Установка

1. Убедитесь, что для *Pathfinder: Wrath of the Righteous* установлен **Unity Mod Manager** (`0.24.0+`).
2. Скачайте актуальный архив (`KitsunePortrait_v0.1.8.zip`) с [Nexus Mods](https://www.nexusmods.com/pathfinderwrathoftherighteous/mods/1151?tab=files) или со страницы [релизов GitHub](https://github.com/NikitaLozinsky/KitsunePortrait/releases).
3. Перетащите `.zip`-архив во вкладку **Mods** в Unity Mod Manager (либо распакуйте содержимое в `<ПапкаИгры>/Mods/KitsunePortrait`).
4. Запустите игру и убедитесь, что **Kitsune Portrait Switcher** включён в UMM (`Ctrl + F10`).

### Использование

- **При создании персонажа и респеке:** выберите расу **Кицунэ**, примите предложение перейти на вкладку портрета (или откройте её вручную) и задайте отдельные портреты в двойной рамке **Лиса / Человек**.
- **В уже начатом прохождении:** нажмите `Ctrl + F10`, откройте вкладку **Kitsune Portrait Switcher**, выберите папки кастомных портретов через **Обзор** (или введите GUID ванильного `BlueprintPortrait`), нажмите **Применить изменения** и сохраните игру, чтобы закрепить пару за слотом.

### Проверка и история изменений

Проверено на **WotR 2.7.0x** статической сверкой API (`168` ссылок на члены игровых сборок) и автоматизированным изолированным прогоном через [PathfinderToolkit](https://github.com/NikitaLozinsky/PathfinderToolkit) (переключение лиса → человек с проверкой портрета и кастомных иконок → возврат в лису → сохранение и холодная перезагрузка без новых исключений в логах).

- **v0.1.8:** Исправлен баг перезаписи слотов сохранения (ротация квиксейвов/автосейвов и перезапись ручных сейвов), из-за которого мод писал привязку под временным именем файла до переименования, а при загрузке человеческая форма сбрасывалась на стандартный шаблон кастомного портрета. Добавлена нормализация `SaveKey` и фолбэк по `GameId`/персонажу, защита от подстановки несуществующей резервной папки, отслеживание баффов Ненио, поддержка резервных спутников в UMM, инициализация иконок при включении мода «на лету» и сброс буферов UMM при загрузке сейва.
- **v0.1.7:** Разделение сохранения настроек по слотам (`SaveLifecyclePatches`), разрешение превью-юнита респека через `PreviewOf`, подмена иконок Ненио и защита от пересоздания панели CharGen (`Panel.IsAlive`).

### Сборка из исходников

Требуются Windows, .NET SDK с пакетом целевой платформы `.NET Framework 4.8` и переменная среды `WOTR_PATH` с путём к установленной игре:

```powershell
$env:WOTR_PATH = 'C:\Program Files (x86)\Steam\steamapps\common\Pathfinder Second Adventure'
dotnet build KitsunePortrait/KitsunePortrait.csproj -c Release
```

Цель MSBuild `DeployMod` автоматически копирует собранную DLL, `Info.json`, `Assets/` и `Locales/` в `$(WOTR_PATH)\Mods\KitsunePortrait`.

[К началу](#top) · [English](#english)
