using System.Text.Json;
using Microsoft.Extensions.Localization;
using NSubstitute;
using Shouldly;
using SufiChain.SufiPlatform.Identity;
using SufiChain.SufiPlatform.SufiForms.Data;
using SufiChain.SufiPlatform.SufiForms.Enums;
using SufiChain.SufiPlatform.SufiForms.Features;
using SufiChain.SufiPlatform.SufiForms.Forms;
using SufiChain.SufiPlatform.SufiForms.Localization;
using SufiChain.SufiPlatform.SufiForms.Records;
using SufiChain.SufiPlatform.SufiForms.Records.Dtos;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Services;
using Volo.Abp.Features;
using Volo.Abp.Guids;
using Volo.Abp.MultiTenancy;
using Xunit;

namespace SufiChain.SufiPlatform.SufiForms.Data;

public class SupportDeskLookupFixtureTests
{
    [Fact]
    public async Task Seeded_record_is_visible_to_the_organization_unit_lookup_query()
    {
        var fixture = new Fixture(formsEnabled: true);
        var tenantId = Guid.Parse("11111111-1111-1111-1111-111111111111");

        await fixture.Seed.SeedAsync(new DataSeedContext(null));
        await fixture.Seed.SeedAsync(new DataSeedContext(tenantId));
        await fixture.Seed.SeedAsync(new DataSeedContext(tenantId));

        fixture.UnitsFor(null).Count.ShouldBe(1);
        fixture.UnitsFor(tenantId).Count.ShouldBe(1);
        fixture.UnitsFor(null)[0].Id.ShouldNotBe(fixture.UnitsFor(tenantId)[0].Id);
        fixture.UnitsFor(null)[0].TenantId.ShouldBeNull();
        fixture.UnitsFor(tenantId)[0].TenantId.ShouldBe(tenantId);
        fixture.UnitsFor(null)[0].DisplayName.ShouldBe(SupportDeskLookupFixtureDataSeedContributor.OrganizationUnitDisplayName);
        fixture.Connections.ShouldBe(new[] { "HostDb", "TenantDb:" + tenantId.ToString("N") }, ignoreOrder: true);

        var host = await fixture.LookupAsync(null);
        var tenant = await fixture.LookupAsync(tenantId);
        host.DisplayName.ShouldBe(SupportDeskLookupFixtureDataSeedContributor.OrganizationUnitDisplayName);
        tenant.DisplayName.ShouldBe(SupportDeskLookupFixtureDataSeedContributor.OrganizationUnitDisplayName);
        host.Id.ShouldBe(fixture.UnitsFor(null)[0].Id);
        tenant.Id.ShouldBe(fixture.UnitsFor(tenantId)[0].Id);
        host.Id.ShouldNotBe(tenant.Id);
    }

    [Fact]
    public async Task Seed_does_nothing_when_forms_are_off()
    {
        var fixture = new Fixture(formsEnabled: false);

        await fixture.Seed.SeedAsync(new DataSeedContext(null));

        fixture.UnitsFor(null).ShouldBeEmpty();
        fixture.Connections.ShouldBeEmpty();
    }

    private sealed class Fixture
    {
        private readonly Dictionary<string, List<OrganizationUnit>> _units = new(StringComparer.Ordinal);
        private readonly Dictionary<string, List<FormDefinition>> _forms = new(StringComparer.Ordinal);
        private readonly Dictionary<string, List<FormRecord>> _records = new(StringComparer.Ordinal);
        private readonly ICurrentTenant _current;
        private readonly HashSet<string> _connections = new(StringComparer.Ordinal);

        public Fixture(bool formsEnabled)
        {
            _current = new CurrentTenant(AsyncLocalCurrentTenantAccessor.Instance);
            var units = Substitute.For<IOrganizationUnitRepository>();
            var definitions = Substitute.For<IFormDefinitionRepository>();
            var records = Substitute.For<IFormRecordRepository>();
            var features = Substitute.For<IFeatureChecker>();
            features.IsEnabledAsync(SufiFormsFeatures.Enable).Returns(formsEnabled);
            var guids = Substitute.For<IGuidGenerator>();
            guids.Create().Returns(_ => Guid.NewGuid());

            units.GetAsync(Arg.Any<string>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
                .Returns(call => Units().FirstOrDefault(unit => unit.DisplayName == call.Arg<string>()));
            units.GetChildrenAsync(Arg.Any<Guid?>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
                .Returns(new List<OrganizationUnit>());
            units.GetListAsync(Arg.Any<IEnumerable<Guid>>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
                .Returns(call =>
                {
                    var ids = call.Arg<IEnumerable<Guid>>().ToHashSet();
                    return Units().Where(unit => ids.Contains(unit.Id)).ToList();
                });
            units.InsertAsync(Arg.Any<OrganizationUnit>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
                .Returns(call =>
                {
                    var unit = call.Arg<OrganizationUnit>();
                    RememberConnection();
                    Units().Add(unit);
                    return unit;
                });

            definitions.FindByKeyAsync(Arg.Any<string>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
                .Returns(call => Forms().FirstOrDefault(form => form.Key == call.Arg<string>()));
            definitions.KeyExistsAsync(Arg.Any<string>(), Arg.Any<Guid?>(), Arg.Any<CancellationToken>())
                .Returns(call => Forms().Any(form => form.Key == call.Arg<string>()));
            definitions.InsertAsync(Arg.Any<FormDefinition>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
                .Returns(call =>
                {
                    var form = call.Arg<FormDefinition>();
                    Forms().Add(form);
                    return form;
                });

            records.GetByExternalReferenceAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>())
                .Returns(call => Records()
                    .Where(record => record.FormKey == call.ArgAt<string>(0)
                        && record.ExternalReference == call.ArgAt<string>(1))
                    .ToList());
            records.InsertAsync(Arg.Any<FormRecord>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
                .Returns(call =>
                {
                    var record = call.Arg<FormRecord>();
                    Records().Add(record);
                    return record;
                });

            var unitManager = new OrganizationUnitManager(units, Substitute.For<IIdentityRoleRepository>());
            var formManager = new FormDefinitionManager(definitions);
            var recordManager = new FormRecordManager();
            Attach(unitManager, guids);
            Attach(formManager, guids);
            Attach(recordManager, guids);

            Seed = new SupportDeskLookupFixtureDataSeedContributor(
                units,
                unitManager,
                definitions,
                formManager,
                records,
                recordManager,
                features,
                _current,
                guids);
            Display = new FormRecordOrganizationUnitDisplay(units, Localizer());
        }

        public SupportDeskLookupFixtureDataSeedContributor Seed { get; }

        public FormRecordOrganizationUnitDisplay Display { get; }

        public IReadOnlyCollection<string> Connections => _connections;

        public List<OrganizationUnit> UnitsFor(Guid? tenantId)
        {
            using (_current.Change(tenantId))
            {
                return Units().ToList();
            }
        }

        public async Task<FormRecordLookupDisplayValueDto> LookupAsync(Guid? tenantId)
        {
            using (_current.Change(tenantId))
            {
                var definition = Forms().Single();
                var record = Records().Single();
                var dto = new FormRecordDto
                {
                    FormKey = record.FormKey,
                    Values = JsonSerializer.Deserialize<Dictionary<string, object?>>(record.ValuesJson) ?? new()
                };
                await Display.ApplyAsync(definition, [dto]);
                definition.FindField(SupportDeskLookupFixtureDataSeedContributor.FieldName)!
                    .FieldType.ShouldBe(FormFieldType.OrganizationUnitLookup);
                return dto.LookupDisplayValues[SupportDeskLookupFixtureDataSeedContributor.FieldName].Single();
            }
        }

        private void Attach(DomainService service, IGuidGenerator guids)
        {
            var lazy = Substitute.For<IAbpLazyServiceProvider>();
            lazy.LazyGetRequiredService<IGuidGenerator>().Returns(guids);
            lazy.LazyGetService(Arg.Any<IGuidGenerator>()).Returns(guids);
            lazy.LazyGetRequiredService<ICurrentTenant>().Returns(_current);
            service.LazyServiceProvider = lazy;
        }

        private void RememberConnection() =>
            _connections.Add(_current.Id == null ? "HostDb" : "TenantDb:" + _current.Id.Value.ToString("N"));

        private List<OrganizationUnit> Units() => Bucket(_units);

        private List<FormDefinition> Forms() => Bucket(_forms);

        private List<FormRecord> Records() => Bucket(_records);

        private List<T> Bucket<T>(Dictionary<string, List<T>> store)
        {
            var key = _current.Id?.ToString("N") ?? "host";
            if (!store.TryGetValue(key, out var bucket))
            {
                bucket = [];
                store[key] = bucket;
            }

            return bucket;
        }

        private static IStringLocalizer<SufiFormsResource> Localizer()
        {
            var localizer = Substitute.For<IStringLocalizer<SufiFormsResource>>();
            localizer[Arg.Any<string>()].Returns(call => new LocalizedString(call.Arg<string>(), call.Arg<string>()));
            return localizer;
        }
    }
}
