# Xenotype Spawn Control FORKED

![](About/Preview.png?raw=true)

**An unofficial fork of [Xenotype Spawn Control](https://github.com/bbradson/Xenotype-Spawn-Control) by Bradson and Gordohn, updated for RimWorld 1.6 and 1.7.**

The original mod has not been updated for 1.7, so I made this fork to keep it alive. The original author is welcome to take any of the changes from this fork into the original mod.

- **Do not use together with the original mod.** Settings are stored separately, so you will need to set your spawn chances again.
- **Safe to add or remove mid-save.** Nothing is written into your save file. Pawns that already exist keep their genes.

[日本語は下にあります](#日本語)

## What it does

Diversify the xenotypes in your world! Control the spawn rates of every xenotype, including your own custom xenotypes, per faction, pawnkind and meme.

- Spawn chances for vanilla, mod and custom xenotypes
- Settings per faction, per pawnkind and per meme
- Randomly generated, fully unique xenotypes and hybrids
- Overview of your custom xenotypes with quick access to the editor

All features of the original mod are kept.

## New in FORKED

- **Accurate spawn chances**: in the original, custom xenotypes were only rolled after the game had already picked Baseliner, so the real chance was lower than the number you set. This is fixed.
- **RimWorld 1.7 support**
- **Edit existing xenotypes**: change the name, genes, inheritability and description of vanilla and mod xenotypes (Baseliner too). Only the changes are saved, so you can restore the original at any time, and removing the mod restores it as well. Edits apply only to pawns generated afterwards.
- **Percent or weight per entry**: fix an exact chance, or share the rest by weight.
- **Templates**: save and reuse sets of spawn chances.
- **Clearer settings**: tabs grouped into "Spawn chances" and "Xenotype editing", lists grouped by vanilla / mod / custom, search box, sorting, and the option to hide custom xenotypes you don't need from the lists.
- Japanese translation

## Requirements

- [Harmony](https://steamcommunity.com/workshop/filedetails/?id=2009463077)
- Biotech DLC

All settings are in Options > Mod settings. There is no button in the game itself.

## Building

The project uses the [Krafs.Rimworld.Ref](https://www.nuget.org/packages/Krafs.Rimworld.Ref) reference assemblies, so no game files are needed. You need the .NET 10 SDK.

```
dotnet build Source/1.6.csproj -c Release
dotnet build Source/1.7.csproj -c Release
```

The DLLs are written to `1.6/Assemblies` and `1.7/Assemblies`.

## Credits and license

- Original mod: **Bradson** and **Gordohn** - [GitHub](https://github.com/bbradson/Xenotype-Spawn-Control)
- Fork: **Kulur**
- [MIT License](LICENSE). The preview image is based on the original mod's artwork.

Please report bugs in the [issues](https://github.com/Kulur-K/Xenotype-Spawn-Control-Forked/issues). Please do not report bugs of this fork to the original author.

---

## 日本語

**Bradson氏とGordohn氏による[Xenotype Spawn Control](https://github.com/bbradson/Xenotype-Spawn-Control)の非公式フォークです。RimWorld 1.6と1.7に対応しています。**

元のMODが1.7に対応していないため、このフォークを作りました。原作者の方は、このフォークでの変更を自由に元のMODへ取り込んでいただいて構いません。

- **元のMODとは同時に使わないでください。** 設定は別に保存されるため、出現確率は設定し直しになります。
- **途中のセーブに追加 / 削除しても問題ありません。** セーブデータには何も書き込みません。既にいるポーンの遺伝子はそのままです。

### できること

世界のゼノタイプをもっと多彩に。自作ゼノタイプも含めて、全てのゼノタイプの出現確率を派閥、ポーン種別、ミームごとに設定できます。

- バニラ、MOD、自作ゼノタイプの出現確率
- 派閥ごと、ポーン種別ごと、ミームごとの設定
- ランダムに生成された唯一無二のゼノタイプや、ハイブリッド (2つのゼノタイプの遺伝子を混ぜたもの) の出現
- 自作ゼノタイプの一覧とエディタへのショートカット

元のMODの機能は全て残しています。

### FORKEDでの変更点

- **出現確率を正確に**: 元のMODでは、ゲームがベースライナーを選んだ後にだけ自作ゼノタイプの抽選が行われるため、実際の確率が設定値より低くなっていました。これを修正しました。
- **RimWorld 1.7対応**
- **既存ゼノタイプの編集**: バニラやMODのゼノタイプ (ベースライナーも含む) の名前、遺伝子、遺伝するかどうか、説明文を変更できます。変更点だけを保存するので、いつでも元に戻せます。MODを外しても元に戻ります。編集はその後に生成されるポーンにだけ反映されます。
- **項目ごとに割合 / 重み**: 確率を固定するか、残りを重みで分け合うかを選べます。
- **テンプレート**: 出現確率の組み合わせを保存して使い回せます。
- **設定画面の整理**: タブを「出現確率」と「ゼノタイプ編集」に分類、一覧をバニラ / MOD / 自作でグループ分け、検索窓、並べ替え、不要な自作ゼノタイプを一覧から隠す機能。
- 日本語翻訳

### 必要なもの

- [Harmony](https://steamcommunity.com/workshop/filedetails/?id=2009463077)
- Biotech DLC

設定は全て「オプション > MODの設定」から行います。ゲーム中のボタンはありません。

### クレジットとライセンス

- 元のMOD: **Bradson**氏、**Gordohn**氏 - [GitHub](https://github.com/bbradson/Xenotype-Spawn-Control)
- フォーク: **Kulur**
- [MITライセンス](LICENSE)。プレビュー画像は元のMODの画像に手を加えたものです。

不具合は[Issues](https://github.com/Kulur-K/Xenotype-Spawn-Control-Forked/issues)へお願いします。このフォークの不具合を原作者に報告しないでください。
