# .NET レイヤー分けの制約検証方法

クリーンアーキテクチャ等でレイヤー（Domain / Application / Infrastructure / Presentation）に分割したとき、
**依存方向を「あるべき形」に保ち続ける**ための検証手段をまとめる。

このリポジトリでは **NetArchTest を主軸**に、実際に動くサンプル（`src/MyApp.*` と `tests/MyApp.ArchitectureTests`）を用意している。

---

## 1. 検証手法の全体像（4 層の防御）

| 層 | 手法 | 検出タイミング | 強制力 |
|----|------|---------------|--------|
| ① プロジェクト参照 | csproj の `ProjectReference` を物理的に分離 | コンパイル時 | ★★★（違反は書けない） |
| ② アーキテクチャテスト | **NetArchTest** / ArchUnitNET | テスト実行時 / CI | ★★☆ |
| ③ Roslyn アナライザー | BannedApiAnalyzers / カスタム Analyzer / .editorconfig | 編集時（IDE 即時） | ★★☆ |
| ④ 静的解析ツール | NDepend(商用) / SonarQube | 継続監視 | ★☆☆ |

実務では多層防御が定石。**① で物理分離 → ② を CI 必須化 → ③ で API ピンポイント封じ込め** の組み合わせが費用対効果が高い。

### なぜ ① だけでは足りないのか

`ProjectReference` の分離は最も強力だが、防げない違反がある:

- **同一アセンブリ内**の名前空間ルール（1 プロジェクトに複数レイヤーを同居させた場合）
- **命名規約**（ユースケースは `UseCase` で終わる、ポートは `I` で始まる 等）
- **循環依存**や、特定の**外部ライブラリ型**（EF Core 等）への依存
- 参照は張っているが「使ってはいけない」型の利用

これらを埋めるのが ② のアーキテクチャテストである。

---

## 2. サンプルプロジェクト構成

依存方向は常に**内向き**（Domain が中心、外側が内側に依存する）。

```
src/
├── MyApp.Domain          … 依存ゼロ。エンティティ・値オブジェクト・業務ルールのみ
├── MyApp.Application      … Domain のみ依存。ユースケース + ポート(インターフェース)を定義
├── MyApp.Infrastructure  … Application のポートを実装(アダプタ)。EF Core 等はここ
└── MyApp.Api             … 合成ルート(Composition Root)。DI で実装を結線、エンドポイント

tests/
└── MyApp.ArchitectureTests … NetArchTest による依存方向・命名規約の検証
```

許可する依存（`ProjectReference`）:

| from → to | Domain | Application | Infrastructure | Api |
|-----------|:------:|:-----------:|:--------------:|:---:|
| **Domain** | – | ✗ | ✗ | ✗ |
| **Application** | ✓ | – | ✗ | ✗ |
| **Infrastructure** | (推移的) | ✓ | – | ✗ |
| **Api** | (推移的) | ✓ | ✓ | – |

### 依存性逆転（DIP）がポイント

`MyApp.Application/IOrderRepository.cs` のように、**インターフェースを Application 側に置く**。
実装は `MyApp.Infrastructure/InMemoryOrderRepository.cs`。
これにより依存の向きが `Infrastructure → Application` に反転し、Application/Domain が永続化技術を知らずに済む。

---

## 3. NetArchTest（主軸）

### 導入

```sh
dotnet add tests/MyApp.ArchitectureTests package NetArchTest.Rules
```

### 依存方向の検証（`tests/MyApp.ArchitectureTests/LayerDependencyTests.cs`）

```csharp
[Fact]
public void Domain_は他のどのレイヤーにも依存してはならない()
{
    var result = Types.InAssembly(typeof(Order).Assembly)   // 対象アセンブリ
        .Should()
        .NotHaveDependencyOnAny("MyApp.Application", "MyApp.Infrastructure", "MyApp.Api")
        .GetResult();

    Assert.True(result.IsSuccessful,
        string.Join(Environment.NewLine, result.FailingTypeNames ?? Enumerable.Empty<string>()));
}
```

ポイント:

- `Types.InAssembly(assembly)` で対象を取得（**目印となる型 `typeof(Order)` からアセンブリを引く**のが定石）。
- `NotHaveDependencyOnAny(...)` で禁止する名前空間を列挙。
- 失敗時は `result.FailingTypeNames` に**違反した型名**が入るので、アサートメッセージに含めると原因が一目で分かる。

### 外部ライブラリ依存の検証

プロジェクト参照だけでは防げない「Domain が EF Core 型を使ってしまった」を検出できる:

```csharp
Types.InAssembly(typeof(Order).Assembly)
    .Should()
    .NotHaveDependencyOnAny("Microsoft.EntityFrameworkCore", "Microsoft.AspNetCore")
    .GetResult();
```

### 命名規約の検証（`NamingConventionTests.cs`）

```csharp
// インターフェースは I で始まる
Types.InAssembly(asm).That().AreInterfaces()
    .Should().HaveNameStartingWith("I").GetResult();

// "UseCase" を含む型は UseCase で終わる
Types.InAssembly(asm).That().HaveNameMatching(".*UseCase.*")
    .Should().HaveNameEndingWith("UseCase").GetResult();
```

### 実行

```sh
dotnet test tests/MyApp.ArchitectureTests
# Passed!  - Failed: 0, Passed: 6, Skipped: 0, Total: 6
```

### 「違反を入れたら本当に落ちるか」の確認

検証手段そのものが機能しているかは、**意図的に違反を入れて Fail を確認**しておくと安心:

1. Domain に `Microsoft.EntityFrameworkCore` を追加し、`DbContext` を継承した型を置く
2. `dotnet test` → `Domain_はインフラ系の外部ライブラリに依存してはならない` が Fail し、
   `MyApp.Domain.ViolationSampleContext` という違反型名が報告される
3. 違反コードを撤去して Green に戻す

（このリポジトリで実施済み。テストが「素通り」する偽陰性でないことを確認できる。）

### NetArchTest vs ArchUnitNET

| | NetArchTest | ArchUnitNET |
|---|---|---|
| 特徴 | 軽量・流暢な API。導入が容易 | 高機能（スライス・循環依存・命名規約） |
| 向き | まず最初に試す / 中小規模 | 大規模・複雑なルール |
| 循環依存検出 | △（限定的） | ◎ |

**迷ったら NetArchTest から**。ルールが複雑化したら ArchUnitNET を検討。

---

## 4. 補完手段

### ① プロジェクト参照（第一防衛線）

`dotnet add <proj> reference <target>` で許可する参照だけを張る。
禁止方向はそもそも参照が無いのでコンパイルできない。
※ 循環参照（例: Domain → Infrastructure → Application → Domain）はビルドエラーになるため、これ自体が一種の検証になる。

#### ProjectReference 形式の検証（ビルド時 MSBuild ガード）

「参照を張らない」運用ルールだけでは、うっかり許可外の `ProjectReference` を足してしまう事故を防げない。
そこで、**csproj に宣言された `ProjectReference` 自体をビルド時に検査**し、許可外があればビルドを失敗させる。
本リポジトリではルート直下の **`Directory.Build.targets`** がこれを担う（全プロジェクトに自動適用される）。

仕組み:

1. プロジェクト名（`MyApp.Domain` 等）から所属レイヤーを判定（対象外の名前は no-op）。
2. レイヤーごとに「参照してよいレイヤー」を定義（内向きのみ許可）。

   | レイヤー | 参照可能 |
   |---------|---------|
   | Domain | （なし） |
   | Application | Domain |
   | Infrastructure | Application, Domain |
   | Api | Application, Infrastructure, Domain |

3. `@(ProjectReference)` を走査し、参照先プロジェクト名のサフィックス（`MyApp.Domain` → `Domain`）を
   その参照のレイヤーとみなす。許可リストに無ければ `Error` タスクでビルドを止める。

```xml
<!-- Directory.Build.targets（抜粋） -->
<Target Name="ValidateLayerReferences" AfterTargets="ResolveProjectReferences"
        Condition="'$(LayerName)' != ''">
  <ItemGroup>
    <_LayerRef Include="@(ProjectReference)">
      <RefLayer>$([System.IO.Path]::GetExtension('%(Filename)').TrimStart('.'))</RefLayer>
    </_LayerRef>
    <_BadRef Include="@(_LayerRef)"
             Condition="'%(_LayerRef.RefLayer)' != '' and
                        !$([System.String]::Copy(';$(AllowedLayerReferences);').Contains(';%(_LayerRef.RefLayer);'))" />
  </ItemGroup>
  <Error Condition="'@(_BadRef)' != ''"
         Text="レイヤー違反: [$(LayerName)] は [@(_BadRef->'%(RefLayer)', ', ')] を参照できません" />
</Target>
```

動作確認（このリポジトリで実施済み）: `Domain` に許可外の `ProjectReference` を足して `dotnet build` すると、

```
error : レイヤー違反: [Domain] は [DemoLeaf] を参照できません（許可レイヤー: '' / 参照元: MyApp.Domain → MyApp.DemoLeaf）
```

とビルドが失敗する。撤去すれば Green に戻る。

#### 推移参照の遮断（`DisableTransitiveProjectReferences`）

同じ `Directory.Build.targets` で、対象レイヤーに対し `DisableTransitiveProjectReferences=true` を設定している。
`ProjectReference` はデフォルトで推移的に伝播するため、`Catalog → Shared → EFCore` のとき
`Catalog` が EF Core 型を使えてしまう。これを遮断すると **各プロジェクトが「実際に使うものだけ」を明示参照**せざるを得なくなり、
csproj 上の宣言（= 上記ガードが見る対象）と実依存が一致する。

```xml
<DisableTransitiveProjectReferences Condition="'$(LayerName)' != ''">true</DisableTransitiveProjectReferences>
```

- コンパイル時の可視性のみを制御（C# から推移先の型を `using` できなくなる）。実行時の DLL 配置には影響しない。
- 効くのは `ProjectReference` の推移のみ。NuGet の推移は `PrivateAssets="all"` で別途制御する。

> NetArchTest（アセンブリの実依存）と ProjectReference 形式（csproj の宣言）は観点が異なるため、
> 両方を併用すると「宣言と実態の両面」から守れる。

### ③ BannedApiAnalyzers（API ピンポイント禁止）

```sh
dotnet add package Microsoft.CodeAnalysis.BannedApiAnalyzers
```

`BannedSymbols.txt` に禁止 API を列挙し、IDE / ビルドでエラー化:

```
T:System.DateTime;Domain では DateTime.Now ではなく IClock を使うこと
```

### ④ 静的解析・カスタムツール

- **NDepend**（商用）: CQLinq で依存ルールを記述、依存グラフ／行列で可視化。
- **SonarQube**: 循環依存・複雑度を継続監視、品質ゲート。
- **カスタム CLI / MSBuild ターゲット**: `.csproj` の `ProjectReference` を静的にパースし、
  ルール定義（JSON 等）と照合して CI で違反を検出する自作ツールも有効。
  本リポジトリでは MSBuild ターゲット版を `Directory.Build.targets` として実装している（「① プロジェクト参照」節を参照）。
  NetArchTest が「コンパイル後のアセンブリの実依存」を見るのに対し、
  この方式は「csproj 上の参照宣言」を見る、という観点の違いがある（両者は補完関係）。

---

## 5. CI への組み込み

アーキテクチャテストは通常のテストと同じく `dotnet test` で実行できるので、CI に組み込むだけで**違反 PR をブロック**できる。

```yaml
# 例: GitHub Actions
- run: dotnet test tests/MyApp.ArchitectureTests --configuration Release
```

---

## まとめ

- **① プロジェクト参照で物理分離**（書けないようにする）。さらに `Directory.Build.targets` の
  **ProjectReference 形式ビルド時ガード**＋`DisableTransitiveProjectReferences` で「宣言上の依存」を締める
- **② NetArchTest を CI 必須化**（参照では防げない同一アセンブリ内ルール・命名・外部依存をカバー）← 本リポジトリの主軸
- **③ BannedApiAnalyzers** で禁止 API を封じ込め

この 3 点を押さえれば、レイヤーの境界は時間が経っても崩れにくくなる。
