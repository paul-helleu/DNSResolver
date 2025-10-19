using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using System;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls.Primitives;

namespace App;

public partial class MainWindow : Window
{
    private int _currentClientPort = 40_000;
    private const int DnsServerPort = 5353;
    private const string DefaultServerIp = "";
    private const int MaxPortBindAttempts = 10;
    private const int SocketTimeoutMs = 5_000;

    public MainWindow()
    {
        InitializeComponent();
    }

    private async void OnValiderClick(object? sender, RoutedEventArgs e)
    {
        var selectedQueryType = GetSelectedQueryType();
        var domainName = InputBox.Text?.Trim() ?? "";
        var serverIpAddress = IpInputBox.Text?.Trim() ?? DefaultServerIp;

        if (!ValidateUserInput(domainName, selectedQueryType))
        {
            await ShowStyledErrorDialog("Veuillez remplir tous les champs et choisir un type de requête.");
            return;
        }

        if (!IsValidIpAddress(serverIpAddress))
        {
            await ShowStyledErrorDialog("L'adresse IP spécifiée n'est pas valide.");
            return;
        }

        try
        {
            if (selectedQueryType == "ALL")
            {
                await HandleMultipleQueryTypes(domainName, serverIpAddress);
            }
            else
            {
                await HandleSingleQueryType(selectedQueryType, domainName, serverIpAddress);
            }
        }
        catch (Exception ex)
        {
            await ShowStyledErrorDialog($"Une erreur est survenue :\n\n{ex.Message}");
        }
    }

    private bool ValidateUserInput(string domain, string? queryType)
    {
        return !string.IsNullOrWhiteSpace(domain) && !string.IsNullOrEmpty(queryType);
    }

    private async Task HandleMultipleQueryTypes(string domainName, string serverIp)
    {
        var queryTypes = new[] { "A", "AAAA", "MX" };
        var responseBuilder = new StringBuilder();

        foreach (var queryType in queryTypes)
        {
            var response = await SendDnsRequestAsync(queryType, domainName, serverIp);
            responseBuilder.AppendLine($"[{queryType}] {response}");
        }

        OutputText.Text = responseBuilder.ToString();
    }

    private async Task HandleSingleQueryType(string queryType, string domainName, string serverIp)
    {
        var response = await SendDnsRequestAsync(queryType, domainName, serverIp);
        OutputText.Text = response;
    }

    private string? GetSelectedQueryType()
    {
        if (RadioA.IsChecked == true) return "A";
        if (RadioAAAA.IsChecked == true) return "AAAA";
        if (RadioMx.IsChecked == true) return "MX";
        return RadioAll.IsChecked == true ? "ALL" : null;
    }

    private async Task<string> SendDnsRequestAsync(string queryType, string domainName, string serverIp)
    {
        var attemptCount = 0;

        while (attemptCount < MaxPortBindAttempts)
        {
            Socket? clientSocket = null;

            try
            {
                clientSocket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp)
                {
                    ReceiveTimeout = SocketTimeoutMs,
                    SendTimeout = SocketTimeoutMs
                };

                var localEndPoint = new IPEndPoint(IPAddress.Any, _currentClientPort);
                clientSocket.Bind(localEndPoint);

                await clientSocket.ConnectAsync(serverIp, DnsServerPort);

                await using var networkStream = new NetworkStream(clientSocket, ownsSocket: true);
                
                var requestMessage = $"{queryType} {domainName}";
                var requestData = Encoding.UTF8.GetBytes(requestMessage);
                await networkStream.WriteAsync(requestData);

                var responseBuffer = new byte[4096];
                var bytesReceived = await networkStream.ReadAsync(responseBuffer, 0, responseBuffer.Length);

                return Encoding.UTF8.GetString(responseBuffer, 0, bytesReceived);
            }
            catch (SocketException ex) when (ex.SocketErrorCode == SocketError.AddressAlreadyInUse)
            {
                _currentClientPort++;
                attemptCount++;
                continue;
            }
            catch (SocketException ex)
            {
                var context = attemptCount == 0 
                    ? "Initialisation de la connexion" 
                    : $"Tentative #{attemptCount + 1}";
                throw new Exception(
                    $"Erreur réseau lors de \"{context}\" avec le port client {_currentClientPort} : {ex.Message}", 
                    ex);
            }
            finally
            {
                clientSocket?.Dispose();
            }
        }

        throw new Exception(
            $"Impossible de lier un port client après {MaxPortBindAttempts} tentatives " +
            $"(dernier port essayé : {_currentClientPort}).");
    }

    private async Task ShowStyledErrorDialog(string errorMessage)
    {
        var errorDialog = new Window
        {
            Title = "Erreur",
            CanResize = false,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            SizeToContent = SizeToContent.WidthAndHeight,
            MinWidth = 400,
            MaxWidth = 600
        };

        var mainPanel = new StackPanel
        {
            Margin = new Thickness(20),
            Spacing = 15
        };

        var messageScrollViewer = new ScrollViewer
        {
            MaxHeight = 300,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto
        };

        var messageText = new TextBlock
        {
            Text = errorMessage,
            TextWrapping = TextWrapping.Wrap,
            Foreground = Brushes.Red,
            FontSize = 13,
            MaxWidth = 560
        };

        messageScrollViewer.Content = messageText;

        var okButton = new Button
        {
            Content = "OK",
            HorizontalAlignment = HorizontalAlignment.Right,
            Width = 100,
            Height = 32
        };

        okButton.Click += (_, _) => errorDialog.Close();

        mainPanel.Children.Add(messageScrollViewer);
        mainPanel.Children.Add(okButton);

        errorDialog.Content = mainPanel;
        await errorDialog.ShowDialog(this);
    }

    private bool IsValidIpAddress(string ipAddress)
    {
        return IPAddress.TryParse(ipAddress, out _);
    }
}