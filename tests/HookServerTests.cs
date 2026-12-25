using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using StreamReader = System.IO.StreamReader;

static class HookServerTests
{
    const int Port = 47899;

    static int Post(string path, string method, string contentType, string body, out string answer)
    {
        var request = (HttpWebRequest)WebRequest.Create("http://127.0.0.1:" + Port + path);
        request.Method = method;
        request.Timeout = 5000;
        if (contentType != null) request.ContentType = contentType;
        request.Headers.Add("X-Claude-Entrypoint", "claude-vscode");
        if (body != null)
        {
            var bytes = Encoding.UTF8.GetBytes(body);
            using (var stream = request.GetRequestStream()) stream.Write(bytes, 0, bytes.Length);
        }
        try
        {
            using (var response = (HttpWebResponse)request.GetResponse())
            using (var reader = new StreamReader(response.GetResponseStream()))
            {
                answer = reader.ReadToEnd();
                return (int)response.StatusCode;
            }
        }
        catch (WebException error)
        {
            answer = null;
            var response = error.Response as HttpWebResponse;
            if (response == null) throw;
            return (int)response.StatusCode;
        }
    }

    static async Task<int> PostAsync(string body)
    {
        var request = (HttpWebRequest)WebRequest.Create("http://127.0.0.1:" + Port + "/notices");
        request.Method = "POST";
        request.ContentType = "application/json";
        var bytes = Encoding.UTF8.GetBytes(body);
        using (var stream = await request.GetRequestStreamAsync()) await stream.WriteAsync(bytes, 0, bytes.Length);
        using (var response = (HttpWebResponse)await request.GetResponseAsync()) return (int)response.StatusCode;
    }

    [Case("POST to /notices with JSON: 200 {} and the body and entrypoint are delivered")]
    static void Delivers()
    {
        var received = new List<string>();
        using (var delivered = new ManualResetEventSlim())
        using (var server = new HookServer(Port, (json, entrypoint) => { lock (received) received.Add(json + "|" + entrypoint); delivered.Set(); }))
        {
            server.Start();
            Check.True(server.Listening, "listening");
            string answer;
            Check.Equal(200, Post("/notices", "POST", "application/json", "{\"a\":1}", out answer));
            Check.Equal("{}", answer);
            Check.True(delivered.Wait(2000), "delivered");
            Check.Equal("{\"a\":1}|claude-vscode", received[0]);
        }
    }

    [Case("a body without charset is read as UTF-8, accents intact")]
    static void Utf8WithoutCharset()
    {
        var received = new List<string>();
        using (var delivered = new ManualResetEventSlim())
        using (var server = new HookServer(Port, (json, entrypoint) => { lock (received) received.Add(json); delivered.Set(); }))
        {
            server.Start();
            string answer;
            var body = "{\"last_assistant_message\":\"Terminei a construção: ações, pilha e ícone — tudo ok\"}";
            Check.Equal(200, Post("/notices", "POST", "application/json", body, out answer));
            Check.True(delivered.Wait(2000), "delivered");
            Check.Equal(body, received[0]);
        }
    }

    [Case("events reach the handler in the order they were sent, even when one is slow to handle")]
    static void KeepsOrder()
    {
        var received = new List<string>();
        using (var all = new CountdownEvent(3))
        using (var server = new HookServer(Port, (json, entrypoint) =>
        {
            if (json.Contains("first")) Thread.Sleep(300);
            lock (received) received.Add(json);
            all.Signal();
        }))
        {
            server.Start();
            string answer;
            foreach (var name in new[] { "first", "second", "third" })
                Post("/notices", "POST", "application/json", "{\"n\":\"" + name + "\"}", out answer);
            Check.True(all.Wait(3000), "all delivered");
            Check.Equal("first,second,third", string.Join(",", received.Select(json => json.Split('"')[3])));
        }
    }

    [Case("wrong path 404, wrong method 405, wrong content-type 415")]
    static void Refuses()
    {
        var calls = 0;
        using (var server = new HookServer(Port, (json, entrypoint) => Interlocked.Increment(ref calls)))
        {
            server.Start();
            string answer;
            Check.Equal(404, Post("/other", "POST", "application/json", "{}", out answer));
            Check.Equal(405, Post("/notices", "GET", null, null, out answer));
            Check.Equal(415, Post("/notices", "POST", "text/plain", "{}", out answer));
            Check.Equal(200, Post("/notices", "POST", "application/json; charset=utf-8", "{}", out answer));
            Thread.Sleep(200);
            Check.Equal(1, calls);
        }
    }

    [Case("a 20 MB body: 200 {} and the event is dropped")]
    static void HugeBody()
    {
        var calls = 0;
        using (var server = new HookServer(Port, (json, entrypoint) => Interlocked.Increment(ref calls)))
        {
            server.Start();
            string answer;
            Check.Equal(200, Post("/notices", "POST", "application/json", "{\"x\":\"" + new string('x', 20 * 1024 * 1024) + "\"}", out answer));
            Check.Equal("{}", answer);
            Thread.Sleep(200);
            Check.Equal(0, calls);
        }
    }

    [Case("200 simultaneous POSTs: all 200 within 2 s")]
    static void Burst()
    {
        ServicePointManager.DefaultConnectionLimit = 256;
        var calls = 0;
        using (var server = new HookServer(Port, (json, entrypoint) => Interlocked.Increment(ref calls)))
        {
            server.Start();
            PostAsync("{\"warm\":true}").Wait();
            var clock = Stopwatch.StartNew();
            var statuses = Enumerable.Range(0, 200).Select(index => PostAsync("{\"n\":" + index + "}")).ToArray();
            try { Task.WaitAll(statuses); }
            catch (AggregateException error) { throw error.InnerExceptions[0]; }
            Check.True(statuses.All(status => status.Result == 200), "all 200");
            Check.True(clock.ElapsedMilliseconds < 2000, clock.ElapsedMilliseconds + " ms");
            Thread.Sleep(200);
            Check.Equal(201, calls);
        }
    }

    [Case("a second server on the same port does not listen and raises StateChanged")]
    static void PortTaken()
    {
        using (var first = new HookServer(Port, (json, entrypoint) => { }))
        using (var second = new HookServer(Port, (json, entrypoint) => { }))
        {
            first.Start();
            var changed = false;
            second.StateChanged += () => changed = true;
            second.Start();
            Check.True(first.Listening, "first listens");
            Check.True(!second.Listening, "second does not");
            Check.True(changed, "StateChanged raised");
        }
    }

    [Case("listens only on 127.0.0.1")]
    static void LoopbackOnly()
    {
        using (var server = new HookServer(Port, (json, entrypoint) => { }))
        {
            server.Start();
            var addresses = IPGlobalProperties.GetIPGlobalProperties().GetActiveTcpListeners().Where(endpoint => endpoint.Port == Port).Select(endpoint => endpoint.Address).ToList();
            Check.True(addresses.Count > 0, "listening");
            Check.True(addresses.All(address => address.Equals(IPAddress.Loopback)), string.Join(",", addresses));
        }
    }
}
