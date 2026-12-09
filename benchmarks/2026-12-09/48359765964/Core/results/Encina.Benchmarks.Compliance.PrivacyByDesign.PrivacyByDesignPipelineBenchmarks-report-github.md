```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 2.98GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.71 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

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
