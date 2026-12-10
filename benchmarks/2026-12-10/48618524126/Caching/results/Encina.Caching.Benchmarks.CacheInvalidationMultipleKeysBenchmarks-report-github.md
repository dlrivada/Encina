```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.24GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.59 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                      | keyCount | Mean         | Error         | StdDev       | Ratio | RatioSD | Gen0    | Gen1    | Gen2    | Allocated | Alloc Ratio |
|---------------------------- |--------- |-------------:|--------------:|-------------:|------:|--------:|--------:|--------:|--------:|----------:|------------:|
| **Invalidation_NoMatchingKeys** | **?**        |     **41.71 μs** |      **5.223 μs** |     **0.286 μs** |  **1.00** |    **0.00** |  **1.0376** |       **-** |       **-** |  **17.31 KB** |        **1.00** |
|                             |          |              |               |              |       |         |         |         |         |           |             |
| **Invalidation_MultipleKeys**   | **5**        |  **4,506.05 μs** | **10,935.435 μs** |   **599.408 μs** |     **?** |       **?** | **17.5781** | **16.6016** | **16.6016** | **362.56 KB** |           **?** |
|                             |          |              |               |              |       |         |         |         |         |           |             |
| **Invalidation_MultipleKeys**   | **10**       | **10,665.56 μs** | **16,745.794 μs** |   **917.893 μs** |     **?** |       **?** | **17.5781** | **16.6016** | **16.6016** |  **705.9 KB** |           **?** |
|                             |          |              |               |              |       |         |         |         |         |           |             |
| **Invalidation_MultipleKeys**   | **25**       | **17,158.70 μs** | **83,862.931 μs** | **4,596.810 μs** |     **?** |       **?** | **19.5313** | **17.5781** | **17.5781** | **914.43 KB** |           **?** |
