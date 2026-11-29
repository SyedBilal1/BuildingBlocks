# Consuming `SharedFoundation` from GitHub Packages

This guide explains how downstream `.NET 11` solutions configure NuGet feeds, authenticate locally and in GitHub Actions CI, and install or update the **`SharedFoundation`** NuGet package published from `SyedBilal1/BuildingBlocks`.

- **Package ID:** `SharedFoundation`
- **Root C# Namespace / Assembly:** `Shared.Foundation` (`Shared.Foundation.*`)
- **GitHub Packages Feed:** `https://nuget.pkg.github.com/SyedBilal1/index.json`
- **Direct Release Assets (`.nupkg` & `.snupkg`):** `https://github.com/SyedBilal1/BuildingBlocks/releases`

---

## 1. Add `nuget.config` to Your Consuming Solution Root

Copy [../templates/consumer.nuget.config](../templates/consumer.nuget.config) into the root directory of your consuming repository (next to your `.sln` / `.slnx` file) and rename it to **`nuget.config`**:

```bash
cp path/to/BuildingBlocks/templates/consumer.nuget.config ./nuget.config
```

What this configuration does:
1. **`<clear />` + deterministic feeds:** Registers `nuget.org` (`https://api.nuget.org/v3/index.json`) and `github` (`https://nuget.pkg.github.com/SyedBilal1/index.json`).
2. **Zero-secret source control:** Reads credentials from `%GITHUB_USERNAME%` and `%GITHUB_PACKAGES_TOKEN%` environment variables so Personal Access Tokens (PATs) are never committed to Git.
3. **`<packageSourceMapping>`:** Routes `SharedFoundation*` exclusively to `github` and all public packages (`*`) exclusively to `nuget.org`, preventing `401 Unauthorized` / `403 Forbidden` lookup errors on public packages and protecting against dependency-confusion attacks.

---

## 2. Local Developer Authentication

GitHub Packages' NuGet registry always requires authentication—even for public repositories.

### Step 2.1 — Generate a Classic GitHub Personal Access Token (PAT)
1. Open **GitHub Settings** -> **Developer settings** -> **Personal access tokens** -> **Tokens (classic)**.
   *(Note: GitHub Packages NuGet registry requires a **classic** PAT; fine-grained PATs are not supported by the NuGet service.)*
2. Click **Generate new token (classic)**.
3. Select the **`read:packages`** scope (no write scopes are needed for consumers).
4. Copy the generated `ghp_...` token. If your organization enforces SAML SSO, click **Configure SSO** -> **Authorize** next to the token.

### Step 2.2 — Option A (Recommended): Set Environment Variables for `nuget.config`

Set `GITHUB_USERNAME` and `GITHUB_PACKAGES_TOKEN` in your local user environment so `dotnet restore`, Visual Studio, VS Code C# Dev Kit, and JetBrains Rider expand `%GITHUB_USERNAME%` and `%GITHUB_PACKAGES_TOKEN%` automatically.

**Windows PowerShell (persist for your user profile + current session):**
```powershell
$env:GITHUB_USERNAME = "<your-github-username>"
$env:GITHUB_PACKAGES_TOKEN = "<your-classic-pat-with-read-packages>"

[Environment]::SetEnvironmentVariable("GITHUB_USERNAME", $env:GITHUB_USERNAME, "User")
[Environment]::SetEnvironmentVariable("GITHUB_PACKAGES_TOKEN", $env:GITHUB_PACKAGES_TOKEN, "User")
```

**Windows Command Prompt (`cmd.exe`):**
```cmd
setx GITHUB_USERNAME "<your-github-username>"
setx GITHUB_PACKAGES_TOKEN "<your-classic-pat-with-read-packages>"
```

**macOS / Linux (`~/.zshrc` or `~/.bashrc`):**
```bash
export GITHUB_USERNAME="<your-github-username>"
export GITHUB_PACKAGES_TOKEN="<your-classic-pat-with-read-packages>"
```

> **Tip:** Restart Visual Studio / VS Code after setting persistent user environment variables so the IDE process inherits them.

### Step 2.3 — Option B: Register the Source Globally via `dotnet nuget add source`

If your repository does not commit `<packageSourceCredentials>` in `nuget.config`, you can store credentials in your machine's user-level NuGet config (`%APPDATA%\NuGet\NuGet.Config` on Windows or `~/.nuget/NuGet/NuGet.Config` on macOS/Linux):

```bash
# Windows (encrypts password with Windows DPAPI)
dotnet nuget add source "https://nuget.pkg.github.com/SyedBilal1/index.json" \
  --name github \
  --username "<your-github-username>" \
  --password "<your-classic-pat-with-read-packages>"

# Linux / macOS (DPAPI is unavailable; store in user profile with restricted 0600 file permissions)
dotnet nuget add source "https://nuget.pkg.github.com/SyedBilal1/index.json" \
  --name github \
  --username "<your-github-username>" \
  --password "<your-classic-pat-with-read-packages>" \
  --store-password-in-clear-text
```

---

## 3. Downstream GitHub Actions CI Authentication

When your consuming microservice restores `SharedFoundation` in GitHub Actions, choose **Option A** (same GitHub owner/org, zero custom secrets) or **Option B** (cross-owner/external repositories).

### Option A — Zero-Secret Access Using `secrets.GITHUB_TOKEN` (Same Owner / Organization)

1. Open the **`SharedFoundation`** package page on GitHub (`https://github.com/users/SyedBilal1/packages/nuget/package/SharedFoundation` or the repository's **Packages** sidebar).
2. Go to **Package settings** -> **Manage Actions access**.
3. Click **Add repository**, select your consuming repository, and assign the **`Read`** role.
4. In the consuming repository's workflow, grant `packages: read` and map `GITHUB_USERNAME` + `GITHUB_PACKAGES_TOKEN` to `secrets.GITHUB_TOKEN` (assuming `nuget.config` from `templates/consumer.nuget.config` is committed at the repo root):

```yaml
permissions:
  contents: read
  packages: read

steps:
  - uses: actions/checkout@v4

  - name: Setup .NET 11
    uses: actions/setup-dotnet@v4
    with:
      dotnet-version: '11.0.x'

  - name: Restore dependencies
    env:
      GITHUB_USERNAME: ${{ github.actor }}
      GITHUB_PACKAGES_TOKEN: ${{ secrets.GITHUB_TOKEN }}
    run: dotnet restore
```

### Option B — Cross-Owner / Organization Secret (`PACKAGES_READ_PAT`)

If the consuming workflow runs in a different GitHub user/organization account where `Manage Actions access` cannot grant `GITHUB_TOKEN` access:

1. Create a classic PAT with **`read:packages`** scope only.
2. Save it in the consuming repository or organization under **Settings** -> **Secrets and variables** -> **Actions** as **`PACKAGES_READ_PAT`**.
3. Pass it as `GITHUB_PACKAGES_TOKEN` during restore:

```yaml
steps:
  - uses: actions/checkout@v4

  - name: Setup .NET 11
    uses: actions/setup-dotnet@v4
    with:
      dotnet-version: '11.0.x'

  - name: Restore dependencies
    env:
      GITHUB_USERNAME: SyedBilal1
      GITHUB_PACKAGES_TOKEN: ${{ secrets.PACKAGES_READ_PAT }}
    run: dotnet restore
```

---

## 4. Installing, Pinning & Updating `SharedFoundation`

### Install Latest Stable Version via .NET CLI
```bash
dotnet add src/YourService.Application/YourService.Application.csproj package SharedFoundation
```

### Install or Update to a Specific Version
```bash
dotnet add src/YourService.Application/YourService.Application.csproj package SharedFoundation --version 4.0.0
```

### Direct `.csproj` `PackageReference`
```xml
<ItemGroup>
  <PackageReference Include="SharedFoundation" Version="4.0.0" />
</ItemGroup>
```

### Central Package Management (`Directory.Packages.props`)
If your solution sets `<ManagePackageVersionsCentrally>true</ManagePackageVersionsCentrally>`:
```xml
<!-- Directory.Packages.props -->
<ItemGroup>
  <PackageVersion Include="SharedFoundation" Version="4.0.0" />
</ItemGroup>

<!-- Project .csproj -->
<ItemGroup>
  <PackageReference Include="SharedFoundation" />
</ItemGroup>
```

### Migrating from Legacy `Shared.Foundation` Package ID
Only the NuGet `PackageId` changed (`Shared.Foundation` -> `SharedFoundation`). The compiled assembly name (`Shared.Foundation.dll`) and all C# namespaces (`Shared.Foundation.Domain.*`, `Shared.Foundation.Application.*`, `Shared.Foundation.Infrastructure.*`, `Shared.Foundation.Common.*`, `Shared.Foundation.Extensions`) remain unchanged—no `using` directives or registration code need to be modified.

---

## 5. IntelliSense, Step-Through Debugging & Troubleshooting

- **XML Documentation & Source Link:** `SharedFoundation` ships XML documentation (`Shared.Foundation.xml`), embedded portable PDB symbols (`Shared.Foundation.pdb`), and GitHub Source Link metadata directly inside `.nupkg`, plus standalone `.snupkg` symbol archives attached to every [GitHub Release](https://github.com/SyedBilal1/BuildingBlocks/releases).
- **`401 Unauthorized` during `dotnet restore`:** Verify `GITHUB_USERNAME` and `GITHUB_PACKAGES_TOKEN` are set in the current shell (`echo $env:GITHUB_USERNAME` in PowerShell) and that the token is a **classic** PAT with `read:packages` (not expired).
- **`403 Forbidden` in GitHub Actions:** Add the consuming repository under **Package settings -> Manage Actions access (`Read`)** and ensure the job declares `permissions: packages: read`, or switch to `secrets.PACKAGES_READ_PAT`.
- **`NU1101: Unable to find package SharedFoundation`:** Confirm `nuget.config` is at or above the directory where `dotnet restore` runs (`dotnet nuget list source` should show both `nuget.org` and `github` Enabled).
