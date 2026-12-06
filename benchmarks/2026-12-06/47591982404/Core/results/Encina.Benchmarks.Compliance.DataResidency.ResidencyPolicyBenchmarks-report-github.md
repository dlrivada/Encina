```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon Platinum 8370C CPU 2.80GHz (Max: 0.80GHz), 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.19 GB Available
.NET SDK 11.0.100
  [Host]    : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                               | Mean | Error | Ratio | RatioSD | Rank | Alloc Ratio |
|------------------------------------- |-----:|------:|------:|--------:|-----:|------------:|
| &#39;Region lookup (baseline)&#39;           |   NA |    NA |     ? |       ? |    ? |           ? |
| &#39;Policy: IsAllowed (allowed region)&#39; |   NA |    NA |     ? |       ? |    ? |           ? |
| &#39;Policy: IsAllowed (blocked region)&#39; |   NA |    NA |     ? |       ? |    ? |           ? |
| &#39;Policy: GetAllowedRegions&#39;          |   NA |    NA |     ? |       ? |    ? |           ? |
| &#39;Transfer: intra-EEA (DE→FR)&#39;        |   NA |    NA |     ? |       ? |    ? |           ? |
| &#39;Transfer: third country (DE→US)&#39;    |   NA |    NA |     ? |       ? |    ? |           ? |

Benchmarks with issues:
  ResidencyPolicyBenchmarks.'Region lookup (baseline)': MediumRun(IterationCount=15, LaunchCount=2, WarmupCount=10)
  ResidencyPolicyBenchmarks.'Policy: IsAllowed (allowed region)': MediumRun(IterationCount=15, LaunchCount=2, WarmupCount=10)
  ResidencyPolicyBenchmarks.'Policy: IsAllowed (blocked region)': MediumRun(IterationCount=15, LaunchCount=2, WarmupCount=10)
  ResidencyPolicyBenchmarks.'Policy: GetAllowedRegions': MediumRun(IterationCount=15, LaunchCount=2, WarmupCount=10)
  ResidencyPolicyBenchmarks.'Transfer: intra-EEA (DE→FR)': MediumRun(IterationCount=15, LaunchCount=2, WarmupCount=10)
  ResidencyPolicyBenchmarks.'Transfer: third country (DE→US)': MediumRun(IterationCount=15, LaunchCount=2, WarmupCount=10)
