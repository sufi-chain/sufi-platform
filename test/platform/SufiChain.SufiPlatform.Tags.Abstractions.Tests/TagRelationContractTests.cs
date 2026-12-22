using Shouldly;
using SufiChain.SufiPlatform.Tags.Relations;
using Xunit;

namespace SufiChain.SufiPlatform.Tags.Abstractions.Tests;

public class TagRelationContractTests
{
    [Theory]
    [InlineData("helpdesk.article", true)]
    [InlineData("helpdesk-ticket", true)]
    [InlineData("a1", true)]
    [InlineData("Helpdesk.article", false)]
    [InlineData("helpdesk..article", false)]
    [InlineData("helpdesk.", false)]
    [InlineData(".helpdesk", false)]
    [InlineData("1article", false)]
    [InlineData("", false)]
    public void Entity_type_keys_must_be_canonical(string value, bool expected)
    {
        TagEntityReference.IsValidEntityType(value).ShouldBe(expected);
    }

    [Fact]
    public void Entity_reference_rejects_an_empty_id()
    {
        Should.Throw<ArgumentException>(() => new TagEntityReference("helpdesk.article", Guid.Empty));
    }

    [Fact]
    public void Vocabulary_rejects_asymmetric_or_cyclic_mismatches()
    {
        Should.Throw<ArgumentException>(() =>
            new TagRelationVocabularyEntry("related-item", "helpdesk.article", "helpdesk.ticket", isSymmetric: true));
        Should.Throw<ArgumentException>(() =>
            new TagRelationVocabularyEntry("supersedes", "helpdesk.article", "helpdesk.article", isSymmetric: true, requiresAcyclicGraph: true));
        Should.Throw<ArgumentException>(() =>
            new TagRelationVocabularyEntry("Related", "helpdesk.article", "helpdesk.article"));
    }

    [Fact]
    public void Vocabulary_accepts_the_helpdesk_relation_shapes()
    {
        var directed = new TagRelationVocabularyEntry("documents-resolution-for", "helpdesk.article", "helpdesk.ticket");
        var symmetric = new TagRelationVocabularyEntry("related-article", "helpdesk.article", "helpdesk.article", isSymmetric: true);
        var acyclic = new TagRelationVocabularyEntry("supersedes-article", "helpdesk.article", "helpdesk.article", requiresAcyclicGraph: true);

        directed.IsSymmetric.ShouldBeFalse();
        symmetric.IsSymmetric.ShouldBeTrue();
        acyclic.RequiresAcyclicGraph.ShouldBeTrue();
    }

    [Fact]
    public void Mutation_request_requires_create_version_zero_and_an_ordered_utc_interval()
    {
        var scope = new TagEntityReference("helpdesk.project", Guid.NewGuid());
        var source = new TagEntityReference("helpdesk.article", Guid.NewGuid());
        var target = new TagEntityReference("helpdesk.ticket", Guid.NewGuid());
        var from = new DateTime(2026, 12, 22, 8, 0, 0, DateTimeKind.Utc);
        var to = from.AddHours(1);

        var created = new TagRelationMutationRequest(
            Guid.NewGuid(), Guid.NewGuid(), 0, TagRelationMutationKind.Create,
            scope, source, target, from, to, Guid.NewGuid(), Guid.NewGuid(), "  accepted  ");
        created.Reason.ShouldBe("accepted");
        created.ExpectedVersion.ShouldBe(0);

        Should.Throw<ArgumentException>(() => new TagRelationMutationRequest(
            Guid.NewGuid(), Guid.NewGuid(), 1, TagRelationMutationKind.Create,
            scope, source, target, from, to, Guid.NewGuid(), Guid.NewGuid(), "accepted"));
        Should.Throw<ArgumentException>(() => new TagRelationMutationRequest(
            Guid.NewGuid(), Guid.NewGuid(), 0, TagRelationMutationKind.Revise,
            scope, source, target, from, to, Guid.NewGuid(), Guid.NewGuid(), "accepted"));
        Should.Throw<ArgumentException>(() => new TagRelationMutationRequest(
            Guid.NewGuid(), Guid.NewGuid(), 0, TagRelationMutationKind.Create,
            scope, source, target, DateTime.SpecifyKind(from, DateTimeKind.Local), to, Guid.NewGuid(), Guid.NewGuid(), "accepted"));
        Should.Throw<ArgumentException>(() => new TagRelationMutationRequest(
            Guid.NewGuid(), Guid.NewGuid(), 0, TagRelationMutationKind.Create,
            scope, source, target, to, from, Guid.NewGuid(), Guid.NewGuid(), "accepted"));
    }
}
