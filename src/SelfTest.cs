using System.Net;
using System.Text;

public static class SelfTest
{
    public const string Session = "sinaleiro-test";

    public static string Post(int port)
    {
        try
        {
            using (var client = new WebClient { Encoding = Encoding.UTF8, Proxy = null })
            {
                client.Headers[HttpRequestHeader.ContentType] = "application/json";
                client.UploadString("http://127.0.0.1:" + port + "/notices", "{\"hook_event_name\":\"Stop\",\"session_id\":\"" + Session + "\"}");
            }
            return null;
        }
        catch (WebException error)
        {
            return error.Message;
        }
    }
}
