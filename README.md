https://kafka2306.github.io/vrmine/
https://kafka2306.github.io/vrmine/io/

# VRMine

VRChat向けの公開ワールドと、その3Dアイテムを作り、確かめるためのrepositoryです。

<p align="center">
  <img src="pages/images/world-create/overview.webp" alt="VRMine World Create - VRChatワールド制作を工場化する" />
</p>

## 見る

- 公開サイト: https://kafka2306.github.io/vrmine/
- 3Dアイテムカタログ: https://kafka2306.github.io/vrmine/io/

## この場面でこれを使う

リポジトリのルートから実行します。コマンドは `Taskfile.yml` に定義されたものだけです。

| したいこと | 開く場所・打つコマンド | 出る成果 |
| --- | --- | --- |
| 3Dアイテムの仕様を変えて作り直す | `config/world-items/<id>.json` を編集 → `blender -b --python scripts/world_item_factory.py -- config/world-items/<id>.json` | `pages/io/items/<id>/` の GLB・FBX・Blend・サムネイル |
| 木の村の7モジュールを作り直す | `task woodland:modules` | Blenderで生成・検証された7アイテム |
| 旗艦「雨と布の中庭」の仕様を検証する | `task courtyard:contracts` | 予算・禁止事項・基準値の検証結果 |
| 旗艦をUnityで作り直す（Unity 2022.3.22f1） | `task courtyard:build-u2` | シーン生成と検証ログ |
| 3Dアイテムの数値を集計する | `task analytics:build` | `.artifacts/analytics/vrmine.duckdb` と dbt docs |
| 変更が全体を壊していないか確かめる | `task check` | 高速な全体チェックの結果 |
| 公開ページを確かめる | `task pages:test` | 公開ページの検証結果 |
| 証跡を残して全体検証する | `vrmine.cmd verify`（`--full` / `--clean` を付ける） | `.vrmine-verify/` の証跡 |

## 詳細と正本

- 目的と成功条件: [MISSION.md](MISSION.md)
- 作業規約とcanonical path: [AGENTS.md](AGENTS.md)
- 実行コマンド: [Taskfile.yml](Taskfile.yml)
- 公開条件のゲート: [config/quality-gates.json](config/quality-gates.json)
- 3Dアイテム仕様: [config/world-items/](config/world-items/)
- ワールド設計仕様: [config/world-design/](config/world-design/)
- 集計モデル（dbt-duckdb、staging → intermediate → marts）: [analytics/](analytics/)
