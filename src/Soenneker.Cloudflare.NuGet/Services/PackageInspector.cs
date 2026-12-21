using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;
using NuGet.Packaging;
using Soenneker.Cloudflare.NuGet.Models;
using Soenneker.Cloudflare.NuGet.Services.Abstract;

namespace Soenneker.Cloudflare.NuGet.Services;

public sealed partial class PackageInspector : IPackageInspector
{
    public const int MaximumPackageBytes = 32 * 1024 * 1024;
    private const int MaximumNuspecBytes = 512 * 1024;

    public PackageMetadata Inspect(Stream stream)
    {
        if (!stream.CanSeek || stream.Length == 0 || stream.Length > MaximumPackageBytes)
            throw new InvalidDataException("The package must be between 1 byte and 32 MiB.");
        stream.Position = 0;
        Span<byte> digest = stackalloc byte[SHA512.HashSizeInBytes];
        SHA512.HashData(stream, digest);
        string hash = Convert.ToBase64String(digest);
        stream.Position = 0;
        using var zip = new ZipArchive(stream, ZipArchiveMode.Read, leaveOpen: true);
        if (zip.Entries.Count > 10000) throw new InvalidDataException("Too many archive entries.");
        long expanded = 0;
        var names = new HashSet<string>(zip.Entries.Count, StringComparer.OrdinalIgnoreCase);
        ZipArchiveEntry? nuspec = null;
        int manifests = 0;
        foreach (ZipArchiveEntry entry in zip.Entries)
        {
            string name = entry.FullName.Replace('\\', '/');
            if (name.StartsWith('/') || name.Contains(':') || name == ".." || name.StartsWith("../", StringComparison.Ordinal) ||
                name.EndsWith("/..", StringComparison.Ordinal) || name.Contains("/../", StringComparison.Ordinal) || !names.Add(name))
                throw new InvalidDataException("Unsafe or duplicate archive entry.");
            expanded = checked(expanded + entry.Length);
            if (expanded > 512L * 1024 * 1024) throw new InvalidDataException("Archive expanded size exceeds 512 MiB.");
            if (!name.Contains('/') && name.EndsWith(".nuspec", StringComparison.OrdinalIgnoreCase))
            {
                nuspec = entry;
                manifests++;
            }
        }
        if (manifests != 1 || nuspec is null || nuspec.Length > MaximumNuspecBytes)
            throw new InvalidDataException("Exactly one root nuspec of at most 512 KiB is required.");
        using Stream manifest = nuspec.Open();
        using var bounded = new MemoryStream((int)nuspec.Length);
        Span<byte> buffer = stackalloc byte[4096];
        int read;
        while ((read = manifest.Read(buffer)) != 0)
        {
            if (bounded.Length + read > MaximumNuspecBytes) throw new InvalidDataException("Nuspec is too large.");
            bounded.Write(buffer[..read]);
        }
        bounded.Position = 0;
        using XmlReader xml = XmlReader.Create(bounded, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, MaxCharactersInDocument = MaximumNuspecBytes });
        XDocument document = XDocument.Load(xml);
        var reader = new NuspecReader(document);
        string id = reader.GetId();
        if (string.IsNullOrEmpty(id) || !PackageIdPattern().IsMatch(id)) throw new InvalidDataException("Invalid package ID.");
        var version = reader.GetVersion();
        string normalized = version.ToNormalizedString();
        int metadata = normalized.IndexOf('+');
        normalized = (metadata < 0 ? normalized : normalized[..metadata]).ToLowerInvariant();
        if (normalized.Length > 256) throw new InvalidDataException("Version is too long.");
        bool semVer2 = IsSemVer2(version);
        int dependencyCount = 0;
        var groups = new List<DependencyGroup>();
        foreach (var group in reader.GetDependencyGroups())
        {
            var dependencies = new List<Models.PackageDependency>(group.Packages.TryGetNonEnumeratedCount(out int count) ? count : 0);
            foreach (var package in group.Packages)
            {
                var range = package.VersionRange;
                semVer2 = semVer2 || IsSemVer2(range.MinVersion) || IsSemVer2(range.MaxVersion);
                dependencies.Add(new Models.PackageDependency(package.Id, range.ToNormalizedString()));
            }
            dependencyCount += dependencies.Count;
            groups.Add(new DependencyGroup(group.TargetFramework.GetShortFolderName(), dependencies.ToArray()));
        }

        string? authors = reader.GetAuthors();
        string? description = reader.GetDescription();
        string? tags = reader.GetTags();
        string? title = reader.GetTitle();
        if (string.IsNullOrWhiteSpace(authors) || string.IsNullOrWhiteSpace(description))
            throw new InvalidDataException("Authors and description are required.");
        if (description.Length > 16384 || authors.Length > 4096 || (tags?.Length ?? 0) > 4096 ||
            (title?.Length ?? 0) > 1024 || groups.Count > 128 || dependencyCount > 2048)
            throw new InvalidDataException("Package metadata exceeds supported limits.");
        return new PackageMetadata(id, normalized, description, Split(authors, ','), Split(tags, ' '),
            title, reader.GetProjectUrl(), reader.GetLicenseMetadata() is { Type: LicenseType.Expression } license ? license.License : null, reader.GetRequireLicenseAcceptance(),
            version.IsPrerelease, semVer2, hash, document.ToString(SaveOptions.DisableFormatting), groups.ToArray());
    }

    private static bool IsSemVer2(global::NuGet.Versioning.NuGetVersion? version) => version != null && (version.Release.Contains('.') || version.HasMetadata);

    private static string[] Split(string? value, char separator) => (value ?? "").Split(separator, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    [GeneratedRegex(@"^[A-Za-z0-9_][A-Za-z0-9_.-]{0,99}$", RegexOptions.CultureInvariant)]
    private static partial Regex PackageIdPattern();
}
