```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.83 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                          | concurrencyLevel | Mean        | Error    | StdDev    | Ratio | RatioSD | Gen0    | Gen1   | Allocated | Alloc Ratio |
|-------------------------------- |----------------- |------------:|---------:|----------:|------:|--------:|--------:|-------:|----------:|------------:|
| **Invalidation_ConcurrentCommands** | **10**               |   **302.41 μs** | **1.957 μs** |  **2.743 μs** |     **?** |       **?** | **10.2539** |      **-** | **173.59 KB** |           **?** |
|                                 |                  |             |          |           |       |         |         |        |           |             |
| **Invalidation_ConcurrentCommands** | **50**               | **1,523.96 μs** | **8.235 μs** | **11.810 μs** |     **?** |       **?** | **52.7344** | **1.9531** | **867.25 KB** |           **?** |
|                                 |                  |             |          |           |       |         |         |        |           |             |
| **Invalidation_NoMatchingKeys**     | **?**                |    **29.52 μs** | **0.085 μs** |  **0.127 μs** |  **1.00** |    **0.00** |  **1.0376** | **0.0305** |  **17.23 KB** |        **1.00** |
