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
    public string Volume;
    public string SectionNotices;
    public string SectionConnection;
    public string SectionGeneral;
    public string SectionAbout;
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
    public string AnswersTo;
    public string AboutPhrase;
    public string Version;
    public string MadeBy;
    public string MadeIn;
    public string UpdateAvailable;
    public string UpdateNow;
    public string UpdateBalloon;
    public string UpdateDownloading;
    public string UpdateReady;
    public string UpdateFailed;
    public string Uninstall;
    public string UninstallConfirm;
    public string Snooze;
    public string MenuHistory;
    public string HistoryEmpty;
    public string SectionLook;
    public string Theme;
    public string[] ThemeNames;
    public string Highlight;
    public string[] HighlightNames;
    public string Glow;
    public string Icon;
    public string[] IconNames;
    public string Font;
    public string TextSize;
    public string Lines;
    public string Width;
    public string MinimumHeight;
    public string HeightAutomatic;
    public string LookNote;
    public string SampleLong;

    public const string Name = "Sinaleiro";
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
        TooltipListening = "Sinaleiro: ligado",
        TooltipPortTaken = "Sinaleiro: porta 47822 ocupada por outro programa",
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
        Volume = "Volume",
        SectionNotices = "Notificações",
        SectionConnection = "Conexão",
        SectionGeneral = "Geral",
        SectionAbout = "Sobre",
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
        AnswersTo = "O sinaleiro atende por Claudio.",
        AboutPhrase = "Mostra, em cartões no canto da tela, quando uma sessão do Claude Code pede permissão, faz uma pergunta ou termina o que fazia.",
        Version = "Versão {0}",
        MadeBy = "Feito por {0}",
        MadeIn = "feito em Porto Alegre",
        UpdateAvailable = "Versão nova: {0}",
        UpdateNow = "Atualizar agora",
        UpdateBalloon = "A versão {0} do Sinaleiro está disponível. Clique para atualizar.",
        UpdateDownloading = "Baixando…",
        UpdateReady = "Pronto. A versão nova abre assim que nenhum cartão estiver esperando.",
        UpdateFailed = "Não deu para atualizar: {0}",
        Uninstall = "Desinstalar…",
        UninstallConfirm = "Desinstalar o Sinaleiro? Ele sai do Iniciar com o Windows, tira os hooks dele do settings.json do Claude Code (guardando um .bak), apaga as configurações e o próprio programa e fecha.",
        Snooze = "Lembrar de novo em…",
        MenuHistory = "Histórico",
        HistoryEmpty = "Nenhum aviso desde que o Sinaleiro abriu.",
        SectionLook = "Aparência",
        Theme = "Tema",
        ThemeNames = new[] { "Automático (Windows)", "Escuro", "Claro" },
        Highlight = "Destaque",
        HighlightNames = new[] { "Borda fina", "Cor cheia", "Moldura que pisca", "Fundo tingido" },
        Glow = "Brilho em volta do cartão",
        Icon = "Ícone",
        IconNames = new[] { "Grande", "Médio", "Pequeno" },
        Font = "Fonte",
        TextSize = "Tamanho da letra",
        Lines = "Linhas de texto",
        Width = "Largura",
        MinimumHeight = "Altura mínima",
        HeightAutomatic = "a do texto",
        LookNote = "Os cartões de exemplo no canto da tela mudam junto com os ajustes.",
        SampleLong = "Este cartão tem texto de sobra para mostrar o efeito de cada ajuste. O número de linhas diz até onde o texto vai antes das reticências. A largura põe mais palavras em cada linha. O ícone menor devolve espaço ao texto. A altura mínima vale para os cartões de pouco texto, como os dois de cima, e o cartão passa dela quando o texto pede. Tema, destaque, brilho e fonte mudam na hora. Quando você sair desta aba, os exemplos somem da tela.",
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
        TooltipListening = "Sinaleiro: on",
        TooltipPortTaken = "Sinaleiro: port 47822 is in use by another program",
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
        Volume = "Volume",
        SectionNotices = "Notifications",
        SectionConnection = "Connection",
        SectionGeneral = "General",
        SectionAbout = "About",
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
        AnswersTo = "The traffic light answers to Claudio.",
        AboutPhrase = "Shows, as cards in the corner of the screen, when a Claude Code session asks for permission, asks a question or finishes what it was doing.",
        Version = "Version {0}",
        MadeBy = "Made by {0}",
        MadeIn = "made in Porto Alegre",
        UpdateAvailable = "New version: {0}",
        UpdateNow = "Update now",
        UpdateBalloon = "Version {0} of the Sinaleiro is available. Click to update.",
        UpdateDownloading = "Downloading…",
        UpdateReady = "Done. The new version opens as soon as no card is waiting.",
        UpdateFailed = "Could not update: {0}",
        Uninstall = "Uninstall…",
        UninstallConfirm = "Uninstall the Sinaleiro? It leaves Start with Windows, removes its hooks from Claude Code's settings.json (keeping a .bak), deletes its settings and the program itself, and closes.",
        Snooze = "Remind me again in…",
        MenuHistory = "History",
        HistoryEmpty = "No notice since the Sinaleiro started.",
        SectionLook = "Appearance",
        Theme = "Theme",
        ThemeNames = new[] { "Automatic (Windows)", "Dark", "Light" },
        Highlight = "Highlight",
        HighlightNames = new[] { "Thin border", "Full color", "Blinking frame", "Tinted background" },
        Glow = "Glow around the card",
        Icon = "Icon",
        IconNames = new[] { "Large", "Medium", "Small" },
        Font = "Font",
        TextSize = "Text size",
        Lines = "Lines of text",
        Width = "Width",
        MinimumHeight = "Minimum height",
        HeightAutomatic = "fits the text",
        LookNote = "The sample cards in the corner of the screen follow these settings.",
        SampleLong = "This card has text to spare, to show what each setting does. The number of lines says how far the text goes before the ellipsis. The width puts more words on each line. A smaller icon gives its space back to the text. The minimum height is for cards with little text, such as the two above, and a card grows past it when the text needs. Theme, highlight, glow and font change at once. When you leave this tab, the samples go away.",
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
        TooltipListening = "Sinaleiro: encendido",
        TooltipPortTaken = "Sinaleiro: puerto 47822 en uso por otro programa",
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
        Volume = "Volumen",
        SectionNotices = "Notificaciones",
        SectionConnection = "Conexión",
        SectionGeneral = "General",
        SectionAbout = "Acerca de",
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
        AnswersTo = "El semáforo responde al nombre de Claudio.",
        AboutPhrase = "Muestra, en tarjetas en la esquina de la pantalla, cuando una sesión de Claude Code pide permiso, hace una pregunta o termina lo que estaba haciendo.",
        Version = "Versión {0}",
        MadeBy = "Hecho por {0}",
        MadeIn = "hecho en Porto Alegre",
        UpdateAvailable = "Nueva versión: {0}",
        UpdateNow = "Actualizar ahora",
        UpdateBalloon = "La versión {0} del Sinaleiro está disponible. Haga clic para actualizar.",
        UpdateDownloading = "Descargando…",
        UpdateReady = "Listo. La nueva versión se abre en cuanto ninguna tarjeta esté esperando.",
        UpdateFailed = "No se pudo actualizar: {0}",
        Uninstall = "Desinstalar…",
        UninstallConfirm = "¿Desinstalar el Sinaleiro? Sale del inicio de Windows, quita sus hooks del settings.json de Claude Code (guardando un .bak), borra su configuración y el propio programa, y se cierra.",
        Snooze = "Recordar de nuevo en…",
        MenuHistory = "Historial",
        HistoryEmpty = "Ningún aviso desde que se abrió el Sinaleiro.",
        SectionLook = "Apariencia",
        Theme = "Tema",
        ThemeNames = new[] { "Automático (Windows)", "Oscuro", "Claro" },
        Highlight = "Resalte",
        HighlightNames = new[] { "Borde fino", "Color pleno", "Marco parpadeante", "Fondo teñido" },
        Glow = "Brillo alrededor de la tarjeta",
        Icon = "Icono",
        IconNames = new[] { "Grande", "Mediano", "Pequeño" },
        Font = "Fuente",
        TextSize = "Tamaño de la letra",
        Lines = "Líneas de texto",
        Width = "Ancho",
        MinimumHeight = "Altura mínima",
        HeightAutomatic = "la del texto",
        LookNote = "Las tarjetas de ejemplo en la esquina de la pantalla cambian con los ajustes.",
        SampleLong = "Esta tarjeta tiene texto de sobra para mostrar el efecto de cada ajuste. El número de líneas dice hasta dónde llega el texto antes de los puntos suspensivos. El ancho pone más palabras en cada línea. El icono más pequeño devuelve espacio al texto. La altura mínima vale para las tarjetas de poco texto, como las dos de arriba, y la tarjeta la supera cuando el texto lo pide. Tema, resalte, brillo y fuente cambian al instante. Al salir de esta pestaña, los ejemplos desaparecen.",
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
