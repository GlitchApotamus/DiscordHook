using DiscordHook.Utils.Discord;
using HarmonyLib;

namespace DiscordHook.Patches;

[HarmonyPatch(typeof(SemiFunc), nameof(SemiFunc.OnSceneSwitch))]
internal static class LevelTransitionPatch
{
    private static readonly string[] CardinalUnits =
    {
        "zero", "one", "two", "three", "four", "five", "six", "seven", "eight", "nine",
        "ten", "eleven", "twelve", "thirteen", "fourteen", "fifteen", "sixteen",
        "seventeen", "eighteen", "nineteen"
    };

    private static readonly string[] OrdinalUnits =
    {
        "zeroth", "first", "second", "third", "fourth", "fifth", "sixth", "seventh",
        "eighth", "ninth", "tenth", "eleventh", "twelfth", "thirteenth", "fourteenth",
        "fifteenth", "sixteenth", "seventeenth", "eighteenth", "nineteenth"
    };

    private static readonly string[] CardinalTens =
    {
        "", "", "twenty", "thirty", "forty", "fifty", "sixty", "seventy", "eighty", "ninety"
    };

    private static readonly string[] OrdinalTens =
    {
        "", "", "twentieth", "thirtieth", "fortieth", "fiftieth", "sixtieth",
        "seventieth", "eightieth", "ninetieth"
    };

    [HarmonyPostfix]
    private static void OnSceneSwitch(bool _gameOver, bool _leaveGame)
    {
        var run = RunManager.instance;
        if (_gameOver || _leaveGame || !run || !run.levelCurrent ||
            run.levelCurrent == run.levelRecording)
        {
            return;
        }

        string message;
        if (SemiFunc.RunIsShop())
        {
            message = run.levelsCompleted > 0
                ? $"Moving to the {ToWords(run.levelsCompleted, ordinal: true)} shop!"
                : "Moving to the shop!";
        }
        else if (SemiFunc.RunIsArena())
        {
            message = "Moving to the disposal arena!";
        }
        else if (SemiFunc.RunIsLevel())
        {
            string levelName = run.levelCurrent.NarrativeName;
            message = string.IsNullOrWhiteSpace(levelName)
                ? $"Moving to level {run.levelsCompleted + 1}!"
                : $"Moving to level {run.levelsCompleted + 1}: {levelName}!";
        }
        else
        {
            return;
        }

        new DiscordMessage().PostDiscordMessage(message, new DiscordEmbed
        {
            Description = message,
            Color = 65280,
        });
    }

    private static string ToWords(int number, bool ordinal)
    {
        if (number < 20) return ordinal ? OrdinalUnits[number] : CardinalUnits[number];
        if (number < 100)
        {
            int tens = number / 10;
            int units = number % 10;
            if (units == 0) return ordinal ? OrdinalTens[tens] : CardinalTens[tens];
            return $"{CardinalTens[tens]}-{ToWords(units, ordinal)}";
        }

        int scale;
        string name;
        if (number >= 1000000000) { scale = 1000000000; name = "billion"; }
        else if (number >= 1000000) { scale = 1000000; name = "million"; }
        else if (number >= 1000) { scale = 1000; name = "thousand"; }
        else { scale = 100; name = "hundred"; }

        string prefix = $"{ToWords(number / scale, ordinal: false)} {name}";
        int remainder = number % scale;
        if (remainder != 0) return $"{prefix} {ToWords(remainder, ordinal)}";
        return ordinal ? $"{prefix}th" : prefix;
    }
}
