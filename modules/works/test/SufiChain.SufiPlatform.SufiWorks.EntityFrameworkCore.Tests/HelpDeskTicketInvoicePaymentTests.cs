using System.Data.Common;
using System.Text;
using System.Text.Json;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using Shouldly;
using SufiChain.SufiPlatform.EventBus;
using SufiChain.SufiPlatform.SufiWorks.Features;
using SufiChain.SufiPlatform.SufiWorks.Ticketing;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Data;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.EntityFrameworkCore;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Payments;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Repositories;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Tickets;
using SufiChain.SufiPlatform.SufiFinance;
using SufiChain.SufiPlatform.SufiFinance.Invoicing;
using SufiChain.SufiPlatform.SufiFinance.Invoicing.EntityFrameworkCore;
using SufiChain.SufiPlatform.SufiFinance.Invoicing.ETOs;
using SufiChain.SufiPlatform.SufiFinance.Payments.ETOs;
using SufiChain.SufiPlatform.SufiFinance.Settings;
using Volo.Abp;
using Volo.Abp.Autofac;
using Volo.Abp.Data;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Guids;
using Volo.Abp.DistributedLocking;
using Volo.Abp.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore.DistributedEvents;
using Volo.Abp.EntityFrameworkCore.Sqlite;
using Volo.Abp.EventBus.Distributed;
using Volo.Abp.Features;
using Volo.Abp.Threading;
using Volo.Abp.Timing;
using Volo.Abp.Modularity;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Settings;
using Volo.Abp.Testing;
using Volo.Abp.Uow;
using Xunit;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Workflows;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Payments;

public class HelpDeskTicketInvoiceReferenceTests
{
    [Fact]
    public void Invoice_payment_feature_defaults_to_off()
    {
        HelpDeskFeatures.Names.TicketingInvoicePayment.ShouldBe("SufiWorks.Ticketing.InvoicePayment");
        var context = new FeatureDefinitionContext();
        new HelpDeskFeatureDefinitionProvider().Define(context);
        var group = context.GetGroupOrNull(HelpDeskFeatures.GroupName);
        group.ShouldNotBeNull();
        group!.Features.Single(item => item.Name == HelpDeskFeatures.Names.TicketingInvoicePayment)
            .DefaultValue.ShouldBe("false");
    }

    [Fact]
    public void SqlServer_receipt_unique_index_covers_a_null_tenant()
    {
        var options = new DbContextOptionsBuilder<TicketingDbContext>()
            .UseSqlServer("Server=127.0.0.1;Database=unused;TrustServerCertificate=True")
            .Options;
        using var context = new TicketingDbContext(options);
        var entity = context.Model.FindEntityType(typeof(TicketFinanceEventReceipt));
        entity.ShouldNotBeNull();
        var index = entity!.GetIndexes().Single(item =>
            item.IsUnique &&
            item.Properties.Any(property => property.Name == nameof(TicketFinanceEventReceipt.TenantScope)));
        index.GetFilter().ShouldBeNull();
        index.Properties.Select(property => property.Name).ShouldBe(new[]
        {
            nameof(TicketFinanceEventReceipt.TenantScope),
            nameof(TicketFinanceEventReceipt.Consumer),
            nameof(TicketFinanceEventReceipt.EventId)
        });
    }

    [Fact]
    public void Receipt_tenant_scope_upgrade_backfills_tenants_and_the_host_before_the_unique_index()
    {
        using var connection = new SqliteConnection("Data Source=:memory:");
        connection.Open();
        Execute(connection, $"""
            CREATE TABLE "{TicketFinanceEventReceiptTenantScopeBackfill.TableName}" (
                "Id" TEXT NOT NULL PRIMARY KEY,
                "TenantId" TEXT NULL,
                "EventId" TEXT NOT NULL,
                "Consumer" TEXT NOT NULL
            );
            """);

        var sharedEvent = Guid.NewGuid();
        var tenantA = Guid.NewGuid();
        var tenantB = Guid.NewGuid();
        const string consumer = TicketFinanceEventReceipt.ConsumerName;
        InsertReceipt(connection, Guid.NewGuid(), tenantA, sharedEvent, consumer);
        InsertReceipt(connection, Guid.NewGuid(), tenantB, sharedEvent, consumer);
        InsertReceipt(connection, Guid.NewGuid(), null, sharedEvent, consumer);

        Execute(connection, $"""
            ALTER TABLE "{TicketFinanceEventReceiptTenantScopeBackfill.TableName}"
            ADD COLUMN "TenantScope" TEXT NOT NULL DEFAULT '{TicketFinanceEventReceiptTenantScopeBackfill.EmptyTenantScope}';
            """);

        var index = $"""
            CREATE UNIQUE INDEX "IX_{TicketFinanceEventReceiptTenantScopeBackfill.TableName}_TenantScope_Consumer_EventId"
            ON "{TicketFinanceEventReceiptTenantScopeBackfill.TableName}" ("TenantScope", "Consumer", "EventId");
            """;
        Should.Throw<SqliteException>(() => Execute(connection, index));

        Execute(connection, TicketFinanceEventReceiptTenantScopeBackfill.Sql);
        Execute(connection, index);

        Scope(connection, tenantA).ShouldBe(tenantA.ToString("D"));
        Scope(connection, tenantB).ShouldBe(tenantB.ToString("D"));
        Scope(connection, null).ShouldBe(TicketFinanceEventReceiptTenantScopeBackfill.EmptyTenantScope);
        CountRows(connection).ShouldBe(3);

        Should.Throw<SqliteException>(() =>
            InsertScoped(connection, Guid.NewGuid(), null, sharedEvent, consumer));
        InsertScoped(connection, Guid.NewGuid(), Guid.NewGuid(), sharedEvent, consumer);
        CountRows(connection).ShouldBe(4);

        static void Execute(SqliteConnection connection, string sql)
        {
            using var command = connection.CreateCommand();
            command.CommandText = sql;
            command.ExecuteNonQuery();
        }

        static void InsertReceipt(SqliteConnection connection, Guid id, Guid? tenantId, Guid eventId, string consumer)
        {
            using var command = connection.CreateCommand();
            command.CommandText = $"""
                INSERT INTO "{TicketFinanceEventReceiptTenantScopeBackfill.TableName}"
                    ("Id", "TenantId", "EventId", "Consumer")
                VALUES ($id, $tenant, $event, $consumer);
                """;
            command.Parameters.AddWithValue("$id", id.ToString("D"));
            command.Parameters.AddWithValue("$tenant", (object?)tenantId?.ToString("D") ?? DBNull.Value);
            command.Parameters.AddWithValue("$event", eventId.ToString("D"));
            command.Parameters.AddWithValue("$consumer", consumer);
            command.ExecuteNonQuery();
        }

        static void InsertScoped(SqliteConnection connection, Guid id, Guid? tenantId, Guid eventId, string consumer)
        {
            using var command = connection.CreateCommand();
            command.CommandText = $"""
                INSERT INTO "{TicketFinanceEventReceiptTenantScopeBackfill.TableName}"
                    ("Id", "TenantId", "TenantScope", "EventId", "Consumer")
                VALUES ($id, $tenant, $scope, $event, $consumer);
                """;
            var scope = tenantId?.ToString("D") ?? TicketFinanceEventReceiptTenantScopeBackfill.EmptyTenantScope;
            command.Parameters.AddWithValue("$id", id.ToString("D"));
            command.Parameters.AddWithValue("$tenant", (object?)tenantId?.ToString("D") ?? DBNull.Value);
            command.Parameters.AddWithValue("$scope", scope);
            command.Parameters.AddWithValue("$event", eventId.ToString("D"));
            command.Parameters.AddWithValue("$consumer", consumer);
            command.ExecuteNonQuery();
        }

        static string? Scope(SqliteConnection connection, Guid? tenantId)
        {
            using var command = connection.CreateCommand();
            command.CommandText = tenantId is null
                ? $"""
                  SELECT "TenantScope" FROM "{TicketFinanceEventReceiptTenantScopeBackfill.TableName}"
                  WHERE "TenantId" IS NULL;
                  """
                : $"""
                  SELECT "TenantScope" FROM "{TicketFinanceEventReceiptTenantScopeBackfill.TableName}"
                  WHERE "TenantId" = $tenant;
                  """;
            if (tenantId is Guid tenant)
            {
                command.Parameters.AddWithValue("$tenant", tenant.ToString("D"));
            }

            return (string?)command.ExecuteScalar();
        }

        static long CountRows(SqliteConnection connection)
        {
            using var command = connection.CreateCommand();
            command.CommandText = $"""SELECT COUNT(*) FROM "{TicketFinanceEventReceiptTenantScopeBackfill.TableName}";""";
            return (long)command.ExecuteScalar()!;
        }
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("HelpDesk:Ticket:")]
    [InlineData("HelpDesk:Ticket:not-a-guid")]
    [InlineData("HelpDesk:Ticket:582")]
    [InlineData("helpdesk:ticket:11111111-1111-1111-1111-111111111111")]
    [InlineData("SufiSaas:Subscription:11111111-1111-1111-1111-111111111111")]
    [InlineData("HelpDesk:Ticket:11111111-1111-1111-1111-111111111111:extra")]
    [InlineData("HelpDesk:Ticket:00000000-0000-0000-0000-000000000000")]
    public void TryParse_rejects_anything_other_than_the_ticket_prefix_and_a_guid(string? value)
    {
        HelpDeskTicketInvoiceReference.TryParse(value, out _).ShouldBeFalse();
    }

    [Fact]
    public void TryParse_accepts_hyphenated_and_compact_guids()
    {
        var ticketId = Guid.Parse("11111111-1111-1111-1111-111111111111");
        HelpDeskTicketInvoiceReference.TryParse(HelpDeskTicketInvoiceReference.Format(ticketId), out var parsed)
            .ShouldBeTrue();
        parsed.ShouldBe(ticketId);
        HelpDeskTicketInvoiceReference.TryParse("HelpDesk:Ticket:" + ticketId.ToString("N"), out var compact)
            .ShouldBeTrue();
        compact.ShouldBe(ticketId);
    }

    [Fact]
    public void Every_ticket_event_has_inbox_category_seed_texts()
    {
        foreach (var name in Enum.GetNames<TicketEventType>())
        {
            var texts = TicketingInboxCategorySeedTexts.GetDisplayNames(name);
            texts["fa"].ShouldNotBeNullOrWhiteSpace();
            texts["en"].ShouldNotBeNullOrWhiteSpace();
            texts["ar"].ShouldNotBeNullOrWhiteSpace();
            texts["es"].ShouldNotBeNullOrWhiteSpace();
        }
    }
}

/// <summary>
/// #583: SQLite persistence for paid, partial, refund, and replay. The invoice lookup is the
/// #582 integration service reading the invoicing tables. The ticket write goes through the
/// ticketing repository.
/// </summary>
public class HelpDeskTicketInvoicePaymentPersistenceTests
    : AbpIntegratedTest<HelpDeskTicketInvoicePaymentSqliteModule>
{
    private static readonly Guid TenantA = Guid.Parse("a0000000-0000-0000-0000-000000000583");
    private static readonly Guid TenantB = Guid.Parse("b0000000-0000-0000-0000-000000000583");
    private static readonly Guid CustomerId = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccc83");
    private static readonly DateTime OccurredAt = new(2026, 11, 7, 9, 0, 0, DateTimeKind.Utc);

    protected override void SetAbpApplicationCreationOptions(AbpApplicationCreationOptions options) =>
        options.UseAutofac();

    [Fact]
    public async Task Full_payment_marks_the_ticket_once_across_replay_and_both_events()
    {
        var ticketId = Guid.NewGuid();
        var reference = HelpDeskTicketInvoiceReference.Format(ticketId);
        var invoice = await SeedAsync(ticketId, reference, InvoiceSeed.Paid);

        var paid = PaidEvent(invoice, reference);
        await HandleAsync(paid);
        await HandleAsync(paid);
        await HandleAsync(new PaymentCompletedEto
        {
            Id = Guid.NewGuid(),
            TenantId = TenantA,
            OccurredAt = OccurredAt,
            PaymentRequestId = invoice.PaymentRequestId!.Value,
            Amount = invoice.TotalAmount,
            CurrencyCode = invoice.CurrencyCode,
            ProviderKey = "Virtual",
            LinkedEntityType = HelpDeskTicketInvoiceReference.LinkedEntityType,
            LinkedEntityId = ticketId
        });

        var stored = await LoadAsync(TenantA, ticketId);
        stored.ReadPaymentState().ShouldBe(TicketPaymentStates.Paid);
        stored.ReadInvoiceId().ShouldBe(invoice.Id.ToString("D"));
        Count(stored, TicketEventType.Created).ShouldBe(1);
        Count(stored, TicketEventType.InvoicePaid).ShouldBe(1);
        Count(stored, TicketEventType.InvoiceRefunded).ShouldBe(0);
        (await CountStoredEventsAsync(ticketId, TicketEventType.InvoicePaid)).ShouldBe(1);
    }

    [Fact]
    public async Task Partial_payment_and_an_unpaid_invoice_leave_the_ticket_unchanged()
    {
        var partialTicketId = Guid.NewGuid();
        var partialReference = HelpDeskTicketInvoiceReference.Format(partialTicketId);
        var partial = await SeedAsync(partialTicketId, partialReference, InvoiceSeed.PartiallyPaid);
        var partialAmount = partial.TotalAmount / 2m;
        partialAmount.ShouldBeLessThan(partial.TotalAmount);
        await HandleAsync(new InvoicePaidEto
        {
            Id = Guid.NewGuid(),
            TenantId = TenantA,
            OccurredAt = OccurredAt,
            InvoiceId = partial.Id,
            PaymentRequestId = partial.PaymentRequestId,
            PaidAmount = partialAmount,
            CurrencyCode = partial.CurrencyCode,
            ExternalReference = partialReference
        });

        var underpaidTicketId = Guid.NewGuid();
        var underpaidReference = HelpDeskTicketInvoiceReference.Format(underpaidTicketId);
        var underpaid = await SeedAsync(underpaidTicketId, underpaidReference, InvoiceSeed.Paid);
        var underpaidEvent = PaidEvent(underpaid, underpaidReference);
        underpaidEvent.Id = Guid.NewGuid();
        underpaidEvent.PaidAmount = underpaid.TotalAmount - 1m;
        await HandleAsync(underpaidEvent);

        var pendingTicketId = Guid.NewGuid();
        var pendingReference = HelpDeskTicketInvoiceReference.Format(pendingTicketId);
        var pending = await SeedAsync(pendingTicketId, pendingReference, InvoiceSeed.Pending);
        await HandleAsync(new InvoicePaidEto
        {
            Id = Guid.NewGuid(),
            TenantId = TenantA,
            OccurredAt = OccurredAt,
            InvoiceId = pending.Id,
            PaidAmount = pending.TotalAmount,
            CurrencyCode = pending.CurrencyCode,
            ExternalReference = pendingReference
        });

        foreach (var ticketId in new[] { partialTicketId, underpaidTicketId, pendingTicketId })
        {
            var stored = await LoadAsync(TenantA, ticketId);
            stored.ReadPaymentState().ShouldBeNull();
            Count(stored, TicketEventType.InvoicePaid).ShouldBe(0);
            (await CountStoredEventsAsync(ticketId, TicketEventType.InvoicePaid)).ShouldBe(0);
        }
    }

    [Fact]
    public async Task Full_refund_keeps_paid_history_and_replay_does_not_add_another_row()
    {
        var ticketId = Guid.NewGuid();
        var reference = HelpDeskTicketInvoiceReference.Format(ticketId);
        var invoice = await SeedAsync(ticketId, reference, InvoiceSeed.Paid);
        await HandleAsync(PaidEvent(invoice, reference));

        var refund = RefundEvent(invoice);
        await HandleAsync(refund);
        await HandleAsync(refund);
        await HandleAsync(PaidEvent(invoice, reference));

        var stored = await LoadAsync(TenantA, ticketId);
        stored.ReadPaymentState().ShouldBe(TicketPaymentStates.Refunded);
        stored.ReadInvoiceId().ShouldBe(invoice.Id.ToString("D"));
        Count(stored, TicketEventType.Created).ShouldBe(1);
        Count(stored, TicketEventType.InvoicePaid).ShouldBe(1);
        Count(stored, TicketEventType.InvoiceRefunded).ShouldBe(1);
        (await CountStoredEventsAsync(ticketId, TicketEventType.InvoicePaid)).ShouldBe(1);
        (await CountStoredEventsAsync(ticketId, TicketEventType.InvoiceRefunded)).ShouldBe(1);

        var partialRefundTicketId = Guid.NewGuid();
        var partialReference = HelpDeskTicketInvoiceReference.Format(partialRefundTicketId);
        var partialInvoice = await SeedAsync(partialRefundTicketId, partialReference, InvoiceSeed.Paid);
        await HandleAsync(PaidEvent(partialInvoice, partialReference));
        await HandleAsync(RefundEvent(partialInvoice, partialInvoice.TotalAmount / 2m));

        var partialStored = await LoadAsync(TenantA, partialRefundTicketId);
        partialStored.ReadPaymentState().ShouldBe(TicketPaymentStates.Paid);
        Count(partialStored, TicketEventType.InvoiceRefunded).ShouldBe(0);
    }

    [Fact]
    public async Task Malformed_references_other_tenants_and_a_disabled_feature_do_not_mark_a_ticket()
    {
        var ticketId = Guid.NewGuid();
        var reference = HelpDeskTicketInvoiceReference.Format(ticketId);
        var invoice = await SeedAsync(ticketId, reference, InvoiceSeed.Paid);
        var paid = PaidEvent(invoice, reference);

        await HandleAsync(new InvoicePaidEto
        {
            Id = Guid.NewGuid(),
            TenantId = TenantA,
            OccurredAt = OccurredAt,
            InvoiceId = invoice.Id,
            PaidAmount = invoice.TotalAmount,
            CurrencyCode = invoice.CurrencyCode,
            ExternalReference = "SufiSaas:Subscription:" + Guid.NewGuid()
        });
        await HandleAsync(new InvoicePaidEto
        {
            Id = Guid.NewGuid(),
            TenantId = TenantA,
            OccurredAt = OccurredAt,
            InvoiceId = invoice.Id,
            PaidAmount = invoice.TotalAmount,
            CurrencyCode = invoice.CurrencyCode,
            ExternalReference = "HelpDesk:Ticket:not-a-guid"
        });
        await HandleAsync(new PaymentCompletedEto
        {
            Id = Guid.NewGuid(),
            TenantId = TenantA,
            OccurredAt = OccurredAt,
            PaymentRequestId = invoice.PaymentRequestId!.Value,
            Amount = invoice.TotalAmount,
            CurrencyCode = invoice.CurrencyCode,
            ProviderKey = "Virtual",
            LinkedEntityType = "Invoice",
            LinkedEntityId = invoice.Id
        });

        var crossTenant = PaidEvent(invoice, reference);
        crossTenant.Id = Guid.NewGuid();
        crossTenant.TenantId = TenantB;
        await HandleAsync(crossTenant);

        var absentTicketId = Guid.NewGuid();
        var absentReference = HelpDeskTicketInvoiceReference.Format(absentTicketId);
        var absentInvoice = CreateInvoice(absentReference, InvoiceSeed.Paid);
        await InTenantAsync(TenantA, () =>
            GetRequiredService<IInvoiceRepository>().InsertAsync(absentInvoice, autoSave: true));
        await HandleAsync(PaidEvent(absentInvoice, absentReference));

        var beforeFeature = await LoadAsync(TenantA, ticketId);
        beforeFeature.ReadPaymentState().ShouldBeNull();
        Count(beforeFeature, TicketEventType.InvoicePaid).ShouldBe(0);

        GetRequiredService<InvoicePaymentFeatureGate>().Enabled = false;
        await HandleAsync(paid);
        var disabled = await LoadAsync(TenantA, ticketId);
        disabled.ReadPaymentState().ShouldBeNull();
        (await CountStoredEventsAsync(ticketId, TicketEventType.InvoicePaid)).ShouldBe(0);
    }

    [Fact]
    public async Task Gateway_payment_then_invoice_linked_refund_keeps_paid_history()
    {
        var ticketId = Guid.NewGuid();
        var reference = HelpDeskTicketInvoiceReference.Format(ticketId);
        var invoice = await SeedAsync(ticketId, reference, InvoiceSeed.Paid);

        await HandleAsync(PaidEvent(invoice, reference));
        await HandleAsync(RefundEvent(invoice));

        var stored = await LoadAsync(TenantA, ticketId);
        stored.ReadPaymentState().ShouldBe(TicketPaymentStates.Refunded);
        Count(stored, TicketEventType.InvoicePaid).ShouldBe(1);
        Count(stored, TicketEventType.InvoiceRefunded).ShouldBe(1);
        (await CountReceiptsAsync(TenantA)).ShouldBe(2);
    }

    [Fact]
    public async Task Paid_event_invoice_identity_must_match_the_lookup()
    {
        var ticketId = Guid.NewGuid();
        var reference = HelpDeskTicketInvoiceReference.Format(ticketId);
        var invoice = await SeedAsync(ticketId, reference, InvoiceSeed.Paid);

        var wrongInvoice = PaidEvent(invoice, reference);
        wrongInvoice.InvoiceId = Guid.NewGuid();
        await HandleAsync(wrongInvoice);

        var wrongPayment = PaidEvent(invoice, reference);
        wrongPayment.PaymentRequestId = Guid.NewGuid();
        await HandleAsync(wrongPayment);

        var stored = await LoadAsync(TenantA, ticketId);
        stored.ReadPaymentState().ShouldBeNull();
        (await CountStoredEventsAsync(ticketId, TicketEventType.InvoicePaid)).ShouldBe(0);
        (await CountReceiptsAsync(TenantA)).ShouldBe(0);
    }

    [Fact]
    public async Task Refund_requires_the_paid_invoice_payment_currency_and_full_amount()
    {
        var ticketId = Guid.NewGuid();
        var reference = HelpDeskTicketInvoiceReference.Format(ticketId);
        var invoice = await SeedAsync(ticketId, reference, InvoiceSeed.Paid);
        await HandleAsync(PaidEvent(invoice, reference));

        var wrongPayment = RefundEvent(invoice);
        wrongPayment.PaymentRequestId = Guid.NewGuid();
        await HandleAsync(wrongPayment);

        var wrongCurrency = RefundEvent(invoice);
        wrongCurrency.CurrencyCode = "USD";
        await HandleAsync(wrongCurrency);

        await HandleAsync(RefundEvent(invoice, 0m));

        var smaller = CreateInvoice("finance:unrelated-small", InvoiceSeed.Paid, unitPrice: 1m);
        await InTenantAsync(TenantA, () =>
            GetRequiredService<IInvoiceRepository>().InsertAsync(smaller, autoSave: true));
        await HandleAsync(RefundEvent(smaller));

        var direct = RefundEvent(invoice);
        direct.LinkedEntityType = HelpDeskTicketInvoiceReference.LinkedEntityType;
        direct.LinkedEntityId = ticketId;
        await HandleAsync(direct);

        var wrongTenant = RefundEvent(invoice);
        wrongTenant.TenantId = TenantB;
        await HandleAsync(wrongTenant);

        var stored = await LoadAsync(TenantA, ticketId);
        stored.ReadPaymentState().ShouldBe(TicketPaymentStates.Paid);
        Count(stored, TicketEventType.InvoiceRefunded).ShouldBe(0);
    }

    [Fact]
    public async Task Refund_before_the_ticket_is_paid_does_not_stick_and_a_later_delivery_still_applies()
    {
        var ticketId = Guid.NewGuid();
        var reference = HelpDeskTicketInvoiceReference.Format(ticketId);
        var invoice = await SeedAsync(ticketId, reference, InvoiceSeed.Paid);
        var refund = RefundEvent(invoice);

        await HandleAsync(refund);
        (await LoadAsync(TenantA, ticketId)).ReadPaymentState().ShouldBeNull();
        (await CountReceiptsAsync(TenantA)).ShouldBe(0);
        await Task.Delay(TimeSpan.FromMilliseconds(400));

        await HandleAsync(PaidEvent(invoice, reference));

        var stored = await LoadAsync(TenantA, ticketId);
        stored.ReadPaymentState().ShouldBe(TicketPaymentStates.Refunded);
        Count(stored, TicketEventType.InvoicePaid).ShouldBe(1);
        Count(stored, TicketEventType.InvoiceRefunded).ShouldBe(1);
    }

    [Fact]
    public async Task Crash_and_commit_failure_roll_back_the_receipt_so_retry_applies()
    {
        var crashTicketId = Guid.NewGuid();
        var crashReference = HelpDeskTicketInvoiceReference.Format(crashTicketId);
        var crashInvoice = await SeedAsync(crashTicketId, crashReference, InvoiceSeed.Paid);
        var fault = GetRequiredService<TicketPaymentSaveFault>();
        var crashPaid = PaidEvent(crashInvoice, crashReference);
        fault.FailNextSave();
        await Should.ThrowAsync<IOException>(() => HandleAsync(crashPaid));
        (await LoadAsync(TenantA, crashTicketId)).ReadPaymentState().ShouldBeNull();
        (await CountReceiptsAsync(TenantA)).ShouldBe(0);

        await HandleAsync(crashPaid);
        (await LoadAsync(TenantA, crashTicketId)).ReadPaymentState().ShouldBe(TicketPaymentStates.Paid);
        (await CountReceiptsAsync(TenantA)).ShouldBe(1);

        var commitTicketId = Guid.NewGuid();
        var commitReference = HelpDeskTicketInvoiceReference.Format(commitTicketId);
        var commitInvoice = await SeedAsync(commitTicketId, commitReference, InvoiceSeed.Paid);
        var commitPaid = PaidEvent(commitInvoice, commitReference);
        fault.FailNextCommit();
        await Should.ThrowAsync<IOException>(() => HandleAsync(commitPaid));
        (await LoadAsync(TenantA, commitTicketId)).ReadPaymentState().ShouldBeNull();

        await HandleAsync(commitPaid);
        (await LoadAsync(TenantA, commitTicketId)).ReadPaymentState().ShouldBe(TicketPaymentStates.Paid);
        (await CountStoredEventsAsync(commitTicketId, TicketEventType.InvoicePaid)).ShouldBe(1);
    }

    [Fact]
    public async Task Concurrent_paid_and_refund_retry_keeps_the_refund()
    {
        var ticketId = Guid.NewGuid();
        var reference = HelpDeskTicketInvoiceReference.Format(ticketId);
        var invoice = await SeedAsync(ticketId, reference, InvoiceSeed.Paid);

        var paidTask = Task.Run(() => HandleAsync(PaidEvent(invoice, reference)));
        var refundTask = Task.Run(() => HandleAsync(RefundEvent(invoice)));
        await Task.WhenAll(paidTask, refundTask);

        var stored = await LoadAsync(TenantA, ticketId);
        stored.ReadPaymentState().ShouldBe(TicketPaymentStates.Refunded);
        Count(stored, TicketEventType.InvoicePaid).ShouldBe(1);
        Count(stored, TicketEventType.InvoiceRefunded).ShouldBe(1);
        (await CountStoredEventsAsync(ticketId, TicketEventType.InvoicePaid)).ShouldBe(1);
        (await CountStoredEventsAsync(ticketId, TicketEventType.InvoiceRefunded)).ShouldBe(1);
    }

    [Fact]
    public async Task Wallet_payment_marks_the_ticket_paid_and_the_same_event_replays()
    {
        var ticketId = Guid.NewGuid();
        var reference = HelpDeskTicketInvoiceReference.Format(ticketId);
        var invoice = CreateInvoice(reference, InvoiceSeed.Pending);
        var eventId = Guid.NewGuid();
        invoice.RecordWalletPayment(
            Guid.NewGuid(),
            Guid.NewGuid(),
            "wallet-" + eventId.ToString("N"),
            OccurredAt,
            eventId);
        invoice.PaymentRequestId.ShouldBeNull();
        var paid = invoice.GetDistributedEvents()
            .Select(item => item.EventData)
            .OfType<InvoicePaidEto>()
            .Single(item => item.Id == eventId);
        paid.PaymentRequestId.ShouldBeNull();
        paid.PaymentMethod.ShouldBe(InvoicePaymentMethod.Wallet);
        paid.PaidAmount.ShouldBe(invoice.TotalAmount);

        var ticket = new Ticket(
            ticketId,
            "T-" + ticketId.ToString("N")[..8],
            "Wallet support",
            "Ticket billed through a wallet.",
            TicketPriority.Normal,
            CustomerId,
            requesterContact: null,
            TenantA,
            DefaultServiceWorkflowFactory.Create(TenantA, Guid.NewGuid));
        await InTenantAsync(TenantA, async () =>
        {
            await GetRequiredService<ITicketRepository>().InsertAsync(ticket, autoSave: true);
            await GetRequiredService<IInvoiceRepository>().InsertAsync(invoice, autoSave: true);
        });

        await HandleAsync(paid);
        await HandleAsync(paid);

        var stored = await LoadAsync(TenantA, ticketId);
        stored.ReadPaymentState().ShouldBe(TicketPaymentStates.Paid);
        stored.ReadInvoiceId().ShouldBe(invoice.Id.ToString("D"));
        Count(stored, TicketEventType.InvoicePaid).ShouldBe(1);
        (await CountStoredEventsAsync(ticketId, TicketEventType.InvoicePaid)).ShouldBe(1);
        (await CountReceiptsAsync(TenantA)).ShouldBe(1);
    }

    [Fact]
    public async Task Host_null_tenant_applies_one_receipt_for_concurrent_delivery_of_the_same_event()
    {
        var ticketId = Guid.NewGuid();
        var reference = HelpDeskTicketInvoiceReference.Format(ticketId);
        var invoice = CreateInvoice(reference, InvoiceSeed.Paid, useExplicitTenant: true);
        var ticket = new Ticket(
            ticketId,
            "T-" + ticketId.ToString("N")[..8],
            "Host support",
            "Host ticket billed through Finance.",
            TicketPriority.Normal,
            CustomerId,
            requesterContact: null,
            tenantId: null,
            workflow: DefaultServiceWorkflowFactory.Create(null, Guid.NewGuid));
        await InTenantAsync(null, async () =>
        {
            await GetRequiredService<ITicketRepository>().InsertAsync(ticket, autoSave: true);
            await GetRequiredService<IInvoiceRepository>().InsertAsync(invoice, autoSave: true);
        });

        var paid = PaidEvent(invoice, reference);
        paid.TenantId = null;
        var first = Task.Run(() => HandleAsync(paid));
        var second = Task.Run(() => HandleAsync(paid));
        await Task.WhenAll(first, second);

        var stored = await LoadAsync(null, ticketId);
        stored.ReadPaymentState().ShouldBe(TicketPaymentStates.Paid);
        Count(stored, TicketEventType.InvoicePaid).ShouldBe(1);
        (await CountReceiptsAsync(null)).ShouldBe(1);
    }

    [Fact]
    public async Task A_non_unique_update_failure_is_not_retried_as_a_concurrency_conflict()
    {
        var ticketId = Guid.NewGuid();
        var reference = HelpDeskTicketInvoiceReference.Format(ticketId);
        var invoice = await SeedAsync(ticketId, reference, InvoiceSeed.Paid);
        var paid = PaidEvent(invoice, reference);
        var fault = GetRequiredService<TicketPaymentSaveFault>();
        fault.FailNextUpdateException();

        await Should.ThrowAsync<DbUpdateException>(() => HandleAsync(paid));
        (await LoadAsync(TenantA, ticketId)).ReadPaymentState().ShouldBeNull();
        (await CountReceiptsAsync(TenantA)).ShouldBe(0);
        fault.UpdateExceptionThrows.ShouldBe(1);
    }

    [Fact]
    public async Task Inbox_applies_a_deferred_refund_when_the_paid_event_arrives_after_the_retry_window()
    {
        var ticketId = Guid.NewGuid();
        var reference = HelpDeskTicketInvoiceReference.Format(ticketId);
        var invoice = await SeedAsync(ticketId, reference, InvoiceSeed.Paid);
        await ClearInboxAsync();
        var refund = RefundEvent(invoice);

        await PublishToInboxAsync(refund);
        (await CountInboxAsync(IncomingEventStatus.Pending)).ShouldBeGreaterThan(0);
        await RunInboxAsync();
        (await LoadAsync(TenantA, ticketId)).ReadPaymentState().ShouldBeNull();
        (await CountReceiptsAsync(TenantA)).ShouldBe(0);
        (await CountInboxAsync(IncomingEventStatus.Pending)).ShouldBe(0);

        await Task.Delay(TimeSpan.FromMilliseconds(400));
        await PublishToInboxAsync(PaidEvent(invoice, reference));
        await RunInboxAsync();

        var stored = await LoadAsync(TenantA, ticketId);
        stored.ReadPaymentState().ShouldBe(TicketPaymentStates.Refunded);
        Count(stored, TicketEventType.InvoicePaid).ShouldBe(1);
        Count(stored, TicketEventType.InvoiceRefunded).ShouldBe(1);
        (await CountReceiptsAsync(TenantA)).ShouldBe(2);
    }

    [Fact]
    public async Task Inbox_applies_a_paid_event_consumed_while_the_feature_was_off()
    {
        var ticketId = Guid.NewGuid();
        var reference = HelpDeskTicketInvoiceReference.Format(ticketId);
        var invoice = await SeedAsync(ticketId, reference, InvoiceSeed.Paid);
        await ClearInboxAsync();
        var paid = PaidEvent(invoice, reference);
        var gate = GetRequiredService<InvoicePaymentFeatureGate>();
        gate.Enabled = false;

        await PublishToInboxAsync(paid);
        await RunInboxAsync();
        var deferred = await LoadAsync(TenantA, ticketId);
        deferred.ReadPaymentState().ShouldBeNull();
        Count(deferred, TicketEventType.InvoicePaid).ShouldBe(0);
        deferred.ReadDeferredPaidEventId().ShouldBe(paid.Id);
        (await CountInboxAsync(IncomingEventStatus.Pending)).ShouldBe(0);

        gate.Enabled = true;
        var stillDeferred = await LoadAsync(TenantA, ticketId);
        stillDeferred.ReadPaymentState().ShouldBeNull();
        stillDeferred.ReadDeferredPaidEventId().ShouldBe(paid.Id);
        (await CountReceiptsAsync(TenantA)).ShouldBe(0);

        await Task.Delay(TimeSpan.FromMilliseconds(400));
        await PublishToInboxAsync(RefundEvent(invoice));
        await RunInboxAsync();

        var stored = await LoadAsync(TenantA, ticketId);
        stored.ReadPaymentState().ShouldBe(TicketPaymentStates.Refunded);
        Count(stored, TicketEventType.InvoicePaid).ShouldBe(1);
        Count(stored, TicketEventType.InvoiceRefunded).ShouldBe(1);
        (await CountReceiptsAsync(TenantA)).ShouldBe(2);
    }

    [Fact]
    public async Task Refund_then_another_refund_then_paid_keeps_both_pending_identities()
    {
        var ticketId = Guid.NewGuid();
        var referenceD = HelpDeskTicketInvoiceReference.Format(ticketId);
        var referenceN = HelpDeskTicketInvoiceReference.Prefix + ticketId.ToString("N");
        HelpDeskTicketInvoiceReference.TryParse(referenceD, out var parsedD).ShouldBeTrue();
        HelpDeskTicketInvoiceReference.TryParse(referenceN, out var parsedN).ShouldBeTrue();
        parsedD.ShouldBe(ticketId);
        parsedN.ShouldBe(ticketId);

        var invoiceA = await SeedAsync(ticketId, referenceD, InvoiceSeed.Paid);
        var invoiceB = CreateInvoice(referenceN, InvoiceSeed.Paid);
        await InTenantAsync(TenantA, () =>
            GetRequiredService<IInvoiceRepository>().InsertAsync(invoiceB, autoSave: true));
        var refundA = RefundEvent(invoiceA);
        var refundB = RefundEvent(invoiceB);

        await HandleAsync(refundA);
        await HandleAsync(refundB);

        var pending = await LoadAsync(TenantA, ticketId);
        pending.ReadPaymentState().ShouldBeNull();
        pending.ReadDeferredRefundEventIds().OrderBy(item => item).ShouldBe(new[] { refundA.Id, refundB.Id }.OrderBy(item => item));
        (await CountReceiptsAsync(TenantA)).ShouldBe(0);

        var paidA = PaidEvent(invoiceA, referenceD);
        await HandleAsync(paidA);

        var stored = await LoadAsync(TenantA, ticketId);
        stored.ReadPaymentState().ShouldBe(TicketPaymentStates.Refunded);
        stored.ReadInvoiceId().ShouldBe(invoiceA.Id.ToString("D"));
        stored.ReadDeferredRefundEventIds().ShouldBe(new[] { refundB.Id });
        Count(stored, TicketEventType.InvoicePaid).ShouldBe(1);
        Count(stored, TicketEventType.InvoiceRefunded).ShouldBe(1);
        EventInvoiceId(stored, TicketEventType.InvoiceRefunded).ShouldBe(invoiceA.Id.ToString("D"));
        (await LoadReceiptEventIdsAsync(TenantA)).OrderBy(item => item).ShouldBe(new[] { paidA.Id, refundA.Id }.OrderBy(item => item));

        await HandleAsync(refundA);
        (await LoadAsync(TenantA, ticketId)).ReadDeferredRefundEventIds().ShouldBe(new[] { refundB.Id });
        (await CountReceiptsAsync(TenantA)).ShouldBe(2);
    }

    [Fact]
    public async Task Paid_b_does_not_receive_a_receipt_when_only_deferred_refund_a_is_applied()
    {
        var ticketId = Guid.NewGuid();
        var referenceD = HelpDeskTicketInvoiceReference.Format(ticketId);
        var referenceN = HelpDeskTicketInvoiceReference.Prefix + ticketId.ToString("N");
        HelpDeskTicketInvoiceReference.TryParse(referenceD, out var parsedD).ShouldBeTrue();
        HelpDeskTicketInvoiceReference.TryParse(referenceN, out var parsedN).ShouldBeTrue();
        parsedD.ShouldBe(ticketId);
        parsedN.ShouldBe(ticketId);

        var invoiceA = await SeedAsync(ticketId, referenceD, InvoiceSeed.Paid);
        var invoiceB = CreateInvoice(referenceN, InvoiceSeed.Paid);
        await InTenantAsync(TenantA, () =>
            GetRequiredService<IInvoiceRepository>().InsertAsync(invoiceB, autoSave: true));
        var gate = GetRequiredService<InvoicePaymentFeatureGate>();
        var paidA = PaidEvent(invoiceA, referenceD);
        var paidB = PaidEvent(invoiceB, referenceN);
        var refundA = RefundEvent(invoiceA);
        try
        {
            await HandleAsync(paidA);
            (await LoadAsync(TenantA, ticketId)).ReadPaymentState().ShouldBe(TicketPaymentStates.Paid);
            (await LoadReceiptEventIdsAsync(TenantA)).ShouldBe(new[] { paidA.Id });

            gate.Enabled = false;
            await HandleAsync(refundA);
            var pending = await LoadAsync(TenantA, ticketId);
            pending.ReadPaymentState().ShouldBe(TicketPaymentStates.Paid);
            pending.ReadDeferredRefundEventIds().ShouldBe(new[] { refundA.Id });
            (await LoadReceiptEventIdsAsync(TenantA)).ShouldBe(new[] { paidA.Id });

            gate.Enabled = true;
            await HandleAsync(paidB);

            var stored = await LoadAsync(TenantA, ticketId);
            stored.ReadPaymentState().ShouldBe(TicketPaymentStates.Refunded);
            stored.ReadInvoiceId().ShouldBe(invoiceA.Id.ToString("D"));
            stored.ReadDeferredRefundEventIds().ShouldBeEmpty();
            Count(stored, TicketEventType.InvoicePaid).ShouldBe(1);
            Count(stored, TicketEventType.InvoiceRefunded).ShouldBe(1);
            EventInvoiceId(stored, TicketEventType.InvoiceRefunded).ShouldBe(invoiceA.Id.ToString("D"));
            (await LoadReceiptEventIdsAsync(TenantA)).OrderBy(item => item)
                .ShouldBe(new[] { paidA.Id, refundA.Id }.OrderBy(item => item));

            var samePayment = PaidEvent(invoiceA, referenceD);
            await HandleAsync(samePayment);
            (await LoadReceiptEventIdsAsync(TenantA)).OrderBy(item => item)
                .ShouldBe(new[] { paidA.Id, refundA.Id, samePayment.Id }.OrderBy(item => item));
            Count((await LoadAsync(TenantA, ticketId)), TicketEventType.InvoicePaid).ShouldBe(1);
        }
        finally
        {
            gate.Enabled = true;
        }
    }

    [Fact]
    public async Task A_different_enabled_payment_does_not_receipt_or_clear_a_deferred_paid_event()
    {
        var ticketId = Guid.NewGuid();
        var referenceD = HelpDeskTicketInvoiceReference.Format(ticketId);
        var referenceN = HelpDeskTicketInvoiceReference.Prefix + ticketId.ToString("N");
        var invoiceA = await SeedAsync(ticketId, referenceD, InvoiceSeed.Paid);
        var invoiceB = CreateInvoice(referenceN, InvoiceSeed.Paid);
        await InTenantAsync(TenantA, () =>
            GetRequiredService<IInvoiceRepository>().InsertAsync(invoiceB, autoSave: true));
        var gate = GetRequiredService<InvoicePaymentFeatureGate>();
        var paidA = PaidEvent(invoiceA, referenceD);
        var paidB = PaidEvent(invoiceB, referenceN);
        gate.Enabled = false;
        try
        {
            await HandleAsync(paidA);
            (await LoadAsync(TenantA, ticketId)).ReadDeferredPaidEventId().ShouldBe(paidA.Id);
            (await CountReceiptsAsync(TenantA)).ShouldBe(0);

            gate.Enabled = true;
            await HandleAsync(paidB);

            var stored = await LoadAsync(TenantA, ticketId);
            stored.ReadPaymentState().ShouldBe(TicketPaymentStates.Paid);
            stored.ReadInvoiceId().ShouldBe(invoiceB.Id.ToString("D"));
            stored.ReadDeferredPaidEventId().ShouldBe(paidA.Id);
            (await LoadReceiptEventIdsAsync(TenantA)).ShouldBe(new[] { paidB.Id });

            await HandleAsync(paidA);
            (await LoadAsync(TenantA, ticketId)).ReadDeferredPaidEventId().ShouldBe(paidA.Id);
            (await CountReceiptsAsync(TenantA)).ShouldBe(1);
        }
        finally
        {
            gate.Enabled = true;
        }
    }

    [Fact]
    public async Task A_later_event_for_the_same_invoice_receipts_the_correlated_deferred_payment()
    {
        var ticketId = Guid.NewGuid();
        var reference = HelpDeskTicketInvoiceReference.Format(ticketId);
        var invoice = await SeedAsync(ticketId, reference, InvoiceSeed.Paid);
        var gate = GetRequiredService<InvoicePaymentFeatureGate>();
        var deferred = PaidEvent(invoice, reference);
        var enabled = PaidEvent(invoice, reference);
        gate.Enabled = false;
        try
        {
            await HandleAsync(deferred);
            gate.Enabled = true;
            await HandleAsync(enabled);

            var stored = await LoadAsync(TenantA, ticketId);
            stored.ReadPaymentState().ShouldBe(TicketPaymentStates.Paid);
            stored.ReadDeferredPaidEventId().ShouldBeNull();
            Count(stored, TicketEventType.InvoicePaid).ShouldBe(1);
            (await LoadReceiptEventIdsAsync(TenantA)).OrderBy(item => item)
                .ShouldBe(new[] { deferred.Id, enabled.Id }.OrderBy(item => item));
        }
        finally
        {
            gate.Enabled = true;
        }
    }

    [Theory]
    [InlineData(2601)]
    [InlineData(2627)]
    public async Task Sql_unique_numbers_on_an_inner_exception_retry_the_same_event(int sqlNumber)
    {
        var ticketId = Guid.NewGuid();
        var reference = HelpDeskTicketInvoiceReference.Format(ticketId);
        var invoice = await SeedAsync(ticketId, reference, InvoiceSeed.Paid);
        var paid = PaidEvent(invoice, reference);
        var fault = GetRequiredService<TicketPaymentSaveFault>();
        fault.NextUpdateException = new DbUpdateException("update failed", new SqlNumberException(sqlNumber));
        fault.FailNextUpdateException();

        await HandleAsync(paid);

        (await LoadAsync(TenantA, ticketId)).ReadPaymentState().ShouldBe(TicketPaymentStates.Paid);
        (await LoadReceiptEventIdsAsync(TenantA)).ShouldBe(new[] { paid.Id });
        fault.UpdateExceptionThrows.ShouldBe(1);
        fault.NextUpdateException.ShouldBeNull();
    }

    [Fact]
    public async Task English_duplicate_key_text_without_a_sql_number_is_not_a_commit_conflict()
    {
        var ticketId = Guid.NewGuid();
        var reference = HelpDeskTicketInvoiceReference.Format(ticketId);
        var invoice = await SeedAsync(ticketId, reference, InvoiceSeed.Paid);
        var paid = PaidEvent(invoice, reference);
        var fault = GetRequiredService<TicketPaymentSaveFault>();
        fault.NextUpdateException = new DbUpdateException("Cannot insert duplicate key row in object 'FinanceEventReceipts'.");
        fault.FailNextUpdateException();

        await Should.ThrowAsync<DbUpdateException>(() => HandleAsync(paid));
        (await LoadAsync(TenantA, ticketId)).ReadPaymentState().ShouldBeNull();
        (await CountReceiptsAsync(TenantA)).ShouldBe(0);
        fault.UpdateExceptionThrows.ShouldBe(1);
    }

    private async Task<Invoice> SeedAsync(Guid ticketId, string reference, InvoiceSeed seed)
    {
        var ticket = new Ticket(
            ticketId,
            "T-" + ticketId.ToString("N")[..8],
            "Paid support",
            "Ticket billed through Finance.",
            TicketPriority.Normal,
            CustomerId,
            requesterContact: null,
            TenantA,
            DefaultServiceWorkflowFactory.Create(TenantA, Guid.NewGuid));
        var invoice = CreateInvoice(reference, seed);

        await InTenantAsync(TenantA, async () =>
        {
            await GetRequiredService<ITicketRepository>().InsertAsync(ticket, autoSave: true);
            await GetRequiredService<IInvoiceRepository>().InsertAsync(invoice, autoSave: true);
        });

        return invoice;
    }

    private async Task HandleAsync<TEvent>(TEvent eventData)
        where TEvent : class
    {
        var handler = new HelpDeskTicketInvoicePaymentHandler(
            GetRequiredService<ITicketRepository>(),
            GetRequiredService<IRepository<TicketFinanceEventReceipt, Guid>>(),
            GetRequiredService<IInvoiceIntegrationService>(),
            GetRequiredService<ICurrentTenant>(),
            GetRequiredService<IFeatureChecker>(),
            GetRequiredService<IUnitOfWorkManager>(),
            GetRequiredService<IGuidGenerator>(),
            NullLogger<HelpDeskTicketInvoicePaymentHandler>.Instance);

        await InUnitOfWorkAsync(() => eventData switch
        {
            InvoicePaidEto paid => handler.HandleEventAsync(paid),
            PaymentCompletedEto completed => handler.HandleEventAsync(completed),
            PaymentRefundedEto refunded => handler.HandleEventAsync(refunded),
            _ => throw new InvalidOperationException("Unsupported event.")
        });
    }

    private async Task<Ticket> LoadAsync(Guid? tenantId, Guid ticketId)
    {
        Ticket? ticket = null;
        await InTenantAsync(tenantId, async () =>
        {
            ticket = await GetRequiredService<ITicketRepository>().FindAsync(ticketId, includeDetails: true);
        });
        ticket.ShouldNotBeNull();
        return ticket!;
    }

    private async Task<int> CountStoredEventsAsync(Guid ticketId, TicketEventType eventType, Guid? tenantId = null)
    {
        tenantId ??= TenantA;
        var count = 0;
        await InTenantAsync(tenantId, async () =>
        {
            var provider = GetRequiredService<IDbContextProvider<ITicketingDbContext>>();
            var context = await provider.GetDbContextAsync();
            count = await context.TicketEvents.CountAsync(item =>
                item.TicketId == ticketId && item.EventType == eventType);
        });
        return count;
    }

    private async Task<List<Guid>> LoadReceiptEventIdsAsync(Guid? tenantId)
    {
        var ids = new List<Guid>();
        await InTenantAsync(tenantId, async () =>
        {
            var provider = GetRequiredService<IDbContextProvider<ITicketingDbContext>>();
            var context = await provider.GetDbContextAsync();
            ids = await context.TicketFinanceEventReceipts.Select(item => item.EventId).ToListAsync();
        });
        return ids;
    }

    private static string? EventInvoiceId(Ticket ticket, TicketEventType eventType)
    {
        var value = ticket.Events.Single(item => item.EventType == eventType)
            .ExtraProperties[TicketEventExtraPropertyKeys.InvoiceId];
        return value switch
        {
            string text => text,
            JsonElement element when element.ValueKind == JsonValueKind.String => element.GetString(),
            JsonElement element => element.ToString(),
            _ => Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture)
        };
    }

    private async Task<int> CountReceiptsAsync(Guid? tenantId)
    {
        var count = 0;
        await InTenantAsync(tenantId, async () =>
        {
            var provider = GetRequiredService<IDbContextProvider<ITicketingDbContext>>();
            var context = await provider.GetDbContextAsync();
            count = await context.TicketFinanceEventReceipts.CountAsync();
        });
        return count;
    }

    private async Task PublishToInboxAsync<TEvent>(TEvent eventData)
        where TEvent : class
    {
        var bus = GetRequiredService<IDistributedEventBus>();
        using var unitOfWork = GetRequiredService<IUnitOfWorkManager>().Begin(requiresNew: true, isTransactional: true);
        await bus.PublishAsync(eventData, onUnitOfWorkComplete: false, useOutbox: false);
        await unitOfWork.CompleteAsync();
    }

    private async Task RunInboxAsync()
    {
        var processor = ActivatorUtilities.CreateInstance<HelpDeskPaymentInboxProcessor>(ServiceProvider);
        await processor.RunOnceAsync();
    }

    private async Task ClearInboxAsync()
    {
        await InUnitOfWorkAsync(async () =>
        {
            var context = await GetRequiredService<IDbContextProvider<HelpDeskPaymentInboxDbContext>>().GetDbContextAsync();
            context.IncomingEvents.RemoveRange(context.IncomingEvents);
            await context.SaveChangesAsync();
        });
    }

    private async Task<int> CountInboxAsync(IncomingEventStatus status)
    {
        var count = 0;
        await InUnitOfWorkAsync(async () =>
        {
            var context = await GetRequiredService<IDbContextProvider<HelpDeskPaymentInboxDbContext>>().GetDbContextAsync();
            count = await context.IncomingEvents.CountAsync(item => item.Status == status);
        });
        return count;
    }

    private async Task InTenantAsync(Guid? tenantId, Func<Task> action)
    {
        using (GetRequiredService<ICurrentTenant>().Change(tenantId))
        {
            await InUnitOfWorkAsync(action);
        }
    }

    private async Task InUnitOfWorkAsync(Func<Task> action)
    {
        using var unitOfWork = GetRequiredService<IUnitOfWorkManager>().Begin(requiresNew: true);
        await action();
        await unitOfWork.CompleteAsync();
    }

    private static InvoicePaidEto PaidEvent(Invoice invoice, string reference) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = TenantA,
        OccurredAt = OccurredAt,
        InvoiceId = invoice.Id,
        PaymentRequestId = invoice.PaymentRequestId,
        PaidAmount = invoice.TotalAmount,
        CurrencyCode = invoice.CurrencyCode,
        ExternalReference = reference
    };

    private static PaymentRefundedEto RefundEvent(Invoice invoice, decimal? refundedAmount = null) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = TenantA,
        OccurredAt = OccurredAt,
        PaymentRequestId = invoice.PaymentRequestId ?? Guid.NewGuid(),
        Amount = invoice.TotalAmount,
        RefundedAmount = refundedAmount ?? invoice.TotalAmount,
        CurrencyCode = invoice.CurrencyCode,
        ProviderKey = "Virtual",
        LinkedEntityType = "Invoice",
        LinkedEntityId = invoice.Id
    };

    private static Invoice CreateInvoice(
        string reference,
        InvoiceSeed seed,
        decimal unitPrice = 100_000m,
        Guid? tenantId = null,
        bool useExplicitTenant = false)
    {
        var tenant = useExplicitTenant ? tenantId : TenantA;
        var id = Guid.NewGuid();
        var invoice = new Invoice(
            id,
            tenant,
            "INV-" + id.ToString("N")[..8],
            CustomerId,
            "IRR",
            "Ticket fee",
            dueDate: null,
            notes: null,
            externalReference: reference);
        invoice.ReplaceLines(
        [
            new InvoiceLineItem(Guid.NewGuid(), id, "Ticket fee", 1m, unitPrice, 0m, null, null, 0)
        ], vatEnabled: false, vatPercent: 0m);
        invoice.Issue(Guid.NewGuid(), OccurredAt, vatEnabled: false, vatPercent: 0m);

        if (seed == InvoiceSeed.Pending)
        {
            return invoice;
        }

        var paymentRequestId = Guid.NewGuid();
        if (seed == InvoiceSeed.PartiallyPaid)
        {
            invoice.MarkPartiallyPaid(paymentRequestId, invoice.TotalAmount / 2m, OccurredAt, Guid.NewGuid());
            return invoice;
        }

        invoice.BeginGatewayPayment(Guid.NewGuid(), paymentRequestId, "Virtual", "pay-" + id.ToString("N"), OccurredAt);
        invoice.CompleteGatewayPayment(
            paymentRequestId,
            invoice.TotalAmount,
            invoice.CurrencyCode,
            OccurredAt,
            Guid.NewGuid());
        return invoice;
    }

    private static int Count(Ticket ticket, TicketEventType eventType) =>
        ticket.Events.Count(item => item.EventType == eventType);

    private enum InvoiceSeed
    {
        Pending,
        PartiallyPaid,
        Paid
    }
}

public sealed class InvoicePaymentFeatureGate
{
    public bool Enabled { get; set; } = true;
}

public sealed class TicketPaymentSaveFault : SaveChangesInterceptor, IDbTransactionInterceptor
{
    private int _saveFailures;
    private int _commitFailures;
    private int _updateFailures;

    public int UpdateExceptionThrows { get; private set; }

    public Exception? NextUpdateException { get; set; }

    public void FailNextSave() => Interlocked.Exchange(ref _saveFailures, 1);

    public void FailNextCommit() => Interlocked.Exchange(ref _commitFailures, 1);

    public void FailNextUpdateException()
    {
        UpdateExceptionThrows = 0;
        Interlocked.Exchange(ref _updateFailures, 1);
    }

    public override InterceptionResult<int> SavingChanges(
        DbContextEventData eventData,
        InterceptionResult<int> result)
    {
        ThrowIfSaveRequested();
        return base.SavingChanges(eventData, result);
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        ThrowIfSaveRequested();
        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    public InterceptionResult TransactionCommitting(
        DbTransaction transaction,
        TransactionEventData eventData,
        InterceptionResult result)
    {
        ThrowIfCommitRequested();
        return result;
    }

    public ValueTask<InterceptionResult> TransactionCommittingAsync(
        DbTransaction transaction,
        TransactionEventData eventData,
        InterceptionResult result,
        CancellationToken cancellationToken = default)
    {
        ThrowIfCommitRequested();
        return ValueTask.FromResult(result);
    }

    private void ThrowIfSaveRequested()
    {
        if (Interlocked.Exchange(ref _updateFailures, 0) > 0)
        {
            UpdateExceptionThrows++;
            var error = NextUpdateException ?? new DbUpdateException("required value missing");
            NextUpdateException = null;
            throw error;
        }

        if (Interlocked.Exchange(ref _saveFailures, 0) > 0)
        {
            throw new IOException("simulated crash before the payment save.");
        }
    }

    private void ThrowIfCommitRequested()
    {
        if (Interlocked.Exchange(ref _commitFailures, 0) > 0)
        {
            throw new IOException("simulated commit failure.");
        }
    }
}

[DependsOn(
    typeof(AbpAutofacModule),
    typeof(AbpTestBaseModule),
    typeof(HelpDeskTicketingEntityFrameworkCoreModule),
    typeof(SufiFinanceInvoicingEntityFrameworkCoreModule),
    typeof(SufiFinanceInvoicingApplicationContractsModule),
    typeof(AbpEntityFrameworkCoreSqliteModule))]
public class HelpDeskTicketInvoicePaymentSqliteModule : AbpModule
{
    private const string SharedMemoryName = "helpdesk-invoice-583";

    private readonly SqliteConnection _keepAlive;
    private readonly TicketPaymentSaveFault _fault = new();

    public HelpDeskTicketInvoicePaymentSqliteModule()
    {
        _keepAlive = new SqliteConnection(ConnectionString());
        _keepAlive.Open();
    }

    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        var gate = new InvoicePaymentFeatureGate();
        var features = Substitute.For<IFeatureChecker>();
        features.IsEnabledAsync(HelpDeskFeatures.Names.TicketingInvoicePayment)
            .Returns(_ => gate.Enabled);
        context.Services.AddSingleton(gate);
        context.Services.AddSingleton(_fault);
        context.Services.Replace(ServiceDescriptor.Singleton(features));

        var lockHandle = Substitute.For<IAbpDistributedLockHandle>();
        var distributedLock = Substitute.For<IAbpDistributedLock>();
        distributedLock
            .TryAcquireAsync(Arg.Any<string>(), Arg.Any<TimeSpan>(), Arg.Any<CancellationToken>())
            .Returns(lockHandle);
        context.Services.Replace(ServiceDescriptor.Singleton(distributedLock));

        var settings = Substitute.For<ISettingProvider>();
        settings.GetOrNullAsync(SufiFinanceSettings.VatEnabled).Returns("false");
        settings.GetOrNullAsync(SufiFinanceSettings.VatPercent).Returns("0");
        context.Services.Replace(ServiceDescriptor.Singleton(settings));

        var definitions = Substitute.For<ISettingDefinitionManager>();
        definitions.GetAsync(SufiFinanceSettings.VatPercent)
            .Returns(new SettingDefinition(SufiFinanceSettings.VatPercent, "0"));
        context.Services.Replace(ServiceDescriptor.Singleton(definitions));
        context.Services.AddSingleton<ILogger<InvoiceVatSettingsReader>>(NullLogger<InvoiceVatSettingsReader>.Instance);
        context.Services.AddTransient<InvoiceVatSettingsReader>();
        context.Services.AddTransient<IInvoiceIntegrationService, InvoiceIntegrationService>();
        context.Services.AddTransient<HelpDeskTicketInvoicePaymentHandler>();
        context.Services.AddAbpDbContext<HelpDeskPaymentInboxDbContext>();

        Configure<AbpDistributedEventBusOptions>(options =>
        {
            options.Handlers.Add<HelpDeskTicketInvoicePaymentHandler>();
            options.Inboxes.Configure(inbox => inbox.UseDbContext<HelpDeskPaymentInboxDbContext>());
        });
        Configure<AbpEventBusBoxesOptions>(options =>
        {
            options.PeriodTimeSpan = TimeSpan.FromHours(1);
        });

        Configure<AbpUnitOfWorkDefaultOptions>(options =>
        {
            options.TransactionBehavior = UnitOfWorkTransactionBehavior.Enabled;
        });

        var connectionString = ConnectionString();
        Configure<AbpDbConnectionOptions>(options =>
        {
            options.ConnectionStrings.Default = connectionString;
            options.ConnectionStrings[SufiWorksDbProperties.ConnectionStringName] = connectionString;
            options.ConnectionStrings[HelpDeskTicketingDbProperties.ConnectionStringName] = connectionString;
            options.ConnectionStrings[SufiFinanceDbProperties.ConnectionStringName] = connectionString;
            options.ConnectionStrings[SufiFinanceInvoicingDbProperties.ConnectionStringName] = connectionString;
        });
        Configure<AbpDbContextOptions>(options =>
            options.Configure(configuration =>
                configuration.DbContextOptions.UseSqlite(connectionString).AddInterceptors(_fault)));
    }

    private static string ConnectionString() =>
        new SqliteConnectionStringBuilder
        {
            DataSource = SharedMemoryName,
            Mode = SqliteOpenMode.Memory,
            Cache = SqliteCacheMode.Shared,
            DefaultTimeout = 5
        }.ToString();

    public override void OnApplicationInitialization(ApplicationInitializationContext context)
    {
        SqliteSchema.Create(context.ServiceProvider.GetRequiredService<TicketingDbContext>());
        SqliteSchema.Create(context.ServiceProvider.GetRequiredService<SufiFinanceInvoicingDbContext>());
        SqliteSchema.Create(context.ServiceProvider.GetRequiredService<HelpDeskPaymentInboxDbContext>());
    }

    public override void OnApplicationShutdown(ApplicationShutdownContext context) => _keepAlive.Dispose();

    private static class SqliteSchema
    {
        public static void Create(DbContext context)
        {
            var script = context.Database.GenerateCreateScript()
                .Replace("[", "\"", StringComparison.Ordinal)
                .Replace("]", "\"", StringComparison.Ordinal);
            var connection = context.Database.GetDbConnection();
            if (connection.State != System.Data.ConnectionState.Open)
            {
                connection.Open();
            }

            foreach (var statement in Split(script))
            {
                using var command = connection.CreateCommand();
                command.CommandText = statement;
                command.ExecuteNonQuery();
            }
        }

        private static IEnumerable<string> Split(string script)
        {
            var builder = new StringBuilder();
            foreach (var line in script.Split('\n'))
            {
                builder.AppendLine(line);
                if (line.TrimEnd().EndsWith(';'))
                {
                    yield return builder.ToString();
                    builder.Clear();
                }
            }

            if (builder.Length > 0)
            {
                yield return builder.ToString();
            }
        }
    }
}

internal sealed class SqlNumberException : Exception
{
    public SqlNumberException(int number)
        : base("provider error")
    {
        Number = number;
    }

    public int Number { get; }
}

public class HelpDeskPaymentInboxDbContext : AbpDbContext<HelpDeskPaymentInboxDbContext>, IHasEventInbox
{
    public DbSet<IncomingEventRecord> IncomingEvents { get; set; } = null!;

    public HelpDeskPaymentInboxDbContext(DbContextOptions<HelpDeskPaymentInboxDbContext> options)
        : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.ConfigureEventInbox();
    }
}

/// <summary>
/// Drives the real inbox store and <c>ProcessFromInboxAsync</c>.
/// <see cref="InboxProcessor"/> wraps those calls in one transaction. On shared-cache SQLite that
/// lock collides with the ticketing transaction, so this runner commits the handler first and then
/// marks the inbox row. SQL Server does not need that split; the handler transaction is the same one.
/// </summary>
public class HelpDeskPaymentInboxProcessor : InboxProcessor
{
    public HelpDeskPaymentInboxProcessor(
        IServiceProvider serviceProvider,
        AbpAsyncTimer timer,
        IDistributedEventBus distributedEventBus,
        IAbpDistributedLock distributedLock,
        IUnitOfWorkManager unitOfWorkManager,
        IClock clock,
        IOptions<AbpEventBusBoxesOptions> eventBusBoxesOptions)
        : base(serviceProvider, timer, distributedEventBus, distributedLock, unitOfWorkManager, clock, eventBusBoxesOptions)
    {
    }

    public async Task RunOnceAsync()
    {
        var options = ServiceProvider.GetRequiredService<IOptions<AbpDistributedEventBusOptions>>().Value;
        var inboxConfig = options.Inboxes.Values.Single();
        var inbox = (IEventInbox)ServiceProvider.GetRequiredService(inboxConfig.ImplementationType);
        var waiting = await inbox.GetWaitingEventsAsync(100);
        foreach (var incoming in waiting)
        {
            using var unitOfWork = UnitOfWorkManager.Begin(requiresNew: true, isTransactional: false);
            await DistributedEventBus.AsSupportsEventBoxes().ProcessFromInboxAsync(incoming, inboxConfig);
            await inbox.MarkAsProcessedAsync(incoming.Id);
            await unitOfWork.CompleteAsync();
        }
    }
}
