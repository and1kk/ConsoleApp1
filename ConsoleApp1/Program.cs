using System.Net.Sockets;
using System.Text;

class ClientProgram
{
    static void Main()
    {
        Console.WriteLine("Client started");

        using var client = new TcpClient();
        client.Connect("127.0.0.1", 5000); // подключаемся к серверу
        var stream = client.GetStream();

        // === Выбор режима ===
        Console.WriteLine("Do you want to (1) Register or (2) Login ? Enter 1 or 2:");
        var choice = Console.ReadLine();

        Console.Write("Enter name: ");
        var name = Console.ReadLine();

        Console.Write("Enter password: ");
        var password = Console.ReadLine();

        string authMsg = choice == "1"
            ? $"REGISTER|{name}|{password}"
            : $"AUTH|{name}|{password}";

        SendMessage(stream, authMsg);
        var response = ReceiveMessage(stream);

        if (!response.StartsWith("OK"))
        {
            Console.WriteLine("Handshake failed: " + response);
            return;
        }

        Console.WriteLine("Authenticated. You can type messages and press Enter. Empty line = poll for new messages.");

        while (true)
        {
            var input = Console.ReadLine();
            if (string.IsNullOrEmpty(input))
            {
                SendMessage(stream, "GET MESSAGES");
                Console.WriteLine("Server: " + ReceiveMessage(stream));
            }
            else
            {
                SendMessage(stream, input);
                Console.WriteLine("Server: " + ReceiveMessage(stream));
            }
        }
    }

    static void SendMessage(NetworkStream stream, string message)
    {
        var buffer = Encoding.UTF8.GetBytes(message + "\n");
        stream.Write(buffer, 0, buffer.Length);
    }

    static string ReceiveMessage(NetworkStream stream)
    {
        var buffer = new byte[1024];
        int bytesRead = stream.Read(buffer, 0, buffer.Length);
        return Encoding.UTF8.GetString(buffer, 0, bytesRead).Trim();
    }
}
