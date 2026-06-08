using System.Reflection;
using MyApp.Application;
using NetArchTest.Rules;
using Xunit;

namespace MyApp.ArchitectureTests;

/// <summary>
/// 命名規約を強制するアーキテクチャテスト。
/// 依存方向だけでなく「設計上の約束事」も自動検証できることを示すサンプル。
/// </summary>
public sealed class NamingConventionTests
{
    private static readonly Assembly ApplicationAssembly = typeof(PlaceOrderUseCase).Assembly;

    [Fact]
    public void インターフェースはIで始まらなければならない()
    {
        var result = Types.InAssembly(ApplicationAssembly)
            .That()
            .AreInterfaces()
            .Should()
            .HaveNameStartingWith("I")
            .GetResult();

        var failing = result.FailingTypeNames ?? Enumerable.Empty<string>();
        Assert.True(
            result.IsSuccessful,
            $"命名規約違反:{Environment.NewLine}{string.Join(Environment.NewLine, failing)}");
    }

    [Fact]
    public void ユースケースはUseCaseで終わらなければならない()
    {
        // 名前に "UseCase" を含む型は、必ず "UseCase" で終わること（途中に紛れていないこと）。
        var result = Types.InAssembly(ApplicationAssembly)
            .That()
            .HaveNameMatching(".*UseCase.*")
            .Should()
            .HaveNameEndingWith("UseCase")
            .GetResult();

        var failing = result.FailingTypeNames ?? Enumerable.Empty<string>();
        Assert.True(
            result.IsSuccessful,
            $"命名規約違反:{Environment.NewLine}{string.Join(Environment.NewLine, failing)}");
    }
}
