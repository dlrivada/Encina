```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12.07 GB Available
.NET SDK 11.0.100
  [Host]    : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                          | concurrencyLevel | Mean        | Error     | StdDev    | Median      | Ratio | RatioSD | Gen0    | Gen1   | Allocated | Alloc Ratio |
|-------------------------------- |----------------- |------------:|----------:|----------:|------------:|------:|--------:|--------:|-------:|----------:|------------:|
| **Invalidation_ConcurrentCommands** | **10**               |   **301.52 μs** |  **1.436 μs** |  **2.059 μs** |   **300.90 μs** |     **?** |       **?** | **10.2539** |      **-** | **174.21 KB** |           **?** |
|                                 |                  |             |           |           |             |       |         |         |        |           |             |
| **Invalidation_ConcurrentCommands** | **50**               | **1,505.55 μs** | **10.459 μs** | **15.330 μs** | **1,506.19 μs** |     **?** |       **?** | **52.7344** | **1.9531** | **870.42 KB** |           **?** |
|                                 |                  |             |           |           |             |       |         |         |        |           |             |
| **Invalidation_NoMatchingKeys**     | **?**                |    **29.05 μs** |  **0.502 μs** |  **0.719 μs** |    **29.55 μs** |  **1.00** |    **0.00** |  **1.0681** | **0.0305** |  **17.49 KB** |        **1.00** |
