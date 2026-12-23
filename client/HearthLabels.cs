using System;
using System.Collections.Generic;
using System.Globalization;

namespace FarmChunkClient
{
    // All mod-owned visible labels use keys. Item/creature names and user names are separate.
    internal static class HearthLabels
    {
        private static readonly Dictionary<string,string[]> Values = new Dictionary<string,string[]>(StringComparer.Ordinal)
        {
            { "hearth.farmchunk.title", new[] { "Farm statistics", "Статистика ферм", "Farmstatistik" } },
            { "hearth.farmchunk.status.disabled", new[] { "Server integration disabled. Local tools remain available.", "Интеграция с сервером отключена. Локальные инструменты доступны.", "Serverintegration deaktiviert. Lokale Werkzeuge bleiben verfügbar." } },
            { "hearth.farmchunk.status.local", new[] { "Local world. No dedicated server is required.", "Локальный мир. Выделенный сервер не требуется.", "Lokale Welt. Kein dedizierter Server nötig." } },
            { "hearth.farmchunk.status.error", new[] { "Statistics unavailable. Local tools remain available.", "Статистика недоступна. Локальные инструменты доступны.", "Statistik nicht verfügbar. Lokale Werkzeuge bleiben verfügbar." } },
            { "hearth.farmchunk.status.denied", new[] { "The server has disabled statistics sharing.", "Сервер отключил передачу статистики.", "Der Server hat die Statistikfreigabe deaktiviert." } },
            { "hearth.farmchunk.status.loading", new[] { "Checking for FarmChunkServer…", "Поиск FarmChunkServer…", "FarmChunkServer wird gesucht…" } },
            { "hearth.farmchunk.status.unsupported", new[] { "No compatible server response. Local tools remain available.", "Нет ответа совместимого сервера. Локальные инструменты доступны.", "Keine kompatible Serverantwort. Lokale Werkzeuge bleiben verfügbar." } },
            { "hearth.farmchunk.status.connected", new[] { "Connected · updated {0} s ago", "Подключено · обновлено {0} с назад", "Verbunden · vor {0} s aktualisiert" } },
            { "hearth.farmchunk.status.raw", new[] { "Unknown format · raw statistics", "Неизвестный формат · исходная статистика", "Unbekanntes Format · Rohstatistik" } },
            { "hearth.farmchunk.active", new[] { "Active zones", "Активные зоны", "Aktive Zonen" } },
            { "hearth.farmchunk.waiting", new[] { "Waiting", "Ожидают", "Wartend" } },
            { "hearth.farmchunk.players", new[] { "Players", "Игроки", "Spieler" } },
            { "hearth.farmchunk.detailed", new[] { "Detailed", "Подробно", "Ausführlich" } },
            { "hearth.farmchunk.compact", new[] { "Compact", "Кратко", "Kompakt" } },
            { "hearth.farmchunk.empty.show", new[] { "Empty: show", "Пустые: показать", "Leere: an" } },
            { "hearth.farmchunk.empty.hide", new[] { "Empty: hide", "Пустые: скрыть", "Leere: aus" } },
            { "hearth.farmchunk.sort.count", new[] { "Sort: count", "По количеству", "Nach Anzahl" } },
            { "hearth.farmchunk.sort.name", new[] { "Sort: A–Z", "По имени", "Nach Name" } },
            { "hearth.farmchunk.none", new[] { "None", "Нет", "Keine" } },
            { "hearth.farmchunk.farms.empty", new[] { "No active farms", "Нет активных ферм", "Keine aktiven Farmen" } },
            { "hearth.farmchunk.creatures", new[] { "Creatures", "Существа", "Kreaturen" } },
            { "hearth.farmchunk.taming", new[] { "Taming progress", "Приручение", "Zähmfortschritt" } },
            { "hearth.farmchunk.taming.note", new[] { "Subset of wild creatures", "Часть диких существ", "Teil der Wildtiere" } },
            { "hearth.farmchunk.taming.empty", new[] { "No started tames", "Нет начатого приручения", "Keine begonnenen Zähmungen" } },
            { "hearth.farmchunk.taming.more", new[] { "+{0} more animals (server limit)", "+{0} животных (лимит сервера)", "+{0} weitere Tiere (Serverlimit)" } },
            { "hearth.farmchunk.types.more", new[] { "+{0} more types (server limit)", "+{0} типов (лимит сервера)", "+{0} weitere Arten (Serverlimit)" } },
            { "hearth.farmchunk.spawners", new[] { "Spawners present", "Спавнеры", "Vorhandene Spawner" } },
            { "hearth.farmchunk.nests", new[] { "Greydwarf nests", "Гнёзда грейдворфов", "Grauzwergnester" } },
            { "hearth.farmchunk.geysers", new[] { "Surtling geysers", "Гейзеры суртлингов", "Surtling-Geysire" } },
            { "hearth.farmchunk.items", new[] { "Ground items · units", "Предметы на земле · шт.", "Bodenobjekte · Stück" } },
            { "hearth.farmchunk.sector", new[] { "Sector", "Сектор", "Sektor" } },
            { "hearth.farmchunk.loaded", new[] { "Loaded", "Загружен", "Geladen" } },
            { "hearth.farmchunk.yes", new[] { "Yes", "Да", "Ja" } },
            { "hearth.farmchunk.pending", new[] { "Pending", "Ожидание", "Ausstehend" } },
            { "hearth.farmchunk.objects", new[] { "Objects", "Объекты", "Objekte" } },
            { "hearth.farmchunk.owned", new[] { "Server-owned", "Владелец: сервер", "Serverbesitz" } },
            { "hearth.farmchunk.instances", new[] { "Instantiated", "Созданные объекты", "Instanziiert" } },
            { "hearth.farmchunk.state.tame", new[] { "tamed", "приручён", "gezähmt" } },
            { "hearth.farmchunk.state.wild", new[] { "wild", "дикий", "wild" } },
            { "hearth.farmchunk.state.young", new[] { "young", "детёныш", "jung" } },
            { "hearth.farmchunk.height", new[] { "Height · sea level", "Высота · ур. моря", "Höhe · Meeresspiegel" } },
            { "hearth.farmchunk.grid.type", new[] { "Grid type", "Тип сетки", "Gittertyp" } },
            { "hearth.farmchunk.grid.size", new[] { "Grid size", "Размер сетки", "Gittergröße" } },
            { "hearth.farmchunk.mode.ground", new[] { "Ground", "Земля", "Boden" } },
            { "hearth.farmchunk.mode.walls", new[] { "Walls", "Стены", "Wände" } },
            { "hearth.farmchunk.mode.corners", new[] { "Corners", "Углы", "Ecken" } },
            { "hearth.farmchunk.direction.n", new[] { "N", "С", "N" } },
            { "hearth.farmchunk.direction.s", new[] { "S", "Ю", "S" } },
            { "hearth.farmchunk.direction.e", new[] { "E", "В", "O" } },
            { "hearth.farmchunk.direction.w", new[] { "W", "З", "W" } },
            { "hearth.farmchunk.unit.m", new[] { "m", "м", "m" } },
            { "hearth.farmchunk.zdo", new[] { "ZDOs", "ZDO", "ZDOs" } },
            { "hearth.farmchunk.collapse", new[] { "Collapse farm", "Свернуть ферму", "Farm einklappen" } },
            { "hearth.farmchunk.expand", new[] { "Expand farm", "Развернуть ферму", "Farm ausklappen" } },
            { "hearth.farmchunk.zone.hud", new[] { "Zone boundaries", "Границы чанков", "Zonengrenzen" } },
            { "hearth.farmchunk.unknown", new[] { "Unavailable", "Недоступно", "Nicht verfügbar" } },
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
            if(!Values.TryGetValue("hearth.farmchunk."+key,out var row)) return "";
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
