```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.17GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.19 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                      | keyCount | Mean        | Error        | StdDev       | Ratio | RatioSD | Gen0    | Gen1    | Gen2    | Allocated | Alloc Ratio |
|---------------------------- |--------- |------------:|-------------:|-------------:|------:|--------:|--------:|--------:|--------:|----------:|------------:|
| **Invalidation_NoMatchingKeys** | **?**        |    **21.40 μs** |     **13.51 μs** |     **0.740 μs** |  **1.00** |    **0.00** |  **1.0376** |  **0.0305** |       **-** |  **17.13 KB** |        **1.00** |
|                             |          |             |              |              |       |         |         |         |         |           |             |
| **Invalidation_MultipleKeys**   | **5**        | **2,079.14 μs** |  **5,993.85 μs** |   **328.543 μs** |     **?** |       **?** | **16.6016** | **15.6250** | **15.6250** | **362.58 KB** |           **?** |
|                             |          |             |              |              |       |         |         |         |         |           |             |
| **Invalidation_MultipleKeys**   | **10**       | **4,196.66 μs** | **15,728.93 μs** |   **862.156 μs** |     **?** |       **?** | **16.6016** | **15.6250** | **15.6250** | **705.88 KB** |           **?** |
|                             |          |             |              |              |       |         |         |         |         |           |             |
| **Invalidation_MultipleKeys**   | **25**       | **6,326.16 μs** | **21,115.49 μs** | **1,157.411 μs** |     **?** |       **?** | **17.5781** | **15.6250** | **15.6250** | **885.91 KB** |           **?** |
