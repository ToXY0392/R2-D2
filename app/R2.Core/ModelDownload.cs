using System.Net;
using System.Net.Http.Headers;
using System.Security.Cryptography;

namespace R2.Core;

/// <summary>A model file R2 needs, with what is expected of it.</summary>
public sealed record ModelDownload(string Name, Uri Url, string Target, long Size, HashAlgorithmName Algorithm, string Hash)
{
    public static ModelDownload Speech { get; } = new("Modèle vocal Whisper",
        new("https://huggingface.co/ggerganov/whisper.cpp/resolve/main/ggml-large-v3-turbo-q5_0.bin"),
        Transcriber.DefaultModel, 574041195, HashAlgorithmName.SHA1, "e050f7970618a659205450ad97eb95a18d69c9ee");

    public static ModelDownload Language { get; } = new("Ministral 3 14B",
        new("https://huggingface.co/mistralai/Ministral-3-14B-Instruct-2512-GGUF/resolve/main/Ministral-3-14B-Instruct-2512-Q5_K_M.gguf"),
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".lmstudio", "models",
            "mistralai", "Ministral-3-14B-Instruct-2512-GGUF", "Ministral-3-14B-Instruct-2512-Q5_K_M.gguf"),
        9621091904, HashAlgorithmName.SHA256, "f16fef77021df0d4c22e69140a2038478370492f51867b6237699918ae711000");

    public bool Present => File.Exists(Target) && new FileInfo(Target).Length == Size;

    /// <summary>Downloads to a ".part" file, resuming what is there, and keeps it only if the fingerprint matches.</summary>
    /// <param name="progress">Share done, from 0 to 1.</param>
    public async Task FetchAsync(HttpClient http, IProgress<double>? progress = null, CancellationToken cancel = default)
    {
        if (Present) return;
        var folder = Path.GetDirectoryName(Target)!;
        Directory.CreateDirectory(folder);
        var part = Target + ".part";
        var have = File.Exists(part) ? new FileInfo(part).Length : 0;
        if (have > Size) have = 0;
        var free = new DriveInfo(Path.GetPathRoot(Path.GetFullPath(folder))!).AvailableFreeSpace;
        if (free < Size - have) throw new IOException($"Pas assez de place sur le disque : il faut {(Size - have) / 1e9:0.0} Go libres.");

        if (have < Size)
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, Url);
            if (have > 0) request.Headers.Range = new RangeHeaderValue(have, null);
            using var response = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancel);
            response.EnsureSuccessStatusCode();
            if (response.StatusCode != HttpStatusCode.PartialContent) have = 0; // the server starts over
            await using var from = await response.Content.ReadAsStreamAsync(cancel);
            await using var to = new FileStream(part, have > 0 ? FileMode.Append : FileMode.Create);
            var buffer = new byte[1 << 20];
            int read;
            while ((read = await from.ReadAsync(buffer, cancel)) > 0)
            {
                await to.WriteAsync(buffer.AsMemory(0, read), cancel);
                have += read;
                progress?.Report(Math.Min(1, (double)have / Size));
            }
        }
        // A short file is kept for the next try.
        if (new FileInfo(part).Length < Size) throw new IOException("Téléchargement interrompu : relance-le, il reprendra où il en était.");

        await using (var file = File.OpenRead(part))
        {
            using var hash = IncrementalHash.CreateHash(Algorithm);
            var buffer = new byte[1 << 20];
            int read;
            while ((read = await file.ReadAsync(buffer, cancel)) > 0) hash.AppendData(buffer, 0, read);
            if (!Convert.ToHexString(hash.GetHashAndReset()).Equals(Hash, StringComparison.OrdinalIgnoreCase))
            {
                file.Close();
                File.Delete(part);
                throw new IOException("Le fichier reçu n’est pas celui attendu : il est supprimé.");
            }
        }
        File.Move(part, Target, overwrite: true);
    }
}
