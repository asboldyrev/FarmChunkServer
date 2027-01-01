using System;
using System.Collections.Generic;
using System.Globalization;

namespace FarmChunkClient
{
    // All mod-owned visible labels use keys. Item/creature names and user names are separate.
    internal static class ClientLabels
    {
        private static readonly Dictionary<string,string[]> Values = new Dictionary<string,string[]>(StringComparer.Ordinal)
        {
            { "farmchunk.title", new[] { "Farm statistics", "Статистика ферм", "Farmstatistik" } },
            { "farmchunk.status.disabled", new[] { "Server integration disabled. Local tools remain available.", "Интеграция с сервером отключена. Локальные инструменты доступны.", "Serverintegration deaktiviert. Lokale Werkzeuge bleiben verfügbar." } },
            { "farmchunk.status.local", new[] { "Local world. No dedicated server is required.", "Локальный мир. Выделенный сервер не требуется.", "Lokale Welt. Kein dedizierter Server nötig." } },
            { "farmchunk.status.error", new[] { "Statistics unavailable. Local tools remain available.", "Статистика недоступна. Локальные инструменты доступны.", "Statistik nicht verfügbar. Lokale Werkzeuge bleiben verfügbar." } },
            { "farmchunk.status.denied", new[] { "The server has disabled statistics sharing.", "Сервер отключил передачу статистики.", "Der Server hat die Statistikfreigabe deaktiviert." } },
            { "farmchunk.status.loading", new[] { "Checking for FarmChunkServer…", "Поиск FarmChunkServer…", "FarmChunkServer wird gesucht…" } },
            { "farmchunk.status.unsupported", new[] { "No compatible server response. Local tools remain available.", "Нет ответа совместимого сервера. Локальные инструменты доступны.", "Keine kompatible Serverantwort. Lokale Werkzeuge bleiben verfügbar." } },
            { "farmchunk.status.connected", new[] { "Connected · updated {0} s ago", "Подключено · обновлено {0} с назад", "Verbunden · vor {0} s aktualisiert" } },
            { "farmchunk.status.raw", new[] { "Unknown format · raw statistics", "Неизвестный формат · исходная статистика", "Unbekanntes Format · Rohstatistik" } },
            { "farmchunk.active", new[] { "Active zones", "Активные зоны", "Aktive Zonen" } },
            { "farmchunk.waiting", new[] { "Waiting", "Ожидают", "Wartend" } },
            { "farmchunk.players", new[] { "Players", "Игроки", "Spieler" } },
            { "farmchunk.detailed", new[] { "Detailed", "Подробно", "Ausführlich" } },
            { "farmchunk.compact", new[] { "Compact", "Кратко", "Kompakt" } },
            { "farmchunk.empty.show", new[] { "Empty: show", "Пустые: показать", "Leere: an" } },
            { "farmchunk.empty.hide", new[] { "Empty: hide", "Пустые: скрыть", "Leere: aus" } },
            { "farmchunk.sort.count", new[] { "Sort: count", "По количеству", "Nach Anzahl" } },
            { "farmchunk.sort.name", new[] { "Sort: A–Z", "По имени", "Nach Name" } },
            { "farmchunk.none", new[] { "None", "Нет", "Keine" } },
            { "farmchunk.farms.empty", new[] { "No active farms", "Нет активных ферм", "Keine aktiven Farmen" } },
            { "farmchunk.creatures", new[] { "Creatures", "Существа", "Kreaturen" } },
            { "farmchunk.taming", new[] { "Taming progress", "Приручение", "Zähmfortschritt" } },
            { "farmchunk.taming.note", new[] { "Subset of wild creatures", "Часть диких существ", "Teil der Wildtiere" } },
            { "farmchunk.taming.empty", new[] { "No started tames", "Нет начатого приручения", "Keine begonnenen Zähmungen" } },
            { "farmchunk.taming.more", new[] { "+{0} more animals (server limit)", "+{0} животных (лимит сервера)", "+{0} weitere Tiere (Serverlimit)" } },
            { "farmchunk.types.more", new[] { "+{0} more types (server limit)", "+{0} типов (лимит сервера)", "+{0} weitere Arten (Serverlimit)" } },
            { "farmchunk.production", new[] { "Production", "Производство", "Produktion" } },
            { "farmchunk.production.more", new[] { "+{0} more buildings (server limit)", "+{0} строений (лимит сервера)", "+{0} weitere Gebäude (Serverlimit)" } },
            { "farmchunk.production.queue", new[] { "Input: {0}", "Сырьё: {0}", "Rohstoff: {0}" } },
            { "farmchunk.production.fuel", new[] { "Fuel: {0}", "Топливо: {0}", "Brennstoff: {0}" } },
            { "farmchunk.production.output", new[] { "Stored/ready: {0}", "Готово: {0}", "Vorrat/fertig: {0}" } },
            { "farmchunk.production.progress", new[] { "Progress: {0}", "Прогресс: {0}", "Fortschritt: {0}" } },
            { "farmchunk.production.state.Unknown", new[] { "Unknown", "Неизвестно", "Unbekannt" } },
            { "farmchunk.production.state.Pending", new[] { "Not loaded", "Не загружено", "Nicht geladen" } },
            { "farmchunk.production.state.Working", new[] { "Working", "Работает", "Arbeitet" } },
            { "farmchunk.production.state.Queued", new[] { "Loaded (state unverified)", "Загружено (статус неизвестен)", "Befüllt (Status unbekannt)" } },
            { "farmchunk.production.state.Empty", new[] { "No input", "Нет сырья", "Kein Rohstoff" } },
            { "farmchunk.production.state.NoFuel", new[] { "No fuel", "Нет топлива", "Kein Brennstoff" } },
            { "farmchunk.production.state.NoInputOrFuel", new[] { "No input or fuel", "Нет сырья и топлива", "Kein Rohstoff oder Brennstoff" } },
            { "farmchunk.production.state.NoRoof", new[] { "Needs roof", "Нет крыши", "Dach fehlt" } },
            { "farmchunk.production.state.SmokeBlocked", new[] { "Smoke blocked", "Дым заблокирован", "Rauch blockiert" } },
            { "farmchunk.production.state.NoWind", new[] { "No wind", "Нет ветра", "Kein Wind" } },
            { "farmchunk.production.state.Blocked", new[] { "Blocked", "Остановлено", "Blockiert" } },
            { "farmchunk.production.state.Full", new[] { "Full", "Заполнено", "Voll" } },
            { "farmchunk.production.state.Ready", new[] { "Ready", "Готово", "Fertig" } },
            { "farmchunk.production.state.Fermenting", new[] { "Fermenting", "Брожение", "Gärt" } },
            { "farmchunk.production.state.Exposed", new[] { "Exposed", "Нужно укрытие", "Ungeschützt" } },
            { "farmchunk.production.state.NoRoot", new[] { "Root not found", "Корень не найден", "Wurzel nicht gefunden" } },
            { "farmchunk.production.state.RootDepleted", new[] { "Root depleted", "Корень истощён", "Wurzel erschöpft" } },
            { "farmchunk.production.state.NoFire", new[] { "No fire", "Нет огня", "Kein Feuer" } },
            { "farmchunk.production.state.Burnt", new[] { "Burnt", "Подгорело", "Verbrannt" } },
            { "farmchunk.production.state.NoSpace", new[] { "Needs space", "Нужно больше места", "Mehr Platz nötig" } },
            { "farmchunk.production.state.WrongBiome", new[] { "Wrong biome", "Неподходящий биом", "Falsches Biom" } },
            { "farmchunk.spawners", new[] { "Spawners present", "Спавнеры", "Vorhandene Spawner" } },
            { "farmchunk.nests", new[] { "Greydwarf nests", "Гнёзда грейдворфов", "Grauzwergnester" } },
            { "farmchunk.geysers", new[] { "Surtling geysers", "Гейзеры суртлингов", "Surtling-Geysire" } },
            { "farmchunk.items", new[] { "Ground items · units", "Предметы на земле · шт.", "Bodenobjekte · Stück" } },
            { "farmchunk.sector", new[] { "Sector", "Сектор", "Sektor" } },
            { "farmchunk.loaded", new[] { "Loaded", "Загружен", "Geladen" } },
            { "farmchunk.yes", new[] { "Yes", "Да", "Ja" } },
            { "farmchunk.pending", new[] { "Pending", "Ожидание", "Ausstehend" } },
            { "farmchunk.objects", new[] { "Objects", "Объекты", "Objekte" } },
            { "farmchunk.owned", new[] { "Server-owned", "Владелец: сервер", "Serverbesitz" } },
            { "farmchunk.instances", new[] { "Instantiated", "Созданные объекты", "Instanziiert" } },
            { "farmchunk.state.tame", new[] { "tamed", "приручён", "gezähmt" } },
            { "farmchunk.state.wild", new[] { "wild", "дикий", "wild" } },
            { "farmchunk.state.young", new[] { "young", "детёныш", "jung" } },
            { "farmchunk.height", new[] { "Height · sea level", "Высота · ур. моря", "Höhe · Meeresspiegel" } },
            { "farmchunk.grid.type", new[] { "Grid type", "Тип сетки", "Gittertyp" } },
            { "farmchunk.grid.size", new[] { "Grid size", "Размер сетки", "Gittergröße" } },
            { "farmchunk.mode.ground", new[] { "Ground", "Земля", "Boden" } },
            { "farmchunk.mode.walls", new[] { "Walls", "Стены", "Wände" } },
            { "farmchunk.mode.corners", new[] { "Corners", "Углы", "Ecken" } },
            { "farmchunk.direction.n", new[] { "N", "С", "N" } },
            { "farmchunk.direction.s", new[] { "S", "Ю", "S" } },
            { "farmchunk.direction.e", new[] { "E", "В", "O" } },
            { "farmchunk.direction.w", new[] { "W", "З", "W" } },
            { "farmchunk.unit.m", new[] { "m", "м", "m" } },
            { "farmchunk.zdo", new[] { "ZDOs", "ZDO", "ZDOs" } },
            { "farmchunk.collapse", new[] { "Collapse farm", "Свернуть ферму", "Farm einklappen" } },
            { "farmchunk.expand", new[] { "Expand farm", "Развернуть ферму", "Farm ausklappen" } },
            { "farmchunk.zone.hud", new[] { "Zone boundaries", "Границы чанков", "Zonengrenzen" } },
            { "farmchunk.unknown", new[] { "Unavailable", "Недоступно", "Nicht verfügbar" } },
        };
        internal static int LanguageIndex(string language)
        {
            var s=(language??"").Trim().ToLowerInvariant();
            if(s=="ru" || s.StartsWith("ru-") || s=="russian" || s=="русский") return 1;
            if(s=="de" || s.StartsWith("de-") || s=="german" || s=="deutsch") return 2;
            return 0;
        }
        internal static string Get(string key,string language,params object[] args)
        {
            if(!Values.TryGetValue("farmchunk."+key,out var row)) return "";
            string value=row[LanguageIndex(language)];
            return args==null || args.Length==0?value:string.Format(CultureInfo.CurrentCulture,value,args);
        }
        internal static bool Complete()
        {
            foreach(var row in Values.Values)
                if(row.Length!=3 || Array.Exists(row,string.IsNullOrWhiteSpace)) return false;
            return true;
        }
    }
}

