using System.Collections.Generic;

namespace PulseDesktop
{
    internal static class Ui
    {
        internal static bool English;
        // Only for app strings. Shortcut names and theme identifiers are stable storage keys.
        static readonly Dictionary<string, string> translations = new Dictionary<string, string>
        {
            { "Вернуть наверх по центру", "Reset to top center" },
            { "Размер", "Size" },
            { "Режимы", "Modes" },
            { "Настроить верхнюю панель", "Customize toolbar" },
            { "Режим включён", "Mode applied" },
            {
                "Главная",
                "Home"
            },
            {
                "Время",
                "Time"
            },
            {
                "Фокус",
                "Focus"
            },
            {
                "Сводка",
                "Today"
            },
            {
                "Полка",
                "Shelf"
            },
            {
                "Идеи",
                "Ideas"
            },
            {
                "Игра",
                "Game"
            },
            {
                "Стиль",
                "Style"
            },
            {
                "Клавиши",
                "Keys"
            },
            {
                "Перевод",
                "Translate"
            },
            {
                "Счёт",
                "Calc"
            },
            {
                "Пресеты",
                "Presets"
            },
            {
                "Плеер",
                "Player"
            },
            {
                "Действие недоступно · попробуй ещё раз",
                "Unavailable. Please try again"
            },
            {
                "Вызов через значок в трее",
                "Open from the system tray"
            },
            {
                "Пробел занят • вызов ",
                "Space is busy • use "
            },
            {
                "Открыть остров",
                "Open island"
            },
            {
                "Встроенный плеер",
                "Local player"
            },
            {
                "Игровая защита вручную · вкл / выкл",
                "Toggle manual game protection"
            },
            {
                "Записать идею",
                "Save an idea"
            },
            {
                "Подборка для разбора",
                "Idea collection"
            },
            {
                "Таймер",
                "Timer"
            },
            {
                "Настроить",
                "Settings"
            },
            {
                "Демо · следующая сцена",
                "Demo • next scene"
            },
            {
                "Открыть демо отдельно",
                "Open demo separately"
            },
            {
                "Не удалось открыть демо",
                "Unable to start demo"
            },
            {
                "По центру экрана",
                "Reset to top center"
            },
            {
                "Скрыть / показать",
                "Hide / show"
            },
            {
                "Папка данных",
                "Data folder"
            },
            {
                "Выйти из демо",
                "Exit demo"
            },
            {
                "Выйти",
                "Exit"
            },
            {
                "На полке · ",
                "On the shelf • "
            },
            {
                "ДЕМО   /   PULSE     ·     F2 следующий эпизод",
                "DEMO   /   PULSE   •   F2 next scene"
            },
            {
                "Закреплено    ·    Pulse",
                "Pinned   •   Pulse"
            },
            {
                "D A N S L A V     /     О С Т Р О В",
                "D A N S L A V     /     I S L A N D"
            },
            {
                "Не удалось открыть",
                "Unable to open"
            },
            {
                "Мандарин",
                "Tangerine"
            },
            {
                "Классика",
                "Classic"
            },
            {
                "Светлый",
                "Light"
            },
            {
                "Стекло",
                "Glass"
            },
            {
                "Лёд",
                "Ice"
            },
            {
                "Закат",
                "Sunset"
            },
            {
                "Лес",
                "Forest"
            },
            {
                "Пион",
                "Peony"
            },
            {
                "Океан",
                "Ocean"
            },
            {
                "Неон",
                "Neon"
            },
            {
                "Графит",
                "Graphite"
            },
            {
                "Мята",
                "Mint"
            },
            {
                "Черника",
                "Blueberry"
            },
            {
                "Мёд",
                "Honey"
            },
            {
                "Рубин",
                "Ruby"
            },
            {
                "Лазурь",
                "Azure"
            },
            {
                "Бумага",
                "Paper"
            },
            {
                "Терминал",
                "Terminal"
            },
            {
                "Свой цвет",
                "Custom"
            },
            {
                "Открепить",
                "Unpin"
            },
            {
                "Закрепить",
                "Pin"
            },
            {
                "Свернуть",
                "Collapse"
            },
            {
                "Завершить приложение",
                "Quit app"
            },
            {
                " мс",
                " ms"
            },
            {
                "Закрыть",
                "Close"
            },
            {
                "Принять",
                "Accept"
            },
            {
                "Отклонить",
                "Decline"
            },
            {
                "ЗАРЯД",
                "BATTERY"
            },
            {
                "Музыка на паузе",
                "Music is paused"
            },
            {
                "Запусти трек в браузере или плеере",
                "Start a track in a browser or player"
            },
            {
                "Пауза / воспроизведение",
                "Play / pause"
            },
            {
                "Щелчок — без звука, колесо — громкость",
                "Click to mute, scroll to change volume"
            },
            {
                "Перемешать",
                "Shuffle"
            },
            {
                "Предыдущий трек",
                "Previous track"
            },
            {
                "Следующий трек",
                "Next track"
            },
            {
                "Повтор трека",
                "Repeat track"
            },
            {
                "Громкость",
                "Volume"
            },
            {
                "Идея",
                "Idea"
            },
            {
                "Снимок",
                "Capture"
            },
            {
                "Секундомер",
                "Stopwatch"
            },
            {
                " м",
                " m"
            },
            {
                "Своё время в минутах",
                "Custom minutes"
            },
            {
                "От 1 до 360 минут",
                "1 to 360 minutes"
            },
            {
                "Установить минуты",
                "Set minutes"
            },
            {
                "Сброс",
                "Reset"
            },
            {
                "Пауза",
                "Pause"
            },
            {
                "Запустить",
                "Start"
            },
            {
                "Продолжить",
                "Resume"
            },
            {
                "Круг",
                "Lap"
            },
            {
                "Старт",
                "Start"
            },
            {
                "Круг ",
                "Lap "
            },
            {
                "Не беспокоить",
                "Do not disturb"
            },
            {
                "Приостанови сообщения на острове. Таймер и напоминания останутся на виду.",
                "Pause island messages. Your timer and reminders stay visible."
            },
            {
                "Осталось  ",
                "Left  "
            },
            {
                "Уведомления разрешены",
                "Notifications on"
            },
            {
                " мин",
                " min"
            },
            {
                "Завершить",
                "End"
            },
            {
                "До вечера",
                "Until tonight"
            },
            {
                "Уведомления Windows  ↗",
                "Windows notifications  ↗"
            },
            {
                "За сегодня",
                "Today"
            },
            {
                "Приложения",
                "Apps"
            },
            {
                "Треки",
                "Tracks"
            },
            {
                "Таймеров завершено",
                "Completed timers"
            },
            {
                "Смена трека",
                "Track changes"
            },
            {
                "Запусков скриншотера",
                "Screenshots"
            },
            {
                "Идей добавлено",
                "Ideas added"
            },
            {
                "Время в программах",
                "Time in apps"
            },
            {
                "Считается только активное время с момента включения. Хранятся названия программ за текущий день.",
                "Counts active time while enabled. App names stay on this PC for the current day."
            },
            {
                "Последние 20 треков остаются в памяти до выхода.",
                "The last 20 tracks stay in memory until you quit."
            },
            {
                "Файлы",
                "Files"
            },
            {
                "Программы",
                "Launchers"
            },
            {
                "Перетащи файл на остров. Отсюда его можно перетащить в монтаж или чат. Полка хранит пути до выхода.",
                "Drop a file onto the island and drag it to an editor or chat. Shortcuts stay until you quit."
            },
            {
                "Убрать с полки",
                "Remove from shelf"
            },
            {
                "Закрепить программу",
                "Pin an app"
            },
            {
                "Программы|*.exe;*.lnk",
                "Apps|*.exe;*.lnk"
            },
            {
                "Звук Windows|*.wav",
                "Sound|*.wav"
            },
            {
                "Мои идеи",
                "My ideas"
            },
            {
                "Готово",
                "Done"
            },
            {
                "Буфер",
                "Clipboard"
            },
            {
                "В разбор",
                "Collect"
            },
            {
                "Все активные",
                "All active"
            },
            {
                "Только ссылки",
                "Links only"
            },
            {
                "Ссылки и заметки",
                "Notes and links"
            },
            {
                "Перетащи ссылку в остров или добавь заметку во вкладке «Мои идеи».",
                "Drop a link onto the island or add a note under My ideas."
            },
            {
                "Включить заметки",
                "Include notes"
            },
            {
                "Скопировать подборку",
                "Copy collection"
            },
            {
                "Подборка пуста",
                "Collection is empty"
            },
            {
                "Вставь текст в чат и отправь, когда закончишь подборку",
                "Paste into chat, then send when ready"
            },
            {
                "Запоминать скопированный текст",
                "Remember copied text"
            },
            {
                "До 20 фрагментов в оперативной памяти. Не включай, если копируешь секреты. Отключение очищает список.",
                "Up to 20 items in memory. Keep off when copying secrets. Disabling clears the list."
            },
            {
                "Копировать",
                "Copy"
            },
            {
                "Сохранить в идеи",
                "Save as idea"
            },
            {
                "Мысль или ссылка   /   Enter сохранить",
                "Idea or link   /   Enter to save"
            },
            {
                "Вставь ссылку или запиши мысль",
                "Paste a link or type an idea"
            },
            {
                "Вставить из буфера",
                "Paste"
            },
            {
                "Добавить",
                "Add"
            },
            {
                "Нет",
                "Off"
            },
            {
                " ч",
                " h"
            },
            {
                "Экспорт",
                "Export"
            },
            {
                "Отложи на потом",
                "Save for later"
            },
            {
                "Пока здесь пусто",
                "Nothing here yet"
            },
            {
                "Ссылку можно бросить прямо на часы. Она появится здесь, даже если ты закроешь приложение.",
                "Drag a link onto the clock. It will still be here after you restart the app."
            },
            {
                "Нажми на кружок слева от идеи, чтобы отметить её готовой.",
                "Click the circle next to an idea to mark it done."
            },
            {
                "Вернуть",
                "Restore"
            },
            {
                "Напомнить ",
                "Remind "
            },
            {
                "dd.MM в HH:mm",
                "dd.MM HH:mm"
            },
            {
                "Заметка",
                "Note"
            },
            {
                "Скопировать",
                "Copy"
            },
            {
                "Открыть источник",
                "Open source"
            },
            {
                "Изменить идею",
                "Edit idea"
            },
            {
                "Назад",
                "Back"
            },
            {
                "Сохранить",
                "Save"
            },
            {
                "Введи текст",
                "Enter some text"
            },
            {
                "Дальше",
                "Next"
            },
            {
                "Темы",
                "Themes"
            },
            {
                "Палитра",
                "Colors"
            },
            {
                "Вид",
                "Shape"
            },
            {
                "Положение",
                "Position"
            },
            {
                "Панель",
                "Layout"
            },
            {
                "Шрифт",
                "Font"
            },
            {
                "Масштаб",
                "Scale"
            },
            {
                "Скругление",
                "Corner radius"
            },
            {
                "Плотность фона",
                "Opacity"
            },
            {
                "Показывать секунды",
                "Show seconds"
            },
            {
                "24-часовой формат",
                "24-hour clock"
            },
            {
                "Показывать обложки",
                "Show artwork"
            },
            {
                "Треки на свёрнутом острове",
                "Track on compact island"
            },
            {
                "Таймер на свёрнутом острове",
                "Timer on compact island"
            },
            {
                "Загрузка системы на главной",
                "System usage on home screen"
            },
            {
                "Обводка",
                "Outline"
            },
            {
                "Тень",
                "Shadow"
            },
            {
                "Остров",
                "Island"
            },
            {
                "Сеть",
                "Network"
            },
            {
                "О проекте",
                "About"
            },
            {
                "Нажми Ctrl или Alt и клавишу. Esc для отмены.",
                "Press Ctrl or Alt and a key. Esc cancels."
            },
            {
                "Рыжим отмечены занятые сочетания. Нажми, чтобы заменить.",
                "Occupied combinations are highlighted. Click to reassign."
            },
            {
                "Нажми сочетание и задай своё. Backspace убирает привязку.",
                "Click a shortcut to edit it. Backspace clears it."
            },
            {
                "Нажми клавиши",
                "Press keys"
            },
            {
                "Вернуть стандартные",
                "Restore defaults"
            },
            {
                "Видимость и анимация",
                "Visibility and motion"
            },
            {
                "События и устройства",
                "Events and devices"
            },
            {
                "Запускать вместе с Windows",
                "Start with Windows"
            },
            {
                "Всегда поверх окон",
                "Always on top"
            },
            {
                "Открывать при наведении",
                "Expand on hover"
            },
            {
                "Прятать при полном экране",
                "Hide in fullscreen"
            },
            {
                "Оповещения Telegram и Discord",
                "Telegram and Discord notifications"
            },
            {
                "Только новые системные уведомления Windows. Сообщения не записываются. Отображаются поверх окон.",
                "New Windows notifications appear above other windows. Messages are not saved."
            },
            {
                "Проверяю доступ",
                "Checking access"
            },
            {
                "Доступ к уведомлениям  ↗",
                "Notification access  ↗"
            },
            {
                "Звук таймера",
                "Timer sound"
            },
            {
                "Выбрать WAV",
                "Choose WAV"
            },
            {
                "По умолчанию",
                "Default"
            },
            {
                "Звук Windows",
                "System sound"
            },
            {
                "Погода на главной · Open-Meteo",
                "Home weather • Open-Meteo"
            },
            {
                "Сменить город",
                "Change city"
            },
            {
                "В Open-Meteo передаётся только название города. Данные погоды © Open-Meteo, CC BY 4.0.",
                "Only the city is sent to Open-Meteo. Weather data © Open-Meteo, CC BY 4.0."
            },
            {
                "Перевод по горячей клавише",
                "Translate using hotkey"
            },
            {
                "Если включить, при нажатии горячей клавиши выделенный текст сразу отправится в Google Translate.",
                "If enabled, the shortcut immediately sends selected text to Google Translate."
            },
            {
                "Пинг в игровой строке",
                "Ping in the game bar"
            },
            {
                "Сохранить адрес",
                "Save address"
            },
            {
                "Введи адрес сервера",
                "Enter server address"
            },
            {
                "Адрес сохранён",
                "Address saved"
            },
            {
                "Измеряется отклик адреса выше. Для пинга игры укажи её сервер. Нужна поддержка ICMP.",
                "Test the specified host. Game servers must support ICMP for this to work."
            },
            {
                "Перерыв в игре",
                "Break reminder"
            },
            {
                "Выключен",
                "Off"
            },
            {
                "Приложение Pulse for Windows",
                "Pulse for Windows app"
            },
            {
                "Левая кнопка открывает, правая сворачивает, колесо над часами меняет громкость. Перетащи ссылку в остров или нажми Ctrl + Alt + D.",
                "Click to expand. Right-click to collapse. Scroll over the clock to change volume. Drop a link or press Ctrl + Alt + D."
            },
            {
                "Первоисточник  ↗",
                "Original video ↗"
            },
            {
                "Закрыть остров",
                "Quit island"
            },
            {
                "Текст отправится в Google только после нажатия кнопки языка.",
                "The text is sent to Google after you choose a language."
            },
            {
                "Копировать перевод",
                "Copy translation"
            },
            {
                "Выдели фразу в редакторе или вставь её сюда",
                "Select text in an editor or paste here"
            },
            {
                "Сократи фразу до 500 байт",
                "Shorten to 500 bytes"
            },
            {
                "Перевожу…",
                "Translating…"
            },
            {
                "Сервис перевода недоступен. Проверь подключение.",
                "Translation unavailable. Check your connection."
            },
            {
                "На русский",
                "To Russian"
            },
            {
                "На английский",
                "To English"
            },
            {
                "Из буфера",
                "Paste"
            },
            {
                "Калькулятор",
                "Calculator"
            },
            {
                "200 + 15%   или   100 USD в RUB",
                "200 + 15%   or   100 USD to RUB"
            },
            {
                "Получаю курсы…",
                "Loading rates…"
            },
            {
                "Проверь выражение или доступ к курсам",
                "Check your expression or connection"
            },
            {
                "Посчитать",
                "Calculate"
            },
            {
                "Для валют загружается таблица cbr-xml-daily.ru. Само выражение остаётся на компьютере.",
                "Rates come from cbr-xml-daily.ru. Your expression stays on this PC."
            },
            {
                "Часы Windows",
                "Windows clock"
            },
            {
                "У курсора",
                "By cursor"
            },
            {
                "Работа",
                "Work"
            },
            {
                "Музыка",
                "Music"
            },
            {
                "Сверху • пружина",
                "Top • spring"
            },
            {
                "Дата • правый угол",
                "Date • right corner"
            },
            {
                "Только клавиши",
                "Keyboard only"
            },
            {
                "Без перекрытий",
                "No overlap"
            },
            {
                "Скрыть в игре",
                "Hide in games"
            },
            {
                "Волна и прогресс",
                "Wave and progress"
            },
            {
                "Есть занятые сочетания • проверь вкладку клавиш",
                "Shortcut conflict • see Keys"
            },
            {
                "Пресет применён",
                "Preset applied"
            },
            {
                "Поведение",
                "Behavior"
            },
            {
                "События",
                "Events"
            },
            {
                "Мои",
                "My presets"
            },
            {
                "Мои клавиши",
                "My shortcuts"
            },
            {
                "Сохранить свой",
                "Save custom"
            },
            {
                "Видимость",
                "Visibility"
            },
            {
                "Всегда",
                "Always"
            },
            {
                "У края",
                "Near edge"
            },
            {
                "По клавишам",
                "Shortcut only"
            },
            {
                "Вызвать",
                "Summon"
            },
            {
                "На месте",
                "In place"
            },
            {
                "Центр экрана",
                "Screen center"
            },
            {
                "Анимация",
                "Motion"
            },
            {
                "Пружина",
                "Spring"
            },
            {
                "Плавно",
                "Smooth"
            },
            {
                "Отключена",
                "Off"
            },
            {
                "Длительность",
                "Duration"
            },
            {
                "Раскрывать при наведении",
                "Expand on hover"
            },
            {
                "Зона у края",
                "Edge zone"
            },
            {
                "Блокировать перенос мышью",
                "Lock position"
            },
            {
                "Экономия • без анимаций и тени",
                "Eco • no shadows or animation"
            },
            {
                "При вызове у курсора или по центру используется монитор под мышью. Повторное нажатие сворачивает панель. В режиме «По клавишам» всплывающие сообщения скрыты.",
                "Cursor and center modes use the screen under the mouse pointer. Press again to collapse. Shortcut mode silences the pop-ups."
            },
            {
                "Приветствие при запуске",
                "Greeting at startup"
            },
            {
                "Сохранено",
                "Saved"
            },
            {
                "Сохрани текущий вид и клавиши",
                "Save current look and shortcuts"
            },
            {
                "Введи название",
                "Enter a name"
            },
            {
                "Такое имя уже есть",
                "Name in use"
            },
            {
                "Заметки, файлы и разрешения остаются общими. Готовые пресеты сохраняют твои сочетания и монитор.",
                "Notes, files and permissions are shared. Built-in presets keep your shortcuts and monitor."
            },
            {
                "Применить",
                "Apply"
            },
            {
                "Монитор",
                "Monitor"
            },
            {
                "Основной",
                "Primary"
            },
            {
                "Экран ",
                "Screen "
            },
            {
                "↖ Слева",
                "↖ Left"
            },
            {
                "↑ Верх",
                "↑ Top"
            },
            {
                "Справа ↗",
                "Right ↗"
            },
            {
                "← Слева",
                "← Left"
            },
            {
                "Центр",
                "Center"
            },
            {
                "Справа →",
                "Right →"
            },
            {
                "↙ Слева",
                "↙ Left"
            },
            {
                "↓ Низ",
                "↓ Bottom"
            },
            {
                "Справа ↘",
                "Right ↘"
            },
            {
                "Часы и дата в две строки",
                "Clock and date on two lines"
            },
            {
                "Запретить перетаскивание",
                "Lock dragging"
            },
            {
                "Отступ",
                "Margin"
            },
            {
                "Полоска у левой или правой стены",
                "Tab at the left or right edge"
            },
            {
                "На панели задач • поверх часов Windows",
                "Over the clock in the taskbar"
            },
            {
                "Внизу панель раскрывается вверх. Системные часы Windows остаются на месте. Чтобы двигать остров вручную, сними блокировку и тяни за часы или подпись.",
                "The bottom island expands up. The Windows clock stays in place. Unlock dragging to move by the clock or footer."
            },
            {
                "Моя музыка",
                "My music"
            },
            {
                "Фон",
                "Background"
            },
            {
                "Текст",
                "Text"
            },
            {
                "Акцент",
                "Accent"
            },
            {
                "Применить палитру",
                "Apply colors"
            },
            {
                "Цвет должен выглядеть как #FF8935",
                "Use HEX such as #FF8935"
            },
            {
                "Текст сливается с фоном",
                "Insufficient text contrast"
            },
            {
                "Взять текущие",
                "Use current"
            },
            {
                "Меняй значения HEX. Образец сверху обновляется сразу.",
                "Edit the HEX fields for a live preview."
            },
            {
                "Свёрнутый остров",
                "Compact island"
            },
            {
                "Часы",
                "Clock"
            },
            {
                "Батарея",
                "Battery"
            },
            {
                "Вкладки",
                "Tabs"
            },
            {
                "Выше",
                "Move up"
            },
            {
                "Ниже",
                "Move down"
            },
            {
                "Основная",
                "Fixed"
            },
            {
                "Скрыть",
                "Hide"
            },
            {
                "Показатели",
                "Readings"
            },
            {
                "Защита",
                "Protection"
            },
            {
                "Вид строки",
                "HUD style"
            },
            {
                "ПИНГ",
                "PING"
            },
            {
                "Сеанс   ",
                "Session   "
            },
            {
                "    ·    FPS активного процесса из RTSS",
                "   •   FPS from RTSS for active process"
            },
            {
                "Убрать строку",
                "Hide desktop HUD"
            },
            {
                "Строка на столе",
                "Desktop HUD"
            },
            {
                "Настроить пинг и перерыв",
                "Ping and break reminders"
            },
            {
                "Автозащита в полном экране и играх",
                "Protect fullscreen and selected games"
            },
            {
                "Оставить показатели • клики насквозь",
                "Keep a click-through HUD"
            },
            {
                "При защите отключаются наведение, уведомления и горячие клавиши. Вручную переключить режим можно через значок в трее.",
                "Disables hover, alerts and shortcuts. Use the tray icon to toggle manual protection."
            },
            {
                "Игры в окне • имена процессов через запятую",
                "Windowed games • comma-separated processes"
            },
            {
                "Запомнить",
                "Save list"
            },
            {
                "Список сохранён",
                "List saved"
            },
            {
                "Например, game.exe, client.exe. Курсор не удерживается в пределах монитора.",
                "For example, game.exe, client.exe. The cursor can move across screens."
            },
            {
                "Включить до отмены в трее",
                "Enable until disabled in tray"
            },
            {
                "Обычный",
                "Normal"
            },
            {
                "Красный",
                "Red"
            },
            {
                "Показатели на рабочем столе",
                "Show HUD on desktop"
            },
            {
                "Реальные FPS доступны с работающим RTSS. Прочерк означает отсутствие данных. В эксклюзивном полном экране игра может скрыть строку.",
                "FPS requires RTSS. A dash means no data. Exclusive fullscreen may obscure the HUD."
            },
            {
                "ДЕМО",
                "DEMO"
            },
            {
                "В демо музыка отключена",
                "Music is disabled in demo mode"
            },
            {
                "Выбери звуковой файл",
                "Choose an audio file"
            },
            {
                "В очереди • ",
                "In queue • "
            },
            {
                "Музыка доступна в обычном режиме",
                "Music is available outside demo mode"
            },
            {
                "Добавить треки",
                "Add tracks"
            },
            {
                "Музыка|*.mp3;*.wav;*.wma;*.aac;*.m4a;*.flac",
                "Music|*.mp3;*.wav;*.wma;*.aac;*.m4a;*.flac"
            },
            {
                "Нет доступа к файлу",
                "File unavailable"
            },
            {
                "Открываю…",
                "Opening…"
            },
            {
                "Формат недоступен. Проверь кодек Windows.",
                "Unsupported format. Check your Windows codecs."
            },
            {
                "Сначала включи трек",
                "Play a track first"
            },
            {
                "Для поиска нужен исполнитель. Для файлов используй «Автор - Трек»",
                "Artist required. Use Artist - Title as the file name"
            },
            {
                "Ищу в LRCLIB…",
                "Searching LRCLIB…"
            },
            {
                "Слова загружены",
                "Lyrics loaded"
            },
            {
                "Синхронный текст не найден",
                "No synced lyrics found"
            },
            {
                "Очередь",
                "Queue"
            },
            {
                "Слова",
                "Lyrics"
            },
            {
                "Звук",
                "Sound"
            },
            {
                "Источники",
                "Sources"
            },
            {
                "+ Музыка",
                "+ Music"
            },
            {
                "Плеер Windows",
                "Windows player"
            },
            {
                "На главную",
                "Home"
            },
            {
                "Выбери трек",
                "Choose a track"
            },
            {
                "Старт / пауза",
                "Play / pause"
            },
            {
                "Предыдущий",
                "Previous"
            },
            {
                "Следующий",
                "Next"
            },
            {
                "Повтор",
                "Repeat"
            },
            {
                "Брось музыку сюда",
                "Drop music here"
            },
            {
                "Или выбери сразу несколько треков. Очередь живёт до закрытия приложения. Поддержка MP3, WAV, FLAC и M4A зависит от кодеков Windows.",
                "Or select multiple files. The queue stays until you quit. MP3, WAV, FLAC and M4A support depends on Windows codecs."
            },
            {
                "Найти слова в LRCLIB",
                "Search LRCLIB"
            },
            {
                "При нажатии отправятся название трека и исполнитель. Локально читается одноимённый файл .lrc рядом с музыкой.",
                "Search sends the artist and track name. You can also use a local .lrc file with the same base name as the audio track."
            },
            {
                "Громкость плеера",
                "Player volume"
            },
            {
                "Системный звук недоступен",
                "System audio unavailable"
            },
            {
                "Громкость Windows",
                "Windows volume"
            },
            {
                "Визуализация",
                "Visualizer"
            },
            {
                "Полосы",
                "Bars"
            },
            {
                "Зеркало",
                "Mirror"
            },
            {
                "Волна",
                "Wave"
            },
            {
                "Только визуализация",
                "Visualizer only"
            },
            {
                "Свечение",
                "Glow"
            },
            {
                "Прогресс на острове",
                "Progress bar"
            },
            {
                "Медиасеансы Windows",
                "Windows media sessions"
            },
            {
                "Автовыбор",
                "Automatic"
            },
            {
                "Плеер или вкладка браузера должны поддерживать управление мультимедиа Windows. Для выбора локальных файлов открой «Очередь».",
                "Select a browser or player that supports Windows media controls. For local files, open Queue."
            },
            {
                "Цвет темы",
                "Theme"
            },
            {
                "Лента Pulse",
                "Pulse ribbon"
            },
            {
                "Ягоды",
                "Berries"
            },
            {
                "Огонь",
                "Fire"
            },
            {
                "Море",
                "Sea"
            },
            {
                "Реакция на уровень звука Windows",
                "React to Windows playback level"
            },
            {
                "Расширять по мере воспроизведения",
                "Grow with track progress"
            },
            {
                "Строка песни на острове",
                "Lyric line on island"
            },
            {
                "Снизу",
                "Bottom"
            },
            {
                "Сверху",
                "Top"
            },
            {
                "Только лента",
                "Ribbon only"
            },
            {
                "Реакция использует пиковый уровень воспроизведения всей системы. Звук и микрофон не записываются.",
                "This uses the system playback peak level. It does not record audio or the microphone."
            },
            {
                "В демо автозапуск отключён",
                "Startup disabled in demo"
            },
            {
                "Нет доступа к автозапуску",
                "Cannot change startup"
            },
            {
                "Выделить область",
                "Capture region"
            },
            {
                "Микрофон",
                "Microphone"
            },
            {
                "Скрыть остров",
                "Hide island"
            },
            {
                "Выход",
                "Quit"
            },
            {
                "Воспроизведение",
                "Play / pause"
            },
            {
                "Сохранить идею",
                "Save idea"
            },
            {
                "Заметки",
                "Notes"
            },
            {
                "Режим игры",
                "Game mode"
            },
            {
                "Полка файлов",
                "File shelf"
            },
            {
                "Показать остров",
                "Show island"
            },
            {
                "Открыть приложение трека",
                "Open media app"
            },
            {
                "Звук вкл / выкл",
                "Mute / unmute"
            },
            {
                "Громче",
                "Volume up"
            },
            {
                "Тише",
                "Volume down"
            },
            {
                "Мой плеер",
                "My player"
            },
            {
                "Следующий пресет",
                "Next preset"
            },
            {
                "Слова песни",
                "Lyrics"
            },
            {
                "Выбрать монитор",
                "Switch monitor"
            },
            {
                "Файл настроек не читается. Исходник сохранён.",
                "Unable to read settings. Original preserved."
            },
            {
                "Нет записи в папку данных",
                "Data folder is read-only"
            },
            {
                "Идеи — ",
                "Ideas — "
            },
            {
                "Ясно",
                "Clear"
            },
            {
                "Облачно",
                "Cloudy"
            },
            {
                "Туман",
                "Fog"
            },
            {
                "Дождь",
                "Rain"
            },
            {
                "Снег",
                "Snow"
            },
            {
                "Ливень",
                "Showers"
            },
            {
                "Гроза",
                "Thunderstorm"
            },
            {
                "разряжен",
                "empty"
            },
            {
                "низкий",
                "low"
            },
            {
                "средний",
                "medium"
            },
            {
                "полный",
                "full"
            },
            {
                "Загружено  ·  ",
                "Downloaded • "
            },
            {
                " МБ/с",
                " MB/s"
            },
            {
                "Зарядка подключена",
                "Charger connected"
            },
            {
                "Питание от батареи",
                "On battery"
            },
            {
                "Мало заряда  ·  ",
                "Low battery • "
            },
            {
                "Раскладка   ",
                "Input language   "
            },
            {
                "вкл",
                "on"
            },
            {
                "выкл",
                "off"
            },
            {
                "Звук выключен",
                "Muted"
            },
            {
                "Громкость   ",
                "Volume   "
            },
            {
                "Через 15 мин  ·  ",
                "In 15 min • "
            },
            {
                "МИК",
                "MIC"
            },
            {
                "КАМ",
                "CAM"
            },
            {
                "Активно   ",
                "Active   "
            },
            {
                "Windows не сообщает заряд устройств",
                "No device battery data from Windows"
            },
            {
                "Яркость   ",
                "Brightness   "
            },
            {
                "Вывод   ",
                "Output   "
            },
            {
                "Накопитель отключён",
                "Drive disconnected"
            },
            {
                "Зарядка, звук, USB, яркость, раскладка",
                "Power, audio, USB, brightness, language"
            },
            {
                "Батареи Bluetooth и Xbox",
                "Bluetooth and Xbox batteries"
            },
            {
                "Проверяю устройства…",
                "Checking devices…"
            },
            {
                "Уведомления о загрузках браузера и Steam",
                "Browser and Steam downloads"
            },
            {
                "Индикатор микрофона и камеры",
                "Camera and microphone indicator"
            },
            {
                "Напомнить об идее за 15 минут",
                "Remind 15 minutes before an idea is due"
            },
            {
                "Локальная проверка папки загрузок, статусов Steam и доступа по данным Windows. Файлы браузера не открываются. Индикаторы зависят от драйверов и обновлений Windows.",
                "Monitors local download metadata, Steam and Windows access status. Browser downloads are not opened. Driver support varies."
            },
            {
                "Ctrl + Alt + Пробел занято. Сейчас работает Ctrl + Alt + I.",
                "Ctrl + Alt + Space is busy. Use Ctrl + Alt + I."
            },
            {
                "Микрофон  ·  Ctrl + Alt + Shift + M",
                "Mic • Ctrl + Alt + Shift + M"
            },
            {
                " • Вызов через трей",
                " • Open from tray"
            },
            {
                "Занято другим действием",
                "Assigned to another action"
            },
            {
                "Занято в Windows",
                "Busy in Windows"
            },
            {
                "Сочетание сохранено",
                "Shortcut saved"
            },
            {
                "Сейчас доступно ",
                "Available now • "
            },
            {
                "Используй Ctrl или Alt",
                "Use Ctrl or Alt"
            },
            {
                "Уже используется на острове",
                "Already assigned"
            },
            {
                "Занято другой программой",
                "Used by another app"
            },
            {
                "Клавиши сохранены",
                "Keys saved"
            },
            {
                "В демо системные действия отключены",
                "System actions disabled in demo"
            },
            {
                "Микрофон недоступен",
                "Microphone unavailable"
            },
            {
                "Микрофон выключен",
                "Microphone muted"
            },
            {
                "Микрофон включён",
                "Microphone on"
            },
            {
                "Фокус · 25 минут",
                "Focus • 25 min"
            },
            {
                "Фокус завершён",
                "Focus ended"
            },
            {
                "Открой плеер в панели задач",
                "Open player from taskbar"
            },
            {
                "Нужна ссылка или текст",
                "Add a link or text"
            },
            {
                "Слишком длинная заметка",
                "Note too long"
            },
            {
                "Идея сохранена",
                "Idea saved"
            },
            {
                "Уже есть · поднял в начало",
                "Already saved • moved to top"
            },
            {
                "В демо файлы не записываются",
                "Demo does not write files"
            },
            {
                "Экспорт готов",
                "Export ready"
            },
            {
                "Не удалось сохранить список",
                "Could not save list"
            },
            {
                "Демо · буфер не изменён",
                "Demo • clipboard unchanged"
            },
            {
                "Скопировано",
                "Copied"
            },
            {
                "Буфер сейчас занят",
                "Clipboard busy"
            },
            {
                "Буфер  ·  ",
                "Clipboard • "
            },
            {
                "Снимок недоступен",
                "Capture unavailable"
            },
            {
                "Демо · системный звук не меняется",
                "Demo • system audio unchanged"
            },
            {
                "Звук недоступен",
                "Audio unavailable"
            },
            {
                "Громкость  ",
                "Volume  "
            },
            {
                "Сначала включи музыку",
                "Play music first"
            },
            {
                "Плеер не поддерживает это действие",
                "Player does not support this action"
            },
            {
                "ДЕМО  ·  Звонок  00:01",
                "DEMO • Call 00:01"
            },
            {
                "ДЕМО  ·  Отклонено",
                "DEMO • Declined"
            },
            {
                "Подтверди звонок в Discord",
                "Confirm call in Discord"
            },
            {
                "Не вижу кнопок звонка в Discord",
                "Discord call buttons unavailable"
            },
            {
                "Нажато «Принять»",
                "Accept clicked"
            },
            {
                "Нажато «Отклонить»",
                "Decline clicked"
            },
            {
                "Не удалось обновить погоду",
                "Weather update failed"
            },
            {
                "Таймер завершён",
                "Time is up"
            },
            {
                "Перерыв  ·  ",
                "Break • "
            },
            {
                " мин в игре",
                " min in game"
            },
            {
                "Напоминание",
                "Reminder"
            },
            {
                "Не забыть",
                "Remember"
            },
            {
                "Мандариновый закат",
                "Tangerine Sunset"
            },
            {
                "Демо",
                "Demo"
            },
            {
                "Снять, как ссылка падает на остров",
                "Record a link dropping onto the island"
            },
            {
                "Записать звук клавиши",
                "Record a keystroke sound"
            },
            {
                "Идея для следующего ролика",
                "Idea for the next clip"
            },
            {
                "Telegram · ДЕМО",
                "Telegram • DEMO"
            },
            {
                "Рома",
                "Alex"
            },
            {
                "Скинь, где ты это нашёл",
                "Send me the link"
            },
            {
                "Discord · ДЕМО",
                "Discord • DEMO"
            },
            {
                "Входящий звонок",
                "Incoming call"
            },
            {
                "Нет доступа к уведомлениям",
                "Notification access unavailable"
            },
            {
                "Ожидаю новые уведомления",
                "Waiting for new notifications"
            },
            {
                "Служба недоступна · ",
                "Service unavailable • "
            },
            {
                "Стрелка",
                "Arrow"
            },
            {
                "Маркер",
                "Marker"
            },
            {
                "Размыть",
                "Blur"
            },
            {
                "Рамка",
                "Frame"
            },
            {
                "Остров  ·  Выдели область",
                "Island • Select region"
            },
            {
                "Текст подписи      •      Esc закрыть      •      Ctrl+Z отменить",
                "Caption    •    Esc close    •    Ctrl+Z undo"
            },
            {
                "Выдели область     •     Esc для отмены",
                "Select region    •    Esc to cancel"
            },
            {
                "Буфер занят",
                "Clipboard busy"
            },
            {
                "Выбери другое имя или папку.",
                "Choose a different file or folder."
            },
            {
                "Звуковые эффекты",
                "Sound effects"
            },
            {
                "Не удалось записать новый файл",
                "Could not save new file"
            }
        };
        public static string Text(string ru)
        {
            string result;
            return English && ru != null && translations.TryGetValue(ru, out result) ? result : ru;
        }
    }

    public partial class Island
    {
        void SelectLanguage(bool english)
        {
            cfg.English = Ui.English = english;
            until = System.DateTime.MinValue;
            notice = "";
            Save();
            if (tray != null)
            {
                foreach (System.Windows.Forms.ToolStripItem item in tray.ContextMenuStrip.Items)
                {
                    if (item.Tag is string)
                        item.Text = Ui.Text((string)item.Tag);
                }
            }

            Register();
            Refresh(true);
        }
    }
}
