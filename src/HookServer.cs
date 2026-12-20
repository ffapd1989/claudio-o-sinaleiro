using System;
using System.Collections.Concurrent;
using System.Net;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using MemoryStream = System.IO.MemoryStream;

public sealed class HookServer : IDisposable
{
    public const int DefaultPort = 47822;
    const string NoticesPath = "/notices";
    const int MaxBody = 8 * 1024 * 1024;
    static readonly TimeSpan Retry = TimeSpan.FromSeconds(60);
    static readonly byte[] EmptyAnswer = Encoding.UTF8.GetBytes("{}");

    readonly int port;
    readonly Action<string, string> received;
    readonly object guard = new object();
    readonly BlockingCollection<Tuple<string, string>> queue = new BlockingCollection<Tuple<string, string>>();
    HttpListener listener;
    Timer retry;
    bool disposed;

    public HookServer(int port, Action<string, string> received)
    {
        this.port = port;
        this.received = received;
        new Thread(Deliver) { IsBackground = true, Name = "hook-events" }.Start();
    }

    public bool Listening { get; private set; }

    public event Action StateChanged;

    public event Action<Exception> Failed;

    public void Start()
    {
        lock (guard)
        {
            if (disposed || Listening) return;
            var candidate = new HttpListener();
            candidate.Prefixes.Add("http://127.0.0.1:" + port + "/");
            try
            {
                candidate.Start();
                listener = candidate;
                Listening = true;
                new Thread(Accept) { IsBackground = true, Name = "hook-server" }.Start(candidate);
            }
            catch (HttpListenerException)
            {
                candidate.Close();
                Listening = false;
                if (retry == null) retry = new Timer(state => Start(), null, Retry, Retry);
            }
            if (Listening && retry != null)
            {
                retry.Dispose();
                retry = null;
            }
        }
        var changed = StateChanged;
        if (changed != null) changed();
    }

    void Accept(object state)
    {
        var current = (HttpListener)state;
        while (current.IsListening)
        {
            HttpListenerContext context;
            try
            {
                context = current.GetContext();
            }
            catch (HttpListenerException)
            {
                return;
            }
            catch (ObjectDisposedException)
            {
                return;
            }
            catch (InvalidOperationException)
            {
                return;
            }
            Task.Run(() => Handle(context));
        }
    }

    void Handle(HttpListenerContext context)
    {
        var request = context.Request;
        var response = context.Response;
        try
        {
            if (request.Url.AbsolutePath != NoticesPath)
            {
                Answer(response, 404, null);
                return;
            }
            if (request.HttpMethod != "POST")
            {
                Answer(response, 405, null);
                return;
            }
            var mediaType = (request.ContentType ?? "").Split(';')[0].Trim();
            if (!string.Equals(mediaType, "application/json", StringComparison.OrdinalIgnoreCase))
            {
                Answer(response, 415, null);
                return;
            }
            var entrypoint = request.Headers["X-Claude-Entrypoint"];
            var body = ReadBody(request);
            if (body != null && !queue.IsAddingCompleted) queue.Add(Tuple.Create(body, entrypoint));
            Answer(response, 200, EmptyAnswer);
        }
        catch (HttpListenerException)
        {
        }
        catch (System.IO.IOException)
        {
        }
        catch (ObjectDisposedException)
        {
        }
    }

    void Deliver()
    {
        foreach (var item in queue.GetConsumingEnumerable())
        {
            try
            {
                received(item.Item1, item.Item2);
            }
            catch (Exception error)
            {
                var failed = Failed;
                if (failed != null) failed(error);
            }
        }
    }

    static string ReadBody(HttpListenerRequest request)
    {
        var buffer = new byte[64 * 1024];
        using (var kept = new MemoryStream())
        {
            var tooBig = false;
            int read;
            while ((read = request.InputStream.Read(buffer, 0, buffer.Length)) > 0)
            {
                if (tooBig) continue;
                if (kept.Length + read > MaxBody) tooBig = true;
                else kept.Write(buffer, 0, read);
            }
            if (tooBig) return null;
            return Encoding.UTF8.GetString(kept.GetBuffer(), 0, (int)kept.Length);
        }
    }

    static void Answer(HttpListenerResponse response, int status, byte[] body)
    {
        response.StatusCode = status;
        if (body != null)
        {
            response.ContentType = "application/json";
            response.ContentLength64 = body.Length;
            response.OutputStream.Write(body, 0, body.Length);
        }
        response.Close();
    }

    public void Dispose()
    {
        lock (guard)
        {
            disposed = true;
            queue.CompleteAdding();
            if (retry != null) retry.Dispose();
            retry = null;
            if (listener != null) listener.Close();
            listener = null;
            Listening = false;
        }
    }
}
