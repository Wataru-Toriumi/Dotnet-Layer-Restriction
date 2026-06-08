using System.Reflection;
using MyApp.Application;
using MyApp.Domain;
using MyApp.Infrastructure;
using NetArchTest.Rules;
using Xunit;

namespace MyApp.ArchitectureTests;

/// <summary>
/// レイヤーの依存方向（内向き＝Domain が中心）を検証するアーキテクチャテスト。
/// プロジェクト参照では防げない「同一名前空間ルール」「特定型への依存禁止」を、テストとして強制する。
/// </summary>
public sealed class LayerDependencyTests
{
    // 各レイヤーの目印（アンカー）となる型から、対象アセンブリを取得する。
    private static readonly Assembly DomainAssembly = typeof(Order).Assembly;
    private static readonly Assembly ApplicationAssembly = typeof(PlaceOrderUseCase).Assembly;
    private static readonly Assembly InfrastructureAssembly = typeof(InMemoryOrderRepository).Assembly;

    private const string DomainNamespace = "MyApp.Domain";
    private const string ApplicationNamespace = "MyApp.Application";
    private const string InfrastructureNamespace = "MyApp.Infrastructure";
    private const string ApiNamespace = "MyApp.Api";

    [Fact]
    public void Domain_は他のどのレイヤーにも依存してはならない()
    {
        var result = Types.InAssembly(DomainAssembly)
            .Should()
            .NotHaveDependencyOnAny(ApplicationNamespace, InfrastructureNamespace, ApiNamespace)
            .GetResult();

        AssertArchitecture(result);
    }

    [Fact]
    public void Application_はInfrastructureとApiに依存してはならない()
    {
        var result = Types.InAssembly(ApplicationAssembly)
            .Should()
            .NotHaveDependencyOnAny(InfrastructureNamespace, ApiNamespace)
            .GetResult();

        AssertArchitecture(result);
    }

    [Fact]
    public void Infrastructure_はApiに依存してはならない()
    {
        var result = Types.InAssembly(InfrastructureAssembly)
            .Should()
            .NotHaveDependencyOn(ApiNamespace)
            .GetResult();

        AssertArchitecture(result);
    }

    [Fact]
    public void Domain_はインフラ系の外部ライブラリに依存してはならない()
    {
        // 例: EF Core / ASP.NET Core などのフレームワークが Domain に漏れていないか。
        var result = Types.InAssembly(DomainAssembly)
            .Should()
            .NotHaveDependencyOnAny(
                "Microsoft.EntityFrameworkCore",
                "Microsoft.AspNetCore",
                "Dapper",
                "System.Data.SqlClient")
            .GetResult();

        AssertArchitecture(result);
    }

    /// <summary>NetArchTest の結果を、違反した型名付きでアサートする共通ヘルパー。</summary>
    private static void AssertArchitecture(TestResult result)
    {
        var failing = result.FailingTypeNames ?? Enumerable.Empty<string>();
        Assert.True(
            result.IsSuccessful,
            $"アーキテクチャ違反が見つかりました:{Environment.NewLine}{string.Join(Environment.NewLine, failing)}");
    }
}
