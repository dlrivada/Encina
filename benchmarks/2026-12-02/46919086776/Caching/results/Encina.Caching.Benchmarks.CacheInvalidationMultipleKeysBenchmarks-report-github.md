```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.53GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.89 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                      | keyCount | Mean        | Error         | StdDev     | Ratio | RatioSD | Gen0    | Gen1    | Gen2    | Allocated | Alloc Ratio |
|---------------------------- |--------- |------------:|--------------:|-----------:|------:|--------:|--------:|--------:|--------:|----------:|------------:|
| **Invalidation_NoMatchingKeys** | **?**        |    **19.49 μs** |      **2.794 μs** |   **0.153 μs** |  **1.00** |    **0.00** |  **1.0376** |  **0.0305** |       **-** |  **17.18 KB** |        **1.00** |
|                             |          |             |               |            |       |         |         |         |         |           |             |
| **Invalidation_MultipleKeys**   | **5**        | **3,815.00 μs** | **12,189.107 μs** | **668.126 μs** |     **?** |       **?** | **17.5781** | **16.1133** | **16.1133** | **702.61 KB** |           **?** |
|                             |          |             |               |            |       |         |         |         |         |           |             |
| **Invalidation_MultipleKeys**   | **10**       | **3,752.76 μs** | **13,677.610 μs** | **749.716 μs** |     **?** |       **?** | **16.6016** | **15.6250** | **15.6250** | **705.88 KB** |           **?** |
|                             |          |             |               |            |       |         |         |         |         |           |             |
| **Invalidation_MultipleKeys**   | **25**       | **5,032.50 μs** | **16,959.500 μs** | **929.607 μs** |     **?** |       **?** | **17.5781** | **15.6250** | **15.6250** |  **885.9 KB** |           **?** |
