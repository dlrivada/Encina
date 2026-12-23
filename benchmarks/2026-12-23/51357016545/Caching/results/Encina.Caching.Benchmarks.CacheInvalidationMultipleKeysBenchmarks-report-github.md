```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.22GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.18 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                      | keyCount | Mean         | Error         | StdDev       | Ratio | RatioSD | Gen0    | Gen1    | Gen2    | Allocated | Alloc Ratio |
|---------------------------- |--------- |-------------:|--------------:|-------------:|------:|--------:|--------:|--------:|--------:|----------:|------------:|
| **Invalidation_NoMatchingKeys** | **?**        |     **21.46 μs** |      **0.464 μs** |     **0.025 μs** |  **1.00** |    **0.00** |  **1.0376** |  **0.0305** |       **-** |  **17.18 KB** |        **1.00** |
|                             |          |              |               |              |       |         |         |         |         |           |             |
| **Invalidation_MultipleKeys**   | **5**        |  **2,654.32 μs** | **13,498.536 μs** |   **739.900 μs** |     **?** |       **?** | **16.6016** | **15.6250** | **15.6250** | **362.57 KB** |           **?** |
|                             |          |              |               |              |       |         |         |         |         |           |             |
| **Invalidation_MultipleKeys**   | **10**       |  **7,308.58 μs** | **77,022.372 μs** | **4,221.856 μs** |     **?** |       **?** | **17.5781** | **16.6016** | **16.6016** | **705.87 KB** |           **?** |
|                             |          |              |               |              |       |         |         |         |         |           |             |
| **Invalidation_MultipleKeys**   | **25**       | **10,472.64 μs** | **45,279.673 μs** | **2,481.932 μs** |     **?** |       **?** | **17.5781** | **15.6250** | **15.6250** | **885.92 KB** |           **?** |
