```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6973P-C 4.17GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.06 GB Available
.NET SDK 11.0.100
  [Host]    : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                                          | Mean | Error | Ratio | RatioSD | Rank | Alloc Ratio |
|------------------------------------------------ |-----:|------:|------:|--------:|-----:|------------:|
| &#39;Pipeline: Block mode, compliant request&#39;       |   NA |    NA |     ? |       ? |    ? |           ? |
| &#39;Pipeline: Block mode, non-compliant (blocked)&#39; |   NA |    NA |     ? |       ? |    ? |           ? |
| &#39;Pipeline: Warn mode, non-compliant&#39;            |   NA |    NA |     ? |       ? |    ? |           ? |
| &#39;Pipeline: Disabled mode (no validation)&#39;       |   NA |    NA |     ? |       ? |    ? |           ? |
| &#39;Pipeline: No attribute (skip branch)&#39;          |   NA |    NA |     ? |       ? |    ? |           ? |

Benchmarks with issues:
  PrivacyByDesignPipelineBenchmarks.'Pipeline: Block mode, compliant request': MediumRun(IterationCount=15, LaunchCount=2, WarmupCount=10)
  PrivacyByDesignPipelineBenchmarks.'Pipeline: Block mode, non-compliant (blocked)': MediumRun(IterationCount=15, LaunchCount=2, WarmupCount=10)
  PrivacyByDesignPipelineBenchmarks.'Pipeline: Warn mode, non-compliant': MediumRun(IterationCount=15, LaunchCount=2, WarmupCount=10)
  PrivacyByDesignPipelineBenchmarks.'Pipeline: Disabled mode (no validation)': MediumRun(IterationCount=15, LaunchCount=2, WarmupCount=10)
  PrivacyByDesignPipelineBenchmarks.'Pipeline: No attribute (skip branch)': MediumRun(IterationCount=15, LaunchCount=2, WarmupCount=10)
