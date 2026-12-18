using System;
using System.Collections.Generic;

namespace MetroKapisi
{
    /// <summary>
    /// Every word the player reads, in English (the default) and Turkish. Japanese is not here:
    /// it is only station sign decoration and is the same in both languages.
    /// </summary>
    public static class Loc
    {
        /// <summary>Raised when the player picks the other language; open screens rewrite their texts.</summary>
        public static event Action Changed;

        public static bool Turkish { get { return GameSettings.Language == Language.Turkish; } }

        /// <summary>The line in the chosen language. A text that is not a key (a Japanese balloon) comes back unchanged.</summary>
        public static string T(string key)
        {
            return key != null && Table.TryGetValue(key, out string[] line) ? line[Turkish ? 1 : 0] : key;
        }

        /// <summary>The English line, for the scene builder.</summary>
        public static string En(string key)
        {
            if (!Table.TryGetValue(key, out string[] line)) throw new ArgumentException("Unknown text key: " + key);
            return line[0];
        }

        public static string F(string key, params object[] values) { return string.Format(T(key), values); }

        public static void Raise() { if (Changed != null) Changed(); }

        /// <summary>All lines of both languages, so the flow test can check that the fonts have every letter.</summary>
        public static IEnumerable<string[]> All { get { return Table.Values; } }

        static readonly Dictionary<string, string[]> Table = new Dictionary<string, string[]>
        {
            // Splash and main menu
            { "splash.status", new[] { "First train is coming", "İlk tren geliyor" } },
            { "splash.opening", new[] { "Doors opening", "Kapılar açılıyor" } },
            { "sign.nowArriving", new[] { "Now arriving", "Şimdi geliyor" } },
            { "sign.line", new[] { "Yamanote Line", "Yamanote Hattı" } },
            { "menu.play", new[] { "Play", "Oyna" } },
            { "menu.settings", new[] { "Settings", "Ayarlar" } },
            { "menu.quit", new[] { "Quit", "Çıkış" } },
            { "menu.version", new[] { "Version {0}", "Sürüm {0}" } },

            // Settings box
            { "settings.title", new[] { "Settings", "Ayarlar" } },
            { "settings.sound", new[] { "Sound", "Ses" } },
            { "settings.display", new[] { "Display", "Görüntü" } },
            { "settings.controls", new[] { "Controls", "Kontroller" } },
            { "settings.volume", new[] { "Volume", "Ses düzeyi" } },
            { "settings.ambience", new[] { "Ambience", "Ortam sesi" } },
            { "settings.quality", new[] { "Quality", "Kalite" } },
            { "settings.sensitivity", new[] { "Mouse sensitivity", "Fare hassasiyeti" } },
            { "settings.fullscreen", new[] { "Full screen", "Tam ekran" } },
            { "settings.language", new[] { "Language", "Dil" } },
            { "settings.back", new[] { "Back", "Geri" } },
            { "settings.on", new[] { "On", "Açık" } },
            { "settings.off", new[] { "Off", "Kapalı" } },
            { "switch.off", new[] { "Off", "Kapalı" } },
            { "switch.on", new[] { "On", "Açık" } },
            { "quality.low", new[] { "Low", "Düşük" } },
            { "quality.medium", new[] { "Medium", "Orta" } },
            { "quality.high", new[] { "High", "Yüksek" } },

            // Departure board
            { "train.next", new[] { "Next train", "Sonraki tren" } },
            { "train.arriving", new[] { "Train arriving", "Tren geliyor" } },
            { "train.unloading", new[] { "Getting off", "Yolcular iniyor" } },
            { "train.departsIn", new[] { "Departs in", "Kalkışa" } },
            { "train.closing", new[] { "Doors closing", "Kapılar kapanıyor" } },
            { "train.departing", new[] { "Departing", "Tren kalkıyor" } },
            { "train.count", new[] { "Train {0}/{1}", "Tren {0}/{1}" } },
            { "unit.seconds", new[] { "s", "sn" } },
            { "hud.delay", new[] { "Delay", "Gecikme" } },
            { "hud.crowded", new[] { "Platform too full", "Peron çok kalabalık" } },
            { "hud.goalDone", new[] { "Goal done: {0}", "Hedef tamam: {0}" } },
            { "hud.shiftStart", new[] { "{0}, {1}", "{0}, {1}" } },
            { "hud.trainArriving", new[] { "Train {0} of {1} arriving at platform", "Tren {0}/{1} perona yaklaşıyor" } },
            { "hud.combo", new[] { "Combo", "Kombo" } },

            // Shift plate and goals
            { "hud.satisfaction", new[] { "Satisfaction", "Memnuniyet" } },
            { "hud.safety", new[] { "Safety", "Güvenlik" } },
            { "hud.goals", new[] { "Goals", "Hedefler" } },
            { "hud.pause", new[] { "Pause", "Duraklat" } },
            { "goal.board", new[] { "Board {0} passengers", "{0} yolcu bindir" } },
            { "goal.squeeze", new[] { "Shove {0} passengers in", "{0} yolcuyu iterek sığdır" } },
            { "goal.delay", new[] { "Max delay {0} s", "En fazla {0} sn gecikme" } },
            { "goal.runners", new[] { "Stop {0} runners", "{0} koşucu durdur" } },
            { "goal.perfect", new[] { "{0} perfect pushes", "{0} kusursuz itiş" } },
            { "level.first", new[] { "First Shift", "İlk Mesai" } },
            { "level.runners", new[] { "Last-Second Runners", "Son Saniye Koşucuları" } },
            { "day.monday", new[] { "Monday", "Pazartesi" } },
            { "day.tuesday", new[] { "Tuesday", "Salı" } },
            { "shift.morning", new[] { "Morning rush", "Sabah yoğunluğu" } },
            { "shift.evening", new[] { "Evening rush", "Akşam yoğunluğu" } },

            // Ability stand
            { "hud.energy", new[] { "Energy", "Enerji" } },
            { "action.push", new[] { "Push", "İt" } },
            { "action.rescue", new[] { "Free", "Kurtar" } },
            { "action.kick", new[] { "Kick", "Tekmele" } },
            { "key.space", new[] { "Space", "Boşluk" } },
            { "hud.door", new[] { "Door {0}", "Kapı {0}" } },
            { "skill.kick", new[] { "Kick", "Tekme" } },
            { "skill.whistle", new[] { "Whistle", "Düdük" } },

            // Pause and result boards
            { "pause.status", new[] { "Service suspended", "Sefer durduruldu" } },
            { "pause.line", new[] { "{0}, train {1} of {2}", "{0}, tren {1}/{2}" } },
            { "pause.resume", new[] { "Resume", "Devam et" } },
            { "button.mainMenu", new[] { "Main menu", "Ana menü" } },
            { "result.shiftOver", new[] { "Shift complete", "Vardiya tamam" } },
            { "result.won", new[] { "Level complete", "Bölüm tamamlandı" } },
            { "result.subAll", new[] { "{0}, all {1} goals met", "{0}, {1} hedefin hepsi tamam" } },
            { "result.subSome", new[] { "{0}, {1} of {2} goals met", "{0}, {2} hedeften {1} tamam" } },
            { "result.lost", new[] { "Level failed", "Bölüm başarısız" } },
            { "result.nextShift", new[] { "Next shift: {0}", "Sıradaki vardiya: {0}" } },
            { "result.allGoals", new[] { "All goals met.", "Bütün hedefler tamam." } },
            { "result.someMissed", new[] { "Some goals were missed.", "Bazı hedefler eksik kaldı." } },
            { "result.overcrowded", new[] { "The platform overflowed.", "Peron aşırı doldu." } },
            { "result.noSatisfaction", new[] { "Passenger satisfaction hit zero.", "Yolcu memnuniyeti sıfırlandı." } },
            { "result.noSafety", new[] { "Safety hit zero.", "Güvenlik sıfırlandı." } },
            { "goalState.done", new[] { "Done", "Tamam" } },
            { "goalState.open", new[] { "Ongoing", "Sürüyor" } },
            { "goalState.missed", new[] { "Missed", "Eksik" } },
            { "result.continue", new[] { "Next shift", "Sonraki vardiya" } },
            { "result.retry", new[] { "Retry", "Tekrar oyna" } },
            { "result.nextLevel", new[] { "Next level", "Sonraki bölüm" } },
            { "result.earnings", new[] { "Earnings", "Kazanç" } },
            { "stat.boarded", new[] { "Passengers boarded", "Binen yolcu" } },
            { "stat.squeezed", new[] { "Shoved in", "İtilerek sıkıştırılan" } },
            { "stat.perfect", new[] { "Perfect pushes", "Kusursuz itiş" } },
            { "stat.combo", new[] { "Best combo", "En yüksek kombo" } },
            { "stat.kicks", new[] { "Kicks", "Tekme" } },
            { "stat.runners", new[] { "Runners stopped", "Durdurulan koşucu" } },
            { "stat.items", new[] { "Items freed", "Kurtarılan eşya" } },
            { "stat.delay", new[] { "Worst delay", "En kötü gecikme" } },

            // Pop-ups, banners and balloons of the game
            { "sim.tired", new[] { "Tired!", "Yorgun!" } },
            { "sim.lastSecondSave", new[] { "Last-second save!", "Son saniye kurtarışı!" } },
            { "sim.kickNotReady", new[] { "Kick not ready", "Tekme hazır değil" } },
            { "sim.faceDoor", new[] { "Face a train door!", "Bir trenin kapısına bak!" } },
            { "sim.queueEmpty", new[] { "Nobody in the queue", "Kuyruk boş" } },
            { "sim.noEnergy", new[] { "Not enough energy!", "Enerji yetersiz!" } },
            { "sim.kickCount", new[] { "Kick: {0} passengers squeezed in", "Tekme: {0} yolcu içeri sıkıştı" } },
            { "sim.kick", new[] { "Kick!", "Tekme!" } },
            { "sim.stopped", new[] { "Stopped!", "Durdu!" } },
            { "sim.itemSaved", new[] { "Item freed!", "Eşya kurtarıldı!" } },
            { "sim.blocked", new[] { "Blocked!", "Engellendi!" } },
            { "sim.tooEarly", new[] { "Too early!", "Daha erken!" } },
            { "sim.departNow", new[] { "Depart!", "Kalkış!" } },
            { "sim.yellowLine", new[] { "Stay behind the yellow line!", "Sarı çizginin gerisine!" } },
            { "sim.melody", new[] { "Departure jingle: last passengers!", "Kalkış melodisi: son yolcular!" } },
            { "sim.doorsClosing", new[] { "Doors closing!", "Kapılar kapanıyor!" } },
            { "sim.perfectDeparture", new[] { "Perfect departure!", "Kusursuz kalkış!" } },
            { "sim.onTime", new[] { "On-time departure!", "Dakik kalkış!" } },
            { "sim.delay", new[] { "Delay: {0} s", "Gecikme: {0} sn" } },
            { "sim.gaveUp", new[] { "Gave up...", "Vazgeçti..." } },
            { "sim.conductor", new[] { "Conductor freed it (delay!)", "Kondüktör kurtardı (gecikme!)" } },
            { "sim.bagStuck", new[] { "Bag stuck! (E)", "Çanta sıkıştı! (E)" } },
            { "sim.lastSecondRunner", new[] { "Last-second runner!", "Son saniye koşucusu!" } },
            { "say.noRoom", new[] { "I don't fit!", "Sığmıyorum!" } },
            { "say.oof", new[] { "Oof!", "Uff!" } },
            { "say.squashed", new[] { "So squashed!", "Sıkıştık!" } },
            { "say.ahh", new[] { "Ahh!", "Ahh!" } },
            { "say.missed", new[] { "Aw, missed it...", "Ah, kaçırdım..." } },
            { "say.ohNo", new[] { "Oh no!", "Hay aksi!" } },
            { "say.ugh", new[] { "Ugh...", "Of..." } },
            { "say.late", new[] { "I'll be late!", "Geç kalacağım!" } },
            { "say.comeOn", new[] { "Come on...", "Hadi ama..." } },

            // Plates over runners
            { "label.runner", new[] { "Runner: whistle (F) or block the way", "Koşucu: F düdük ya da önüne geç" } },
            { "label.headphones", new[] { "Runner in headphones: block them, E", "Koşucu (kulaklıklı): önüne geç, E" } },
            { "label.behind", new[] { "Runner behind you, look back", "Koşan yolcu var, arkana bak" } },

            // Signs of the 3D station
            { "led.next", new[] { "Next train on the way", "Sonraki tren yolda" } },
            { "led.arriving", new[] { "Train arriving", "Tren geliyor" } },
            { "led.unloading", new[] { "Let riders off first", "Önce inenler" } },
            { "led.departsIn", new[] { "Departs in {0} s", "Kalkışa {0} sn" } },
            { "led.closing", new[] { "Doors closing", "Kapılar kapanıyor" } },
            { "led.departed", new[] { "Train departed", "Tren kalktı" } },
            { "sign.exit", new[] { "Exit", "Çıkış" } },
        };
    }
}
