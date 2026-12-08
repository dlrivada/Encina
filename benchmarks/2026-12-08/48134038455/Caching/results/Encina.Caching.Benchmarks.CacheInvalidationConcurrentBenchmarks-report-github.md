```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.40GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12.63 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                          | concurrencyLevel | Mean        | Error     | StdDev    | Ratio | RatioSD | Gen0    | Gen1   | Allocated | Alloc Ratio |
|-------------------------------- |----------------- |------------:|----------:|----------:|------:|--------:|--------:|-------:|----------:|------------:|
| **Invalidation_ConcurrentCommands** | **10**               |   **216.87 μs** |  **44.73 μs** |  **2.452 μs** |     **?** |       **?** | **10.4980** | **0.2441** |  **174.2 KB** |           **?** |
|                                 |                  |             |           |           |       |         |         |        |           |             |
| **Invalidation_ConcurrentCommands** | **50**               | **1,044.94 μs** | **512.94 μs** | **28.116 μs** |     **?** |       **?** | **52.7344** | **1.9531** | **870.44 KB** |           **?** |
|                                 |                  |             |           |           |       |         |         |        |           |             |
| **Invalidation_NoMatchingKeys**     | **?**                |    **20.88 μs** |  **14.98 μs** |  **0.821 μs** |  **1.00** |    **0.00** |  **1.0376** | **0.0305** |  **17.06 KB** |        **1.00** |
