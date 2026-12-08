# Sample: gateway

Two services behind a YARP gateway that validates the token and forwards the user.

[![CI of gateway by day](reports/gateway/ci.svg)](https://dotskit.sawking.tech/samples.html#gateway)

![How to read the days](https://raw.githubusercontent.com/sawking-tech/DotNetSolutionKit.Samples/full/.samples/legend.svg)

Each square is a day in UTC, Monday at the top and Sunday at the bottom. A day shows the result of the
last CI run up to it: green for a pass, red for a failure. A day without a run shows how long ago the
run was: after a pass it turns a step bluer every 2 days, after a failure a little darker every day,
ice blue or dark red from day 30 on. A day keeps its colour; a new run makes its day green or red
again. A pale square is a day before the first run; the fading squares on the right are the weeks to
come.

Generated from [DotNetSolutionKit v3.0.0](https://github.com/sawking-tech/DotNetSolutionKit/releases/tag/v3.0.0) with:

```bash
dotnet new DotNetSolutionKit -N ST -P DotNetSolutionKit.Samples -S Orders --solution --github-cicd true --allow-scripts yes
dotnet new DotNetSolutionKit -N ST -P DotNetSolutionKit.Samples -S Billing --allow-scripts yes
dotnet new DotNetSolutionKit -N ST -P DotNetSolutionKit.Samples -S Gateway --api-gateway true --allow-scripts yes
```

Nothing here is edited by hand: the branch is replaced when the template moves on.
