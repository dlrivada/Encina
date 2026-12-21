```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 2.99GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.11 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                          | concurrencyLevel | Mean        | Error      | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|-------------------------------- |----------------- |------------:|-----------:|----------:|------:|--------:|-------:|----------:|------------:|
| **Invalidation_ConcurrentCommands** | **10**               |   **372.55 μs** |  **70.210 μs** |  **3.848 μs** |     **?** |       **?** | **1.9531** | **173.58 KB** |           **?** |
|                                 |                  |             |            |           |       |         |        |           |             |
| **Invalidation_ConcurrentCommands** | **50**               | **1,883.83 μs** | **315.805 μs** | **17.310 μs** |     **?** |       **?** | **9.7656** | **867.29 KB** |           **?** |
|                                 |                  |             |            |           |       |         |        |           |             |
| **Invalidation_NoMatchingKeys**     | **?**                |    **35.44 μs** |   **0.963 μs** |  **0.053 μs** |  **1.00** |    **0.00** | **0.1831** |  **17.37 KB** |        **1.00** |
