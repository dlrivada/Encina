```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.17 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                      | keyCount | Mean         | Error        | StdDev       | Ratio | RatioSD | Gen0    | Gen1    | Gen2    | Allocated | Alloc Ratio |
|---------------------------- |--------- |-------------:|-------------:|-------------:|------:|--------:|--------:|--------:|--------:|----------:|------------:|
| **Invalidation_NoMatchingKeys** | **?**        |     **42.58 μs** |     **17.08 μs** |     **0.936 μs** |  **1.00** |    **0.00** |  **1.0376** |       **-** |       **-** |  **17.22 KB** |        **1.00** |
|                             |          |              |              |              |       |         |         |         |         |           |             |
| **Invalidation_MultipleKeys**   | **5**        |  **4,073.27 μs** | **12,508.23 μs** |   **685.619 μs** |     **?** |       **?** | **17.5781** | **16.6016** | **16.6016** | **362.59 KB** |           **?** |
|                             |          |              |              |              |       |         |         |         |         |           |             |
| **Invalidation_MultipleKeys**   | **10**       | **15,776.44 μs** | **53,097.74 μs** | **2,910.466 μs** |     **?** |       **?** | **17.5781** | **16.6016** | **16.6016** |  **705.9 KB** |           **?** |
|                             |          |              |              |              |       |         |         |         |         |           |             |
| **Invalidation_MultipleKeys**   | **25**       | **13,349.01 μs** | **83,619.82 μs** | **4,583.485 μs** |     **?** |       **?** | **17.5781** | **15.6250** | **15.6250** | **885.93 KB** |           **?** |
