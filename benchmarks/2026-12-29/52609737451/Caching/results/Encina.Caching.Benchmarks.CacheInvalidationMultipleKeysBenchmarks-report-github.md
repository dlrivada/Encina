```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.57GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.8 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                      | keyCount | Mean        | Error         | StdDev     | Ratio | RatioSD | Gen0    | Gen1    | Gen2    | Allocated | Alloc Ratio |
|---------------------------- |--------- |------------:|--------------:|-----------:|------:|--------:|--------:|--------:|--------:|----------:|------------:|
| **Invalidation_NoMatchingKeys** | **?**        |    **30.68 μs** |      **1.604 μs** |   **0.088 μs** |  **1.00** |    **0.00** |  **0.1831** |       **-** |       **-** |  **17.12 KB** |        **1.00** |
|                             |          |             |               |            |       |         |         |         |         |           |             |
| **Invalidation_MultipleKeys**   | **5**        | **2,608.65 μs** |  **6,179.199 μs** | **338.703 μs** |     **?** |       **?** | **15.6250** | **15.6250** | **15.6250** | **362.59 KB** |           **?** |
|                             |          |             |               |            |       |         |         |         |         |           |             |
| **Invalidation_MultipleKeys**   | **10**       | **4,915.97 μs** | **13,812.310 μs** | **757.099 μs** |     **?** |       **?** | **15.6250** | **15.6250** | **15.6250** | **705.88 KB** |           **?** |
|                             |          |             |               |            |       |         |         |         |         |           |             |
| **Invalidation_MultipleKeys**   | **25**       | **6,213.47 μs** | **15,999.127 μs** | **876.966 μs** |     **?** |       **?** | **15.6250** | **15.6250** | **15.6250** | **914.77 KB** |           **?** |
