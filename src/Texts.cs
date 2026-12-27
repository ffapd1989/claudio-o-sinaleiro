using System;
using System.Globalization;

public enum Locale { Pt, En, Es }

public sealed class Texts
{
    public string PermissionWord;
    public string QuestionWord;
    public string DoneWord;
    public string SubagentWord;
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
    public string TooltipWaiting;
    public string RowPermission;
    public string RowQuestion;
    public string RowDone;
    public string RowSubagent;
    public string OneSubagent;
    public string SeveralSubagents;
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
    public string HooksCount;
    public string HooksUnreadable;
    public string HooksUnreadableHint;
    public string LastEvent;
    public string LastEventFrom;
    public string NotConnected;
    public string NotConnectedHint;
    public string Connect;
    public string NeedsRepair;
    public string NeedsRepairHint;
    public string Repair;
    public string Waiting;
    public string WaitingHint;
    public string Receiving;
    public string NoClaudeCode;
    public string NoClaudeCodeHint;
    public string InstallClaudeCode;
    public string HooksOff;
    public string HooksOffHint;
    public string Blocked;
    public string BlockedHint;
    public string PortTaken;
    public string PortTakenHint;
    public string OpenFile;
    public string RemoveHooks;
    public string HooksFailed;
    public string ShowEntries;
    public string EntriesIntro;
    public string Copy;
    public string Copied;
    public string Details;
    public string TestHint;
    public string TestButton;
    public string TestArrived;
    public string TestPortTaken;
    public string TestFailed;
    public string TestLost;
    public string KeepIcon;
    public string TaskbarSettings;
    public string WelcomeTitle;
    public string WelcomeIntro;
    public string StepConnect;
    public string StepTest;
    public string StepIcon;
    public string StepIconText;
    public string WelcomeDone;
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
    public string CheckForUpdates;
    public string UpdateChecking;
    public string UpToDate;
    public string UpdateCheckFailed;
    public string UpdateUnexpected;
    public string UpdatesByItself;
    public string UpdateInstalledWaits;
    public string UpdateUnreachable;
    public string UpdateTaskMissing;
    public string Uninstall;
    public string UninstallConfirm;
    public string Snooze;
    public string MenuHistory;
    public string HistoryEmpty;
    public string SessionsTitle;
    public string SearchHistory;
    public string AllProjects;
    public string ClearHistory;
    public string HistoryNoMatch;
    public string PanelLayout;
    public string[] PanelLayoutNames;
    public string[] StateNames;
    public string[] StateGroupNames;
    public string SessionsEmpty;
    public string GoToNext;
    public string IconClick;
    public string PinnedPanel;
    public string PinnedPanelRow;
    public string AlwaysOnTop;
    public string WindowMinimize;
    public string WindowMaximize;
    public string WindowRestore;
    public string WindowClose;
    public string OpenInWindowMode;
    public string LeaveWindowMode;
    public string CustomizePinned;
    public string PinnedTextSize;
    public string PinnedHistoryToo;
    public string TimeWaited;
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
    public const string ClaudeCodeSetup = "https://code.claude.com/docs/en/setup";
    public const string TaskbarPage = "ms-settings:taskbar";
    public static readonly string[] LanguageNames = { "Português", "English", "Español" };

    static readonly Texts Portuguese = new Texts
    {
        PermissionWord = "PERMISSÃO",
        QuestionWord = "PERGUNTA",
        DoneWord = "CONCLUÍDO",
        SubagentWord = "SUBAGENTE",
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
        TooltipWaiting = "Sinaleiro: {0} esperando você",
        TooltipPortTaken = "Sinaleiro: porta 47822 ocupada por outro programa",
        RowPermission = "Permissão",
        RowQuestion = "Pergunta",
        RowDone = "Concluído",
        RowSubagent = "Subagente",
        OneSubagent = "1 subagente",
        SeveralSubagents = "{0} subagentes",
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
        HooksCount = "{0} de {1} eventos no settings.json",
        HooksUnreadable = "O settings.json não é um JSON válido, e o Sinaleiro não mexe nele.",
        HooksUnreadableHint = "Corrija o arquivo. O Sinaleiro confere de novo sozinho.",
        LastEvent = "Último evento recebido: {0}.",
        LastEventFrom = "Último evento recebido: {0}, da sessão em {1}.",
        NotConnected = "O Sinaleiro ainda não está conectado ao Claude Code.",
        NotConnectedHint = "Conectar grava as entradas de hook do Sinaleiro no settings.json do Claude Code, uma para cada evento, e não mexe no resto do arquivo. O arquivo anterior fica guardado como settings.json.bak.",
        Connect = "Conectar ao Claude Code",
        NeedsRepair = "A conexão com o Claude Code está incompleta.",
        NeedsRepairHint = "Faltam entradas do Sinaleiro no settings.json, ou as que estão lá são de uma versão anterior. Reparar regrava só as entradas dele.",
        Repair = "Reparar",
        Waiting = "Conectado ao Claude Code. Nenhum evento chegou ainda.",
        WaitingHint = "O primeiro evento chega quando uma sessão do Claude Code pedir algo ou terminar. Se nada chegar, reabra as sessões que já estavam abertas e confira se o Claude Code é da versão 2.1.63 ou mais nova.",
        Receiving = "Conectado ao Claude Code e recebendo eventos.",
        NoClaudeCode = "O Claude Code não foi encontrado neste computador.",
        NoClaudeCodeHint = "A pasta de configuração dele ({0}) não existe. Instale o Claude Code e abra-o uma vez.",
        InstallClaudeCode = "Como instalar o Claude Code",
        HooksOff = "Os hooks estão desligados no Claude Code.",
        HooksOffHint = "O settings.json tem \"disableAllHooks\": true. Enquanto essa linha estiver lá, nenhum aviso chega.",
        Blocked = "Sua organização não deixa o Claude Code usar os hooks do Sinaleiro.",
        BlockedHint = "As configurações gerenciadas por ela só aceitam os hooks que ela escolheu. Fale com quem administra o Claude Code na sua organização.",
        PortTaken = "A porta 47822 está em uso por outro programa.",
        PortTakenHint = "Sem ela, os eventos do Claude Code não chegam. O Sinaleiro tenta de novo a cada minuto.",
        OpenFile = "Abrir arquivo",
        RemoveHooks = "Remover hooks",
        HooksFailed = "Não deu para gravar o settings.json: {0}",
        ShowEntries = "Ver o que será gravado",
        EntriesIntro = "Estas entradas entram na chave \"hooks\" de {0}. Quem preferir pode copiá-las e colar no arquivo à mão.",
        Copy = "Copiar",
        Copied = "Copiado",
        Details = "Detalhes",
        TestHint = "Envia um evento de teste pela porta 47822, como o Claude Code faz, e mostra um cartão de cada tipo, com o som.",
        TestButton = "Mostrar cartões de teste",
        TestArrived = "O evento de teste chegou, e os cartões estão no canto da tela.",
        TestPortTaken = "O teste não foi enviado: a porta 47822 está em uso por outro programa.",
        TestFailed = "O teste não chegou: {0}",
        TestLost = "O teste foi enviado, mas não chegou ao Sinaleiro.",
        KeepIcon = "Manter o ícone à vista",
        TaskbarSettings = "Abrir ajustes da barra de tarefas",
        WelcomeTitle = "Boas-vindas ao Sinaleiro",
        WelcomeIntro = "Ele mostra um cartão no canto da tela quando uma sessão do Claude Code pede permissão, faz uma pergunta ou termina o que fazia. São três passos.",
        StepConnect = "Conecte ao Claude Code",
        StepTest = "Veja os cartões de teste",
        StepIcon = "Deixe o ícone à vista",
        StepIconText = "O Sinaleiro fica na área de notificação, ao lado do relógio, e é por ali que se abrem o histórico e os ajustes. O Windows guarda ícones novos atrás da seta: arraste o do Sinaleiro para fora dela, ou ligue-o nos ajustes da barra de tarefas.",
        WelcomeDone = "Concluir",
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
        CheckForUpdates = "Verificar atualizações",
        UpdateChecking = "Verificando…",
        UpToDate = "Você está na versão mais recente. Verificado {0}.",
        UpdateCheckFailed = "Não deu para verificar: {0}",
        UpdateUnexpected = "o GitHub deu uma resposta inesperada.",
        UpdatesByItself = "Esta cópia se atualiza sozinha, a cada 10 minutos.",
        UpdateInstalledWaits = "Versão nova instalada. Ela assume assim que nenhum cartão estiver esperando.",
        UpdateUnreachable = "o GitHub não respondeu.",
        UpdateTaskMissing = "a tarefa de atualização não existe mais. Rode o install.ps1 de novo.",
        Uninstall = "Desinstalar…",
        UninstallConfirm = "Desinstalar o Sinaleiro? Ele sai do Iniciar com o Windows, tira os hooks dele do settings.json do Claude Code (guardando um .bak), apaga as configurações e o próprio programa e fecha.",
        Snooze = "Lembrar de novo em…",
        MenuHistory = "Histórico",
        HistoryEmpty = "Nenhum aviso desde que o Sinaleiro abriu.",
        SessionsTitle = "Sessões ativas",
        GoToNext = "Ir para a que espera há mais tempo",
        IconClick = "O clique no ícone abre",
        PinnedPanel = "Modo janela",
        PinnedPanelRow = "Modo janela: as sessões numa janela comum, no lugar dos cartões",
        AlwaysOnTop = "Sempre no topo",
        WindowMinimize = "Minimizar",
        WindowMaximize = "Maximizar",
        WindowRestore = "Restaurar",
        WindowClose = "Fechar",
        OpenInWindowMode = "Abrir em modo janela",
        LeaveWindowMode = "Sair do modo janela",
        CustomizePinned = "Customizar também o modo janela",
        PinnedTextSize = "Tamanho da letra no modo janela",
        PinnedHistoryToo = "Aplicar também aos cartões do Histórico",
        SearchHistory = "Buscar no histórico",
        AllProjects = "Todos os projetos",
        ClearHistory = "Limpar histórico",
        HistoryNoMatch = "Nenhum aviso com esse filtro.",
        PanelLayout = "Painel de sessões",
        PanelLayoutNames = new[] { "Por projeto", "Por estado", "Lista", "Sessões e histórico juntos" },
        StateNames = new[] { "Esperando você", "Parada", "Trabalhando", "Ociosa" },
        StateGroupNames = new[] { "Esperando você", "Paradas", "Trabalhando", "Ociosas" },
        SessionsEmpty = "Nenhuma sessão por enquanto. Uma sessão que já estava aberta aparece no próximo evento dela.",
        TimeWaited = "Espera por você desde que o Sinaleiro abriu: {0}",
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
        SubagentWord = "SUBAGENT",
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
        TooltipWaiting = "Sinaleiro: {0} waiting for you",
        TooltipPortTaken = "Sinaleiro: port 47822 is in use by another program",
        RowPermission = "Permission",
        RowQuestion = "Question",
        RowDone = "Done",
        RowSubagent = "Subagent",
        OneSubagent = "1 subagent",
        SeveralSubagents = "{0} subagents",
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
        HooksCount = "{0} of {1} events in settings.json",
        HooksUnreadable = "settings.json is not valid JSON, and the Sinaleiro leaves it alone.",
        HooksUnreadableHint = "Fix the file. The Sinaleiro checks again by itself.",
        LastEvent = "Last event received: {0}.",
        LastEventFrom = "Last event received: {0}, from the session in {1}.",
        NotConnected = "The Sinaleiro is not connected to Claude Code yet.",
        NotConnectedHint = "Connecting writes the Sinaleiro's hook entries to Claude Code's settings.json, one for each event, and leaves the rest of the file alone. The previous file is kept as settings.json.bak.",
        Connect = "Connect to Claude Code",
        NeedsRepair = "The connection to Claude Code is incomplete.",
        NeedsRepairHint = "Some of the Sinaleiro's entries are missing from settings.json, or the ones there come from an earlier version. Repair rewrites only its own entries.",
        Repair = "Repair",
        Waiting = "Connected to Claude Code. No event has arrived yet.",
        WaitingHint = "The first event arrives when a Claude Code session asks for something or finishes. If nothing arrives, reopen the sessions that were already open and check that Claude Code is version 2.1.63 or newer.",
        Receiving = "Connected to Claude Code and receiving events.",
        NoClaudeCode = "Claude Code was not found on this computer.",
        NoClaudeCodeHint = "Its configuration folder ({0}) does not exist. Install Claude Code and open it once.",
        InstallClaudeCode = "How to install Claude Code",
        HooksOff = "Hooks are turned off in Claude Code.",
        HooksOffHint = "settings.json has \"disableAllHooks\": true. While that line is there, no notice arrives.",
        Blocked = "Your organization does not let Claude Code use the Sinaleiro's hooks.",
        BlockedHint = "Its managed settings accept only the hooks it chose. Talk to whoever administers Claude Code in your organization.",
        PortTaken = "Port 47822 is in use by another program.",
        PortTakenHint = "Without it, Claude Code's events do not arrive. The Sinaleiro tries again every minute.",
        OpenFile = "Open file",
        RemoveHooks = "Remove hooks",
        HooksFailed = "Could not write settings.json: {0}",
        ShowEntries = "See what will be written",
        EntriesIntro = "These entries go under the \"hooks\" key of {0}. You can also copy them and paste them into the file by hand.",
        Copy = "Copy",
        Copied = "Copied",
        Details = "Details",
        TestHint = "Sends a test event through port 47822, as Claude Code does, and shows a card of each kind, with its sound.",
        TestButton = "Show test cards",
        TestArrived = "The test event arrived, and the cards are in the corner of the screen.",
        TestPortTaken = "The test was not sent: port 47822 is in use by another program.",
        TestFailed = "The test did not arrive: {0}",
        TestLost = "The test was sent, but it did not reach the Sinaleiro.",
        KeepIcon = "Keep the icon in sight",
        TaskbarSettings = "Open taskbar settings",
        WelcomeTitle = "Welcome to the Sinaleiro",
        WelcomeIntro = "It shows a card in the corner of the screen when a Claude Code session asks for permission, asks a question or finishes what it was doing. There are three steps.",
        StepConnect = "Connect to Claude Code",
        StepTest = "See the test cards",
        StepIcon = "Keep the icon in sight",
        StepIconText = "The Sinaleiro lives in the notification area, beside the clock, and that is where the history and the settings open from. Windows keeps new icons behind the arrow: drag the Sinaleiro's out of it, or turn it on in the taskbar settings.",
        WelcomeDone = "Done",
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
        CheckForUpdates = "Check for updates",
        UpdateChecking = "Checking…",
        UpToDate = "You have the latest version. Checked {0}.",
        UpdateCheckFailed = "Could not check: {0}",
        UpdateUnexpected = "GitHub gave an unexpected answer.",
        UpdatesByItself = "This copy updates by itself, every 10 minutes.",
        UpdateInstalledWaits = "A new version is installed. It takes over as soon as no card is waiting.",
        UpdateUnreachable = "GitHub did not answer.",
        UpdateTaskMissing = "the update task is gone. Run install.ps1 again.",
        Uninstall = "Uninstall…",
        UninstallConfirm = "Uninstall the Sinaleiro? It leaves Start with Windows, removes its hooks from Claude Code's settings.json (keeping a .bak), deletes its settings and the program itself, and closes.",
        Snooze = "Remind me again in…",
        MenuHistory = "History",
        HistoryEmpty = "No notice since the Sinaleiro started.",
        SessionsTitle = "Active sessions",
        GoToNext = "Go to the one waiting the longest",
        IconClick = "A click on the icon opens",
        PinnedPanel = "Window mode",
        PinnedPanelRow = "Window mode: the sessions in a regular window, in place of the cards",
        AlwaysOnTop = "Always on top",
        WindowMinimize = "Minimize",
        WindowMaximize = "Maximize",
        WindowRestore = "Restore",
        WindowClose = "Close",
        OpenInWindowMode = "Open in window mode",
        LeaveWindowMode = "Leave window mode",
        CustomizePinned = "Customize the window mode too",
        PinnedTextSize = "Text size in window mode",
        PinnedHistoryToo = "Apply to the History cards too",
        SearchHistory = "Search the history",
        AllProjects = "All projects",
        ClearHistory = "Clear history",
        HistoryNoMatch = "No notice matches this filter.",
        PanelLayout = "Sessions panel",
        PanelLayoutNames = new[] { "By project", "By state", "List", "Sessions and history together" },
        StateNames = new[] { "Waiting for you", "Stopped", "Working", "Idle" },
        StateGroupNames = new[] { "Waiting for you", "Stopped", "Working", "Idle" },
        SessionsEmpty = "No session yet. A session that was already open shows at its next event.",
        TimeWaited = "Time waiting for you since the Sinaleiro started: {0}",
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
        SubagentWord = "SUBAGENTE",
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
        TooltipWaiting = "Sinaleiro: {0} esperándole",
        TooltipPortTaken = "Sinaleiro: puerto 47822 en uso por otro programa",
        RowPermission = "Permiso",
        RowQuestion = "Pregunta",
        RowDone = "Listo",
        RowSubagent = "Subagente",
        OneSubagent = "1 subagente",
        SeveralSubagents = "{0} subagentes",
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
        HooksCount = "{0} de {1} eventos en settings.json",
        HooksUnreadable = "settings.json no es un JSON válido, y el Sinaleiro no lo toca.",
        HooksUnreadableHint = "Corrija el archivo. El Sinaleiro vuelve a comprobarlo solo.",
        LastEvent = "Último evento recibido: {0}.",
        LastEventFrom = "Último evento recibido: {0}, de la sesión en {1}.",
        NotConnected = "El Sinaleiro todavía no está conectado a Claude Code.",
        NotConnectedHint = "Conectar escribe las entradas de hook del Sinaleiro en el settings.json de Claude Code, una por evento, y no toca el resto del archivo. El archivo anterior queda guardado como settings.json.bak.",
        Connect = "Conectar a Claude Code",
        NeedsRepair = "La conexión con Claude Code está incompleta.",
        NeedsRepairHint = "Faltan entradas del Sinaleiro en settings.json, o las que hay son de una versión anterior. Reparar reescribe solo sus entradas.",
        Repair = "Reparar",
        Waiting = "Conectado a Claude Code. Todavía no llegó ningún evento.",
        WaitingHint = "El primer evento llega cuando una sesión de Claude Code pide algo o termina. Si no llega nada, reabra las sesiones que ya estaban abiertas y compruebe que Claude Code sea de la versión 2.1.63 o posterior.",
        Receiving = "Conectado a Claude Code y recibiendo eventos.",
        NoClaudeCode = "No se encontró Claude Code en este equipo.",
        NoClaudeCodeHint = "Su carpeta de configuración ({0}) no existe. Instale Claude Code y ábralo una vez.",
        InstallClaudeCode = "Cómo instalar Claude Code",
        HooksOff = "Los hooks están desactivados en Claude Code.",
        HooksOffHint = "settings.json tiene \"disableAllHooks\": true. Mientras esa línea esté ahí, no llega ningún aviso.",
        Blocked = "Su organización no deja que Claude Code use los hooks del Sinaleiro.",
        BlockedHint = "Su configuración administrada solo acepta los hooks que ella eligió. Hable con quien administra Claude Code en su organización.",
        PortTaken = "El puerto 47822 está en uso por otro programa.",
        PortTakenHint = "Sin él, los eventos de Claude Code no llegan. El Sinaleiro lo intenta de nuevo cada minuto.",
        OpenFile = "Abrir archivo",
        RemoveHooks = "Quitar hooks",
        HooksFailed = "No se pudo guardar settings.json: {0}",
        ShowEntries = "Ver lo que se escribirá",
        EntriesIntro = "Estas entradas van en la clave \"hooks\" de {0}. También puede copiarlas y pegarlas en el archivo a mano.",
        Copy = "Copiar",
        Copied = "Copiado",
        Details = "Detalles",
        TestHint = "Envía un evento de prueba por el puerto 47822, como hace Claude Code, y muestra una tarjeta de cada tipo, con su sonido.",
        TestButton = "Mostrar tarjetas de prueba",
        TestArrived = "El evento de prueba llegó, y las tarjetas están en la esquina de la pantalla.",
        TestPortTaken = "La prueba no se envió: el puerto 47822 está en uso por otro programa.",
        TestFailed = "La prueba no llegó: {0}",
        TestLost = "La prueba se envió, pero no llegó al Sinaleiro.",
        KeepIcon = "Mantener el icono a la vista",
        TaskbarSettings = "Abrir ajustes de la barra de tareas",
        WelcomeTitle = "Le damos la bienvenida al Sinaleiro",
        WelcomeIntro = "Muestra una tarjeta en la esquina de la pantalla cuando una sesión de Claude Code pide permiso, hace una pregunta o termina lo que estaba haciendo. Son tres pasos.",
        StepConnect = "Conecte a Claude Code",
        StepTest = "Vea las tarjetas de prueba",
        StepIcon = "Deje el icono a la vista",
        StepIconText = "El Sinaleiro vive en el área de notificación, junto al reloj, y desde ahí se abren el historial y los ajustes. Windows guarda los iconos nuevos detrás de la flecha: arrastre el del Sinaleiro fuera de ella, o actívelo en los ajustes de la barra de tareas.",
        WelcomeDone = "Listo",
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
        CheckForUpdates = "Buscar actualizaciones",
        UpdateChecking = "Comprobando…",
        UpToDate = "Tiene la versión más reciente. Comprobado {0}.",
        UpdateCheckFailed = "No se pudo comprobar: {0}",
        UpdateUnexpected = "GitHub dio una respuesta inesperada.",
        UpdatesByItself = "Esta copia se actualiza sola, cada 10 minutos.",
        UpdateInstalledWaits = "Nueva versión instalada. Toma el relevo en cuanto ninguna tarjeta esté esperando.",
        UpdateUnreachable = "GitHub no respondió.",
        UpdateTaskMissing = "la tarea de actualización ya no existe. Ejecute install.ps1 de nuevo.",
        Uninstall = "Desinstalar…",
        UninstallConfirm = "¿Desinstalar el Sinaleiro? Sale del inicio de Windows, quita sus hooks del settings.json de Claude Code (guardando un .bak), borra su configuración y el propio programa, y se cierra.",
        Snooze = "Recordar de nuevo en…",
        MenuHistory = "Historial",
        HistoryEmpty = "Ningún aviso desde que se abrió el Sinaleiro.",
        SessionsTitle = "Sesiones activas",
        GoToNext = "Ir a la que más tiempo lleva esperando",
        IconClick = "El clic en el icono abre",
        PinnedPanel = "Modo ventana",
        PinnedPanelRow = "Modo ventana: las sesiones en una ventana común, en lugar de las tarjetas",
        AlwaysOnTop = "Siempre encima",
        WindowMinimize = "Minimizar",
        WindowMaximize = "Maximizar",
        WindowRestore = "Restaurar",
        WindowClose = "Cerrar",
        OpenInWindowMode = "Abrir en modo ventana",
        LeaveWindowMode = "Salir del modo ventana",
        CustomizePinned = "Personalizar también el modo ventana",
        PinnedTextSize = "Tamaño de la letra en modo ventana",
        PinnedHistoryToo = "Aplicar también a las tarjetas del Historial",
        SearchHistory = "Buscar en el historial",
        AllProjects = "Todos los proyectos",
        ClearHistory = "Borrar historial",
        HistoryNoMatch = "Ningún aviso con ese filtro.",
        PanelLayout = "Panel de sesiones",
        PanelLayoutNames = new[] { "Por proyecto", "Por estado", "Lista", "Sesiones e historial juntos" },
        StateNames = new[] { "Esperándole", "Detenida", "Trabajando", "Inactiva" },
        StateGroupNames = new[] { "Esperándole", "Detenidas", "Trabajando", "Inactivas" },
        SessionsEmpty = "Ninguna sesión por ahora. Una sesión que ya estaba abierta aparece en su próximo evento.",
        TimeWaited = "Espera por usted desde que se abrió el Sinaleiro: {0}",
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
