using System;
using System.Globalization;

public enum Locale { Pt, En, Es }

public sealed class Texts
{
    public string PermissionWord;
    public string QuestionWord;
    public string DoneWord;
    public string AgeNow;
    public string AgeMinutes;
    public string AgeHours;
    public string FileEdit;
    public string OneMoreQuestion;
    public string MoreQuestions;
    public string MenuSettings;
    public string MenuTest;
    public string MenuQuit;
    public string TooltipListening;
    public string TooltipPortTaken;
    public string RowPermission;
    public string RowQuestion;
    public string RowDone;
    public string ColumnShow;
    public string ColumnSound;
    public string ColumnExpiry;
    public string Play;
    public string Never;
    public string CrashNotice;
    public string UpdateFailedNotice;
    public string SampleQuestion;
    public string SampleAnswer;
    public string[] SoundNames;
    public string TabSettings;
    public string TabAbout;
    public string Language;
    public string LanguageAutomatic;
    public string StartWithWindows;
    public string HooksTitle;
    public string HooksCount;
    public string HooksUnreadable;
    public string LastEvent;
    public string NoEventYet;
    public string ReinstallHooks;
    public string HooksWritten;
    public string HooksAlreadyRight;
    public string HooksFailed;
    public string AboutPhrase;
    public string Version;
    public string MadeBy;
    public string MadeIn;

    public const string Name = "Claudio, o Sinaleiro";
    public const string Author = "Felipe Drummond";
    public const string AuthorSite = "devensor.dev";
    public const string Repository = "https://github.com/ffapd1989/claudio-o-sinaleiro";
    public static readonly string[] LanguageNames = { "Português", "English", "Español" };

    static readonly Texts Portuguese = new Texts
    {
        PermissionWord = "PERMISSÃO",
        QuestionWord = "PERGUNTA",
        DoneWord = "CONCLUÍDO",
        AgeNow = "agora",
        AgeMinutes = "há {0} min",
        AgeHours = "há {0} h",
        FileEdit = "Editar {0}",
        OneMoreQuestion = "+1 pergunta",
        MoreQuestions = "+{0} perguntas",
        MenuSettings = "Ajustes…",
        MenuTest = "Testar cartões",
        MenuQuit = "Sair",
        TooltipListening = "Claudio, o Sinaleiro: ligado",
        TooltipPortTaken = "Claudio, o Sinaleiro: porta 47822 ocupada por outro programa",
        RowPermission = "Permissão",
        RowQuestion = "Pergunta",
        RowDone = "Concluído",
        ColumnShow = "Mostrar",
        ColumnSound = "Som",
        ColumnExpiry = "Expira em",
        Play = "Ouvir",
        Never = "Nunca",
        CrashNotice = "O Sinaleiro caiu três vezes em 10 minutos e fica fechado até o próximo login.",
        UpdateFailedNotice = "A versão nova do Sinaleiro não passou nos testes; a anterior continua.",
        SampleQuestion = "Qual opção fica?",
        SampleAnswer = "Tudo pronto: os cartões funcionam.",
        SoundNames = new[] { "Nenhum", "Batida", "Sino", "Ping", "Alarme", "Bolha" },
        TabSettings = "Configurações",
        TabAbout = "Sobre",
        Language = "Idioma",
        LanguageAutomatic = "Automático (Windows)",
        StartWithWindows = "Iniciar com o Windows",
        HooksTitle = "Hooks do Claude Code",
        HooksCount = "{0} de {1} eventos no settings.json",
        HooksUnreadable = "O settings.json não é um JSON válido, e o Sinaleiro não mexe nele.",
        LastEvent = "Último evento recebido: {0}",
        NoEventYet = "Nenhum evento recebido desde que o Sinaleiro abriu",
        ReinstallHooks = "Reinstalar hooks",
        HooksWritten = "Hooks gravados. Sessões já abertas podem precisar ser reabertas.",
        HooksAlreadyRight = "Os hooks já estavam certos, e nada mudou.",
        HooksFailed = "Não deu para gravar o settings.json: {0}",
        AboutPhrase = "Mostra, em cartões no canto da tela, quando uma sessão do Claude Code pede permissão, faz uma pergunta ou termina o que fazia.",
        Version = "Versão {0}",
        MadeBy = "Feito por {0}",
        MadeIn = "feito em Porto Alegre",
    };

    static readonly Texts English = new Texts
    {
        PermissionWord = "PERMISSION",
        QuestionWord = "QUESTION",
        DoneWord = "DONE",
        AgeNow = "now",
        AgeMinutes = "{0} min ago",
        AgeHours = "{0} h ago",
        FileEdit = "Edit {0}",
        OneMoreQuestion = "+1 question",
        MoreQuestions = "+{0} questions",
        MenuSettings = "Settings…",
        MenuTest = "Test cards",
        MenuQuit = "Quit",
        TooltipListening = "Claudio, o Sinaleiro: on",
        TooltipPortTaken = "Claudio, o Sinaleiro: port 47822 is in use by another program",
        RowPermission = "Permission",
        RowQuestion = "Question",
        RowDone = "Done",
        ColumnShow = "Show",
        ColumnSound = "Sound",
        ColumnExpiry = "Expires after",
        Play = "Play",
        Never = "Never",
        CrashNotice = "The Sinaleiro crashed three times in 10 minutes and stays closed until the next sign-in.",
        UpdateFailedNotice = "The new version of the Sinaleiro failed its tests; the previous one keeps running.",
        SampleQuestion = "Which option stays?",
        SampleAnswer = "All set: the cards work.",
        SoundNames = new[] { "None", "Knock", "Chime", "Ping", "Alarm", "Bubble" },
        TabSettings = "Settings",
        TabAbout = "About",
        Language = "Language",
        LanguageAutomatic = "Automatic (Windows)",
        StartWithWindows = "Start with Windows",
        HooksTitle = "Claude Code hooks",
        HooksCount = "{0} of {1} events in settings.json",
        HooksUnreadable = "settings.json is not valid JSON, and the Sinaleiro leaves it alone.",
        LastEvent = "Last event received: {0}",
        NoEventYet = "No event received since the Sinaleiro started",
        ReinstallHooks = "Reinstall hooks",
        HooksWritten = "Hooks written. Sessions already open may need to be reopened.",
        HooksAlreadyRight = "The hooks were already right, and nothing changed.",
        HooksFailed = "Could not write settings.json: {0}",
        AboutPhrase = "Shows, as cards in the corner of the screen, when a Claude Code session asks for permission, asks a question or finishes what it was doing.",
        Version = "Version {0}",
        MadeBy = "Made by {0}",
        MadeIn = "made in Porto Alegre",
    };

    static readonly Texts Spanish = new Texts
    {
        PermissionWord = "PERMISO",
        QuestionWord = "PREGUNTA",
        DoneWord = "LISTO",
        AgeNow = "ahora",
        AgeMinutes = "hace {0} min",
        AgeHours = "hace {0} h",
        FileEdit = "Editar {0}",
        OneMoreQuestion = "+1 pregunta",
        MoreQuestions = "+{0} preguntas",
        MenuSettings = "Ajustes…",
        MenuTest = "Probar tarjetas",
        MenuQuit = "Salir",
        TooltipListening = "Claudio, o Sinaleiro: encendido",
        TooltipPortTaken = "Claudio, o Sinaleiro: puerto 47822 en uso por otro programa",
        RowPermission = "Permiso",
        RowQuestion = "Pregunta",
        RowDone = "Listo",
        ColumnShow = "Mostrar",
        ColumnSound = "Sonido",
        ColumnExpiry = "Caduca tras",
        Play = "Escuchar",
        Never = "Nunca",
        CrashNotice = "El Sinaleiro falló tres veces en 10 minutos y queda cerrado hasta el próximo inicio de sesión.",
        UpdateFailedNotice = "La nueva versión del Sinaleiro no pasó las pruebas; sigue la anterior.",
        SampleQuestion = "¿Qué opción queda?",
        SampleAnswer = "Todo listo: las tarjetas funcionan.",
        SoundNames = new[] { "Ninguno", "Golpe", "Campana", "Ping", "Alarma", "Burbuja" },
        TabSettings = "Configuración",
        TabAbout = "Acerca de",
        Language = "Idioma",
        LanguageAutomatic = "Automático (Windows)",
        StartWithWindows = "Iniciar con Windows",
        HooksTitle = "Hooks de Claude Code",
        HooksCount = "{0} de {1} eventos en settings.json",
        HooksUnreadable = "settings.json no es un JSON válido, y el Sinaleiro no lo toca.",
        LastEvent = "Último evento recibido: {0}",
        NoEventYet = "Ningún evento recibido desde que se abrió el Sinaleiro",
        ReinstallHooks = "Reinstalar hooks",
        HooksWritten = "Hooks guardados. Puede que haya que reabrir las sesiones ya abiertas.",
        HooksAlreadyRight = "Los hooks ya estaban bien, y no cambió nada.",
        HooksFailed = "No se pudo guardar settings.json: {0}",
        AboutPhrase = "Muestra, en tarjetas en la esquina de la pantalla, cuando una sesión de Claude Code pide permiso, hace una pregunta o termina lo que estaba haciendo.",
        Version = "Versión {0}",
        MadeBy = "Hecho por {0}",
        MadeIn = "hecho en Porto Alegre",
    };

    public static Texts For(Locale locale)
    {
        switch (locale)
        {
            case Locale.Pt: return Portuguese;
            case Locale.Es: return Spanish;
            default: return English;
        }
    }

    public static Locale LocaleOf(string cultureName)
    {
        var language = (cultureName ?? "").Split('-')[0].ToLowerInvariant();
        if (language == "pt") return Locale.Pt;
        if (language == "es") return Locale.Es;
        return Locale.En;
    }

    public static Texts For(Locale? chosen)
    {
        return For(chosen ?? LocaleOf(CultureInfo.CurrentUICulture.Name));
    }
}
