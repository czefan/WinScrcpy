using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

internal static class ClipboardService
{
    const int MaxBytes = 512 * 1024;
    static readonly UTF8Encoding Utf8 = new UTF8Encoding(false, true);

    internal static byte[] Encode(string text)
    {
        if (string.IsNullOrEmpty(text)) throw new InvalidDataException("电脑剪贴板中没有可用文本");
        // Binder serializes strings as UTF-16. Reserve space for ClipData metadata.
        if (text.Length > 480 * 1024 || Utf8.GetByteCount(text) > MaxBytes)
            throw new InvalidDataException("文本过长（最多 512 KiB UTF-8 且不超过 491520 个 UTF-16 代码单元）");
        return Utf8.GetBytes(text);
    }

    // A null payload requests a read. No clipboard bytes are put in argv or diagnostics.
    internal static async Task<string> TransferAsync(AdbClient adb, string serial, byte[] payload, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        using Stream resource = typeof(ClipboardService).Assembly.GetManifestResourceStream("ClipboardHelper.jar");
        byte[] jar = new byte[resource.Length];
        resource.ReadExactly(jar);
        string helper = Convert.ToBase64String(jar);
        string hash = Convert.ToHexStringLower(SHA256.HashData(jar));
        // Use ASCII on both pipes: Windows adb may convert LF and stop at Ctrl+Z.
        string command = "set -e; umask 077; " +
            "find /data/local/tmp -maxdepth 1 -type f -name 'WinScrcpy.clip.????????' -mtime +60s -delete 2>/dev/null || :; " +
            "f=$(mktemp /data/local/tmp/WinScrcpy.clip.XXXXXXXX); trap 'rm -f \"$f\"' EXIT; " +
            $"dd bs=1 count={helper.Length} status=none | base64 -d > \"$f\"; " +
            $"test \"$(sha256sum < \"$f\")\" = \"{hash}  -\"; chmod 400 \"$f\"; " +
            $"CLASSPATH=\"$f\" timeout 6 app_process / ClipboardHelper {payload?.Length ?? -1}";
        CommandOutput result = await adb.RunAdbAsync(new[] { "-s", serial, "shell", "-T", command }, 10000, ct,
            standardInput: payload == null ? helper : helper + Convert.ToBase64String(payload))
            .ConfigureAwait(false);
        ct.ThrowIfCancellationRequested();
        if (result.TimedOut) throw new InvalidDataException("剪贴板操作超时");
        if (!string.IsNullOrEmpty(result.LaunchError)) throw new InvalidDataException(result.LaunchError);
        if (!result.Success)
            throw new InvalidDataException("无法访问设备剪贴板，请检查连接、解锁设备后重试");
        return Decode(result.StdOut, payload != null);
    }

    internal static string Decode(string response, bool sending)
    {
        if (sending)
        {
            if (response == "OK") return null;
            throw new InvalidDataException("无法确认设备剪贴板已更新");
        }
        if (response == "EMPTY") throw new InvalidDataException("设备剪贴板中没有可用文本，或系统限制了读取");
        if (response == "LIMIT") throw new InvalidDataException("设备剪贴板文本超过 512 KiB");
        int split = response.IndexOf(':');
        if (split > 0 && int.TryParse(response.AsSpan(0, split), out int length) && length is > 0 and <= MaxBytes)
        {
            byte[] bytes = new byte[length];
            if (Convert.TryFromBase64Chars(response.AsSpan(split + 1), bytes, out int count) && count == length)
            {
                string text = Utf8.GetString(bytes);
                if (!text.Contains('\0')) return text;
            }
        }
        throw new InvalidDataException("设备返回的剪贴板文本无效或不完整");
    }
}
