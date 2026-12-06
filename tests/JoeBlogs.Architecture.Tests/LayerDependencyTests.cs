using System.Reflection;
using FluentAssertions;
using JoeBlogs.Application;
using JoeBlogs.Domain.Entities;
using JoeBlogs.Infrastructure.Data;
using NetArchTest.Rules;

namespace JoeBlogs.Architecture.Tests;

/// <summary>
/// Enforces the Clean Architecture dependency rule at test time:
/// Domain ← Application ← Infrastructure ← Web (composition root only).
/// </summary>
public class LayerDependencyTests
{
    private const string DomainNs = "JoeBlogs.Domain";
    private const string ApplicationNs = "JoeBlogs.Application";
    private const string InfrastructureNs = "JoeBlogs.Infrastructure";
    private const string WebNs = "JoeBlogs.Web";

    private static readonly Assembly DomainAssembly = typeof(Post).Assembly;
    private static readonly Assembly ApplicationAssembly = typeof(DependencyInjection).Assembly;
    private static readonly Assembly InfrastructureAssembly = typeof(BlogDbContext).Assembly;
    private static readonly Assembly WebAssembly = typeof(Program).Assembly;

    private static readonly string[] FrameworkAndPersistenceNamespaces =
    {
        "Microsoft.EntityFrameworkCore",
        "Microsoft.AspNetCore",
        "Npgsql"
    };

    [Fact]
    public void Domain_references_no_other_assembly_than_the_base_class_library()
    {
        var references = DomainAssembly.GetReferencedAssemblies()
            .Select(a => a.Name!)
            .Where(n => !n.StartsWith("System", StringComparison.Ordinal) && n != "netstandard")
            .ToList();

        references.Should().BeEmpty("the domain layer must not depend on anything");
    }

    [Fact]
    public void Domain_does_not_depend_on_outer_layers_or_frameworks()
    {
        var result = Types.InAssembly(DomainAssembly)
            .ShouldNot()
            .HaveDependencyOnAny(new[] { ApplicationNs, InfrastructureNs, WebNs }
                .Concat(FrameworkAndPersistenceNamespaces).ToArray())
            .GetResult();

        result.IsSuccessful.Should().BeTrue(Describe(result));
    }

    [Fact]
    public void Application_does_not_depend_on_infrastructure_web_ef_core_or_asp_net_core()
    {
        var result = Types.InAssembly(ApplicationAssembly)
            .ShouldNot()
            .HaveDependencyOnAny(new[] { InfrastructureNs, WebNs }
                .Concat(FrameworkAndPersistenceNamespaces).ToArray())
            .GetResult();

        result.IsSuccessful.Should().BeTrue(Describe(result));
    }

    [Fact]
    public void Application_assembly_does_not_reference_ef_core_or_asp_net_core()
    {
        var references = ApplicationAssembly.GetReferencedAssemblies().Select(a => a.Name!).ToList();

        references.Should().NotContain(n =>
            n.StartsWith("Microsoft.EntityFrameworkCore", StringComparison.Ordinal)
            || n.StartsWith("Microsoft.AspNetCore", StringComparison.Ordinal)
            || n.StartsWith("Npgsql", StringComparison.Ordinal)
            || n.StartsWith(InfrastructureNs, StringComparison.Ordinal)
            || n.StartsWith(WebNs, StringComparison.Ordinal));
    }

    [Fact]
    public void Infrastructure_does_not_depend_on_web()
    {
        var result = Types.InAssembly(InfrastructureAssembly)
            .ShouldNot()
            .HaveDependencyOn(WebNs)
            .GetResult();

        result.IsSuccessful.Should().BeTrue(Describe(result));
    }

    [Fact]
    public void Only_the_composition_root_in_web_uses_infrastructure_types()
    {
        // Program.cs (top-level statements compile to the Program class plus
        // compiler-generated nested types) is the only place allowed to wire
        // up Infrastructure. Every component, page and helper must go through
        // Application interfaces instead.
        var offenders = Types.InAssembly(WebAssembly)
            .That()
            .HaveDependencyOn(InfrastructureNs)
            .GetTypes()
            .Where(t => !IsProgramOrNestedInProgram(t))
            .Select(t => t.FullName)
            .ToList();

        offenders.Should().BeEmpty();
    }

    private static bool IsProgramOrNestedInProgram(Type type)
    {
        for (var current = type; current is not null; current = current.DeclaringType)
        {
            if (current == typeof(Program))
            {
                return true;
            }
        }
        return false;
    }

    private static string Describe(TestResult result) =>
        result.FailingTypeNames is null
            ? string.Empty
            : "offending types: " + string.Join(", ", result.FailingTypeNames);
}
