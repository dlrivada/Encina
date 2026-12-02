```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon Platinum 8370C CPU 2.80GHz (Max: 2.78GHz), 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.26 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                          | Mean | Error | Ratio | RatioSD | Rank | Alloc Ratio |
|------------------------------------------------ |-----:|------:|------:|--------:|-----:|------------:|
| &#39;Pipeline: Block mode, compliant request&#39;       |   NA |    NA |     ? |       ? |    ? |           ? |
| &#39;Pipeline: Block mode, non-compliant (blocked)&#39; |   NA |    NA |     ? |       ? |    ? |           ? |
| &#39;Pipeline: Warn mode, non-compliant&#39;            |   NA |    NA |     ? |       ? |    ? |           ? |
| &#39;Pipeline: Disabled mode (no validation)&#39;       |   NA |    NA |     ? |       ? |    ? |           ? |
| &#39;Pipeline: No attribute (skip branch)&#39;          |   NA |    NA |     ? |       ? |    ? |           ? |

Benchmarks with issues:
  PrivacyByDesignPipelineBenchmarks.'Pipeline: Block mode, compliant request': ShortRun(IterationCount=3, LaunchCount=1, WarmupCount=3)
  PrivacyByDesignPipelineBenchmarks.'Pipeline: Block mode, non-compliant (blocked)': ShortRun(IterationCount=3, LaunchCount=1, WarmupCount=3)
  PrivacyByDesignPipelineBenchmarks.'Pipeline: Warn mode, non-compliant': ShortRun(IterationCount=3, LaunchCount=1, WarmupCount=3)
  PrivacyByDesignPipelineBenchmarks.'Pipeline: Disabled mode (no validation)': ShortRun(IterationCount=3, LaunchCount=1, WarmupCount=3)
  PrivacyByDesignPipelineBenchmarks.'Pipeline: No attribute (skip branch)': ShortRun(IterationCount=3, LaunchCount=1, WarmupCount=3)
