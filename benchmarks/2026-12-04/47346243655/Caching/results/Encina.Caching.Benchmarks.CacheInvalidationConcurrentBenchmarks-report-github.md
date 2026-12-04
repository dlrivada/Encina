```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 3.55GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12.02 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                          | concurrencyLevel | Mean        | Error        | StdDev    | Ratio | RatioSD | Gen0    | Gen1   | Allocated | Alloc Ratio |
|-------------------------------- |----------------- |------------:|-------------:|----------:|------:|--------:|--------:|-------:|----------:|------------:|
| **Invalidation_ConcurrentCommands** | **10**               |   **283.71 μs** |    **88.999 μs** |  **4.878 μs** |     **?** |       **?** | **10.2539** |      **-** |  **174.2 KB** |           **?** |
|                                 |                  |             |              |           |       |         |         |        |           |             |
| **Invalidation_ConcurrentCommands** | **50**               | **1,336.47 μs** | **1,156.548 μs** | **63.394 μs** |     **?** |       **?** | **52.7344** | **1.9531** | **870.45 KB** |           **?** |
|                                 |                  |             |              |           |       |         |         |        |           |             |
| **Invalidation_NoMatchingKeys**     | **?**                |    **24.27 μs** |     **5.217 μs** |  **0.286 μs** |  **1.00** |    **0.00** |  **1.0376** | **0.0305** |  **17.39 KB** |        **1.00** |
