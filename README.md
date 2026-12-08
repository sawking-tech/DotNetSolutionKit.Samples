# Sample: full

Every flag: the bus with an outbox, Infisical, feature flags, the API diff, access rules over a tenant tree, object storage, ClickHouse, MongoDB and email; three services, the third, Notifications, added by dotskit after the template made the first two.

[![CI of full by day](reports/full/ci.svg)](https://dotskit.sawking.tech/samples.html#full)

Generated from [DotNetSolutionKit v3.0.0](https://github.com/sawking-tech/DotNetSolutionKit/releases/tag/v3.0.0) with:

```bash
dotnet new DotNetSolutionKit -N ST -P DotNetSolutionKit.Samples -S Orders --solution --github-cicd true --messaging rabbitmq:outbox -I true --diff-api true --feature-flags true --hierarchy-rules true --storage true --clickhouse true --mongodb true --allow-scripts yes --code-style true
dotnet new DotNetSolutionKit -N ST -P DotNetSolutionKit.Samples -S Billing --messaging rabbitmq:outbox -I true --diff-api true --feature-flags true --storage true --clickhouse true --allow-scripts yes
dotskit init
dotskit new -S Notifications --notify email --messaging rabbitmq:outbox --diff-api true
```

dotskit is the template's tool, SawKing.DotsKit.Tool of the same version; it ran here with --yes and
--allow-dirty, as the folder was a fresh generation, not a git tree.

Nothing here is edited by hand: the branch is replaced when the template moves on.

## The samples

| Branch | What it shows | CI |
|---|---|---|
| [`single`](https://github.com/sawking-tech/DotNetSolutionKit.Samples/tree/single) | One service with the defaults: PostgreSQL, Hangfire, docker compose files, and CI. | [![CI](https://github.com/sawking-tech/DotNetSolutionKit.Samples/actions/workflows/ci.yml/badge.svg?branch=single)](https://github.com/sawking-tech/DotNetSolutionKit.Samples/actions/workflows/ci.yml?query=branch%3Asingle) |
| [`gateway`](https://github.com/sawking-tech/DotNetSolutionKit.Samples/tree/gateway) | Two services behind a YARP gateway that validates the token and forwards the user. | [![CI](https://github.com/sawking-tech/DotNetSolutionKit.Samples/actions/workflows/ci.yml/badge.svg?branch=gateway)](https://github.com/sawking-tech/DotNetSolutionKit.Samples/actions/workflows/ci.yml?query=branch%3Agateway) |
| [`full`](https://github.com/sawking-tech/DotNetSolutionKit.Samples/tree/full) | Every flag: the bus with an outbox, Infisical, feature flags, the API diff, access rules over a tenant tree, object storage, ClickHouse, MongoDB and email; three services, the third, Notifications, added by dotskit after the template made the first two. | [![CI](https://github.com/sawking-tech/DotNetSolutionKit.Samples/actions/workflows/ci.yml/badge.svg?branch=full)](https://github.com/sawking-tech/DotNetSolutionKit.Samples/actions/workflows/ci.yml?query=branch%3Afull) |
| [`full-alt`](https://github.com/sawking-tech/DotNetSolutionKit.Samples/tree/full-alt) | SQL Server, xUnit, secrets from Vault, Kubernetes manifests and the audit journal, which rides on the bus with an outbox; two services. | [![CI](https://github.com/sawking-tech/DotNetSolutionKit.Samples/actions/workflows/ci.yml/badge.svg?branch=full-alt)](https://github.com/sawking-tech/DotNetSolutionKit.Samples/actions/workflows/ci.yml?query=branch%3Afull-alt) |
| [`full-dev`](https://github.com/sawking-tech/DotNetSolutionKit.Samples/tree/full-dev) | The flags of full and the ones dev adds before a release, generated from the template's dev once a day when it has moved. A red CI here is a break in dev before a release. Its third service, Notifications, is added by dotskit after the template made the first two. | [![CI](https://github.com/sawking-tech/DotNetSolutionKit.Samples/actions/workflows/ci.yml/badge.svg?branch=full-dev)](https://github.com/sawking-tech/DotNetSolutionKit.Samples/actions/workflows/ci.yml?query=branch%3Afull-dev) |
| [`canary`](https://github.com/sawking-tech/DotNetSolutionKit.Samples/tree/canary) | Not a sample: the detector of the runner's environment. One recipe generated from the newest release of the template on the SDK the runner brings, built and tested by canary.yml. Creates no branch and is never shown on the samples page. | [![CI](https://github.com/sawking-tech/DotNetSolutionKit.Samples/actions/workflows/ci.yml/badge.svg?branch=canary)](https://github.com/sawking-tech/DotNetSolutionKit.Samples/actions/workflows/ci.yml?query=branch%3Acanary) |
| [`lifecycle`](https://github.com/sawking-tech/DotNetSolutionKit.Samples/tree/lifecycle) | The life of a solution on the template: made with the release two minors before the next one, changed by the team, then described, upgraded and grown by dotskit, each step a commit. Owned by lifecycle.yml, not generated from a release tag. | [![CI](https://github.com/sawking-tech/DotNetSolutionKit.Samples/actions/workflows/ci.yml/badge.svg?branch=lifecycle)](https://github.com/sawking-tech/DotNetSolutionKit.Samples/actions/workflows/ci.yml?query=branch%3Alifecycle) |

The CI of each branch by day, as [the samples page](https://dotskit.sawking.tech/samples.html) shows it:

[![CI of single by day](https://raw.githubusercontent.com/sawking-tech/DotNetSolutionKit.Samples/single/reports/single/ci.svg)](https://dotskit.sawking.tech/samples.html#single)

[![CI of gateway by day](https://raw.githubusercontent.com/sawking-tech/DotNetSolutionKit.Samples/gateway/reports/gateway/ci.svg)](https://dotskit.sawking.tech/samples.html#gateway)

[![CI of full by day](https://raw.githubusercontent.com/sawking-tech/DotNetSolutionKit.Samples/full/reports/full/ci.svg)](https://dotskit.sawking.tech/samples.html#full)

[![CI of full-alt by day](https://raw.githubusercontent.com/sawking-tech/DotNetSolutionKit.Samples/full-alt/reports/full-alt/ci.svg)](https://dotskit.sawking.tech/samples.html#full-alt)

[![CI of full-dev by day](https://raw.githubusercontent.com/sawking-tech/DotNetSolutionKit.Samples/full-dev/reports/full-dev/ci.svg)](https://dotskit.sawking.tech/samples.html#full-dev)

[![CI of canary by day](https://raw.githubusercontent.com/sawking-tech/DotNetSolutionKit.Samples/canary/reports/canary/ci.svg)](https://dotskit.sawking.tech/samples.html#canary)

[![CI of lifecycle by day](https://raw.githubusercontent.com/sawking-tech/DotNetSolutionKit.Samples/lifecycle/reports/lifecycle/ci.svg)](https://dotskit.sawking.tech/samples.html#lifecycle)

![How to read the days](https://raw.githubusercontent.com/sawking-tech/DotNetSolutionKit.Samples/full/.samples/legend.svg)

Each square is a day in UTC, Monday at the top and Sunday at the bottom. A day shows the result of the
last CI run up to it: green for a pass, red for a failure. A day without a run shows how long ago the
run was: after a pass it turns a step bluer every 2 days, after a failure a little darker every day,
ice blue or dark red from day 30 on. A day keeps its colour; a new run makes its day green or red
again. A pale square is a day before the first run; the fading squares on the right are the weeks to
come.

On a release [regenerate](.github/workflows/regenerate.yml) rebuilds every branch: the newest tag is the
release, and the template's samples-dispatch wakes this repository the minute the packages are out.
full-dev follows dev instead, where the next release is built: it is rebuilt on that next release, or by
hand: gh workflow run regenerate.yml -f force=true.
[lifecycle](https://github.com/sawking-tech/DotNetSolutionKit.Samples/tree/lifecycle) is the life of a solution rather than a generation: made with the release
two minors before the next one, changed by the team, then described, upgraded and grown by dotskit, a commit
a step; [its workflow](.github/workflows/lifecycle.yml) keeps its own daily cron.
After each CI run of a branch, [report](.github/workflows/report.yml) writes the run into the branch's
reports/<branch>/ folder: tests, coverage, time and the branch's files, one file per release, and
ci.svg, the picture of its days above.
The automation - what starts a rebuild and what the runs mean - is in
[.samples/AUTOMATION.md](.samples/AUTOMATION.md).
