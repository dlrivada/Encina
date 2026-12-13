```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.01GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.4 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                          | concurrencyLevel | Mean        | Error    | StdDev   | Median      | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|-------------------------------- |----------------- |------------:|---------:|---------:|------------:|------:|--------:|-------:|----------:|------------:|
| **Invalidation_ConcurrentCommands** | **10**               |   **276.08 μs** | **0.366 μs** | **0.524 μs** |   **275.89 μs** |     **?** |       **?** | **1.9531** | **173.59 KB** |           **?** |
|                                 |                  |             |          |          |             |       |         |        |           |             |
| **Invalidation_ConcurrentCommands** | **50**               | **1,393.01 μs** | **2.277 μs** | **3.337 μs** | **1,392.54 μs** |     **?** |       **?** | **9.7656** | **867.31 KB** |           **?** |
|                                 |                  |             |          |          |             |       |         |        |           |             |
| **Invalidation_NoMatchingKeys**     | **?**                |    **27.15 μs** | **0.193 μs** | **0.282 μs** |    **27.38 μs** |  **1.00** |    **0.00** | **0.1831** |  **17.16 KB** |        **1.00** |
