```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.65GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.22 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                          | concurrencyLevel | Mean        | Error    | StdDev   | Ratio | RatioSD | Gen0    | Allocated | Alloc Ratio |
|-------------------------------- |----------------- |------------:|---------:|---------:|------:|--------:|--------:|----------:|------------:|
| **Invalidation_ConcurrentCommands** | **10**               |   **423.45 μs** | **0.881 μs** | **1.319 μs** |     **?** |       **?** | **10.2539** | **173.58 KB** |           **?** |
|                                 |                  |             |          |          |       |         |         |           |             |
| **Invalidation_ConcurrentCommands** | **50**               | **2,123.14 μs** | **6.672 μs** | **9.780 μs** |     **?** |       **?** | **50.7813** | **867.24 KB** |           **?** |
|                                 |                  |             |          |          |       |         |         |           |             |
| **Invalidation_NoMatchingKeys**     | **?**                |    **41.98 μs** | **0.282 μs** | **0.405 μs** |  **1.00** |    **0.00** |  **1.0376** |  **17.07 KB** |        **1.00** |
