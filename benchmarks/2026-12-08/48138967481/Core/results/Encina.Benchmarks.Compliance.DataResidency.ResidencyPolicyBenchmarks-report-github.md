```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon Platinum 8370C CPU 2.80GHz (Max: 2.79GHz), 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.81 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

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
  ResidencyPolicyBenchmarks.'Region lookup (baseline)': ShortRun(IterationCount=3, LaunchCount=1, WarmupCount=3)
  ResidencyPolicyBenchmarks.'Policy: IsAllowed (allowed region)': ShortRun(IterationCount=3, LaunchCount=1, WarmupCount=3)
  ResidencyPolicyBenchmarks.'Policy: IsAllowed (blocked region)': ShortRun(IterationCount=3, LaunchCount=1, WarmupCount=3)
  ResidencyPolicyBenchmarks.'Policy: GetAllowedRegions': ShortRun(IterationCount=3, LaunchCount=1, WarmupCount=3)
  ResidencyPolicyBenchmarks.'Transfer: intra-EEA (DE→FR)': ShortRun(IterationCount=3, LaunchCount=1, WarmupCount=3)
  ResidencyPolicyBenchmarks.'Transfer: third country (DE→US)': ShortRun(IterationCount=3, LaunchCount=1, WarmupCount=3)
