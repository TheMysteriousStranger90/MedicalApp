using System.Text.RegularExpressions;
using ArchUnitNET.Domain;
using ArchUnitNET.Loader;
using ArchUnitNET.xUnitV3;
using Medical.Application.Common;
using Medical.Domain.Common;
using Medical.Infrastructure.Persistence;
using static ArchUnitNET.Fluent.ArchRuleDefinition;

namespace Medical.ArchitectureTests;

/// <summary>Dependencies point inward: Domain ← Application ← Infrastructure; the host is the only composition root.</summary>
public sealed class LayerTests
{
    private static readonly Architecture Architecture = new ArchLoader()
        .LoadAssemblies(typeof(Entity<>).Assembly, typeof(ClinicCalendar).Assembly, typeof(MedicalDbContext).Assembly)
        .Build();

    [Theory]
    [InlineData("Medical.Infrastructure")]
    [InlineData("Medical.GrpcService")]
    [InlineData("Medical.Contracts")]
    [InlineData("Microsoft.EntityFrameworkCore")]
    [InlineData("Microsoft.AspNetCore")]
    [InlineData("Grpc")]
    [InlineData("Google.Protobuf")]
    [InlineData("MailKit")]
    [InlineData("MimeKit")]
    public void ApplicationTypes_DependingOnOuterNamespace_AreNotAllowed(string forbiddenNamespace)
    {
        var rule = Types().That().ResideInNamespaceMatching(InNamespace("Medical.Application"))
            .Should().NotDependOnAnyTypesThat().ResideInNamespaceMatching(InNamespace(forbiddenNamespace));

        rule.Check(Architecture);
    }

    [Theory]
    [InlineData("Medical.GrpcService")]
    [InlineData("Medical.Contracts")]
    [InlineData("Grpc")]
    public void InfrastructureTypes_DependingOnTheHostOrTransport_AreNotAllowed(string forbiddenNamespace)
    {
        var rule = Types().That().ResideInNamespaceMatching(InNamespace("Medical.Infrastructure"))
            .Should().NotDependOnAnyTypesThat().ResideInNamespaceMatching(InNamespace(forbiddenNamespace));

        rule.Check(Architecture);
    }

    [Fact]
    public void ApplicationHandlers_AreInternalAndSealed()
    {
        var rule = Classes().That().ResideInNamespaceMatching(InNamespace("Medical.Application"))
            .And().HaveNameEndingWith("Handler")
            .Should().NotBePublic()
            .AndShould().BeSealed();

        rule.Check(Architecture);
    }

    [Fact]
    public void InfrastructureAdapters_AreNotPublic()
    {
        var rule = Classes().That().ResideInNamespaceMatching(InNamespace("Medical.Infrastructure.Persistence.Repositories"))
            .Or().ResideInNamespaceMatching(InNamespace("Medical.Infrastructure.Persistence.Queries"))
            .Should().NotBePublic();

        rule.Check(Architecture);
    }

    private static string InNamespace(string root) => $"^{Regex.Escape(root)}(\\..+)?$";
}
