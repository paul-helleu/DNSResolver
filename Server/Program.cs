using System.Net;
using System.Net.Sockets;
using System.Text;
using Server;

const int port = 5353;
const string dataFileRelativePath = "../../../../dns_records.csv";
const int maxMessageSize = 256;
const int connectionTimeoutMs = 5000;

var listener = new TcpListener(IPAddress.Any, port);
var dnsFileReader = new DnsFileReader(dataFileRelativePath);

listener.Start();
Console.WriteLine($"Serveur démarré sur le port {port}.");

while (true)
{
    Console.WriteLine("En attente d'une connexion...");

    try
    {
        using TcpClient client = listener.AcceptTcpClient();
        client.ReceiveTimeout = connectionTimeoutMs;
        client.SendTimeout = connectionTimeoutMs;
        
        Console.WriteLine($"Client connecté depuis {client.Client.RemoteEndPoint}");

        using var stream = client.GetStream();
        var buffer = new byte[maxMessageSize];
        var bytesRead = stream.Read(buffer, 0, buffer.Length);
        
        if (bytesRead == 0)
        {
            Console.WriteLine("Aucune donnée reçue du client.");
            continue;
        }

        var receivedMessage = Encoding.UTF8.GetString(buffer, 0, bytesRead).Trim();
        Console.WriteLine($"Requête reçue : {receivedMessage}");

        if (receivedMessage.Length > 200)
        {
            SendResponse(stream, "Erreur : requête trop longue.");
            continue;
        }

        var requestParts = receivedMessage.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (requestParts.Length != 2)
        {
            SendResponse(stream, "Erreur : requête invalide. Format attendu : [TYPE] [domaine]");
            continue;
        }

        var queryTypeString = requestParts[0];
        var domainName = requestParts[1];

        if (!Enum.TryParse<QueryType>(queryTypeString, true, out QueryType queryType))
        {
            SendResponse(stream, $"Erreur : type de requête non supporté ({SanitizeForLog(queryTypeString)}).");
            continue;
        }

        if (!IsValidDomainName(domainName))
        {
            SendResponse(stream, "Erreur : nom de domaine invalide.");
            continue;
        }

        try
        {
            var result = dnsFileReader.ExtractDataFromFile(domainName, queryType);
            SendResponse(stream, result);
        }
        catch (UnknowDomainNameException ex)
        {
            SendResponse(stream, $"Erreur : {ex.Message}");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Erreur interne : {ex.Message}");
            SendResponse(stream, "Erreur : impossible de traiter la requête.");
        }
        
        client.Close();
    }
    catch (SocketException ex)
    {
        Console.WriteLine($"Erreur Socket : {ex.Message}");
    }
    catch (IOException ex)
    {
        Console.WriteLine($"Erreur I/O (timeout possible) : {ex.Message}");
    }
    catch (Exception ex)
    {
        Console.WriteLine($"Erreur lors du traitement d'un client : {ex.Message}");
    }
}

static void SendResponse(NetworkStream stream, string message)
{
    var data = Encoding.UTF8.GetBytes(message);
    stream.Write(data, 0, data.Length);
}

static bool IsValidDomainName(string domain)
{
    if (string.IsNullOrWhiteSpace(domain) || domain.Length > 253)
        return false;

    return domain.All(c => char.IsLetterOrDigit(c) || c == '.' || c == '-' || c == '_');
}

static string SanitizeForLog(string input)
{
    if (input.Length > 50)
        input = input[..50] + "...";
    
    return new string(input.Where(c => !char.IsControl(c)).ToArray());
}