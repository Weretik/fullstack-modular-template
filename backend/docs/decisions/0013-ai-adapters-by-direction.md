# 0013. AI adapters by direction: MCP tools in an optional `<Module>.Mcp` project, model clients in Infrastructure

Status: accepted, 2026-12-10

## Context

AI features reach a module from two sides. An AI client (a chat assistant, an IDE, another agent) can call the
application through the Model Context Protocol (MCP): a server lists tools, each with a name, a description for the
model and a JSON schema of its arguments, and the client's model decides which tool to call. And the application can
call a model itself through `IChatClient` or a provider SDK, to read a document or draft a text.

Without a fixed place every feature would choose its own: tools in the host, an `Mcp/` folder in every `Api`, one
shared assistant module, or a model client called straight from a handler. The direction of the call decides the
layer, as it does for every adapter: an MCP server is an inbound adapter, like an HTTP endpoint; a model client is an
outbound adapter, like the database or an e-mail service.

## Decision

- **Inbound: `<Module>.Mcp`.** A module that offers tools gets an optional sixth project. It references only its own
  `Application`, `Contracts` (its own and other modules'), `BuildingBlocks.Api` and `ModelContextProtocol.AspNetCore`.
  A tool is a thin adapter: arguments → one command or query → `ISender` → tool result through the shared `Result`
  mapping; no business rule, validation or query in it. Every tool has a description and a `snake_case` name; read
  tools are marked read-only; a write tool makes a draft or a reversible change; a delete tool needs its own decision.
- **Registration.** `<Module>.Mcp` has `Add<Name>Mcp()`, called from `Add<Name>Module()` in the module's `Api`, the
  only project that references it. `BuildingBlocks.Api/Mcp/` holds the shared setup (Streamable HTTP, stateless, a
  call log, the `Result` mapping, the rate limit and authorization policy); the host maps one `/mcp` and keeps no list
  of tools, so removing a module removes its tools.
- **Who is calling.** Tools run with the signed-in user's permissions. A remote client signs in with OAuth 2.1, and
  the `Identity` module is the authorization server: protected resource and authorization server metadata, dynamic
  client registration with an allowlist of redirect hosts, the authorization code flow with PKCE `S256` only and public
  clients only. The access token is an ordinary session of that user, with the same lifetime and revocation as the
  admin app's sign-in. The OAuth endpoints are anonymous by design and use the sign-in rate limit.
- **Outbound: Infrastructure behind a port.** `Application` declares the port with the module's own types; the
  `IChatClient` client and its options live in `Infrastructure`. Tools that the application gives a model wrap the
  module's use cases the same way MCP tools do.
- **Package boundary.** Only `*.Mcp` and `BuildingBlocks.Api` reference the MCP SDK; only `Infrastructure` projects
  reference model packages.

## Consequences

- AI clients can use a module with no second deployable, and every module still carries all its entry points.
- One more project per module that offers tools.
- OAuth code in `Identity` is security code; the first module with tools adds it with tests of the whole flow.
- `tests/ArchitectureTests/Boundaries/AiAdapterTests.cs` checks the references and package boundaries now; the first
  tool adds tests for descriptions, `snake_case` names and the absence of delete tools.
