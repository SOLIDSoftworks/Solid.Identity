# Solid.Identity [![build](https://github.com/SOLIDSoftworks/Solid.Identity/actions/workflows/test.yml/badge.svg?branch=v4)](https://github.com/SOLIDSoftworks/Solid.Identity/actions/workflows/test.yml)
This repository is a collection of packages that we have written over the years, consolodated into a single repository.

## v4 releases

The v4 packages target .NET 8, .NET 9, and .NET 10. Build with the .NET 10 SDK and install the .NET 8 and 9 runtimes (including ASP.NET Core) to run the full test suite.

The **publish** workflow defaults to a dry run: it builds and tests all three targets and packs the solution. To publish from `v4`, supply an unused v4 version and turn off the dry run:

```sh
gh workflow run publish.yml --ref v4 -f version=4.0.6 -f dry-run=false
```

Publishing uses [NuGet Trusted Publishing](https://learn.microsoft.com/en-us/nuget/nuget-org/trusted-publishing). Set the `NUGET_USER` Actions secret to the NuGet.org profile name associated with the policy, rather than an email address. The policy must match owner `SOLIDSoftworks`, repository `Solid.Identity`, and workflow file `publish.yml`, with the environment field left blank. The workflow exchanges its GitHub OIDC token for a short-lived NuGet API key, pushes the packages, and creates a GitHub release for the exact commit it built. A prerelease version such as `4.0.6-rc.1` also works.

## The packages
- Solid.Http.Core
- Solid.Http.Json
- Solid.Http.Xml
- Solid.Http.Zip
- Solid.Http
- Solid.IdentityModel.Tokens
- Solid.IdentityModel.Tokens.Saml
- Solid.IdentityModel.Xml
- Solid.IdentityModel.Protocols.WsTrust
- Solid.Identity.Protocols.Saml2p
- Solid.Identity.Protocols.WsTrust
- Solid.ServiceModel
- Solid.Extensions.ServiceModel
- Solid.ServiceModel.Security.WsTrust
- Solid.Testing.Core
- Solid.Testing.AspNetCore
- Solid.Testing.AspNetCore.Extensions.Https
- Solid.Testing.AspNetCore.Extensions.XUnit
- Solid.Extensions.AspNetCore.Soap
- Solid.Extensions.AspNetCore.XUnit.Soap
- Solid.Testing.Certificates
