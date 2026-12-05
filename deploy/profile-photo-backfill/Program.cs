using System.Data;
using System.Security.Cryptography;
using System.Text.Json;
using Carpediem.Infrastructure.Audit;
using Carpediem.Infrastructure.Persistence;
using Carpediem.Modules.Identity.Domain;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using SkiaSharp;

// Hosted mode is explicitly opt-in and defaults to inventory-only dry run.
var hosted = args.Length is 4 or 5 && args[0] == "--hosted-demo";
if (!hosted && args.Length != 2 || hosted && args.Length == 5 && args[4] != "--apply")
    throw new ArgumentException("Usage: ProfilePhotoBackfill <local-database-name> <user-id-allowlist.json> OR --hosted-demo <expected-server> <expected-database> <user-id-allowlist.json> [--apply]");
var database = hosted ? args[2] : args[0];
var allowlist = hosted ? args[3] : args[1];
var apply = !hosted || args.Length == 5 && args[4] == "--apply";
var connection = new SqlConnectionStringBuilder(Environment.GetEnvironmentVariable("CARPEDIEM_DEMO_BACKFILL_CONNECTION_STRING")
    ?? throw new InvalidOperationException("Set CARPEDIEM_DEMO_BACKFILL_CONNECTION_STRING without logging it."));
var localTargets = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "localhost", "127.0.0.1", "[::1]", "carpediem-sql", "sql" };
var server = connection.DataSource.Replace("tcp:", "", StringComparison.OrdinalIgnoreCase).Split(',')[0];
if (!string.Equals(connection.InitialCatalog, database, StringComparison.Ordinal) ||
    (hosted ? !string.Equals(connection.DataSource, args[1], StringComparison.OrdinalIgnoreCase) :
        !localTargets.Contains(server) || !database.StartsWith("Carpediem", StringComparison.Ordinal) ||
        !database.Contains("Test", StringComparison.OrdinalIgnoreCase) && !database.Contains("Rehearsal", StringComparison.OrdinalIgnoreCase)))
    throw new InvalidOperationException("Connection does not exactly match the explicitly allowed target.");
var ids = JsonSerializer.Deserialize<Guid[]>(await File.ReadAllTextAsync(allowlist))?.Distinct().ToArray();
if (ids is null || ids.Length == 0 || ids.Any(x => x == Guid.Empty)) throw new InvalidOperationException("Provide a nonempty explicit account-ID allowlist.");
var options = new DbContextOptionsBuilder<CarpediemDbContext>().UseSqlServer(connection.ConnectionString).Options;
await using var db = new CarpediemDbContext(options);
await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
if (await db.Users.CountAsync(x => ids.Contains(x.Id)) != ids.Length) throw new InvalidOperationException("An allowlisted account does not exist; no changes made.");
if (hosted && await db.Users.CountAsync() != ids.Length)
    throw new InvalidOperationException("Hosted inventory differs from the synthetic-account allowlist; no changes made.");
var roleCounts = await db.UserRoles.Where(x => ids.Contains(x.UserId)).Join(db.Roles, x => x.RoleId, x => x.Id, (grant, role) => role.Name!)
    .GroupBy(x => x).Select(x => new { Role = x.Key, Count = x.Count() }).ToListAsync();
if (new[] { "Admin", "ChiefLeader", "Leader" }.Any(role => !roleCounts.Any(x => x.Role == role)))
    throw new InvalidOperationException("The rehearsal allowlist must cover Admin, ChiefLeader, and Leader accounts; no changes made.");
var existing = await db.Set<ProfilePhoto>().Where(x => ids.Contains(x.UserId)).Select(x => x.UserId).ToArrayAsync();
var generatedHashes = new HashSet<string>(StringComparer.Ordinal);
foreach (var id in ids.Except(existing))
{
    var bytes = GeneratePortrait(id);
    if (!generatedHashes.Add(Convert.ToHexString(SHA256.HashData(bytes))))
        throw new InvalidOperationException("Synthetic portrait distinctness check failed; no changes made.");
    var photo = new ProfilePhoto { UserId = id, Content = bytes, Width = 128, Height = 128, UpdatedAt = DateTimeOffset.UtcNow };
    db.Set<ProfilePhoto>().Add(photo);
    db.AuditLogs.Add(AuditLog.SyntheticDemoPhotoBackfilled(id, DateTimeOffset.UtcNow, photo.Version));
}
if (!apply)
{
    Console.WriteLine(JsonSerializer.Serialize(new { DryRun = true, AccountsChecked = ids.Length, PhotosToAdd = ids.Length - existing.Length, PhotosPreserved = existing.Length, Roles = roleCounts }));
    return;
}
await db.SaveChangesAsync();
var covered = await db.Set<ProfilePhoto>().CountAsync(x => ids.Contains(x.UserId));
if (covered != ids.Length) throw new InvalidOperationException("Photo coverage incomplete; rolling back.");
await transaction.CommitAsync();
Console.WriteLine(JsonSerializer.Serialize(new { AccountsChecked = ids.Length, PhotosAdded = ids.Length - existing.Length, PhotosPreserved = existing.Length, DistinctGeneratedPhotos = generatedHashes.Count, Covered = covered, Roles = roleCounts }));

static byte[] GeneratePortrait(Guid syntheticAccountId)
{
    // Stable variation comes solely from the synthetic ID, never a name or other personal information.
    var variant = SHA256.HashData(syntheticAccountId.ToByteArray());
    using var bitmap = new SKBitmap(128, 128);
    using var canvas = new SKCanvas(bitmap);
    canvas.Clear(new SKColor((byte)(150 + variant[0] % 80), (byte)(150 + variant[1] % 80), (byte)(150 + variant[2] % 80)));
    using var paint = new SKPaint { IsAntialias = true };
    paint.Color = new SKColor((byte)(25 + variant[3] % 100), (byte)(25 + variant[4] % 100), (byte)(25 + variant[5] % 100));
    canvas.DrawOval(new SKRect(12, 77, 116, 163), paint);
    var center = 58 + variant[6] % 13;
    var faceWidth = 20 + variant[7] % 8;
    paint.Color = new SKColor((byte)(150 + variant[8] % 90), (byte)(105 + variant[9] % 85), (byte)(75 + variant[10] % 95));
    canvas.DrawRoundRect(new SKRect(center - 9, 63, center + 9, 88), 5, 5, paint);
    canvas.DrawOval(new SKRect(center - faceWidth, 17, center + faceWidth, 79), paint);
    paint.Color = new SKColor((byte)(20 + variant[11] % 60), (byte)(20 + variant[12] % 60), (byte)(20 + variant[13] % 60));
    canvas.DrawOval(new SKRect(center - faceWidth - 2, 10, center + faceWidth + 2, 35 + variant[14] % 9), paint);
    canvas.DrawCircle(center - 9, 48, 2, paint); canvas.DrawCircle(center + 9, 48, 2, paint);
    paint.Style = SKPaintStyle.Stroke; paint.StrokeWidth = 2;
    canvas.DrawArc(new SKRect(center - 8, 54, center + 8, 65), 15, 150, false, paint);
    using var encoded = bitmap.Encode(SKEncodedImageFormat.Jpeg, 85);
    return encoded.ToArray();
}
