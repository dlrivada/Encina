```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.04GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.89 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                      | keyCount | Mean        | Error         | StdDev       | Ratio | RatioSD | Gen0    | Gen1    | Gen2    | Allocated | Alloc Ratio |
|---------------------------- |--------- |------------:|--------------:|-------------:|------:|--------:|--------:|--------:|--------:|----------:|------------:|
| **Invalidation_NoMatchingKeys** | **?**        |    **40.13 μs** |      **1.968 μs** |     **0.108 μs** |  **1.00** |    **0.00** |  **1.0376** |       **-** |       **-** |   **17.4 KB** |        **1.00** |
|                             |          |             |               |              |       |         |         |         |         |           |             |
| **Invalidation_MultipleKeys**   | **5**        | **3,192.29 μs** |  **8,882.306 μs** |   **486.869 μs** |     **?** |       **?** | **17.5781** | **16.6016** | **16.6016** | **362.58 KB** |           **?** |
|                             |          |             |               |              |       |         |         |         |         |           |             |
| **Invalidation_MultipleKeys**   | **10**       | **6,468.56 μs** | **20,511.528 μs** | **1,124.306 μs** |     **?** |       **?** | **17.5781** | **16.6016** | **16.6016** | **705.87 KB** |           **?** |
|                             |          |             |               |              |       |         |         |         |         |           |             |
| **Invalidation_MultipleKeys**   | **25**       | **9,261.79 μs** | **31,717.433 μs** | **1,738.540 μs** |     **?** |       **?** | **17.5781** | **15.6250** | **15.6250** | **885.91 KB** |           **?** |
