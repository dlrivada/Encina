```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.35GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                          | concurrencyLevel | Mean        | Error      | StdDev    | Ratio | RatioSD | Gen0    | Gen1   | Allocated | Alloc Ratio |
|-------------------------------- |----------------- |------------:|-----------:|----------:|------:|--------:|--------:|-------:|----------:|------------:|
| **Invalidation_ConcurrentCommands** | **10**               |   **328.79 μs** | **142.343 μs** |  **7.802 μs** |     **?** |       **?** | **10.2539** |      **-** | **174.18 KB** |           **?** |
|                                 |                  |             |            |           |       |         |         |        |           |             |
| **Invalidation_ConcurrentCommands** | **50**               | **1,685.61 μs** | **472.140 μs** | **25.880 μs** |     **?** |       **?** | **52.7344** | **1.9531** | **870.49 KB** |           **?** |
|                                 |                  |             |            |           |       |         |         |        |           |             |
| **Invalidation_NoMatchingKeys**     | **?**                |    **33.10 μs** |   **2.857 μs** |  **0.157 μs** |  **1.00** |    **0.00** |  **1.0376** |      **-** |  **17.14 KB** |        **1.00** |
