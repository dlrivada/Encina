```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.64GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.57 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                      | keyCount | Mean        | Error         | StdDev       | Ratio | RatioSD | Gen0    | Gen1    | Gen2    | Allocated | Alloc Ratio |
|---------------------------- |--------- |------------:|--------------:|-------------:|------:|--------:|--------:|--------:|--------:|----------:|------------:|
| **Invalidation_NoMatchingKeys** | **?**        |    **41.20 μs** |      **3.918 μs** |     **0.215 μs** |  **1.00** |    **0.00** |  **1.0376** |       **-** |       **-** |  **17.23 KB** |        **1.00** |
|                             |          |             |               |              |       |         |         |         |         |           |             |
| **Invalidation_MultipleKeys**   | **5**        | **3,316.00 μs** | **10,230.372 μs** |   **560.761 μs** |     **?** |       **?** | **17.5781** | **16.6016** | **16.6016** | **362.57 KB** |           **?** |
|                             |          |             |               |              |       |         |         |         |         |           |             |
| **Invalidation_MultipleKeys**   | **10**       | **7,495.19 μs** | **32,212.847 μs** | **1,765.695 μs** |     **?** |       **?** | **17.5781** | **16.6016** | **16.6016** | **705.87 KB** |           **?** |
|                             |          |             |               |              |       |         |         |         |         |           |             |
| **Invalidation_MultipleKeys**   | **25**       | **9,694.27 μs** | **37,563.006 μs** | **2,058.955 μs** |     **?** |       **?** | **17.5781** | **15.6250** | **15.6250** | **914.92 KB** |           **?** |
