class Program
{
    static async Task Main(string[] args)
    {
        // 1. 設定你的連線參數 (填入你剛才驗證成功的資料)
        var config = new Dictionary<string, string>
        {
            { "hostname", "20.226.26.141" },
            { "port", "3391" },
            { "username", "simsci" },
            { "password", "G1!j@ap!_15k" },
            { "ignore-cert", "true" },
            { "security", "nla" },
            { "width", "1024" },
            { "height", "768" },
            { "dpi", "96" }
        };

        using var proxy = new GuacamoleProxyClient("127.0.0.1", 4822);
        await proxy.ConnectAsync();

        // Step 1: Handshake - Select Protocol
        // 告訴 guacd 我們要用 "rdp"
        await proxy.SendInstructionAsync("select", "rdp");

        // Step 2: Handshake - Wait for Args
        // guacd 會回傳它支援的參數清單，例如: 4.args,8.hostname,4.port,...
        var response = await proxy.ReadInstructionAsync();
        // 簡單解析：response[0] 應該是 "x.args"
        if (!response[0].EndsWith("args"))
        {
            Console.WriteLine("Error: Expected args instruction");
            return;
        }

        // 解析 args 參數順序 (這很重要，connect 時要依照這個順序填值)
        // 這裡做一個簡單的 Parser 提取參數名
        var argNames = ParseArgs(response);
        
        // Step 3: Handshake - Send Connect
        // 依照 argNames 的順序，從 config 裡拿值組裝
        var connectArgs = new string[argNames.Count];
        for (int i = 0; i < argNames.Count; i++)
        {
            string key = argNames[i];
            // 如果 config 有這個 key 就填值，沒有就填空字串
            connectArgs[i] = config.ContainsKey(key) ? config[key] : "";
        }

        // 先發送 size (建議)
        await proxy.SendInstructionAsync("size", "1024", "768", "96");
        // 發送 connect
        await proxy.SendInstructionAsync("connect", connectArgs);

        // Step 4: Handshake - Wait for Ready
        // 如果成功，guacd 會回傳 "ready"
        var connectResponse = await proxy.ReadInstructionAsync();
        if (connectResponse[0].EndsWith("ready"))
        {
            Console.WriteLine("✅ Handshake Successful! Connection ID: " + connectResponse[1]);
        }
        else
        {
            Console.WriteLine("❌ Handshake Failed.");
        }
    }

    // 極簡版 Parser：從 "4.args,8.hostname,..." 提取 ["hostname", ...]
    static List<string> ParseArgs(string[] rawParts)
    {
        var list = new List<string>();
        // 從 index 1 開始，因為 index 0 是 "args"
        for (int i = 1; i < rawParts.Length; i++)
        {
            var part = rawParts[i];
            // 去掉前面的長度前綴 (ex: "8.hostname" -> "hostname")
            int dotIndex = part.IndexOf('.');
            if (dotIndex > 0)
            {
                list.Add(part.Substring(dotIndex + 1));
            }
        }
        return list;
    }
}