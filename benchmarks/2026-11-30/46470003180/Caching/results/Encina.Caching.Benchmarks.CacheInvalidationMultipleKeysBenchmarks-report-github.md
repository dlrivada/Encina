```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.71GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.98 GB Available
.NET SDK 10.0.404
  [Host]   : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v3
  ShortRun : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                      | keyCount | Mean        | Error         | StdDev       | Ratio | RatioSD | Gen0    | Gen1    | Gen2    | Allocated | Alloc Ratio |
|---------------------------- |--------- |------------:|--------------:|-------------:|------:|--------:|--------:|--------:|--------:|----------:|------------:|
| **Invalidation_NoMatchingKeys** | **?**        |    **37.83 μs** |      **1.219 μs** |     **0.067 μs** |  **1.00** |    **0.00** |  **1.0376** |       **-** |       **-** |  **17.45 KB** |        **1.00** |
|                             |          |             |               |              |       |         |         |         |         |           |             |
| **Invalidation_MultipleKeys**   | **5**        | **3,203.79 μs** |  **8,896.744 μs** |   **487.661 μs** |     **?** |       **?** | **17.5781** | **16.6016** | **16.6016** | **362.56 KB** |           **?** |
|                             |          |             |               |              |       |         |         |         |         |           |             |
| **Invalidation_MultipleKeys**   | **10**       | **6,399.41 μs** | **18,090.709 μs** |   **991.613 μs** |     **?** |       **?** | **17.5781** | **16.6016** | **16.6016** | **705.92 KB** |           **?** |
|                             |          |             |               |              |       |         |         |         |         |           |             |
| **Invalidation_MultipleKeys**   | **25**       | **9,235.66 μs** | **39,474.395 μs** | **2,163.725 μs** |     **?** |       **?** | **17.5781** | **15.6250** | **15.6250** | **886.08 KB** |           **?** |
