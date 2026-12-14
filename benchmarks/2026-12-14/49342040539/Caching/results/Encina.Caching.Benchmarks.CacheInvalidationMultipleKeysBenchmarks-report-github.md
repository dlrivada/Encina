```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.53GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.77 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                      | keyCount | Mean        | Error         | StdDev     | Ratio | RatioSD | Gen0    | Gen1    | Gen2    | Allocated | Alloc Ratio |
|---------------------------- |--------- |------------:|--------------:|-----------:|------:|--------:|--------:|--------:|--------:|----------:|------------:|
| **Invalidation_NoMatchingKeys** | **?**        |    **18.83 μs** |      **1.326 μs** |   **0.073 μs** |  **1.00** |    **0.00** |  **1.0376** |  **0.0305** |       **-** |  **17.38 KB** |        **1.00** |
|                             |          |             |               |            |       |         |         |         |         |           |             |
| **Invalidation_MultipleKeys**   | **5**        | **3,787.93 μs** | **12,716.894 μs** | **697.056 μs** |     **?** |       **?** | **17.5781** | **16.1133** | **16.1133** |  **702.6 KB** |           **?** |
|                             |          |             |               |            |       |         |         |         |         |           |             |
| **Invalidation_MultipleKeys**   | **10**       | **3,877.01 μs** | **13,323.050 μs** | **730.281 μs** |     **?** |       **?** | **16.6016** | **15.6250** | **15.6250** | **705.89 KB** |           **?** |
|                             |          |             |               |            |       |         |         |         |         |           |             |
| **Invalidation_MultipleKeys**   | **25**       | **4,983.04 μs** | **17,226.733 μs** | **944.255 μs** |     **?** |       **?** | **17.5781** | **15.6250** | **15.6250** | **885.95 KB** |           **?** |
