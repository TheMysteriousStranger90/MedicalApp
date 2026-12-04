using ArchUnitNET.Domain;
using ArchUnitNET.Loader;
using ArchUnitNET.xUnitV3;
using Medical.Domain.Common;
using static ArchUnitNET.Fluent.ArchRuleDefinition;

namespace Medical.ArchitectureTests;

/// <summary>The domain layer stays free of frameworks and transport types.</summary>
public sealed class DomainLayerTests
{
    private static readonly Architecture Architecture =
        new ArchLoader().LoadAssemblies(typeof(Entity<>).Assembly).Build();

    private static readonly IObjectProvider<IType> DomainTypes =
        Types().That().ResideInNamespaceMatching(@"^Medical\.Domain(\..+)?$").As("Domain types");

    [Theory]
    [InlineData("Microsoft.EntityFrameworkCore")]
    [InlineData("Microsoft.AspNetCore")]
    [InlineData("Microsoft.Extensions")]
    [InlineData("Grpc")]
    [InlineData("Google.Protobuf")]
    [InlineData("MediatR")]
    [InlineData("MailKit")]
    [InlineData("MimeKit")]
    [InlineData("Medical.Contracts")]
    [InlineData("Medical.Application")]
    [InlineData("Medical.Infrastructure")]
    public void DomainTypes_DependingOnOuterNamespace_AreNotAllowed(string forbiddenNamespace)
    {
        var rule = Types().That().Are(DomainTypes)
            .Should().NotDependOnAnyTypesThat().ResideInNamespaceMatching($"^{forbiddenNamespace.Replace(".", "\\.", StringComparison.Ordinal)}(\\..+)?$");

        rule.Check(Architecture);
    }

    [Fact]
    public void ConcreteDomainClasses_NotDesignedForInheritance_AreSealed()
    {
        var rule = Classes().That().Are(DomainTypes)
            .And().AreNotAbstract()
            .And().DoNotHaveFullName(typeof(Result).FullName!)
            .And().DoNotHaveFullName(typeof(Error).FullName!)
            .Should().BeSealed();

        rule.Check(Architecture);
    }

    [Fact]
    public void DomainEvents_AreImmutableSealedRecords()
    {
        var rule = Classes().That().ImplementInterface(typeof(IDomainEvent))
            .Should().BeSealed()
            .AndShould().BeRecord();

        rule.Check(Architecture);
    }
}
