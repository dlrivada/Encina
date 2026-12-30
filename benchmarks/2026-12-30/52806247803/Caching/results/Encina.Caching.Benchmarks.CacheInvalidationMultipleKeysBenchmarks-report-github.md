```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.82 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                      | keyCount | Mean        | Error         | StdDev       | Ratio | RatioSD | Gen0    | Gen1    | Gen2    | Allocated | Alloc Ratio |
|---------------------------- |--------- |------------:|--------------:|-------------:|------:|--------:|--------:|--------:|--------:|----------:|------------:|
| **Invalidation_NoMatchingKeys** | **?**        |    **29.87 μs** |      **1.166 μs** |     **0.064 μs** |  **1.00** |    **0.00** |  **1.0376** |  **0.0305** |       **-** |  **17.02 KB** |        **1.00** |
|                             |          |             |               |              |       |         |         |         |         |           |             |
| **Invalidation_MultipleKeys**   | **5**        | **2,715.76 μs** |  **7,641.576 μs** |   **418.861 μs** |     **?** |       **?** | **17.5781** | **16.6016** | **16.6016** | **362.56 KB** |           **?** |
|                             |          |             |               |              |       |         |         |         |         |           |             |
| **Invalidation_MultipleKeys**   | **10**       | **5,843.18 μs** | **24,830.354 μs** | **1,361.035 μs** |     **?** |       **?** | **17.5781** | **16.6016** | **16.6016** | **705.91 KB** |           **?** |
|                             |          |             |               |              |       |         |         |         |         |           |             |
| **Invalidation_MultipleKeys**   | **25**       | **8,028.19 μs** | **33,369.643 μs** | **1,829.103 μs** |     **?** |       **?** | **19.5313** | **17.5781** | **17.5781** | **914.91 KB** |           **?** |
