using System.Reflection;

static class TextsTests
{
    [Case("the language follows the Windows culture, English as the last resort")]
    static void LocaleFromCulture()
    {
        Check.Equal(Locale.Pt, Texts.LocaleOf("pt-BR"));
        Check.Equal(Locale.Pt, Texts.LocaleOf("pt-PT"));
        Check.Equal(Locale.Es, Texts.LocaleOf("es-AR"));
        Check.Equal(Locale.En, Texts.LocaleOf("fr-FR"));
        Check.Equal(Locale.En, Texts.LocaleOf(""));
        Check.Equal(Locale.En, Texts.LocaleOf(null));
    }

    [Case("a chosen language wins over Windows, and none means Windows")]
    static void ChosenLanguage()
    {
        Check.Equal(Texts.For(Locale.Es), Texts.For((Locale?)Locale.Es));
        Check.Equal(Texts.For(Texts.LocaleOf(System.Globalization.CultureInfo.CurrentUICulture.Name)), Texts.For((Locale?)null));
    }

    [Case("every text exists in every language, with its placeholder")]
    static void EveryText()
    {
        foreach (var locale in new[] { Locale.Pt, Locale.En, Locale.Es })
        {
            var texts = Texts.For(locale);
            foreach (var field in typeof(Texts).GetFields(BindingFlags.Public | BindingFlags.Instance))
            {
                if (field.FieldType != typeof(string)) continue;
                var value = (string)field.GetValue(texts);
                Check.True(!string.IsNullOrEmpty(value), locale + " " + field.Name);
            }
            foreach (var withNumber in new[] { texts.AgeMinutes, texts.AgeHours, texts.FileEdit, texts.MoreQuestions, texts.HooksCount, texts.LastEvent, texts.HooksFailed, texts.Version, texts.MadeBy, texts.UpdateAvailable, texts.UpdateBalloon, texts.UpdateFailed, texts.LastEventFrom, texts.NoClaudeCodeHint, texts.EntriesIntro, texts.TestFailed, texts.UpToDate, texts.UpdateCheckFailed, texts.TimeWaited, texts.TooltipWaiting, texts.SeveralSubagents })
                Check.True(withNumber.Contains("{0}"), locale + " placeholder in " + withNumber);
            Check.True(texts.LastEventFrom.Contains("{1}"), locale + " session placeholder");
            Check.Equal(6, texts.SoundNames.Length);
            Check.Equal(System.Enum.GetNames(typeof(SessionState)).Length, texts.StateNames.Length);
            Check.Equal(texts.StateNames.Length, texts.StateGroupNames.Length);
            Check.Equal(System.Enum.GetNames(typeof(PanelLayout)).Length, texts.PanelLayoutNames.Length);
            Check.Equal(System.Enum.GetNames(typeof(Theme)).Length, texts.ThemeNames.Length);
            Check.Equal(System.Enum.GetNames(typeof(Highlight)).Length, texts.HighlightNames.Length);
            Check.Equal(System.Enum.GetNames(typeof(IconSize)).Length, texts.IconNames.Length);
        }
    }

    [Case("tray tooltips fit the 63 characters Windows allows")]
    static void TooltipsFit()
    {
        foreach (var locale in new[] { Locale.Pt, Locale.En, Locale.Es })
        {
            var texts = Texts.For(locale);
            Check.True(texts.TooltipListening.Length <= 63, locale + " listening");
            Check.True(texts.TooltipPortTaken.Length <= 63, locale + " port taken: " + texts.TooltipPortTaken.Length);
            Check.True(string.Format(texts.TooltipWaiting, 999).Length <= 63, locale + " waiting");
        }
    }

    [Case("the words match the spec")]
    static void Words()
    {
        Check.Equal("PERMISSÃO", Texts.For(Locale.Pt).PermissionWord);
        Check.Equal("DONE", Texts.For(Locale.En).DoneWord);
        Check.Equal("hace {0} min", Texts.For(Locale.Es).AgeMinutes);
        Check.Equal("Batida", Texts.For(Locale.Pt).SoundNames[1]);
        Check.Equal("Ninguno", Texts.For(Locale.Es).SoundNames[0]);
        Check.Equal("Which option stays?", Texts.For(Locale.En).SampleQuestion);
        Check.Equal("Sinaleiro: ligado", Texts.For(Locale.Pt).TooltipListening);
    }
}
