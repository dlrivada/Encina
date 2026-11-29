```

BenchmarkDotNet v0.15.8, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.67GHz, 1 CPU, 4 logical and 2 physical cores
.NET SDK 10.0.404
  [Host]    : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v3
  MediumRun : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v3

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                          | concurrencyLevel | Mean        | Error     | StdDev    | Ratio | RatioSD | Gen0    | Allocated | Alloc Ratio |
|-------------------------------- |----------------- |------------:|----------:|----------:|------:|--------:|--------:|----------:|------------:|
| **Invalidation_ConcurrentCommands** | **10**               |   **412.77 μs** |  **1.233 μs** |  **1.768 μs** |     **?** |       **?** | **10.2539** |  **173.8 KB** |           **?** |
|                                 |                  |             |           |           |       |         |         |           |             |
| **Invalidation_ConcurrentCommands** | **50**               | **2,031.17 μs** | **14.333 μs** | **20.556 μs** |     **?** |       **?** | **50.7813** | **868.38 KB** |           **?** |
|                                 |                  |             |           |           |       |         |         |           |             |
| **Invalidation_NoMatchingKeys**     | **?**                |    **38.63 μs** |  **0.284 μs** |  **0.416 μs** |  **1.00** |    **0.01** |  **1.0376** |   **17.1 KB** |        **1.00** |
