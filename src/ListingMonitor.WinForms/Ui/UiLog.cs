using System.Text;

namespace ListingMonitor.WinForms.Ui;

/// <summary>
/// Servislerin <c>Console.WriteLine</c> çıktısını yakalar ve "Loglar" sekmesinde gösterir
/// (eski uygulamadaki "Sistem Logları" ekranı). Bellek şişmesin diye son ~200 KB tutulur.
/// </summary>
public static class UiLog
{
    private const int MaxChars = 200_000;
    private static readonly StringBuilder Buffer = new();
    private static readonly object Gate = new();

    public static event Action<string>? LineAdded;

    public static void Install() => Console.SetOut(new LogWriter(Console.Out));

    public static string Snapshot()
    {
        lock (Gate) return Buffer.ToString();
    }

    public static void Clear()
    {
        lock (Gate) Buffer.Clear();
    }

    private static void Append(string line)
    {
        var stamped = $"[{DateTime.Now:HH:mm:ss}] {line}";
        lock (Gate)
        {
            Buffer.AppendLine(stamped);
            if (Buffer.Length > MaxChars) Buffer.Remove(0, Buffer.Length - MaxChars / 2);
        }
        LineAdded?.Invoke(stamped);
    }

    private sealed class LogWriter : TextWriter
    {
        private readonly TextWriter _inner;
        private readonly StringBuilder _line = new();

        public LogWriter(TextWriter inner) => _inner = inner;

        public override Encoding Encoding => Encoding.UTF8;

        public override void Write(char value)
        {
            if (value == '\n')
            {
                Append(_line.ToString().TrimEnd('\r'));
                _line.Clear();
            }
            else
            {
                _line.Append(value);
            }
            _inner.Write(value);
        }
    }
}
