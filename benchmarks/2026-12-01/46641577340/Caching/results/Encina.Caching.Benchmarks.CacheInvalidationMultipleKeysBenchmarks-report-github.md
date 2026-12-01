```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12.06 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                      | keyCount | Mean         | Error         | StdDev       | Ratio | RatioSD | Gen0    | Gen1    | Gen2    | Allocated | Alloc Ratio |
|---------------------------- |--------- |-------------:|--------------:|-------------:|------:|--------:|--------:|--------:|--------:|----------:|------------:|
| **Invalidation_NoMatchingKeys** | **?**        |     **29.41 μs** |      **1.080 μs** |     **0.059 μs** |  **1.00** |    **0.00** |  **1.0376** |  **0.0305** |       **-** |   **17.2 KB** |        **1.00** |
|                             |          |              |               |              |       |         |         |         |         |           |             |
| **Invalidation_MultipleKeys**   | **5**        |  **2,977.51 μs** | **10,417.595 μs** |   **571.024 μs** |     **?** |       **?** | **17.5781** | **16.6016** | **16.6016** | **362.58 KB** |           **?** |
|                             |          |              |               |              |       |         |         |         |         |           |             |
| **Invalidation_MultipleKeys**   | **10**       |  **8,512.00 μs** | **46,608.865 μs** | **2,554.789 μs** |     **?** |       **?** | **17.5781** | **16.6016** | **16.6016** | **705.89 KB** |           **?** |
|                             |          |              |               |              |       |         |         |         |         |           |             |
| **Invalidation_MultipleKeys**   | **25**       | **18,324.24 μs** | **88,662.740 μs** | **4,859.904 μs** |     **?** |       **?** | **17.5781** | **15.6250** | **15.6250** | **885.93 KB** |           **?** |
