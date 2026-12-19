# The Misprint: One in a Million Words — Save Editor

**TheMisPrintSaveEditor** is a small, unofficial Windows utility for the Steam game *The Misprint: One in a Million Words* (App ID 5628850). It shows the page and spelling of the misprint and can move the misprint to page 1.

[Download the Windows EXE](https://github.com/Stardisk/TheMisPrintSaveEditor/releases/latest/download/TheMisPrintSaveEditor.exe)

Licensed under the [MIT License](LICENSE). Copyright (c) 2026 Stardisk.

## Use

1. Close the game and run `TheMisPrintSaveEditor.exe`. Use the Steam installation you trust. The editor loads the game's local `Egg.Core.dll` for its save codec. If Steam discovery fails, select `The Misprint.exe` in the game folder.
2. The editor opens the only matching save under `%USERPROFILE%\AppData\LocalLow\NaltGames\The Misprint` or lets you pick a JSON file with **…**.
3. After starting a new book, click **Reload** or press **F5** to read the same file again. This works while the game is running and does not write to the save.
4. Close the game before editing. Clicking **Move misprint to page 1** immediately saves the change and creates a timestamped `.bak` beside the original.
5. Open page 1 in the game. The editor prefers the second word and skips crossed-out positions. It leaves the current reading position alone.

The editor changes only the digits of `oddIndex` in the decoded JSON. It preserves the word, counters and other fields. It does not reset past strikes or unlock achievements. It refuses to overwrite a file that changed since loading. The button is disabled for a solved book, a misprint already on page 1, an unavailable first page or an unsupported save version.

To undo, close the game and copy the desired backup over the original JSON file, keeping the original file name. Keep a separate copy of important saves. Game updates may change the format or break compatibility.

## Requirements and build

Windows 10/11 with .NET Framework 4.8 and the game installed. The standalone EXE is unsigned. No game binaries or saves are distributed.

Run `build.cmd` in the repository folder. It uses the .NET Framework C# compiler included with Windows. Run `test.cmd "full path to Egg.Core.dll"` to exercise synthetic saves in a temporary folder. Tests do not open your saves.

## По-русски

Закройте игру и запустите редактор. Он покажет страницу и слово с опечаткой. После начала новой книги нажмите **Reload** или **F5**. Редактор перечитает тот же файл, даже если игра запущена. Перед переносом закройте игру. Кнопка **Move misprint to page 1** сразу переносит опечатку на первую страницу и создаёт резервную копию рядом с сохранением. Текущая страница и счётчик зачёркиваний остаются прежними. Для отката закройте игру и замените исходный JSON его копией из файла `.bak`.
