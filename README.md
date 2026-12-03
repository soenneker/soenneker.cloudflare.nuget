[![Docker Hub](https://img.shields.io/docker/pulls/soenneker/cloudflare-nuget?style=for-the-badge&logo=docker&label=Docker%20Hub)](https://hub.docker.com/r/soenneker/cloudflare-nuget)
[![Docker publish workflow](https://img.shields.io/github/actions/workflow/status/soenneker/soenneker.cloudflare.nuget/publish-container.yml?branch=main&style=for-the-badge&label=Docker%20publish)](https://github.com/soenneker/soenneker.cloudflare.nuget/actions/workflows/publish-container.yml)
[![](https://img.shields.io/nuget/v/soenneker.cloudflare.nuget.svg?style=for-the-badge)](https://www.nuget.org/packages/soenneker.cloudflare.nuget/)
[![](https://img.shields.io/github/actions/workflow/status/soenneker/soenneker.cloudflare.nuget/build-and-test.yml?style=for-the-badge)](https://github.com/soenneker/soenneker.cloudflare.nuget/actions/workflows/build-and-test.yml)
[![](https://img.shields.io/nuget/dt/soenneker.cloudflare.nuget.svg?style=for-the-badge)](https://www.nuget.org/packages/soenneker.cloudflare.nuget/)
[![](https://img.shields.io/github/actions/workflow/status/soenneker/soenneker.cloudflare.nuget/codeql.yml?style=for-the-badge)](https://github.com/soenneker/soenneker.cloudflare.nuget/actions/workflows/codeql.yml)

# ![](https://user-images.githubusercontent.com/4441470/224455560-91ed3ee7-f510-4041-a8d2-3fc093025112.png) Soenneker.Cloudflare.NuGet
### A private NuGet service on Cloudflare Workers, Containers, D1, and R2.

## Installation

```
dotnet add package Soenneker.Cloudflare.NuGet
```

The file is copied to the output directory, and located at the relative path: `Resources\`.
