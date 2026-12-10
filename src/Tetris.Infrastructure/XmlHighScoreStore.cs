using System.Security;
using System.Globalization;
using System.Xml;
using System.Xml.Linq;
using Tetris.Application;

namespace Tetris.Infrastructure;

/// <summary>Stores the default user's highest score alongside the executable.</summary>
public sealed class XmlHighScoreStore : IHighScoreStore
{
    private readonly string _path;
    private readonly SemaphoreSlim _gate = new(1, 1);

    public XmlHighScoreStore(string? path = null)
    {
        _path = Path.GetFullPath(path ?? Path.Combine(AppContext.BaseDirectory, "Save", "Default", "highscore.xml"));
    }

    public async Task<HighScoreLoadResult> LoadAsync(CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try { return await Task.Run(Read, cancellationToken).ConfigureAwait(false); }
        finally { _gate.Release(); }
    }

    public async Task<HighScoreSaveResult> SaveAsync(long score, CancellationToken cancellationToken = default)
    {
        if (score < 0) throw new ArgumentOutOfRangeException(nameof(score));
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try { return await Task.Run(() => Write(score, cancellationToken), cancellationToken).ConfigureAwait(false); }
        finally { _gate.Release(); }
    }

    private HighScoreLoadResult Read()
    {
        try
        {
            using var stream = new FileStream(_path, FileMode.Open, FileAccess.Read, FileShare.Read);
            using var reader = XmlReader.Create(stream, new XmlReaderSettings
            {
                DtdProcessing = DtdProcessing.Prohibit,
                XmlResolver = null,
                MaxCharactersInDocument = 4096
            });
            var root = XDocument.Load(reader).Root;
            if (root?.Name != "HighScore" || (string?)root.Attribute("Version") != "1" ||
                root.Attributes().Count() != 1 || root.Elements().Count() != 1 ||
                root.Element("Score") is not { } scoreElement || scoreElement.HasElements ||
                !long.TryParse(scoreElement.Value, NumberStyles.None, CultureInfo.InvariantCulture, out long score))
                return new(0, StorageFailure.InvalidData);
            return new(score, StorageFailure.None);
        }
        catch (OperationCanceledException) { throw; }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or SecurityException or XmlException or ArgumentException)
        {
            return new(0, Classify(e));
        }
    }

    private HighScoreSaveResult Write(long score, CancellationToken cancellationToken)
    {
        string? temp = null;
        try
        {
            // Never silently overwrite an existing unreadable or newer score.
            var existing = Read();
            if (existing.Failure is not (StorageFailure.None or StorageFailure.Missing))
                return new(existing.Failure);
            if (existing.Succeeded && existing.Score >= score) return new(StorageFailure.None);

            string directory = Path.GetDirectoryName(_path)!;
            Directory.CreateDirectory(directory);
            temp = Path.Combine(directory, $".{Path.GetFileName(_path)}.{Guid.NewGuid():N}.tmp");
            cancellationToken.ThrowIfCancellationRequested();
            using (var stream = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                new XDocument(new XElement("HighScore", new XAttribute("Version", "1"),
                    new XElement("Score", score.ToString(CultureInfo.InvariantCulture)))).Save(stream);
                stream.Flush(flushToDisk: true);
            }
            cancellationToken.ThrowIfCancellationRequested();
            if (existing.Succeeded) File.Replace(temp, _path, null);
            else File.Move(temp, _path);
            temp = null;
            return new(StorageFailure.None);
        }
        catch (OperationCanceledException) { throw; }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or SecurityException or ArgumentException)
        {
            return new(Classify(e));
        }
        finally
        {
            if (temp is not null)
                try { File.Delete(temp); } catch (IOException) { } catch (UnauthorizedAccessException) { } catch (SecurityException) { }
        }
    }

    private static StorageFailure Classify(Exception e) => e switch
    {
        XmlException => StorageFailure.InvalidData,
        FileNotFoundException or DirectoryNotFoundException => StorageFailure.Missing,
        UnauthorizedAccessException or SecurityException => StorageFailure.AccessDenied,
        IOException io when (io.HResult & 0xFFFF) is 32 or 33 => StorageFailure.Busy,
        _ => StorageFailure.IoError
    };
}
