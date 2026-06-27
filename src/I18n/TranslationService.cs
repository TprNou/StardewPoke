
using StardewModdingAPI;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;

namespace StardewPoke.I18n
{
    public class TranslationService
    {
        private readonly IMonitor _monitor;
        private readonly ITranslationHelper _translation;

        public TranslationService(IMonitor monitor, IModHelper helper)
        {
            _monitor = monitor;
            _translation = helper.Translation;
        }

        public string GetPokemonName(string englishName)
        {
            if (string.IsNullOrEmpty(englishName)) return englishName;
            var key = $"pokemon.{englishName.ToLowerInvariant()}";
            var translation = _translation.Get(key);
            return translation.HasValue() ? translation.ToString() : englishName;
        }

        public string GetMoveName(string englishName)
        {
            if (string.IsNullOrEmpty(englishName)) return englishName;
            var key = $"move.{englishName.ToLowerInvariant()}";
            var translation = _translation.Get(key);
            return translation.HasValue() ? translation.ToString() : englishName;
        }
    }
}
