```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.59GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.85 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                          | concurrencyLevel | Mean        | Error     | StdDev    | Ratio | RatioSD | Gen0    | Allocated | Alloc Ratio |
|-------------------------------- |----------------- |------------:|----------:|----------:|------:|--------:|--------:|----------:|------------:|
| **Invalidation_ConcurrentCommands** | **10**               |   **422.09 μs** |  **17.96 μs** |  **0.984 μs** |     **?** |       **?** | **10.2539** |  **173.6 KB** |           **?** |
|                                 |                  |             |           |           |       |         |         |           |             |
| **Invalidation_ConcurrentCommands** | **50**               | **2,150.01 μs** | **441.48 μs** | **24.199 μs** |     **?** |       **?** | **50.7813** |  **867.2 KB** |           **?** |
|                                 |                  |             |           |           |       |         |         |           |             |
| **Invalidation_NoMatchingKeys**     | **?**                |    **39.41 μs** |  **10.01 μs** |  **0.549 μs** |  **1.00** |    **0.00** |  **1.0376** |  **17.52 KB** |        **1.00** |
