# AspireClosedNetwork

React (Vite) と ASP.NET Core を Azure Container Apps に配備するサンプルです。ブラウザーは同じオリジンにある `/api/status` を呼び出します。Azure では ASP.NET Core が Vite のビルド成果物も配信し、API はマネージド ID で PostgreSQL と Key Vault に接続します。

## ローカルで起動

.NET 10 SDK、Aspire CLI 17.0.0 以降、Node.js と npm、Linux コンテナーを実行できる Docker を準備します。Node.js は 24 LTS で検証しています。

```powershell
aspire run
```

Dashboard で `webfrontend` の URL を開きます。Vite が `/api` を ASP.NET Core に転送し、画面にローカル PostgreSQL の接続状態が表示されます。開発時は Aspire が npm の依存をインストールし、PostgreSQL をコンテナーで起動します。Key Vault のチェックは Azure 配備時に有効になります。

Aspire 17.0.0 の既定では、ローカルは PostgreSQL 18、Azure は 16 です。バージョン固有の機能を使う場合は AppHost で両方のバージョンを揃えてください。

## Azure のネットワーク

```mermaid
flowchart LR
    User["VNet に接続したブラウザー"] --> Ingress["Container Apps Private Endpoint"]
    Ingress --> App["Container Apps<br/>React + ASP.NET Core"]
    App --> Db["PostgreSQL Private Endpoint"]
    App --> Vault["Key Vault Private Endpoint"]
    App --> Registry["ACR Private Endpoint"]
    Runner["VNet に接続した配備端末"] --> Registry
```

| 接続先 | Private DNS ゾーン |
| --- | --- |
| Container Apps 環境 | `privatelink.<region>.azurecontainerapps.io` |
| PostgreSQL Flexible Server | `privatelink.postgres.database.azure.com` |
| Key Vault | `privatelink.vaultcore.azure.net` |
| ACR Premium | `privatelink.azurecr.io` |

4 サービスの Public Network Access を無効にし、サブネットに Service Endpoint を設定しません。Key Vault と ACR は信頼済みサービスによるネットワークルールのバイパスも無効です。Container App の `external` ingress は環境外から Private Endpoint 経由で到達するための設定です。環境の公開アクセスは無効です。[Container Apps の Private Endpoint](https://learn.microsoft.com/azure/container-apps/how-to-use-private-endpoint)

VNet は `10.42.0.0/16`、Container Apps 委任サブネットは `10.42.0.0/23`、Private Endpoint 用は `10.42.2.0/27`、管理端末用は `10.42.3.0/24` です。既存ネットワークとピアリングする場合は AppHost の CIDR を確認し、クライアント側からも上記の Private DNS ゾーンを解決できるようにします。

このテンプレートの閉域化は、アプリへの受信と各 PaaS のデータプレーンが対象です。Azure 管理 API、Entra ID、依存パッケージの取得などに必要な送信通信は実行環境から許可してください。サンプル画面にユーザー認証は含まれていません。PostgreSQL のマネージド ID には、Aspire の既定でサーバーの Entra 管理者ロールが付与されます。業務アプリに転用する際は、アプリ用の PostgreSQL ロールに必要な権限を個別に付与してください。[Aspire の PostgreSQL 統合](https://aspire.dev/integrations/cloud/azure/azure-postgresql/azure-postgresql-host/)

## Azure に配備

Azure CLI でサインインし、対象リソースグループでリソースの作成とロール割り当てが可能な ID を使います。レジストリへのイメージ送信には `AcrPush` または該当するレジストリ設定に応じた書き込みロールが必要です。例のリージョンは必要に応じて変更してください。ACR Premium、Private Endpoint、PostgreSQL などに Azure の利用料金が発生します。

```powershell
az login
$env:Azure__SubscriptionId = '<subscription-id>'
$env:Azure__Location = 'japaneast'
$env:Azure__ResourceGroup = 'rg-private-portal'
```

1. 初回は、Azure 管理 API に接続できる端末でインフラを先に作成します。ACR を含め公開アクセスは作成時から無効です。

   ```powershell
   aspire do provision-azure-bicep-resources --environment Production
   ```

2. Private Endpoint に到達できる端末で同じ生成済みプロジェクトを開き、同じ Azure 設定を指定します。管理サブネットに置いた VM、VPN・ピアリング経由の端末、または VNet に接続済みの自己ホスト型ランナーを使用できます。ACR のログイン名とリージョンデータ用ホスト名が Private Endpoint の IP に解決されることを確認します。
3. その端末からアプリをビルドして配備します。

   ```powershell
   aspire deploy --environment Production
   ```

### 配備後の確認

- VNet 側から Container App、PostgreSQL、Key Vault、ACR の通常の FQDN を名前解決し、プライベート IP が返ることを確認します。
- Container App の HTTPS URL と `/api/status` を開きます。PostgreSQL と Key Vault のチェックが `Healthy` なら、実行時 ID で両サービスへ到達できています。レスポンスにシークレット値は含まれません。
- VNet 外からアプリへ到達できないことを確認します。Azure 側では 4 サービスの公開アクセスが `Disabled`、Private Endpoint の承認状態が `Approved`、サブネットの `serviceEndpoints` が空であることを確認します。

### Azure に接続せずに構成を確認

```powershell
aspire publish --output-path ./aspire-output
bicep build ./aspire-output/main.bicep
```

`aspire publish` は配備用の Bicep を出力します。Aspire 17.0.0 の Azure ネットワーク連携は実験的 API のため、その診断抑制は AppHost の該当ブロックに限定しています。Container Apps の入口は、生成される `aca-ingress` モジュールも確認してください。

このプロジェクトの一部は [Aspire 17.0.0 の公式スターター](https://github.com/microsoft/aspire/tree/v17.0.0/src/Aspire.ProjectTemplates) に基づきます。[MIT ライセンス](LICENSE.txt) を参照してください。
