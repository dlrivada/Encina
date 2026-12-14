```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.60GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.81 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                      | keyCount | Mean         | Error         | StdDev       | Ratio | RatioSD | Gen0    | Gen1    | Gen2    | Allocated | Alloc Ratio |
|---------------------------- |--------- |-------------:|--------------:|-------------:|------:|--------:|--------:|--------:|--------:|----------:|------------:|
| **Invalidation_NoMatchingKeys** | **?**        |     **29.56 μs** |      **1.280 μs** |     **0.070 μs** |  **1.00** |    **0.00** |  **1.0376** |  **0.0305** |       **-** |  **17.23 KB** |        **1.00** |
|                             |          |              |               |              |       |         |         |         |         |           |             |
| **Invalidation_MultipleKeys**   | **5**        |  **3,012.07 μs** |  **8,859.855 μs** |   **485.639 μs** |     **?** |       **?** | **17.5781** | **16.6016** | **16.6016** | **362.56 KB** |           **?** |
|                             |          |              |               |              |       |         |         |         |         |           |             |
| **Invalidation_MultipleKeys**   | **10**       |  **6,511.53 μs** | **21,686.245 μs** | **1,188.696 μs** |     **?** |       **?** | **17.5781** | **16.6016** | **16.6016** | **705.92 KB** |           **?** |
|                             |          |              |               |              |       |         |         |         |         |           |             |
| **Invalidation_MultipleKeys**   | **25**       | **10,874.68 μs** | **65,138.149 μs** | **3,570.442 μs** |     **?** |       **?** | **17.5781** | **15.6250** | **15.6250** | **885.92 KB** |           **?** |
