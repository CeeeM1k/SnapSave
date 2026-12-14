# SnapSave 📸

<p align="center">
  <img src="docs/banner.png" alt="SnapSave banner" width="100%"/>
</p>

<p align="center">
  <a href="https://github.com/CeeeM1k/SnapSave/actions/workflows/build.yml"><img src="https://github.com/CeeeM1k/SnapSave/actions/workflows/build.yml/badge.svg" alt="Build"/></a>
  <img src="https://img.shields.io/badge/.NET-8.0-512BD4?logo=dotnet&logoColor=white" alt=".NET 8"/>
  <img src="https://img.shields.io/badge/Windows-11-0078D4?logo=windows11&logoColor=white" alt="Windows 11"/>
  <img src="https://img.shields.io/badge/platform-x64-lightgrey" alt="x64"/>
  <img src="https://img.shields.io/badge/license-MIT-8B5CF6" alt="MIT"/>
  <img src="https://img.shields.io/badge/UI-WPF%20dark-6366F1" alt="WPF"/>
</p>

<p align="center">
  <b>Современное приложение для Windows 11, которое делает скриншоты по вашей горячей клавише<br/>и автоматически сохраняет их в нужную папку в нужном формате.</b>
</p>

---

## ✨ Возможности

| | |
|---|---|
| ⌨️ **Горячая клавиша** | Любая клавиша или сочетание — одиночные клавиши (F11, PrintScreen) тоже работают. Запись прямо в окне. По умолчанию — **PrintScreen**. |
| 📁 **Своя папка** | Выберите любую папку для автосохранения (по умолчанию `Изображения\SnapSave`). |
| 🖼️ **Форматы** | **PNG** (без потерь), **JPG** (компактный, качество 92), **BMP** (без сжатия). |
| 🔔 **Уведомления Windows** | Всплывающий toast после каждого снимка (можно отключить). |
| 🎨 **Современный UI** | Тёмная тема, градиентные кнопки, плавные анимации, скругления, кастомный заголовок. |
| 🧠 **Запоминание настроек** | Всё хранится в `%APPDATA%\SnapSave\settings.json`. |
| 📌 **Работа в трее** | Закрытие окна сворачивает приложение в область уведомлений. |
| 🖥️ **Все мониторы** | Снимок делается со всей рабочей области (мультимониторные конфигурации поддерживаются). |

## 🚀 Установка

1. Скачайте `SnapSave.exe` из **Actions → Build → Artifacts** (или из релиза).
2. Запустите — установка не требуется, приложение самодостаточное (self-contained).
3. При необходимости снимите блокировку: *Свойства файла → «Разблокировать»* (SmartScreen может предупредить о неизвестном издателе — это нормально для самостоятельно собранных приложений).

## 🕹️ Как пользоваться

1. Нажмите на поле **«Горячая клавиша»** и введите сочетание, например `Ctrl + Shift + S` или просто `F11` (Esc — отмена).
2. Выберите **папку** для сохранения и **формат** файла.
3. Нажмите вашу горячую клавишу в любой момент — снимок сохранится автоматически, появится уведомление.

> 💡 Одиночные клавиши (PrintScreen, F11, F12…) перехватываются собственным низкоуровневым клавиатурным хуком — они работают даже тогда, когда клавишу «перехватывает» Windows (например, PrintScreen для «Ножниц») или другой софт. Сочетания с модификаторами (Ctrl+… и т.п.) регистрируются через Win32 `RegisterHotKey`.

Имя файла: `SnapSave_2026-12-14_15-30-00.png`

## 🛠️ Сборка из исходников

Требуется [.NET SDK 8.0](https://dotnet.microsoft.com/download):

```bash
git clone https://github.com/CeeeM1k/SnapSave.git
cd SnapSave
dotnet publish src/SnapSave/SnapSave.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true
```

Готовый файл: `src/SnapSave/bin/Release/net8.0-windows10.0.17763.0/win-x64/publish/SnapSave.exe`

> ⚙️ Автоматическая сборка также выполняется в **GitHub Actions** при каждом пуше в `main` — артефакт `SnapSave-win-x64` появляется в разделе Actions.

## 🧱 Технологии и структура

```
SnapSave/
├─ .github/workflows/build.yml   # CI: сборка self-contained exe
├─ docs/banner.png               # баннер для README
├─ make-assets.ps1               # генератор иконки и баннера
└─ src/SnapSave/
   ├─ App.xaml / App.xaml.cs     # тема, палитра, стили кнопок и переключателей
   ├─ MainWindow.xaml(.cs)       # интерфейс и логика
   ├─ NativeMethods.cs           # Win32 RegisterHotKey
   ├─ Settings.cs                # JSON-настройки
   ├─ ScreenshotService.cs       # захват экрана и сохранение в PNG/JPG/BMP
   └─ ToastService.cs            # toast-уведомления Windows
```

* **Платформа:** WPF, .NET 8, C#
* **Горячие клавиши:** Win32 `RegisterHotKey` (работают глобально, в любой программе)
* **Захват экрана:** GDI+ `CopyFromScreen` по границам виртуального рабочего стола
* **Уведомления:** `Microsoft.Toolkit.Uwp.Notifications` + fallback на трей-балун
* **DPI:** Per-Monitor V2 (манифест) — корректная работа на мониторах с разным масштабом

## 📄 Лицензия

[MIT](LICENSE) © 2026 CeeeM1k
