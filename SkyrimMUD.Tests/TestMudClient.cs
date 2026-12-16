using System.Net;
using System.Net.Sockets;
using System.Text;

namespace SkyrimMUD.Tests;

internal sealed class TestMudClient : IDisposable
{
	private static readonly TimeSpan ReadTimeout = TimeSpan.FromSeconds(5);

	private readonly TcpClient _client;
	private readonly StreamReader _reader;
	private readonly StreamWriter _writer;

	private TestMudClient(TcpClient client)
	{
		_client = client;
		var stream = client.GetStream();
		_reader = new StreamReader(stream, new UTF8Encoding(false), detectEncodingFromByteOrderMarks: false);
		_writer = new StreamWriter(stream, new UTF8Encoding(false))
		{
			AutoFlush = true,
			NewLine = "\r\n"
		};
	}

	public static async Task<TestMudClient> ConnectAsync(IPEndPoint endpoint)
	{
		var client = new TcpClient();
		await client.ConnectAsync(endpoint.Address, endpoint.Port);
		return new TestMudClient(client);
	}

	public async Task SendAsync(string line)
	{
		await _writer.WriteLineAsync(line);
	}

	public async Task SendLinesAsync(params string[] lines)
	{
		foreach (var line in lines)
		{
			await _writer.WriteLineAsync(line);
		}
	}

	public async Task SendRawAsync(byte[] bytes)
	{
		var stream = _client.GetStream();
		await stream.WriteAsync(bytes);
		await stream.FlushAsync();
	}

	public async Task<string[]> ReadUntilAsync(Func<string, bool> predicate)
	{
		var lines = new List<string>();
		while (true)
		{
			var line = await _reader.ReadLineAsync().WaitAsync(ReadTimeout);
			if (line is null)
			{
				throw new InvalidOperationException("Connection closed before the expected output appeared.");
			}

			lines.Add(line);
			if (predicate(line))
			{
				return lines.ToArray();
			}

			if (lines.Count >= 100)
			{
				throw new InvalidOperationException("Too many lines received.");
			}
		}
	}

	public void Dispose()
	{
		_reader.Dispose();
		_writer.Dispose();
		_client.Dispose();
	}
}
