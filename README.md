# game--framework
Unity開発用の汎用フレームワーク

## 機能一覧

| 機能 | 名前空間 | 概要 |
| --- | --- | --- |
| シーン遷移 | `GameBase.SceneTransition` | シーン遷移、フェード演出の差し込み、遷移履歴、前のシーンへの復帰 |

## シーン遷移

### 使い方
Unityシーンごとに次の4つをゲーム側で実装し、各UnityシーンをBuild ProfilesのScene Listに追加します。

```csharp
public class TitleArg : ISceneArg
{
}

// Unityシーンのルートオブジェクトに1つ配置し、シーン内オブジェクトへの参照を持たせる（子オブジェクトは検索されない）
public class TitleView : SceneRootViewBase
{
}

public class TitleController : SceneControllerBase<TitleArg, TitleView>
{
    public TitleController(TitleView view) : base(view)
    {
    }

    public override IEnumerator Initialize(TitleArg arg)
    {
        yield break;
    }
}

public class TitleScene : SceneBase<TitleArg, TitleView>
{
    public TitleScene(TitleArg arg) : base(arg)
    {
    }

    // Unityシーン名と一致させる
    public override string SceneName => "Title";

    protected override ISceneController<TitleArg, TitleView> CreateController(TitleView view)
    {
        return new TitleController(view);
    }
}
```

```csharp
SceneTransitionManager.Instance.ChangeScene(new TitleScene(new TitleArg()));
SceneTransitionManager.Instance.Back();
```

### 遷移の順序
1. フェードアウト
2. 現在のシーンの `SceneEnd`
3. 次のUnityシーンの読み込み（Additive）と、前のUnityシーンの破棄
4. 次のシーンの `Initialize`
5. フェードイン
6. 次のシーンの `SceneStart`

Unityシーンは加算で読み込みます。破棄するのはマネージャーが読み込んだ直前のUnityシーンだけなので、最初の遷移を呼び出したシーン（`SceneTransitionManager` やフェーダーなどを置く常駐シーン）は残ります。常駐シーンにカメラを置く場合は、各シーンとの重複に注意してください。Viewの取得はシーン名（`SceneName`）で行います。

遷移中の `ChangeScene` / `Back` は無視され、`false` が返ります。`SceneStart` からは次の遷移を開始できます。

遷移の途中で例外が発生した場合は、例外をログに出力して遷移中の状態を解除し、次の `ChangeScene` / `Back` を受け付けます。現在のシーンの `SceneEnd` が失敗したなど、現在のシーンが切り替わる前の失敗では、履歴も遷移前に戻ります。切り替わった後の失敗では、遷移先が現在のシーンのまま残り、`Back` で前のシーンへ戻れます。常駐シーンを別名にしておいてください（同名のシーンが複数あると、名前でViewを取得できません）。

#### 失敗の通知
遷移の途中で例外が発生すると、`SceneTransitionManager.TransitionFailed` イベントで `SceneTransitionError` が通知されます。ゲーム側で購読して、メッセージの表示や特定の画面への強制遷移に使えます。

```csharp
SceneTransitionManager.Instance.TransitionFailed += error =>
{
    ShowMessage($"画面遷移に失敗しました: {error.Exception.Message}");
    SceneTransitionManager.Instance.ClearHistory();
    SceneTransitionManager.Instance.ChangeScene(new TitleScene(new TitleSceneArg()));
};
```

- `SceneTransitionError` には、例外（`Exception`）、失敗した段階（`Stage`: `FadeOut` / `SceneEnd` / `LoadScene` / `Initialize` / `FadeIn` / `SceneStart`）、遷移元（`FromScene`）、遷移先（`ToScene`）が入ります。
- 通知は、画面を元に戻し、遷移中の状態を解除した後に行われます。そのため、ハンドラーの中で `ChangeScene` を呼んで別のシーンへ遷移できます。
- ハンドラーの中で始めた遷移がさらに失敗した場合は、通知が繰り返されないよう、エラーログだけを出力して通知は省略します。
- ハンドラーが例外を投げても、他のハンドラーへの通知や遷移の状態には影響しません（例外はログに出力されます）。
- `SceneEnd` が失敗したシーンでは、次の遷移（強制遷移を含む）で `SceneEnd` を再度呼びません。
- `SceneStart` で発生した例外も `Stage` が `SceneStart` として通知されます。この時点で遷移は完了しているため、遷移先が現在のシーンのまま残ります。

### 遷移履歴
- 履歴には `IScene` のインスタンスを保持します。戻ると同じパラメータで初期化し直され、コントローラーは作り直されます。
- 遷移先と同じ `SceneName` が履歴にある場合、そこから現在のシーンまでの履歴を削除します。
  例: A → B → C から B へ遷移すると、履歴は A のみになります。
- ロード画面など戻り先にしないシーンは `IHistoryExcludedScene` を実装します（`SceneBase` と併用できます）。そのシーンから遷移しても履歴に追加されません。
  例: A → ロード画面 → B と遷移して戻ると、A に戻ります。

### フェード演出
フェードの見た目はプロジェクトごとに `ISceneFader` を実装し、最初の遷移の前に `SetFader` で設定します。未設定の場合は演出なしで遷移します。フェーダーはシーンをまたいで破棄されないオブジェクトにしてください。

実装例は `Debug/SceneTransition/CanvasSceneFader.cs`（黒の全画面フェード）です。Debugは本番ビルドに含まれないため、使う場合はゲーム側へコピーしてください。

### 動作確認
`Debug/SceneTransition/` の4つのシーン（`SceneTransitionTest`、`SceneTransitionTestA` / `B` / `C`）をScene Listに追加し、`SceneTransitionTest` を再生して画面上のボタンで操作します。`SceneTransitionTest` は常駐シーンとして残り、A / B / C が加算で入れ替わります。
