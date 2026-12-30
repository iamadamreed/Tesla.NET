import { origin } from "@origin/ci";

const dotnetHosts = [
  "builds.dotnet.microsoft.com",
  "dot.net",
  "api.nuget.org",
  "www.nuget.org",
  "nuget.azure.cn",
  "globalcdn.nuget.org",
];

origin({
  on: { pull_request: true, push: { branches: ["main"] } },
  jobs: {
    "hygiene-and-format": {
      name: "Hygiene & Formatting",
      timeout: "20m",
      platform: { cpu: 2, memory: "4Gi", disk: "16Gi" },
      egress: { allow: dotnetHosts },
      steps: [
        "curl -fsSL https://dot.net/v1/dotnet-install.sh -o /tmp/dotnet-install.sh",
        "bash /tmp/dotnet-install.sh --channel 10.0 --install-dir /tmp/dotnet",
        "bash /tmp/dotnet-install.sh --channel 11.0 --install-dir /tmp/dotnet",
        'echo "/tmp/dotnet" >> "$ORIGIN_CI_PATH"',
        'export PATH="/tmp/dotnet:$PATH"',
        'export DOTNET_ROOT="/tmp/dotnet"',
        "dotnet --list-sdks",
        "./scripts/verify-oss-hygiene.sh",
        "dotnet restore Tesla.slnx",
        "dotnet format whitespace Tesla.slnx --verify-no-changes --no-restore",
      ],
    },
    "build-test-pack": {
      name: "Build, Test & Pack",
      timeout: "30m",
      platform: { cpu: 4, memory: "8Gi", disk: "32Gi" },
      egress: { allow: dotnetHosts },
      steps: [
        "curl -fsSL https://dot.net/v1/dotnet-install.sh -o /tmp/dotnet-install.sh",
        "bash /tmp/dotnet-install.sh --channel 10.0 --install-dir /tmp/dotnet",
        "bash /tmp/dotnet-install.sh --channel 11.0 --install-dir /tmp/dotnet",
        'echo "/tmp/dotnet" >> "$ORIGIN_CI_PATH"',
        'export PATH="/tmp/dotnet:$PATH"',
        'export DOTNET_ROOT="/tmp/dotnet"',
        "dotnet --list-sdks",
        "dotnet restore Tesla.slnx",
        "dotnet build Tesla.slnx --configuration Release --no-restore",
        "dotnet test --solution Tesla.slnx --configuration Release --no-build -- --coverage --coverage-output-format cobertura --coverage-settings eng/coverage.settings.xml --report-trx --timeout 5m",
        "dotnet pack Tesla.slnx --configuration Release --no-build",
        "./scripts/verify-packages.sh artifacts/package/release",
        "dotnet run --project samples/Tesla.Sample.Cli/Tesla.Sample.Cli.csproj --configuration Release --framework net11.0",
      ],
    },
  },
});
