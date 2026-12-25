using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;

namespace BeyondApe.EditorTools
{
    /// <summary>
    /// Takes the parts the game needs out of Epic's official Unity add-on and puts them into the project as a package of their own.
    /// They are not part of the game's download, because Epic's terms only allow passing them on inside a finished game.
    /// </summary>
    public static class EpicFiles
    {
        public const string Version = "6.3.2", Url = "https://github.com/EOS-Contrib/eos_plugin_for_unity/releases/download/v" + Version + "/com.playeveryware.eos-" + Version + ".tgz";
        public const string Sha256 = "c65ac9f8a1f9056cd9dd45868ef03c97dbf72f08bd8192519734da044a64c957"; public const long Size = 127072961;
        /// <summary>Where they go. The folder is left out of the project's shared history.</summary>
        public const string Folder = "Packages/com.beyondape.epic";
        private const string Code = "package/Runtime/EOS_SDK/", Dll = "package/Runtime/Windows/x64/EOSSDK-Win64-Shipping.dll", Aar = "package/PlatformSpecificAssets~/EOS/Android/static-stdc++/aar/eos-sdk.aar";

        /// <summary>All of it is there, and from the right version.</summary>
        public static bool In(string folder)
        {
            string p = Path.Combine(folder, "package.json"); return File.Exists(p) && File.ReadAllText(p).Contains("\"" + Version + "\"");
        }

        public static bool Genuine(string file)
        {
            var f = new FileInfo(file); if (!f.Exists || f.Length != Size) return false;
            using var sha = SHA256.Create(); using FileStream s = f.OpenRead(); return BitConverter.ToString(sha.ComputeHash(s)).Replace("-", "").Equals(Sha256, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>Unpack Epic's add-on. What the game doesn't use stays out, and the scripts get short names, because Windows has trouble with long paths.</summary>
        public static void Unpack(string tgz, string folder)
        {
            string at = folder + "~new"; if (Directory.Exists(at)) Directory.Delete(at, true); Directory.CreateDirectory(at); int scripts = 0; bool dll = false, aar = false, asmdef = false;
            using (FileStream f = File.OpenRead(tgz)) using (var z = new GZipStream(f, CompressionMode.Decompress))
                foreach ((string name, Stream body, long size) in Entries(z))
                {
                    if (name == Dll) { Save(body, size, at, "Windows/EOSSDK-Win64-Shipping.dll"); Meta(at, "Windows/EOSSDK-Win64-Shipping.dll", "6e0b3c5f1d9a4b7e8c2f5a1d3e7b9c40", WindowsPlugin); dll = true; }
                    else if (name == Aar) { var m = new MemoryStream((int)size); Copy(body, m, size); m.Position = 0; Android(m, at); aar = true; }
                    else if (name.StartsWith(Code, StringComparison.Ordinal))
                    {
                        if (name.EndsWith(".cs", StringComparison.Ordinal)) Save(body, size, at, $"EOS/{++scripts:0000}.cs"); else if (name.EndsWith(".asmdef", StringComparison.Ordinal)) { Save(body, size, at, "EOS/com.Epic.OnlineServices.asmdef"); asmdef = true; }
                        else if (name.EndsWith(".txt", StringComparison.Ordinal)) Save(body, size, at, Path.GetFileName(name)); // Epic's licence, and the ones of what is inside
                    }
                }
            if (!dll || !aar || !asmdef || scripts < 500) throw new InvalidDataException("This isn't the add-on that was expected.");
            Write(at, "package.json", "{\n  \"name\": \"com.beyondape.epic\",\n  \"version\": \"" + Version + "\",\n  \"displayName\": \"Epic Online Services for Beyond Ape\",\n  \"description\": \"Epic's library, unpacked by Beyond Ape > Online Play. It falls under Epic's terms: don't pass it on by itself.\",\n  \"unity\": \"6000.0\"\n}\n");
            if (Directory.Exists(folder)) Directory.Delete(folder, true); Directory.Move(at, folder);
        }

        private static void Android(Stream aar, string at)
        {
            using var z = new ZipArchive(aar, ZipArchiveMode.Read); void Take(string from, string to, string guid, string settings)
            {
                ZipArchiveEntry e = z.GetEntry(from) ?? throw new InvalidDataException("Epic's Quest file has no " + from); using Stream s = e.Open(); Save(s, e.Length, at, to); Meta(at, to, guid, settings);
            }
            Take("classes.jar", "Android/eos.jar", "2d7f4a9be1c04c6f9a5381d0c7e6b214", AndroidJar); Take("jni/arm64-v8a/libEOSSDK.so", "Android/arm64-v8a/libEOSSDK.so", "b84d1e6a3f7c4e0d95a2c6f01b3d8e57", AndroidLibrary);
        }

        // ================================================================================================ files
        private static void Save(Stream from, long size, string at, string name)
        {
            string p = Path.Combine(at, name); Directory.CreateDirectory(Path.GetDirectoryName(p)); using FileStream f = File.Create(p); Copy(from, f, size);
        }
        private static void Write(string at, string name, string text) => File.WriteAllText(Path.Combine(at, name), text);
        private static void Copy(Stream from, Stream to, long size)
        {
            var b = new byte[81920]; while (size > 0) { int n = from.Read(b, 0, (int)Math.Min(b.Length, size)); if (n <= 0) throw new EndOfStreamException("The download is cut off."); to.Write(b, 0, n); size -= n; }
        }

        /// <summary>The files of a tar archive, one after the other. Each has to be read, or left alone, before the next one comes.</summary>
        private static IEnumerable<(string, Stream, long)> Entries(Stream s)
        {
            var h = new byte[512]; string longName = null;
            for (; ; )
            {
                if (!Fill(s, h, 512) || h[0] == 0) yield break; string name = Text(h, 0, 100), before = Text(h, 257, 5) == "ustar" ? Text(h, 345, 155) : ""; if (before.Length > 0) name = before + "/" + name;
                long size = 0; foreach (char c in Text(h, 124, 12).Trim()) if (c >= '0' && c <= '7') size = size * 8 + (c - '0'); long rest = (512 - size % 512) % 512; char kind = (char)h[156];
                if (kind == 'L' || kind == 'x') // the next one's name is too long for its own header
                {
                    var b = new byte[size]; if (!Fill(s, b, (int)size)) yield break; Skip(s, rest); string t = Encoding.UTF8.GetString(b); if (kind == 'L') { longName = t.TrimEnd('\0'); continue; }
                    foreach (string line in t.Split('\n')) { int i = line.IndexOf(" path=", StringComparison.Ordinal); if (i > 0) longName = line.Substring(i + 6); } continue;
                }
                if (longName != null) { name = longName; longName = null; } if (name.StartsWith("./", StringComparison.Ordinal)) name = name.Substring(2);
                var part = new Part(s, size); if (kind == '0' || kind == '\0') yield return (name, part, size); Skip(s, part.Left + rest);
            }
        }
        private static string Text(byte[] b, int at, int n) { int e = at; while (e < at + n && b[e] != 0) e++; return Encoding.UTF8.GetString(b, at, e - at); }
        private static bool Fill(Stream s, byte[] b, int n) { int at = 0; while (at < n) { int k = s.Read(b, at, n - at); if (k <= 0) return false; at += k; } return true; }
        private static void Skip(Stream s, long n) { var b = new byte[81920]; while (n > 0) { int k = s.Read(b, 0, (int)Math.Min(b.Length, n)); if (k <= 0) throw new EndOfStreamException("The download is cut off."); n -= k; } }

        /// <summary>One file inside the archive.</summary>
        private sealed class Part : Stream
        {
            private readonly Stream s; public long Left { get; private set; }
            public Part(Stream from, long size) { s = from; Left = size; }
            public override int Read(byte[] b, int at, int n) { n = s.Read(b, at, (int)Math.Min(n, Left)); Left -= n; return n; }
            public override bool CanRead => true; public override bool CanSeek => false; public override bool CanWrite => false; public override long Length => throw new NotSupportedException();
            public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }
            public override void Flush() { } public override long Seek(long o, SeekOrigin from) => throw new NotSupportedException(); public override void SetLength(long n) => throw new NotSupportedException(); public override void Write(byte[] b, int at, int n) => throw new NotSupportedException();
        }

        // ================================================================================================ which device each library is for
        private static void Meta(string at, string name, string guid, string settings) => Write(at, name + ".meta", "fileFormatVersion: 2\nguid: " + guid + "\nPluginImporter:\n  externalObjects: {}\n  serializedVersion: 2\n  iconMap: {}\n  executionOrder: {}\n  defineConstraints: []\n  isPreloaded: 0\n  isOverridable: 0\n  isExplicitlyReferenced: 0\n  validateReferences: 1\n  platformData:\n" + settings + "  userData: \n  assetBundleName: \n  assetBundleVariant: \n");
        private static string For(string group, string name, bool on, string cpu) => $"  - first:\n      {group}: {name}\n    second:\n      enabled: {(on ? 1 : 0)}\n      settings:{(cpu == null ? " {}" : "\n        CPU: " + cpu)}\n";
        private static string Only(bool android, string cpu) => "  - first:\n      '': Any\n    second:\n      enabled: 0\n      settings:\n        Exclude Android: " + (android ? 0 : 1) + "\n        Exclude Editor: 1\n        Exclude Linux64: 1\n        Exclude OSXUniversal: 1\n        Exclude Win: 1\n        Exclude Win64: " + (android ? 1 : 0) + "\n"
            + For("Android", "Android", android, android ? cpu : "ARMv7") + For("Any", "", false, null) + "  - first:\n      Editor: Editor\n    second:\n      enabled: 0\n      settings:\n        CPU: AnyCPU\n        DefaultValueInitialized: true\n        OS: AnyOS\n"
            + For("Standalone", "Linux64", false, "None") + For("Standalone", "OSXUniversal", false, "None") + For("Standalone", "Win", false, "None") + For("Standalone", "Win64", !android, android ? "None" : cpu);
        private static readonly string WindowsPlugin = Only(false, "x86_64"), AndroidJar = Only(true, null), AndroidLibrary = Only(true, "ARM64");
    }
}
