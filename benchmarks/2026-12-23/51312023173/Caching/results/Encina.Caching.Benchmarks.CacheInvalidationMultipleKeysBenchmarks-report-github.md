```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.29GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.21 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                      | keyCount | Mean        | Error         | StdDev       | Ratio | RatioSD | Gen0    | Gen1    | Gen2    | Allocated | Alloc Ratio |
|---------------------------- |--------- |------------:|--------------:|-------------:|------:|--------:|--------:|--------:|--------:|----------:|------------:|
| **Invalidation_NoMatchingKeys** | **?**        |    **21.38 μs** |      **4.507 μs** |     **0.247 μs** |  **1.00** |    **0.00** |  **1.0376** |  **0.0305** |       **-** |  **17.22 KB** |        **1.00** |
|                             |          |             |               |              |       |         |         |         |         |           |             |
| **Invalidation_MultipleKeys**   | **5**        | **2,360.08 μs** | **10,815.973 μs** |   **592.860 μs** |     **?** |       **?** | **16.6016** | **15.6250** | **15.6250** |  **362.6 KB** |           **?** |
|                             |          |             |               |              |       |         |         |         |         |           |             |
| **Invalidation_MultipleKeys**   | **10**       | **4,404.08 μs** | **20,617.446 μs** | **1,130.112 μs** |     **?** |       **?** | **16.6016** | **15.6250** | **15.6250** | **705.89 KB** |           **?** |
|                             |          |             |               |              |       |         |         |         |         |           |             |
| **Invalidation_MultipleKeys**   | **25**       | **6,938.50 μs** |  **8,179.572 μs** |   **448.350 μs** |     **?** |       **?** | **17.5781** | **15.6250** | **15.6250** |  **885.9 KB** |           **?** |
