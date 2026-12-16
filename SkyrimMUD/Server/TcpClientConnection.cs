using System.Collections.Concurrent;
using System.Net.Sockets;
using System.Text;
using SkyrimMUD.Console;

namespace SkyrimMUD.Server;

internal sealed class TcpClientConnection : IClientConnection
{
	private readonly TcpClient _client;
	private readonly Stream _stream;
	private readonly CancellationTokenSource _readCts = new();
	private readonly Task _readTask;
	private readonly ConcurrentQueue<string> _inputLines = new();
	private readonly List<byte> _lineBytes = [];
	private readonly byte[] _readBuffer = new byte[1024];
	private readonly StringBuilder _output = new();
	private readonly object _outputLock = new();
	private readonly SemaphoreSlim _writeLock = new(1, 1);
	private volatile bool _connected = true;
	private bool _skipLf;

	public TcpClientConnection(TcpClient client)
	{
		_client = client ?? throw new ArgumentNullException(nameof(client));
		_stream = client.GetStream();
		_readTask = Task.Run(PumpInputAsync);
	}

	public bool SupportsColor { get; set; } = true;

	public bool IsConnected => _connected;

	public string? TryTakeLine()
	{
		return _inputLines.TryDequeue(out var line) ? line : null;
	}

	public void Send(string text)
	{
		var rendered = RichText.Render(text, SupportsColor);
		lock (_outputLock)
		{
			_output.Append(rendered);
		}
	}

	public void SendLine(string text)
	{
		var rendered = RichText.Render(text, SupportsColor);
		lock (_outputLock)
		{
			_output.Append(rendered).Append('\n');
		}
	}

	public async Task FlushAsync()
	{
		string payload;
		lock (_outputLock)
		{
			if (_output.Length == 0)
			{
				return;
			}

			payload = _output.ToString();
			_output.Clear();
		}

		var normalized = payload.Replace("\r\n", "\n").Replace("\n", "\r\n");
		var bytes = Encoding.UTF8.GetBytes(normalized);

		await _writeLock.WaitAsync().ConfigureAwait(false);
		try
		{
			await _stream.WriteAsync(bytes).ConfigureAwait(false);
			await _stream.FlushAsync().ConfigureAwait(false);
		}
		catch (Exception exception) when (exception is IOException or ObjectDisposedException or SocketException)
		{
			_connected = false;
		}
		finally
		{
			_writeLock.Release();
		}
	}

	public async ValueTask DisposeAsync()
	{
		_connected = false;
		_readCts.Cancel();
		_client.Close();

		try
		{
			await _readTask.ConfigureAwait(false);
		}
		catch (Exception exception) when (exception is OperationCanceledException or IOException or ObjectDisposedException or SocketException)
		{
		}

		_readCts.Dispose();
		_client.Dispose();
	}

	private async Task PumpInputAsync()
	{
		try
		{
			while (!_readCts.IsCancellationRequested)
			{
				var bytesRead = await _stream.ReadAsync(_readBuffer.AsMemory(), _readCts.Token).ConfigureAwait(false);
				if (bytesRead == 0)
				{
					break;
				}

				for (var index = 0; index < bytesRead; index++)
				{
					ProcessByte(_readBuffer[index]);
				}
			}
		}
		catch (OperationCanceledException)
		{
		}
		catch (Exception exception) when (exception is IOException or ObjectDisposedException or SocketException)
		{
		}
		finally
		{
			_connected = false;
		}
	}

	private void ProcessByte(byte value)
	{
		if (value == (byte)'\r')
		{
			EnqueueCurrentLine();
			_skipLf = true;
			return;
		}

		if (value == (byte)'\n')
		{
			if (_skipLf)
			{
				_skipLf = false;
				return;
			}

			EnqueueCurrentLine();
			return;
		}

		_skipLf = false;

		if (value is 8 or 127)
		{
			if (_lineBytes.Count > 0)
			{
				_lineBytes.RemoveAt(_lineBytes.Count - 1);
			}

			return;
		}

		if (value >= 32)
		{
			_lineBytes.Add(value);
		}
	}

	private void EnqueueCurrentLine()
	{
		_inputLines.Enqueue(Encoding.UTF8.GetString(_lineBytes.ToArray()));
		_lineBytes.Clear();
	}
}
