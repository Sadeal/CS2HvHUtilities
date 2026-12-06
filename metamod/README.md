# Экспериментальный порт CS2HvHUtilities на MetaMod

Это каркас C++-плагина. В нём есть точка входа для MetaMod, загрузка файла gamedata и заготовки обработчиков. Игровые события, команды и хуки пока не подключены к CS2. Для игрового сервера используйте [версию для CounterStrikeSharp](../README.md).

## Сборка

Нужны CMake 3.20+, компилятор C++20 и исходники Metamod:Source с заголовками KHook. Используйте Metamod:Source 2.0.0.1494 или совместимую версию.

```bash
cmake -S metamod -B build-metamod -DMETAMOD_SOURCE_DIR=/path/to/metamod-source
cmake --build build-metamod --config Release
```

При экспериментальной загрузке каркас ожидает файл `addons/metamod/gamedata/cs2hvhutilities.gamedata.json` относительно каталога игры. Файл содержит заготовки сигнатур для будущего подключения хуков.
