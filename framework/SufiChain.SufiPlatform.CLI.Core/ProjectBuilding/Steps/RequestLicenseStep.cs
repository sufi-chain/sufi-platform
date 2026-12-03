using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using SufiChain.SufiPlatform.CLI.Auth;
using SufiChain.SufiPlatform.CLI.ProjectBuilding.Pipeline;

namespace SufiChain.SufiPlatform.CLI.ProjectBuilding.Steps;

/// <summary>
/// Asks the console for a licence and writes it into the new host.
/// A free key is written so the first run is licensed. A paid key is recorded
/// as pending, and the host stays unlicensed until a valid key exists.
/// </summary>
public class RequestLicenseStep : ProjectBuildPipelineStep
{
    public const string LicenseFile = "data/ce-license.json";
    public const string PendingFile = "data/license-request.json";

    private readonly ILicenseRequester _requester;

    public RequestLicenseStep(ILicenseRequester requester)
    {
        _requester = requester;
    }

    public override string Description => "Requesting a licence...";

    public override async Task ExecuteAsync(ProjectBuildContext context)
    {
        var keyType = string.Equals(context.Args.LicenseKeyType, "paid", StringComparison.OrdinalIgnoreCase)
            ? "paid"
            : "free";
        var instanceId = string.IsNullOrWhiteSpace(context.Args.LicenseInstanceId)
            ? Guid.NewGuid().ToString("N")
            : context.Args.LicenseInstanceId.Trim();
        var issued = await _requester.RequestAsync(keyType, instanceId);
        var pending = !string.Equals(issued.Status, "issued", StringComparison.OrdinalIgnoreCase)
            || string.IsNullOrWhiteSpace(issued.Token);

        var request = new
        {
            issued.LicenseId,
            instanceId,
            keyType,
            status = pending ? "pending" : "issued",
            issued.ConfirmUrl
        };
        context.Files[PendingFile] = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(request));

        if (pending)
        {
            context.Files.Remove(LicenseFile);
            context.LicenseSummary = "Paid licence " + issued.LicenseId + " is pending. Setup is not complete until a valid key exists.";
            return;
        }

        context.Files[LicenseFile] = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(new
        {
            Token = issued.Token
        }));
        WriteLicensingSection(context, issued.PublicKeyPem, issued.ConfirmUrl);
        context.LicenseSummary = "Free licence " + issued.LicenseId + " was written to " + LicenseFile + ".";
    }

    private static void WriteLicensingSection(ProjectBuildContext context, string? publicKeyPem, string? confirmUrl)
    {
        foreach (var path in context.Files.Keys.Where(path => path.EndsWith("appsettings.json", StringComparison.OrdinalIgnoreCase)).ToList())
        {
            JsonNode? root;
            try
            {
                root = JsonNode.Parse(Encoding.UTF8.GetString(context.Files[path]));
            }
            catch (JsonException)
            {
                continue;
            }

            if (root is not JsonObject document)
            {
                continue;
            }

            document["SufiLicensing"] = new JsonObject
            {
                ["PublicKeyPem"] = publicKeyPem,
                ["ConfirmUrl"] = confirmUrl,
                ["LicensePath"] = LicenseFile
            };
            context.Files[path] = Encoding.UTF8.GetBytes(document.ToJsonString(new JsonSerializerOptions { WriteIndented = true }));
        }
    }
}
