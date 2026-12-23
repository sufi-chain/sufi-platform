using System;
using System.IO;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using Shouldly;
using SufiChain.SufiPlatform.SufiCom.BusinessChannels;
using SufiChain.SufiPlatform.SufiCom.EntityFrameworkCore;
using SufiChain.SufiPlatform.SufiCom.Templates;
using Xunit;

namespace SufiChain.SufiPlatform.SufiCom.Application.Tests.Persistence;

public class ComSoftDeleteUniqueIndexTests
{
    [Fact]
    public void Message_template_unique_index_filters_soft_deleted_rows()
    {
        AssertUniqueFilter(typeof(MessageTemplate), new[] { "TemplateKey", "Culture", "TenantId" }, "[IsDeleted] = 0");
    }

    [Fact]
    public void Operator_queue_name_unique_index_filters_soft_deleted_rows()
    {
        AssertUniqueFilter(typeof(OperatorQueue), new[] { "TenantId", "Name" }, "[IsDeleted] = 0");
    }

    [Fact]
    public void Mongo_unique_indexes_filter_soft_deleted_templates_queues_and_channel_connectors()
    {
        var templates = ReadModuleFile("src", "SufiChain.SufiPlatform.SufiCom.MongoDB", "MongoDB", "SufiComMongoDbContextExtensions.cs");
        templates.ShouldContain("IX_MessageTemplate_Key_Culture_Tenant");
        templates.ShouldContain("PartialFilterExpression = Builders<BsonDocument>.Filter.Eq(\"IsDeleted\", false)");

        var channels = ReadModuleFile("src", "SufiChain.SufiPlatform.SufiCom.MongoDB", "MongoDB", "ChannelMongoDbContextExtensions.cs");
        channels.ShouldContain("IX_Channel_Tenant_ConnectorAccount");
        channels.ShouldContain("IX_OperatorQueue_Tenant_Name");
        channels.ShouldContain("PartialFilterExpression = Builders<BsonDocument>.Filter.Eq(\"IsDeleted\", false)");
    }

    [Fact]
    public void Channel_delete_unbinds_connectors_before_soft_delete()
    {
        var source = ReadModuleFile("src", "SufiChain.SufiPlatform.SufiCom.Application", "BusinessChannels", "ChannelAppService.cs");
        var delete = ExtractMethod(source, "DeleteAsync");
        delete.ShouldContain("channel.Unbind(connector.Id)");
        delete.ShouldContain("_channels.DeleteAsync(channel)");
    }

    [Fact]
    public void Telegram_user_connection_delete_releases_channel_connector_bindings()
    {
        var source = ReadModuleFile("src", "SufiChain.SufiPlatform.SufiCom.Application", "Connections", "TelegramConnectionAppService.cs");
        var delete = ExtractMethod(source, "DeleteAsync");
        delete.ShouldContain("ChannelConnectorType.TelegramUser");
        delete.ShouldContain("Connectors.DeleteAsync(binding)");
        delete.ShouldContain("Repository.DeleteAsync(id)");
    }

    private static void AssertUniqueFilter(Type entityType, string[] properties, string filter)
    {
        var builder = new ModelBuilder();
        builder.ConfigureSufiCom();
        var entity = builder.Model.FindEntityType(entityType);
        entity.ShouldNotBeNull();
        var index = entity!.GetIndexes().Single(candidate =>
            candidate.IsUnique &&
            candidate.Properties.Select(property => property.Name).SequenceEqual(properties));
        index.GetFilter().ShouldBe(filter);
    }

    private static string ExtractMethod(string source, string methodName)
    {
        var marker = " " + methodName + "(";
        var start = source.IndexOf(marker, StringComparison.Ordinal);
        start.ShouldBeGreaterThan(-1);
        var brace = source.IndexOf('{', start);
        brace.ShouldBeGreaterThan(-1);
        var depth = 0;
        for (var i = brace; i < source.Length; i++)
        {
            if (source[i] == '{')
            {
                depth++;
            }
            else if (source[i] == '}')
            {
                depth--;
                if (depth == 0)
                {
                    return source.Substring(brace, i - brace + 1);
                }
            }
        }

        throw new InvalidOperationException("Could not extract " + methodName);
    }

    private static string ReadModuleFile(params string[] relativeParts)
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory != null)
        {
            var candidate = Path.Combine(new[] { directory.FullName, "modules", "com" }.Concat(relativeParts).ToArray());
            if (File.Exists(candidate))
            {
                return File.ReadAllText(candidate);
            }

            directory = directory.Parent;
        }

        throw new FileNotFoundException(string.Join("/", relativeParts));
    }
}
