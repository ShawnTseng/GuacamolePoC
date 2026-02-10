using System.Net.Sockets;
using System.Text;

public class GuacamoleProxyClient : IDisposable
{
    private readonly TcpClient _client;
    private NetworkStream _stream;
    private readonly string _guacdHost;
    private readonly int _guacdPort;

    public GuacamoleProxyClient(string guacdHost = "127.0.0.1", int guacdPort = 4822)
    {
        _guacdHost = guacdHost;
        _guacdPort = guacdPort;
        _client = new TcpClient();
    }

    public async Task ConnectAsync()
    {
        Console.WriteLine($"[*] Connecting to guacd at {_guacdHost}:{_guacdPort}...");
        await _client.ConnectAsync(_guacdHost, _guacdPort);
        _stream = _client.GetStream();
        Console.WriteLine("[*] Connected to guacd.");
    }

    // 發送指令：例如 ("select", "rdp") 會變成 "6.select,3.rdp;"
    public async Task SendInstructionAsync(string opcode, params string[] args)
    {
        var sb = new StringBuilder();
        sb.Append($"{opcode.Length}.{opcode}");

        foreach (var arg in args)
        {
            sb.Append($",{arg.Length}.{arg}");
        }
        sb.Append(";");

        byte[] data = Encoding.UTF8.GetBytes(sb.ToString());
        await _stream.WriteAsync(data, 0, data.Length);
        Console.WriteLine($"-> Sent: {sb}"); // Debug Log
    }

    // 讀取指令：簡單實作，讀取直到分號 ";"
    public async Task<string[]> ReadInstructionAsync()
    {
        var buffer = new List<byte>();
        var readBuffer = new byte[1];

        // 這是簡化版讀取，正式版建議用 PipeReader 優化效能
        while (true)
        {
            int bytesRead = await _stream.ReadAsync(readBuffer, 0, 1);
            if (bytesRead == 0) throw new Exception("Connection closed by guacd");

            if (readBuffer[0] == (byte)';') break;
            buffer.Add(readBuffer[0]);
        }

        string raw = Encoding.UTF8.GetString(buffer.ToArray());
        Console.WriteLine($"<- Recv: {raw};"); // Debug Log
        
        // 解析 "4.args,8.hostname,..." 這種格式
        // 為了 PoC 簡單，我們這裡只回傳 raw string 的 parts，實際需完整 Parser
        // 這裡我們偷懶，假設 guacd 回傳格式標準，直接用 Split(',') 處理純文字部分是不夠的
        // 但為了 Handshake 驗證，我們只要能讀到 "ready" 或 "args" 關鍵字即可
        return raw.Split(','); 
    }

    public void Dispose()
    {
        _stream?.Dispose();
        _client?.Dispose();
    }
}