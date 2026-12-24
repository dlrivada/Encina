```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.63GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.16 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                      | keyCount | Mean        | Error         | StdDev       | Ratio | RatioSD | Gen0    | Gen1    | Gen2    | Allocated | Alloc Ratio |
|---------------------------- |--------- |------------:|--------------:|-------------:|------:|--------:|--------:|--------:|--------:|----------:|------------:|
| **Invalidation_NoMatchingKeys** | **?**        |    **41.46 μs** |      **3.190 μs** |     **0.175 μs** |  **1.00** |    **0.00** |  **1.0376** |       **-** |       **-** |  **17.27 KB** |        **1.00** |
|                             |          |             |               |              |       |         |         |         |         |           |             |
| **Invalidation_MultipleKeys**   | **5**        | **3,198.75 μs** |  **8,591.621 μs** |   **470.936 μs** |     **?** |       **?** | **17.5781** | **16.6016** | **16.6016** | **362.56 KB** |           **?** |
|                             |          |             |               |              |       |         |         |         |         |           |             |
| **Invalidation_MultipleKeys**   | **10**       | **6,520.25 μs** | **23,252.582 μs** | **1,274.553 μs** |     **?** |       **?** | **17.5781** | **16.6016** | **16.6016** | **705.86 KB** |           **?** |
|                             |          |             |               |              |       |         |         |         |         |           |             |
| **Invalidation_MultipleKeys**   | **25**       | **9,884.16 μs** | **44,280.158 μs** | **2,427.145 μs** |     **?** |       **?** | **17.5781** | **15.6250** | **15.6250** | **885.94 KB** |           **?** |
