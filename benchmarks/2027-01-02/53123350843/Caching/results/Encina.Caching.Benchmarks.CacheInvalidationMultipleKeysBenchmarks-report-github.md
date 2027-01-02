```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.53GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.14 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                      | keyCount | Mean        | Error        | StdDev       | Ratio | RatioSD | Gen0    | Gen1    | Gen2    | Allocated | Alloc Ratio |
|---------------------------- |--------- |------------:|-------------:|-------------:|------:|--------:|--------:|--------:|--------:|----------:|------------:|
| **Invalidation_NoMatchingKeys** | **?**        |    **21.15 μs** |     **20.44 μs** |     **1.121 μs** |  **1.00** |    **0.00** |  **1.0071** |  **0.0305** |       **-** |  **16.93 KB** |        **1.00** |
|                             |          |             |              |              |       |         |         |         |         |           |             |
| **Invalidation_MultipleKeys**   | **5**        | **1,917.88 μs** |  **5,128.07 μs** |   **281.087 μs** |     **?** |       **?** | **16.6016** | **15.6250** | **15.6250** |  **362.6 KB** |           **?** |
|                             |          |             |              |              |       |         |         |         |         |           |             |
| **Invalidation_MultipleKeys**   | **10**       | **4,433.36 μs** | **16,202.16 μs** |   **888.095 μs** |     **?** |       **?** | **16.6016** | **15.6250** | **15.6250** | **705.88 KB** |           **?** |
|                             |          |             |              |              |       |         |         |         |         |           |             |
| **Invalidation_MultipleKeys**   | **25**       | **6,276.59 μs** | **30,489.91 μs** | **1,671.255 μs** |     **?** |       **?** | **17.5781** | **15.6250** | **15.6250** | **885.89 KB** |           **?** |
