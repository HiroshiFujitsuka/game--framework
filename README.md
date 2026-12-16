# game--framework
Unity開発用の汎用フレームワーク

## 機能一覧

| 機能 | 名前空間 | 概要 |
| --- | --- | --- |
| シーン遷移 | `GameBase.SceneTransition` | シーン遷移、フェード演出の差し込み、遷移履歴、前のシーンへの復帰 |
| カメラスタック | `GameBase.CameraStack` | URPのカメラスタックをpriority順に自動で積み直す |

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

遷移の途中で例外が発生した場合は、例外をログに出力して遷移中の状態を解除し、次の `ChangeScene` / `Back` を受け付けます。現在のシーンの `SceneEnd` が失敗したなど、現在のシーンが切り替わる前の失敗では、履歴も遷移前に戻ります。切り替わった後の失敗では、遷移先が現在のシーンのまま残ります。`Back` で戻れるのは、遷移前のシーンが履歴に残っている場合だけです（例: A → B → C から B へ遷移して B の初期化に失敗すると、B と C は履歴から削除済みなので、戻り先は A になります）。常駐シーンを別名にしておいてください（同名のシーンが複数あると、名前でViewを取得できません）。

#### 失敗の通知
遷移の途中で例外が発生すると、`SceneTransitionManager.TransitionFailed` イベントで `SceneTransitionError` が通知されます。ゲーム側で購読して、メッセージの表示や特定の画面への強制遷移に使えます。

```csharp
SceneTransitionManager.Instance.TransitionFailed += error =>
{
    ShowMessage($"画面遷移に失敗しました: {error.Exception.Message}");
    // 失敗した遷移先が現在のシーンのまま残るため、ChangeScene が履歴へ記録した後に履歴を消す。
    // 先に消すと、失敗したシーンが履歴に残り、Back で同じ失敗を繰り返す。
    if (SceneTransitionManager.Instance.ChangeScene(new TitleScene(new TitleArg())))
    {
        SceneTransitionManager.Instance.ClearHistory();
    }
};
```

- `SceneTransitionError` には、例外（`Exception`）、失敗した段階（`Stage`: `FadeOut` / `SceneEnd` / `LoadScene` / `Initialize` / `FadeIn`）、遷移元（`FromScene`）、遷移先（`ToScene`）が入ります。
- 通知は、画面を元に戻し、遷移中の状態を解除した後に行われます。そのため、ハンドラーの中で `ChangeScene` を呼んで別のシーンへ遷移できます。
- ハンドラーの中で始めた遷移がさらに失敗した場合は、通知が繰り返されないよう、エラーログだけを出力して通知は省略します。
- ハンドラーが例外を投げても、他のハンドラーへの通知や遷移の状態には影響しません（例外はログに出力されます）。
- 失敗した時点で止めたコルーチン（`Initialize` や `FadeOut` / `FadeIn` の入れ子）は破棄されるため、その中の `try` / `finally` は実行されます。最後まで進めたコルーチンと、遷移の途中で `SceneTransitionManager` が破棄された場合に残っているコルーチンも、同様に破棄されます。
- フェーダーの `FadeIn()` が復帰処理の中で例外を投げても、遷移中の状態は解除され、通知も行われます。
- `SceneEnd` が失敗したシーンでは、次の遷移（強制遷移を含む）で `SceneEnd` を再度呼びません。
- `SceneStart` の例外は遷移の失敗として扱わず、通知の対象外です（遷移はすでに完了しているため、ログへの出力のみ）。必要ならゲーム側で `SceneStart` の中で `try` / `catch` してください。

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

## カメラスタック

Universal Render Pipeline（URP）が必要です。

### シーン構成

| シーン | カメラ | 内容 | 遷移時 |
| --- | --- | --- | --- |
| Base | Baseカメラのみ | `CameraStackRoot` | 破棄しない |
| Overlay | Overlayカメラ | ダイアログやフェードなど | 破棄しない |
| ゲーム | Overlayカメラ | 3DオブジェクトやUI | 入れ替わる |

Baseシーンから起動し、OverlayシーンをAdditiveで読み込んでから、`SceneTransitionManager` でゲームシーンへ遷移します。

### 使い方
1. Baseカメラに `CameraStackRoot` をアタッチします（1つだけ置きます）。
2. 各Overlayカメラに `StackedCamera` をアタッチし、`Priority` を設定します。

どちらのコンポーネントも、インスペクターの `Camera` に対象のカメラを指定します。エディタでアタッチすると同じオブジェクトのカメラが自動で入ります。未設定の場合はエラーを出力し、スタックに反映しません。実行中の `AddComponent` で追加する使い方には対応していません。

カメラの `Render Type` はコンポーネントが実行時に設定します。`Priority` の小さい順に描画し、大きいほど手前に表示します。同じ値の場合は後に有効になったカメラが手前になる（実行中に `Priority` を変えて同じ値になった場合も、有効になった順で決まる）ため、前後関係が必要なカメラには別の値を設定してください。

`StackedCamera` が有効・無効になった場合（シーンの読み込み・破棄を含む）はスタックを自動で積み直すため、画面遷移時の呼び出しは不要です。実行中に `Priority` を変えた場合も積み直します。積み直しは描画の直前にまとめて行うので、同じフレームで複数のカメラが増減しても1回です。スタックの内容は `CameraStackRoot` が管理するので、インスペクターや別のスクリプトで追加したカメラは積み直し時に外れます。

### カメラを置くときの注意
- 各カメラの `Culling Mask` を分けてください。重なっていると、別のカメラ向けのオブジェクトも描画されます。
- UIをスタックの順に重ねるには、CanvasのRender Modeを `Screen Space - Camera` にして、対象のカメラを指定します。`Screen Space - Overlay` のCanvasは、すべてのカメラより手前に表示されます。
- `AudioListener` は常駐するBaseカメラに置き、ゲームシーンのカメラには置かないでください。

### 動作確認
`Debug/CameraStack/` の4つのシーン（`CameraStackTest`、`CameraStackTestOverlay`、`CameraStackTestA` / `B`）をScene Listに追加し、`CameraStackTest` を再生します。画面左に現在のスタックが表示され、ボタンでゲームシーンA / Bを切り替えられます。
