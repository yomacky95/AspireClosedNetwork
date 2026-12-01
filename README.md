# Aspire Azure Private Link テンプレート

React (Vite)、ASP.NET Core、Azure Database for PostgreSQL Flexible Server、Azure Key Vault の構成を生成する Aspire 17.0.0 テンプレートです。Azure では Container Apps の入口、PostgreSQL、Key Vault、コンテナーイメージ用の Azure Container Registry (ACR) を Private Endpoint 経由にします。

## GitHub から生成する

Aspire CLI 17.0.0 以降で、次のコマンドを実行します。再現性が必要な場合は `--template-repository-ref` にタグまたはコミット SHA を指定できます。[Aspire CLI のテンプレート仕様](https://aspire.dev/reference/cli/commands/aspire-new/)

```powershell
aspire new --template-repository https://github.com/yomacky95/AspireClosedNetwork --template-path templates/closed-network --name PrivatePortal --output ./PrivatePortal
```

このリポジトリをチェックアウト済みなら、ルートから次のコマンドで確認できます。

```powershell
aspire new --template-path ./templates/closed-network --name PrivatePortal --output ./PrivatePortal
```

生成後の起動、Azure 配備、疎通確認は [プロジェクトの README](templates/closed-network/README.md) を参照してください。テンプレートの一部は [Aspire 17.0.0 の公式スターター](https://github.com/microsoft/aspire/tree/v17.0.0/src/Aspire.ProjectTemplates) に基づきます。ライセンスは [MIT](LICENSE.txt) です。
