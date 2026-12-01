```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.60GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12.06 GB Available
.NET SDK 10.0.404
  [Host]   : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v3
  ShortRun : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                      | keyCount | Mean        | Error         | StdDev       | Ratio | RatioSD | Gen0    | Gen1    | Gen2    | Allocated | Alloc Ratio |
|---------------------------- |--------- |------------:|--------------:|-------------:|------:|--------:|--------:|--------:|--------:|----------:|------------:|
| **Invalidation_NoMatchingKeys** | **?**        |    **37.86 μs** |      **8.748 μs** |     **0.480 μs** |  **1.00** |    **0.00** |  **1.0376** |       **-** |       **-** |  **17.19 KB** |        **1.00** |
|                             |          |             |               |              |       |         |         |         |         |           |             |
| **Invalidation_MultipleKeys**   | **5**        | **3,173.93 μs** |  **8,288.910 μs** |   **454.343 μs** |     **?** |       **?** | **17.5781** | **16.6016** | **16.6016** | **362.58 KB** |           **?** |
|                             |          |             |               |              |       |         |         |         |         |           |             |
| **Invalidation_MultipleKeys**   | **10**       | **6,603.60 μs** | **19,800.844 μs** | **1,085.351 μs** |     **?** |       **?** | **17.5781** | **16.6016** | **16.6016** | **705.91 KB** |           **?** |
|                             |          |             |               |              |       |         |         |         |         |           |             |
| **Invalidation_MultipleKeys**   | **25**       | **8,582.56 μs** | **29,242.675 μs** | **1,602.890 μs** |     **?** |       **?** | **17.5781** | **15.6250** | **15.6250** | **886.07 KB** |           **?** |
