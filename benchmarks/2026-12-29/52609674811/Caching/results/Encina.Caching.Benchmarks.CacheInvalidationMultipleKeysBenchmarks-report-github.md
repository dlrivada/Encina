```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.47GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.79 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                      | keyCount | Mean        | Error         | StdDev     | Ratio | RatioSD | Gen0    | Gen1    | Gen2    | Allocated | Alloc Ratio |
|---------------------------- |--------- |------------:|--------------:|-----------:|------:|--------:|--------:|--------:|--------:|----------:|------------:|
| **Invalidation_NoMatchingKeys** | **?**        |    **30.55 μs** |      **2.701 μs** |   **0.148 μs** |  **1.00** |    **0.00** |  **0.1831** |       **-** |       **-** |  **17.28 KB** |        **1.00** |
|                             |          |             |               |            |       |         |         |         |         |           |             |
| **Invalidation_MultipleKeys**   | **5**        | **2,609.52 μs** |  **6,787.002 μs** | **372.019 μs** |     **?** |       **?** | **15.6250** | **15.6250** | **15.6250** | **362.61 KB** |           **?** |
|                             |          |             |               |            |       |         |         |         |         |           |             |
| **Invalidation_MultipleKeys**   | **10**       | **5,030.94 μs** | **13,853.527 μs** | **759.359 μs** |     **?** |       **?** | **15.6250** | **15.6250** | **15.6250** | **705.91 KB** |           **?** |
|                             |          |             |               |            |       |         |         |         |         |           |             |
| **Invalidation_MultipleKeys**   | **25**       | **6,294.03 μs** | **16,176.453 μs** | **886.686 μs** |     **?** |       **?** | **15.6250** | **15.6250** | **15.6250** | **885.92 KB** |           **?** |
