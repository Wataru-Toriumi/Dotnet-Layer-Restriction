# Dotnet-Layer-Restriction

.net でレイヤーの依存関係を整理し、その制約を検証する方法をまとめたリポジトリ。

## 検証方法のまとめ

- [docs/layer-restriction-verification.md](docs/layer-restriction-verification.md) … 検証手法の全体像（4 層の防御）・NetArchTest の使い方・ProjectReference 形式のビルド時ガードを解説。

## サンプル構成

クリーンアーキテクチャ（依存は常に内向き）の最小サンプルと、その制約を検証するテストを同梱。

```
src/
├── MyApp.Domain          依存ゼロ（エンティティ・業務ルール）
├── MyApp.Application      Domain のみ依存（ユースケース + ポート）
├── MyApp.Infrastructure  ポート実装（アダプタ）
└── MyApp.Api             合成ルート（DI 結線 + エンドポイント）

tests/
└── MyApp.ArchitectureTests   NetArchTest による依存方向・命名規約の検証
```

検証は 2 つの観点で行う。

- **NetArchTest**（主軸）… コンパイル後アセンブリの実依存を検証。`dotnet test` で実行。
- **`Directory.Build.targets`** … csproj の `ProjectReference` 宣言をビルド時に検査（+ `DisableTransitiveProjectReferences`）。

## 実行

```sh
# .NET SDK は mise で導入
mise exec -- dotnet build LayerRestriction.slnx
mise exec -- dotnet test tests/MyApp.ArchitectureTests
```
