```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.76 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                      | keyCount | Mean        | Error         | StdDev     | Ratio | RatioSD | Gen0    | Gen1    | Gen2    | Allocated | Alloc Ratio |
|---------------------------- |--------- |------------:|--------------:|-----------:|------:|--------:|--------:|--------:|--------:|----------:|------------:|
| **Invalidation_NoMatchingKeys** | **?**        |    **27.62 μs** |      **2.431 μs** |   **0.133 μs** |  **1.00** |    **0.00** |  **0.1831** |       **-** |       **-** |  **16.94 KB** |        **1.00** |
|                             |          |             |               |            |       |         |         |         |         |           |             |
| **Invalidation_MultipleKeys**   | **5**        | **2,451.55 μs** |  **5,915.277 μs** | **324.236 μs** |     **?** |       **?** | **15.6250** | **15.6250** | **15.6250** | **362.58 KB** |           **?** |
|                             |          |             |               |            |       |         |         |         |         |           |             |
| **Invalidation_MultipleKeys**   | **10**       | **4,537.13 μs** | **12,998.099 μs** | **712.470 μs** |     **?** |       **?** | **15.6250** | **15.6250** | **15.6250** |  **705.9 KB** |           **?** |
|                             |          |             |               |            |       |         |         |         |         |           |             |
| **Invalidation_MultipleKeys**   | **25**       | **5,574.35 μs** | **13,988.925 μs** | **766.780 μs** |     **?** |       **?** | **15.6250** | **15.6250** | **15.6250** | **885.91 KB** |           **?** |
