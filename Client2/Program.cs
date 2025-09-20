using System.Net;
using System.Net.Sockets;
using System.Text;

void SendMessageToServer(Socket socket, string message)
{
    socket.Send(Encoding.UTF8.GetBytes(message));
}

string ReceiveMessageFromServer(Socket socket)
{
    var buffer = new byte[1024];
    int bytesRead = socket.Receive(buffer);
    return Encoding.UTF8.GetString(buffer, 0, bytesRead);
}

Console.WriteLine("Client started");

var ipAddress = IPAddress.Parse("192.168.0.118");
var port = 6666;

Console.Write("Enter your name: ");
var name = Console.ReadLine();

string message = string.Empty;

Task.Run(() =>
{
    while (true)
    {
        var newMessage = Console.ReadLine();
        lock (message)
        {
            message = newMessage;
        }
    }
});

while (true)
{
    var clientSocket = new Socket(
        AddressFamily.InterNetwork,
        SocketType.Stream,
        ProtocolType.Tcp
    );

    clientSocket.Connect(new IPEndPoint(ipAddress, port));

    SendMessageToServer(clientSocket, name);
    var ok = ReceiveMessageFromServer(clientSocket);

    lock (message)
    {
        if (message == string.Empty)
        {
            SendMessageToServer(clientSocket, "GET MESSAGES");
        }
        else
        {
            SendMessageToServer(clientSocket, message);
            message = string.Empty;
        }
    }

    var newMessages = ReceiveMessageFromServer(clientSocket);
    if (newMessages != "NO MESSAGES")
    {
        Console.WriteLine(newMessages);
    }

    clientSocket.Shutdown(SocketShutdown.Both);
    clientSocket.Close();

    Thread.Sleep(2000);
}
