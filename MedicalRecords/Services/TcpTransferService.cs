using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;

namespace MedicalRecords.Services;

/// <summary>
/// Prijenos sifrirane medicinske kartice putem TCP veze. Posluzitelj ceka jednu vezu i
/// prima podatke, a klijent se spaja i salje ih. Sigurnost se postize tako sto se preko
/// veze salje vec AES-sifrirani sadrzaj (simulacija TLS zastite na razini aplikacije).
/// </summary>
public class TcpTransferService
{
    /// <summary>
    /// Pokrece posluzitelj na localhostu, ceka jednu dolaznu vezu, procita sve bajtove
    /// i vraca ih. Koristi se na strani lijecnika koji prima karticu.
    /// </summary>
    public async Task<byte[]> PrimiJednomAsync(int port, CancellationToken token = default)
    {
        var listener = new TcpListener(IPAddress.Loopback, port);
        listener.Start();
        try
        {
            using TcpClient klijent = await listener.AcceptTcpClientAsync(token);
            using NetworkStream stream = klijent.GetStream();
            using var ms = new MemoryStream();
            await stream.CopyToAsync(ms, token);
            return ms.ToArray();
        }
        finally
        {
            listener.Stop();
        }
    }

    /// <summary>
    /// Spaja se na posluzitelj i salje predane (sifrirane) bajtove kartice.
    /// </summary>
    public async Task PosaljiAsync(byte[] podaci, string host, int port, CancellationToken token = default)
    {
        using var klijent = new TcpClient();
        await klijent.ConnectAsync(host, port, token);
        using NetworkStream stream = klijent.GetStream();
        await stream.WriteAsync(podaci, token);
        await stream.FlushAsync(token);
    }
}
