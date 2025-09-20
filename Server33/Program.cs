using System.Net;
using System.Net.Sockets;
using System.Text;
using Server33.Models;

class Program
{
    static object syncRoot = new();
    static List<MailBox> mailBoxes = new();
    static Dictionary<string, string> users = new(); // username -> password

    static void Main()
    {
        Console.WriteLine("Server started...");

        var ipAddress = IPAddress.Any;
        var port = 5000;

        var serverSocket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
        serverSocket.Bind(new IPEndPoint(ipAddress, port));
        serverSocket.Listen(10);

        Console.WriteLine($"Listening on {ipAddress}:{port}");

        while (true)
        {
            var clientSocket = serverSocket.Accept();
            Task.Run(() => HandleClient(clientSocket));
        }
    }

    static void SendMessageToClient(Socket socket, string message)
    {
        socket.Send(Encoding.UTF8.GetBytes(message + "\n"));
    }

    static string ReceiveMessageFromClient(Socket socket)
    {
        var buffer = new byte[1024];
        int bytesRead = socket.Receive(buffer);
        return Encoding.UTF8.GetString(buffer, 0, bytesRead).Trim();
    }

    static void HandleClient(Socket clientSocket)
    {
        string name = "";
        try
        {
            var authRequest = ReceiveMessageFromClient(clientSocket);
            var parts = authRequest.Split('|');

            if (parts.Length == 3 && parts[0] == "AUTH")
            {
                name = parts[1];
                var password = parts[2];

                lock (syncRoot)
                {
                    if (users.ContainsKey(name) && users[name] == password)
                        SendMessageToClient(clientSocket, "OK");
                    else
                    {
                        SendMessageToClient(clientSocket, "ERR|Invalid credentials");
                        clientSocket.Close();
                        return;
                    }
                }
            }
            else if (parts.Length == 3 && parts[0] == "REGISTER")
            {
                name = parts[1];
                var password = parts[2];

                lock (syncRoot)
                {
                    if (users.ContainsKey(name))
                    {
                        SendMessageToClient(clientSocket, "ERR|User already exists");
                        clientSocket.Close();
                        return;
                    }
                    users[name] = password;
                }
                SendMessageToClient(clientSocket, "OK");
            }
            else
            {
                SendMessageToClient(clientSocket, "ERR|Invalid handshake");
                clientSocket.Close();
                return;
            }

            MailBox mailBox;
            lock (syncRoot)
            {
                mailBox = mailBoxes.FirstOrDefault(mb => mb.Name == name);
                if (mailBox == null)
                {
                    mailBox = new MailBox { Name = name };
                    mailBoxes.Add(mailBox);
                }
            }

            // === Основной цикл общения ===
            while (true)
            {
                var message = ReceiveMessageFromClient(clientSocket);
                if (string.IsNullOrEmpty(message)) break;

                if (message == "GET MESSAGES")
                {
                    string payload;
                    lock (syncRoot)
                    {
                        payload = mailBox.Messages.Count > 0 ? string.Join("\n", mailBox.Messages) : "NO MESSAGES";
                        mailBox.Messages.Clear();
                    }
                    SendMessageToClient(clientSocket, payload);
                }
                else
                {
                    Console.WriteLine($"Message from {name}: {message}");

                    // Добавляем в другие почтовые ящики
                    lock (syncRoot)
                    {
                        foreach (var mb in mailBoxes.Where(x => x.Name != name))
                            mb.Messages.Add($"{name}: {message}");
                    }

                    // === Сервер может отвечать прямо из консоли ===
                    Console.Write($"Reply to {name}: ");
                    var reply = Console.ReadLine();
                    if (!string.IsNullOrEmpty(reply))
                        SendMessageToClient(clientSocket, $"Server: {reply}");
                    else
                        SendMessageToClient(clientSocket, "OK");
                }
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Client {name} disconnected: {ex.Message}");
        }
        finally
        {
            try
            {
                clientSocket.Shutdown(SocketShutdown.Both);
                clientSocket.Close();
            }
            catch { }
        }
    }
}
